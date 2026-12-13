using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>Work that waits on a choice written away from a gate.</summary>
public class PlanChoiceWaitTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";

    // c waits on the colour itself, d through c, and f on nothing of it. The size is asked after nothing is done.
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n"
        + "- [ ] [[e]] {after a; choice} Which colour?\n  - a) (recommended) Red | warm | low\n  - b) Blue | cool | low\n  - Why: it is warm.\n"
        + "- [ ] [[g]] {after d; choice} Which size?\n  - a) (recommended) Small | neat | low\n  - b) Large | plain | low\n  - Why: it is neat.\n"
        + "- [ ] [[c]] {after e} Paint.\n- [ ] [[d]] {after c} Dry.\n- [ ] [[f]] Sweep.\n- [ ] [[h]] {after g} Box.\n- [ ] [[b]] {after d, h, f; gate} Land.\n";

    private static SimulatedTestRepo Approved()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    private static Salon.SourceControl.IRepository Source(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static PlanScheduler Scheduler(SimulatedTestRepo repo) => new(repo.Root, repo.Source) { Commands = new SimulatedChecks() };

    private static PlanState State(SimulatedTestRepo repo) => new PlanLog(repo.Root, One).State();

    private static string[] Next(PlanScheduler scheduler) => [.. scheduler.Next(Noon).Select(s => s.Step)];

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, string step) =>
        repo.DriverWithChecks(new FakeProvider(Script(id == "t" ? Passing : Writes($"src/{id}.txt", "more"))))
            .StartAsync(Direct, new TaskOptions { TaskId = id, Steps = [step] });

    private static void Answer(SimulatedTestRepo repo, string choice, params string[] said) =>
        PlanLandings.Answer(Source(repo), repo.Source, One, choice, said, TimeProvider.System);

    private static string Refused(Action answer) => Assert.Throws<SalonSetupException>(answer).Message;

    private static string Shown(SimulatedTestRepo repo)
    {
        var output = new StringWriter();
        Assert.Equal(Program.Ok, PlanCheck.Show(repo.Root, "TST-PL-1", output, repo.Source));
        return output.ToString().ReplaceLineEndings("\n");
    }

    [Fact]
    public async Task What_waits_on_a_choice_starts_only_once_it_is_answered_and_is_told_that_answer_and_no_other()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        Assert.Contains("not asked", Refused(() => Answer(repo, "e", "a")));
        Assert.Equal(["TST-PL-1a", "TST-PL-1f"], Next(scheduler));
        await Start(repo, "t", "TST-PL-1a");

        Assert.Equal(["TST-PL-1f"], Next(scheduler));
        Assert.Contains("Waits on you, the choice TST-PL-1e: Which colour?", Shown(repo));
        await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "u", "TST-PL-1c"));
        var tip = Source(repo).ResolveBranch("tst/pl-1");

        Answer(repo, "e", "b", "a pale one");

        Assert.Equal(tip, Source(repo).ResolveBranch("tst/pl-1"));
        var started = scheduler.Next(Noon);
        Assert.Equal(["TST-PL-1c", "TST-PL-1f"], started.Select(s => s.Step));
        Assert.Contains("Answer: option b, \"Blue\", in words \"a pale one\"", started[0].Description);
        Assert.Contains("Do not guess", started[0].Description);
        Assert.DoesNotContain("Which size?", started[0].Description);
        Assert.DoesNotContain("Blue", started[1].Description);
        Assert.Contains(Owner.Events(State(repo), []), told => told.Text.Contains("TST-PL-1e, Which colour?: option b", StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_answer_changes_until_a_task_begins_on_a_step_that_waits_and_the_next_landing_writes_it()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Answer(repo, "e", "a");
        Answer(repo, "e", "b");
        await Start(repo, "u", "TST-PL-1c");

        Assert.Contains("has begun on a step that waits on TST-PL-1e", Refused(() => Answer(repo, "e", "a")));

        await Start(repo, "v", "TST-PL-1d");
        await Start(repo, "w", "TST-PL-1f");
        // The size holds its own step, and the gate with it.
        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        Answer(repo, "g", "a");
        var last = Assert.Single(scheduler.Next(Noon));
        Assert.Equal("TST-PL-1h", last.Step);
        Assert.Contains("Which size?", last.Description);
        // h comes after the size, and through it after the colour.
        Assert.Contains("Which colour?", last.Description);
        await Start(repo, "x", "TST-PL-1h");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));

        PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);

        var document = repo.Show(repo.CheckedOutBranch()!, Document).ReplaceLineEndings("\n");
        Assert.Contains("- [x] [[e]] {after a; choice} Which colour?", document);
        Assert.Contains("- [x] [[g]] {after d; choice} Which size?", document);
        Assert.Contains("**TST-PL-1e: Which colour?** Option b", document);
        Assert.Contains("landed", Refused(() => Answer(repo, "e", "a")));
    }
}
