using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanLandingTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] **a** One.\n- [ ] **b** (after a; gate) Land.\n- [ ] **c** Three.\n- [ ] **d** (gate) Land.\n";
    private const string Process = "run the process tier";

    /// <summary>A check for landings only beside the two a task runs, and a landing that leaves <c>test</c> out.</summary>
    private static readonly SalonConfig WithProcess = DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = "echo ok", ["test"] = PassingTest, ["process"] = Process },
        LandingOnly = new HashSet<string> { "process" },
        Landing = ["build", "process"],
    };

    private static SimulatedTestRepo Approved(SalonConfig? config = null)
    {
        var repo = new SimulatedTestRepo(config);
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    private static (PlanScheduler Scheduler, TableCommandRunner Asked) Scheduler(SimulatedTestRepo repo, int process = 0)
    {
        var checks = new SimulatedChecks();
        checks.Table.Answers(Process, process, process == 0 ? "ok" : "2 tests failed");
        return (new PlanScheduler(repo.Root, repo.Source) { Commands = checks }, checks.Table);
    }

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static string Tip(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost")).ResolveBranch("tst/pl-1");

    private static string[] Next(PlanScheduler scheduler) => [.. scheduler.Next(Noon).Select(s => s.Step)];

    /// <summary>A task of the plan that passes and is merged. The first writes what the simulated <c>test</c> looks for.</summary>
    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, string step) =>
        repo.DriverWithChecks(new FakeProvider(Script(id == "t" ? Passing : Writes($"src/{id}.txt", "more"))))
            .StartAsync(Direct, new TaskOptions { TaskId = id, Steps = [step] });

    [Fact]
    public async Task At_a_gate_nothing_starts_and_the_landings_checks_are_run_once_and_the_gate_shown()
    {
        using var repo = Approved(WithProcess);
        var (scheduler, asked) = Scheduler(repo);
        Assert.Equal(["TST-PL-1a", "TST-PL-1c"], Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        await Start(repo, "t", "TST-PL-1a");

        Assert.Empty(Next(scheduler));
        Assert.Equal([One], scheduler.Owed(Noon));
        Assert.Null(Log(repo).State().Landing);

        Assert.Null(await scheduler.CheckAsync(One));

        var state = Log(repo).State();
        Assert.Equal(new PlanLanding("b", Tip(repo)), state.Landing);
        Assert.Null(state.Escalation);
        Assert.Equal(["echo ok", Process], asked.CommandLines);
        Assert.Equal(0, repo.WorkingCopyCount());

        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Single(Log(repo).Read().OfType<LandingChecked>());
        Assert.Equal(2, asked.CommandLines.Count);
    }

    [Fact]
    public async Task A_landing_whose_checks_fail_shows_no_gate_and_is_an_escalation_about_the_branch_run_once_for_a_commit()
    {
        using var repo = Approved(WithProcess);
        var (scheduler, asked) = Scheduler(repo, process: 1);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));

        Assert.Null(await scheduler.CheckAsync(One));

        var state = Log(repo).State();
        Assert.Null(state.Landing);
        Assert.Equal(new BranchEscalation(Tip(repo), "", "process", "2 tests failed"), state.Escalation);
        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Single(Log(repo).Read().OfType<LandingChecked>());
        Assert.Equal(2, asked.CommandLines.Count);
    }

    [Fact]
    public async Task Before_a_gate_is_shown_the_repositorys_branch_is_taken_in_and_its_checks_leave_out_one_for_landings_only()
    {
        using var repo = Approved(WithProcess);
        var (scheduler, asked) = Scheduler(repo, process: 1);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        var failed = Tip(repo);
        var (later, askedLater) = Scheduler(repo);

        repo.Write("notes.txt", "moved\n");
        repo.CommitPath("notes.txt", "Change notes");
        Assert.Empty(Next(later));

        var took = Assert.Single(Log(repo).Read().OfType<BranchTookIn>());
        Assert.NotEqual(failed, took.Commit);
        Assert.Equal(took.Commit, Log(repo).State().Owed);
        Assert.Null(await later.CheckAsync(One));
        Assert.Equal(["echo ok"], askedLater.CommandLines);
        Assert.Null(Log(repo).State().Owed);
        Assert.Null(Log(repo).State().Landing);
        Assert.NotNull(Log(repo).State().LandingEscalation);

        Assert.Empty(Next(later));
        Assert.Equal([One], later.Owed(Noon));
        Assert.Null(await later.CheckAsync(One));

        var state = Log(repo).State();
        Assert.Equal(new PlanLanding("b", took.Commit), state.Landing);
        Assert.Null(state.Escalation);
        Assert.Equal(["echo ok", "echo ok", Process], askedLater.CommandLines);
        Assert.Equal(2, asked.CommandLines.Count);
    }

    [Fact]
    public async Task A_gate_waits_for_every_task_of_the_plan_to_end_before_its_checks_are_run()
    {
        using var repo = Approved();
        var (scheduler, _) = Scheduler(repo);
        Log(repo).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "running", Address = "TST-TK-9", Steps = ["c"] });
        repo.Write("docs/salon/tasks/running/events.jsonl", "");
        await Start(repo, "t", "TST-PL-1a");

        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Empty(Log(repo).Read().OfType<LandingChecked>());

        Log(repo).Append(TimeProvider.System, _ => new TaskDropped { TaskId = "running", Reason = "declined" });

        Assert.Empty(Next(scheduler));
        Assert.Equal([One], scheduler.Owed(Noon));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(new PlanLanding("b", Tip(repo)), Log(repo).State().Landing);
    }

    [Fact]
    public async Task A_gate_shown_is_withdrawn_when_a_task_is_merged_and_shown_again_once_the_checks_pass_on_what_that_left()
    {
        using var repo = Approved();
        var (scheduler, _) = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        var shown = Log(repo).State().Landing!;

        await Start(repo, "u", "TST-PL-1c");

        Assert.Null(Log(repo).State().Landing);
        Assert.Empty(Next(scheduler));
        Assert.Equal([One], scheduler.Owed(Noon));
        Assert.Null(await scheduler.CheckAsync(One));
        var again = Log(repo).State().Landing!;
        Assert.Equal(("b", Tip(repo)), (again.Gate, again.Commit));
        Assert.NotEqual(shown.Commit, again.Commit);
    }

    [Fact]
    public async Task Checks_of_a_landing_are_not_run_for_a_commit_the_branch_has_left()
    {
        using var repo = Approved();
        await Start(repo, "t", "TST-PL-1a");
        var was = Tip(repo);
        await Start(repo, "u", "TST-PL-1c");
        var branches = new PlanBranches(repo.Source.Open(repo.Root, new("test", "test@localhost"))) { Commands = new SimulatedChecks() };

        await branches.CheckLandingAsync(Log(repo), "b", was);

        Assert.Empty(Log(repo).Read().OfType<LandingChecked>());

        await branches.CheckLandingAsync(Log(repo), "b", Tip(repo));

        Assert.Equal(new PlanLanding("b", Tip(repo)), Log(repo).State().Landing);
    }

    [Fact]
    public async Task A_gate_shown_stands_when_the_repositorys_branch_moves_and_nothing_is_taken_in_or_run()
    {
        using var repo = Approved();
        var (scheduler, asked) = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        var shown = Log(repo).State().Landing!;
        var ran = asked.CommandLines.Count;

        repo.Write("notes.txt", "moved\n");
        repo.CommitPath("notes.txt", "Change notes");

        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(shown, Log(repo).State().Landing);
        Assert.Equal(shown.Commit, Tip(repo));
        Assert.Empty(Log(repo).Read().OfType<BranchTookIn>());
        Assert.Equal(ran, asked.CommandLines.Count);
    }

    [Fact]
    public async Task A_gate_shown_is_withdrawn_when_the_checks_of_the_last_tasks_merge_then_fail()
    {
        using var repo = Approved();
        var (scheduler, _) = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        var shown = Log(repo).State().Landing!;

        Log(repo).Append(TimeProvider.System, _ => new BranchChecked { Commit = shown.Commit, TaskId = "t", Failed = "test", Output = "late" });

        var state = Log(repo).State();
        Assert.Null(state.Landing);
        Assert.Equal("test", state.Escalation?.Check);
        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
    }

    [Fact]
    public async Task With_no_landing_named_the_checks_before_a_gate_are_those_a_task_runs()
    {
        using var repo = Approved();
        var (scheduler, asked) = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));

        Assert.Null(await scheduler.CheckAsync(One));

        Assert.Equal(["echo ok"], asked.CommandLines);
        Assert.NotNull(Log(repo).State().Landing);
        Assert.Equal(["build", "test"], DefaultConfig.LandingChecks);
    }
}
