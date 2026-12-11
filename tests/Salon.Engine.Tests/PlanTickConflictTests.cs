using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>
/// What salon does for a task of a plan when other tasks tick steps in the plan's document. The simulation merges by
/// whole file, so a tick of any step conflicts with the task's own, as one on a neighbouring line does under git.
/// </summary>
public class PlanTickConflictTests
{
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [x] [[a]] Done.\n- [ ] [[b]] Two.\n- [ ] [[c]] Three.\n- [ ] [[d]] Four.\n- [ ] [[e]] {after b, c, d; gate} Land.\n";

    private static readonly string TickedB = Text.Replace("- [ ] [[b]] Two.", "- [x] [[b]] {by TST-TK-8} Two.");
    private static readonly string TickedC = Text.Replace("- [ ] [[c]] Three.", "- [x] [[c]] {by TST-TK-9} Three.");

    /// <summary>An attempt that does the work of step c and ticks it, so the task's branch changes the plan's document.</summary>
    private static FakeAttempt BuildsC => new()
    {
        Files = { ["src/ok.txt"] = "pass" },
        ToolCalls = [new() { Tool = PlanStepTool.Tool, Select = [PlanStepTool.Tick, "c", ""] }],
    };

    private static SimulatedTestRepo Approved(string? text = null)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, text ?? Text);
        repo.Commit("A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
        return repo;
    }

    /// <summary>The plan's branch gains a commit, as another task's merge would give it.</summary>
    private static string Meanwhile(SimulatedTestRepo repo, params (string Path, string Text)[] files)
    {
        var commit = repo.MakeCommit(repo.Rev("tst/pl-1"), files.ToDictionary(f => f.Path, f => (string?)f.Text), "Meanwhile");
        repo.MoveBranch("tst/pl-1", commit);
        return commit;
    }

    private static Task<TaskResult> Start(Driver driver) =>
        driver.StartAsync(Reviewed, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1c"] });

    /// <summary>A driver for which the plan's branch gains a commit after the task has ended and before it is merged.</summary>
    private static Driver MovingBeforeTheMerge(SimulatedTestRepo repo, Action move)
    {
        var moved = false;

        // No DriverPoint lies between the last look for a conflict and the merge into the plan's branch. The clock is
        // read there, to stamp what is logged after TaskFinished.
        var clock = new ReadClock(() =>
        {
            if (!moved && repo.Events("t").OfType<TaskFinished>().Any())
            {
                moved = true;
                move();
            }
        });
        var driver = repo.Driver(new FakeProvider(Script(BuildsC)), clock);
        driver.Commands = new SimulatedChecks();
        return driver;
    }

    private static int Implemented(SimulatedTestRepo repo) => repo.Events("t").OfType<StepStarted>().Count(s => s.StepId == "implement");

    [Fact]
    public async Task A_tick_is_merged_by_salon_after_a_task_has_resolved_two_conflicts_of_its_own()
    {
        using var repo = Approved();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(BuildsC, Writes("src/ok.txt", "pass, both ways"), Writes("src/ok.txt", "pass, all ways"))));
        string? tick = null;
        driver.Probe = (point, id, attempt) =>
        {
            if (point == DriverPoint.AfterProvider && id == "implement")
            {
                if (attempt < 3)
                {
                    Meanwhile(repo, ("src/ok.txt", $"pass, their way {attempt}\n"));
                }
                else
                {
                    tick = Meanwhile(repo, (Document, TickedB));
                }
            }

            return false;
        };

        var result = await Start(driver);

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.True(result.Merge!.Done);
        Assert.Equal(2, repo.Events("t").OfType<ConflictBegun>().Count());
        Assert.Equal(3, Implemented(repo));
        Assert.Equal(tick, Assert.Single(repo.Events("t").OfType<BroughtUpToDate>()).Base);
        var document = repo.Show("tst/pl-1", Document);
        Assert.Contains("- [x] [[b]] {by TST-TK-8} Two.", document);
        Assert.Contains("- [x] [[c]]", document);
        Assert.DoesNotContain("<<<<<<<", document);
    }

    [Fact]
    public async Task A_tick_that_lands_between_a_tasks_last_step_and_its_merge_is_merged_by_salon_and_runs_no_step_again()
    {
        using var repo = Approved();
        string? tick = null;

        var result = await Start(MovingBeforeTheMerge(repo, () => tick = Meanwhile(repo, (Document, TickedB))));

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.True(result.Merge!.Done);
        Assert.Empty(repo.Events("t").OfType<MergeHeld>());
        Assert.Empty(repo.Events("t").OfType<ConflictBegun>());
        Assert.Equal(1, Implemented(repo));
        Assert.Equal(tick, Assert.Single(repo.Events("t").OfType<BroughtUpToDate>()).Base);
        var document = repo.Show("tst/pl-1", Document);
        Assert.Contains("- [x] [[b]] {by TST-TK-8} Two.", document);
        Assert.Contains("- [x] [[c]]", document);
    }

    [Fact]
    public async Task A_task_that_split_its_step_has_a_tick_merged_by_salon_with_its_parts_kept()
    {
        using var repo = Approved();
        var split = BuildsC with
        {
            ToolCalls = [new() { Tool = PlanStepTool.Tool, Select = [PlanStepTool.Split, "c", """[{ "text": "Half.", "built": true }, { "text": "The rest." }]"""] }],
        };
        var driver = repo.DriverWithChecks(new FakeProvider(Script(split)));
        driver.Probe = (point, id, _) =>
        {
            if (point == DriverPoint.AfterProvider && id == "implement")
            {
                Meanwhile(repo, (Document, TickedB));
            }

            return false;
        };

        var result = await Start(driver);

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.True(result.Merge!.Done);
        Assert.Empty(repo.Events("t").OfType<ConflictBegun>());
        Assert.Equal(1, Implemented(repo));
        var document = repo.Show("tst/pl-1", Document);
        Assert.Contains("- [x] [[b]] {by TST-TK-8} Two.", document);
        Assert.Contains("- [x] [[c.1]] {by TST-TK-1} Half.", document);
        Assert.Contains("- [ ] [[c.2]] The rest.", document);
    }

    [Fact]
    public async Task Two_tasks_that_split_parts_of_one_step_from_one_commit_are_both_merged_with_a_number_each()
    {
        using var repo = Approved(Text.Replace("- [ ] [[c]] Three.\n", "- [ ] [[c]] Three.\n  - [ ] [[c.1]] Left.\n  - [ ] [[c.2]] Right.\n"));
        Driver Splitting(string part, string name) => repo.DriverWithChecks(new FakeProvider(Script(new FakeAttempt
        {
            Files = { [$"src/{name}.txt"] = "work", ["src/ok.txt"] = "pass" },
            ToolCalls = [new() { Tool = PlanStepTool.Tool, Select = [PlanStepTool.Split, part, $$"""[{ "text": "{{name}}, built.", "built": true }, { "text": "{{name}}, left." }]"""] }],
        })));
        TaskResult? other = null;
        var first = Splitting("c.1", "ok");
        first.Probe = (point, id, _) =>
        {
            // The other task starts, ends and is merged while this one's step is still under way.
            if (point == DriverPoint.AfterProvider && id == "implement" && other is null)
            {
                other = Task.Run(() => Splitting("c.2", "other").StartAsync(Reviewed, new TaskOptions { TaskId = "u", Steps = ["TST-PL-1c.2"] })).GetAwaiter().GetResult();
            }

            return false;
        };

        var result = await first.StartAsync(Reviewed, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1c.1"] });

        Assert.True(other!.Merge!.Done);
        Assert.True(result.Merge!.Done);
        Assert.Empty(repo.Events("t").OfType<Escalated>());
        var document = repo.Show("tst/pl-1", Document);
        Assert.Contains("- [x] [[c.1]] {by TST-TK-1} ok, built.\n  - [ ] [[c.4]] ok, left.\n", document);
        Assert.Contains("- [x] [[c.2]] {by TST-TK-2} other, built.\n  - [ ] [[c.3]] other, left.\n", document);
        // The plan's owner is told of the parts by the numbers the plan's branch has.
        var merged = new PlanLog(repo.Root, new Address("TST", "PL", 1)).State().Tasks.Single(t => t.TaskId == "t");
        Assert.Contains("  - [ ] [[c.4]] ok, left.", merged.Parts);
    }

    /// <summary>Salon cannot write a document where both sides ticked the same step, and it writes no other file.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_merge_salon_cannot_make_by_itself_is_held(bool inSourceToo)
    {
        using var repo = Approved();
        string? theirs = null;
        var driver = MovingBeforeTheMerge(repo, () => theirs = inSourceToo
            ? Meanwhile(repo, (Document, TickedB), ("src/ok.txt", "pass, their way\n"))
            : Meanwhile(repo, (Document, TickedC)));

        var result = await Start(driver);

        Assert.False(result.Merge!.Done);
        var held = Assert.Single(repo.Events("t").OfType<MergeHeld>());
        Assert.Equal(("tst/pl-1", $"Conflicts with tst/pl-1 in {(inSourceToo ? $"{Document}, src/ok.txt" : Document)}."), (held.Into, held.Reason));
        Assert.Empty(repo.Events("t").OfType<BroughtUpToDate>());
        Assert.Equal(theirs, repo.Rev("tst/pl-1"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_driver_that_dies_after_salon_merged_a_tick_and_before_saying_so_leaves_a_task_that_is_merged(bool ended)
    {
        using var repo = Approved();
        var driver = ended
            ? MovingBeforeTheMerge(repo, () => Meanwhile(repo, (Document, TickedB)))
            : repo.DriverWithChecks(new FakeProvider(Script(BuildsC)));
        driver.Probe = (point, id, _) =>
        {
            if (!ended && point == DriverPoint.AfterProvider && id == "implement")
            {
                Meanwhile(repo, (Document, TickedB));
            }

            return point == DriverPoint.AfterConflictBranch;
        };
        await Assert.ThrowsAsync<DriverInterruptedException>(() => Start(driver));
        Assert.Empty(repo.Events("t").OfType<BroughtUpToDate>());

        var again = repo.DriverWithChecks(new FakeProvider(Script(new FakeAttempt())));
        var result = ended ? await again.MergeAsync("t") : await again.ResumeAsync("t");

        Assert.True(result.Merge!.Done);
        Assert.Single(repo.Events("t").OfType<BroughtUpToDate>());
        Assert.Equal(1, Implemented(repo));
        Assert.Contains("- [x] [[b]] {by TST-TK-8} Two.", repo.Show("tst/pl-1", Document));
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
