using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A change to a plan's territory holds the steps it is for.</summary>
public sealed class TerritoryChangeTests
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {after c; gate} Land.\n";

    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly string[] Wider = ["src/**", "tests/**", "guide/**"];

    private static SimulatedTestRepo Approved()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static Salon.SourceControl.IRepository Source(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static (PlanChange? Change, IReadOnlyList<string> Refusals) Propose(SimulatedTestRepo repo, string lines, IReadOnlyList<string> territory) =>
        PlanChanges.Propose(Source(repo), One, lines, territory, 0, "It is needed.", TimeProvider.System);

    private static string[] Next(SimulatedTestRepo repo) =>
        [.. TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks()).Next(Noon).Select(s => s.Step)];

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, string step) =>
        repo.DriverWithChecks(new FakeProvider(Script(Passing)))
            .StartAsync(Direct, new TaskOptions { TaskId = id, Steps = [step] });

    [Fact]
    public async Task A_step_a_territory_change_is_for_does_not_start_while_the_change_waits()
    {
        using var repo = Approved();
        Assert.Equal(["TST-PL-1a", "TST-PL-1c"], Next(repo));

        var (change, refusals) = Propose(repo, "For: TST-PL-1c", Wider);

        Assert.Empty(refusals);
        Assert.Contains("Territory for step c: src/**, tests/**, guide/**, which was: src/**, tests/**", change!.Difference);
        Assert.Equal(["TST-PL-1a"], Next(repo));
        Assert.Contains("TST-PL-1c needs the territory that change 1 to the plan adds", (await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "u", "TST-PL-1c"))).Message);

        PlanChanges.Approve(Source(repo), One, 1, TimeProvider.System);

        Assert.Equal(["TST-PL-1a", "TST-PL-1c"], Next(repo));
        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "u", "TST-PL-1c")).Outcome);
    }

    [Fact]
    public void A_change_that_adds_to_the_territory_names_a_step_the_new_path_can_reach()
    {
        using var repo = Approved();
        Log(repo).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "u", Address = "TST-TK-9", Steps = ["c"] });

        Assert.Contains("`For: b`", Assert.Single(Propose(repo, "- [ ] [[e]] Five.\n  - Files: `guide/a.md`", Wider).Refusals));
        Assert.Contains("z, which is not a step", Assert.Single(Propose(repo, "For: z", Wider).Refusals));
        Assert.Contains("step b, which writes no file", Assert.Single(Propose(repo, "For: b", Wider).Refusals));
        Assert.StartsWith("Step c is already started", Assert.Single(Propose(repo, "For: c", Wider).Refusals));
        // A step more is not enough: it has to use what is new.
        Assert.StartsWith("Step c is already started", Assert.Single(Propose(repo, "- [ ] [[e]] Five.\n  - Files: `src/a.cs`\nFor: c", Wider).Refusals));
        Assert.Null(Log(repo).State().Change);

        Assert.Empty(Propose(repo, "- [ ] [[e]] Five.\n  - Files: `guide/a.md`\nFor: c", Wider).Refusals);
        Assert.Empty(Propose(repo, "- [ ] [[a]] One, with its guide.\n  - Files: `guide/a.md`\nFor: c", Wider).Refusals);

        // A territory that only loses a path is for no step.
        Assert.Empty(Propose(repo, "", ["src/**"]).Refusals);
    }

    [Fact]
    public async Task A_step_whose_task_runs_is_refused_as_started()
    {
        using var repo = Approved();
        IReadOnlyList<string> refusals = [];
        var driver = repo.Driver(new TerritoryTakenTests.MidAttempt(() => refusals = Propose(repo, "For: a", Wider).Refusals));
        driver.Commands = new SimulatedChecks();

        await driver.StartAsync(Direct, new TaskOptions { TaskId = "u", Steps = ["TST-PL-1a"] });

        Assert.StartsWith("Step a is already started", Assert.Single(refusals));
    }

    [Fact]
    public async Task A_step_is_refused_as_started_where_one_task_of_it_or_of_a_part_has_not_escalated()
    {
        using var repo = Approved();
        var cannot = new FakeAttempt { ToolCalls = [new() { Tool = "cannot_do", Select = ["not yet"] }] };
        var escalated = await repo.DriverWithChecks(new FakeProvider(Script(cannot))).StartAsync(Direct, new TaskOptions { TaskId = "u", Steps = ["TST-PL-1a"] });
        Assert.Equal(TaskOutcome.Escalated, escalated.Outcome);
        // A task of a part of the step, whose log is not there.
        Log(repo).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "v", Address = "TST-TK-9", Steps = ["a.1"] });

        Assert.StartsWith("Step a is already started", Assert.Single(Propose(repo, "For: a", Wider).Refusals));
    }

    [Fact]
    public void A_step_that_is_ticked_or_merged_is_refused_as_done()
    {
        using var repo = Approved();
        var was = Source(repo).ResolveBranch("tst/pl-1");
        var ticked = PlanLandings.Written(Source(repo), One, was, Document, Text.Replace("- [ ] [[a]]", "- [x] [[a]]"), TestMessages.Said("a by hand"));
        Source(repo).AdvanceBranch("tst/pl-1", ticked, was);
        Log(repo).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "u", Address = "TST-TK-9", Steps = ["c"] });
        Log(repo).Append(TimeProvider.System, _ => new TaskMerged { TaskId = "u", Commit = ticked });

        Assert.StartsWith("Step a is already done", Assert.Single(Propose(repo, "For: a", Wider).Refusals));
        Assert.StartsWith("Step c is already done", Assert.Single(Propose(repo, "For: c", Wider).Refusals));
    }

    [Fact]
    public void A_waiting_change_that_can_no_longer_be_approved_says_so_where_the_command_line_shows_it()
    {
        using var repo = Approved();
        Propose(repo, "- [ ] [[c]] Three, with its guide.\nFor: c", Wider);
        string Shown()
        {
            var output = new StringWriter();
            TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
            return output.ToString();
        }

        Assert.DoesNotContain("can no longer be approved", Shown());

        var was = Source(repo).ResolveBranch("tst/pl-1");
        var ticked = PlanLandings.Written(Source(repo), One, was, Document, Text.Replace("- [ ] [[c]]", "- [x] [[c]]"), TestMessages.Said("c by hand"));
        Source(repo).AdvanceBranch("tst/pl-1", ticked, was);

        var shown = Shown();
        Assert.Contains("can no longer be approved", shown);
        Assert.Contains("Step c is done", shown);
    }
}
