using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>
/// How a task of a plan stops when other tasks tick steps in the plan's document. The simulation merges by whole file,
/// so a tick of any step conflicts with the task's own, as one on a neighbouring line does under git.
/// </summary>
public class PlanTickConflictTests
{
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [x] [[a]] Done.\n- [ ] [[b]] Two.\n- [ ] [[c]] Three.\n- [ ] [[d]] Four.\n- [ ] [[e]] {after b, c, d; gate} Land.\n";

    private static readonly string TickedB = Text.Replace("- [ ] [[b]] Two.", "- [x] [[b]] {by TST-TK-8} Two.");
    private static readonly string TickedBAndD = TickedB.Replace("- [ ] [[d]] Four.", "- [x] [[d]] {by TST-TK-9} Four.");

    /// <summary>An attempt that does the work of step c and ticks it, so the task's branch changes the plan's document.</summary>
    private static FakeAttempt BuildsC => new()
    {
        Files = { ["src/ok.txt"] = "pass" },
        ToolCalls = [new() { Tool = PlanStepTool.Tool, Select = [PlanStepTool.Tick, "c", ""] }],
    };

    private static SimulatedTestRepo Approved()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.Commit("A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
        return repo;
    }

    /// <summary>The plan's branch gains a commit, as another task's merge would give it.</summary>
    private static string Meanwhile(SimulatedTestRepo repo, string path, string text)
    {
        var commit = repo.MakeCommit(repo.Rev("tst/pl-1"), new Dictionary<string, string?> { [path] = text }, "Meanwhile");
        repo.MoveBranch("tst/pl-1", commit);
        return commit;
    }

    private static Task<TaskResult> Start(Driver driver) =>
        driver.StartAsync(Reviewed, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1c"] });

    private static TaskState State(SimulatedTestRepo repo) => TaskState.Fold(repo.Events("t"));

    [Fact]
    public async Task A_task_that_resolved_a_conflict_in_src_and_then_one_tick_escalates_at_the_next_tick_and_again_when_retried()
    {
        using var repo = Approved();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(BuildsC, Writes("src/ok.txt", "pass, both ways"), new FakeAttempt())));
        var ticks = new List<string>();
        driver.Probe = (point, id, attempt) =>
        {
            if (point == DriverPoint.AfterProvider && id == "implement")
            {
                switch (attempt)
                {
                    case 1:
                        Meanwhile(repo, "src/ok.txt", "pass, their way\n");
                        break;
                    case 2:
                        ticks.Add(Meanwhile(repo, Document, TickedB));
                        break;
                    case 3:
                        ticks.Add(Meanwhile(repo, Document, TickedBAndD));
                        break;
                }
            }

            return false;
        };

        var result = await Start(driver);

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        var begun = repo.Events("t").OfType<ConflictBegun>().ToList();
        Assert.Equal(2, begun.Count);
        Assert.Equal(["src/ok.txt"], begun[0].Files);

        // The second try goes on the document alone, which salon writes itself and the author leaves as it is.
        Assert.Equal([Document], begun[1].Files);
        Assert.Empty(begun[1].Marked);
        var third = repo.Events("t").OfType<StepFinished>().Single(s => s.StepId == "implement" && s.Attempt == 3);
        Assert.True(third.Succeeded);
        Assert.Null(third.Commit);

        // The task's branch holds the plan's branch as far as the first tick, and not the second.
        Assert.Equal(ticks[0], State(repo).BaseCommit);
        var document = repo.Show(repo.Branch("t"), Document);
        Assert.Contains("- [x] [[b]] {by TST-TK-8} Two.", document);
        Assert.Contains("- [x] [[c]]", document);
        Assert.Contains("- [ ] [[d]] Four.", document);
        Assert.DoesNotContain("<<<<<<<", document);

        var escalated = repo.Events("t").OfType<Escalated>().Single();
        Assert.True(escalated.OfFinish);
        Assert.StartsWith(
            $"Its work conflicts with tst/pl-1 in {Document}. It has set out to resolve its own conflict twice already, and does not a third time.",
            escalated.Reason);

        var again = await repo.DriverWithChecks(new FakeProvider(Script(new FakeAttempt()))).RetryAsync("t", "Look again.");

        Assert.Equal(TaskOutcome.Escalated, again.Outcome);
        Assert.Equal(4, repo.Events("t").OfType<StepStarted>().Count(s => s.StepId == "implement"));
        Assert.Null(repo.Events("t").OfType<StepFinished>().Last(s => s.StepId == "implement").Commit);
        Assert.Equal(2, repo.Events("t").OfType<ConflictBegun>().Count());
        Assert.Equal(escalated.Reason, repo.Events("t").OfType<Escalated>().Last().Reason);
    }

    [Fact]
    public async Task A_tick_that_lands_between_a_tasks_last_step_and_its_merge_holds_the_merge_and_runs_no_step_again()
    {
        using var repo = Approved();
        string? tick = null;

        // No DriverPoint lies between the last look for a conflict and the merge into the plan's branch. The clock is
        // read there, to stamp what is logged after TaskFinished.
        var clock = new ReadClock(() =>
        {
            if (tick is null && repo.Events("t").OfType<TaskFinished>().Any())
            {
                tick = Meanwhile(repo, Document, TickedB);
            }
        });
        var driver = repo.Driver(new FakeProvider(Script(BuildsC)), clock);
        driver.Commands = new SimulatedChecks();

        var result = await Start(driver);

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.False(result.Merge!.Done);
        var held = Assert.Single(repo.Events("t").OfType<MergeHeld>());
        Assert.Equal(("tst/pl-1", $"Conflicts with tst/pl-1 in {Document}."), (held.Into, held.Reason));
        Assert.Empty(repo.Events("t").OfType<ConflictBegun>());
        Assert.Empty(repo.Events("t").OfType<Escalated>());
        Assert.Single(repo.Events("t").OfType<StepStarted>(), s => s.StepId == "implement");
        Assert.Equal(tick, repo.Rev("tst/pl-1"));
    }

    private sealed class ReadClock(Action read) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            read();
            return System.GetUtcNow();
        }
    }
}
