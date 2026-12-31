using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanRecheckTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
    private const string Build = "echo ok";
    private const string Process = "run the process tier";

    private static readonly SalonConfig WithProcess = DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = PassingTest, ["process"] = Process },
        LandingOnly = new HashSet<string> { "process" },
        Landing = ["build", "process"],
    };

    private static async Task<SimulatedTestRepo> Merged()
    {
        var repo = new SimulatedTestRepo(WithProcess);
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        return repo;
    }

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static IRepository Opened(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static (string Plan, string Repository) Branches(SimulatedTestRepo repo) =>
        (Opened(repo).ResolveBranch("tst/pl-1"), Opened(repo).Head());

    private static SimulatedChecks Checks(string? failing = null)
    {
        var checks = new SimulatedChecks();
        checks.Table.Answers(Process, failing == Process ? 1 : 0, failing == Process ? "2 tests failed" : "ok");
        if (failing == Build)
        {
            checks.Table.Answers(Build, 1, "broke");
        }

        return checks;
    }

    private static PlanBranches Runner(SimulatedTestRepo repo, SimulatedChecks checks) => TestEngine.Branches(Opened(repo), repo.Source, checks);

    private static async Task<IReadOnlyList<BranchRechecked>> Recheck(SimulatedTestRepo repo, SimulatedChecks checks)
    {
        using var recheck = Runner(repo, checks).BeginRecheck(Log(repo));
        return await recheck.RunAsync();
    }

    // Process tier: the abort is seen by a watch that waits two seconds on the real clock.
    [Fact]
    [Trait("Tier", "process")]
    public async Task Salon_plan_recheck_is_cancelled_by_an_abort()
    {
        using var repo = await LandingFailed();
        using var data = new TempFolder();
        var checks = new SimulatedChecks();
        checks.Table.Holds(Process);
        var run = InProcessSalon.RunAsync(
            repo.Root, data.Path, repo.Source, services => services.AddSingleton<ICommandRunner>(checks), ["plan", "recheck", One.ToString()]);
        await checks.Table.ArrivedAsync(TimeSpan.FromSeconds(30));

        var (aborted, said) = await InProcessSalon.RunAsync(repo.Root, data.Path, repo.Source, "abort", One.ToString());
        var (_, output) = await run.WaitAsync(TimeSpan.FromSeconds(30));

        Assert.True(aborted == 0, said);
        Assert.Contains("it was aborted", output);
        Assert.Empty(Log(repo).Read().OfType<BranchRechecked>());
    }

    /// <summary>The plan's gate is reached and the landing's second check fails.</summary>
    private static async Task<SimulatedTestRepo> LandingFailed()
    {
        var repo = await Merged();
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, Checks(failing: Process));
        scheduler.Next(Noon);
        await scheduler.CheckAsync(One);
        Assert.NotNull(Log(repo).State().LandingEscalation);
        return repo;
    }

    /// <summary>The plan's branch takes the repository's in, and the first of the checks after that fails.</summary>
    private static async Task<SimulatedTestRepo> TakingInFailed()
    {
        var repo = await Merged();
        repo.Write("notes.txt", "moved\n");
        repo.CommitPath("notes.txt", "Change notes");
        Runner(repo, Checks()).TakeIn(Log(repo));
        await Runner(repo, Checks(failing: Build)).CheckAsync(Log(repo));
        Assert.NotNull(Log(repo).State().TookInEscalation);
        return repo;
    }

    private static async Task<SimulatedTestRepo> AfterTaskFailed()
    {
        var repo = await Merged();
        var tip = Branches(repo).Plan;
        Log(repo).Append(TimeProvider.System, _ => new BranchChecked { Commit = tip, TaskId = "t", Failed = "build", Output = "broke" });
        Assert.NotNull(Log(repo).State().TaskEscalation);
        return repo;
    }

    private static Task<SimulatedTestRepo> Failed(BranchFailure of) => of switch
    {
        BranchFailure.AfterTask => AfterTaskFailed(),
        BranchFailure.AfterTakingIn => TakingInFailed(),
        _ => LandingFailed(),
    };

    [Fact]
    public async Task A_landings_failed_check_that_passes_on_asking_shows_the_gate_and_moves_no_branch_of_the_repository()
    {
        using var repo = await LandingFailed();
        var before = Branches(repo);
        var checks = Checks();

        var ran = Assert.Single(await Recheck(repo, checks));

        Assert.Equal([Process], checks.Table.CommandLines);
        Assert.Null(ran.Failed);
        Assert.Equal("b", ran.Gate);
        var state = Log(repo).State();
        Assert.Null(state.Escalation);
        Assert.Equal(new PlanLanding("b", before.Plan), state.Landing);
        var recorded = Assert.Single(Log(repo).Read().OfType<BranchRechecked>());
        Assert.Equal((BranchFailure.ForLanding, before.Plan, "test"), (recorded.Of, recorded.Commit, recorded.By));
        Assert.Equal(before, Branches(repo));
        Assert.Equal(0, repo.WorkingCopyCount());
    }

    [Theory]
    [InlineData(BranchFailure.AfterTask)]
    [InlineData(BranchFailure.AfterTakingIn)]
    public async Task A_failed_check_of_the_plans_branch_that_passes_on_asking_is_run_with_those_it_left_unrun_and_ends_the_escalation(BranchFailure of)
    {
        using var repo = await Failed(of);
        var before = Branches(repo);
        var checks = Checks();

        var ran = Assert.Single(await Recheck(repo, checks));

        Assert.Equal(["build", "test"], ran.Checks);
        // The other of the two is the test the simulation answers itself, which the table does not record.
        Assert.Equal([Build], checks.Table.CommandLines);
        Assert.Null(ran.Failed);
        Assert.Null(Log(repo).State().Escalation);
        Assert.Single(Log(repo).Read().OfType<BranchRechecked>());
        Assert.Equal(before, Branches(repo));
    }

    [Theory]
    [InlineData(BranchFailure.AfterTask, Build, "broke")]
    [InlineData(BranchFailure.AfterTakingIn, Build, "broke")]
    [InlineData(BranchFailure.ForLanding, Process, "2 tests failed")]
    public async Task A_check_that_fails_again_on_asking_stays_an_escalation_of_the_same_commit(BranchFailure of, string failing, string said)
    {
        using var repo = await Failed(of);
        var stood = Log(repo).State().FailureOf(of)!;
        var before = Branches(repo);

        var ran = Assert.Single(await Recheck(repo, Checks(failing)));

        Assert.NotNull(ran.Failed);
        var state = Log(repo).State();
        Assert.Equal(stood with { Output = said }, state.FailureOf(of));
        Assert.Null(state.Landing);
        Assert.Single(Log(repo).Read().OfType<BranchRechecked>());
        Assert.Equal(before, Branches(repo));
    }

    [Fact]
    public async Task A_pass_on_a_commit_the_plans_branch_has_left_shows_no_gate_there()
    {
        using var repo = await LandingFailed();
        var failed = Branches(repo).Plan;
        repo.Write("notes.txt", "moved\n");
        repo.CommitPath("notes.txt", "Change notes");
        Runner(repo, Checks()).TakeIn(Log(repo));
        await Runner(repo, Checks()).CheckAsync(Log(repo));

        var ran = Assert.Single(await Recheck(repo, Checks()));

        Assert.Equal(failed, ran.Commit);
        Assert.Null(ran.Gate);
        Assert.Null(Log(repo).State().Landing);
        Assert.Null(Log(repo).State().Escalation);
        Assert.True(Log(repo).State().LandingDue("b", Branches(repo).Plan));
    }

    [Fact]
    public async Task Asking_where_no_check_has_failed_is_refused()
    {
        using var repo = await Merged();

        var refused = Assert.Throws<SalonSetupException>(() => Runner(repo, Checks()).BeginRecheck(Log(repo)));

        Assert.Contains("No check of plan TST-PL-1 has failed", refused.Message);
        Assert.Empty(Log(repo).Read().OfType<BranchRechecked>());
    }

    [Fact]
    public async Task Asking_while_the_checks_run_is_refused_and_nothing_else_runs_them_meanwhile()
    {
        using var repo = await TakingInFailed();
        var first = Runner(repo, Checks()).BeginRecheck(Log(repo));

        var refused = Assert.Throws<SalonSetupException>(() => Runner(repo, Checks()).BeginRecheck(Log(repo)));
        Assert.Contains("running already", refused.Message);

        repo.Write("more.txt", "moved\n");
        repo.CommitPath("more.txt", "Change more");
        Runner(repo, Checks()).TakeIn(Log(repo));
        var meanwhile = Checks();
        await Runner(repo, meanwhile).CheckAsync(Log(repo));
        Assert.Empty(meanwhile.Table.CommandLines);
        Assert.NotNull(Log(repo).State().Owed);

        first.Dispose();
        await Runner(repo, meanwhile).CheckAsync(Log(repo));
        Assert.Null(Log(repo).State().Owed);
    }

    private static async Task<IReadOnlyList<BranchRechecked>> RecheckAll(SimulatedTestRepo repo, SimulatedChecks checks)
    {
        using var recheck = Runner(repo, checks).BeginRecheckAll(Log(repo));
        return await recheck.RunAsync();
    }

    [Fact]
    public async Task A_full_run_runs_every_check_where_none_failed_and_the_last_run_carried_each()
    {
        using var repo = await Merged();
        var tip = Branches(repo).Plan;
        Log(repo).Append(TimeProvider.System, _ => new BranchChecked
        {
            Commit = tip,
            TaskId = "t",
            Carried = [new CarriedCheck("build", "a1", 1), new CarriedCheck("test", "a1", 1)],
        });
        var checks = Checks();

        var ran = Assert.Single(await RecheckAll(repo, checks));

        Assert.Equal([Build], checks.Table.CommandLines);
        Assert.Equal(["build", "test"], ran.Checks);
        Assert.True(ran.All);
        Assert.Equal(BranchFailure.AfterTask, ran.Of);
        Assert.Equal("t", ran.TaskId);
        Assert.Equal(["build", "test"], ran.Passed);
        Assert.Null(Log(repo).State().Failing);
    }

    [Fact]
    public async Task A_failure_of_a_full_run_stands_as_an_escalation_that_a_recheck_runs_again()
    {
        using var repo = await Merged();

        var ran = Assert.Single(await RecheckAll(repo, Checks(failing: Build)));

        Assert.Equal("build", ran.Failed);
        var state = Log(repo).State();
        Assert.Equal("build", state.TaskEscalation?.Check);
        Assert.Equal(Branches(repo).Plan, state.TaskEscalation?.Commit);

        var again = Assert.Single(await Recheck(repo, Checks()));

        Assert.Null(again.Failed);
        Assert.False(again.All);
        Assert.Null(Log(repo).State().Failing);
    }

    [Theory]
    [InlineData(BranchFailure.ForLanding, false)]
    [InlineData(BranchFailure.ForLanding, true)]
    [InlineData(BranchFailure.AfterTask, false)]
    [InlineData(BranchFailure.AfterTask, true)]
    [InlineData(BranchFailure.AfterTakingIn, false)]
    [InlineData(BranchFailure.AfterTakingIn, true)]
    public async Task A_recheck_runs_the_failed_check_though_an_earlier_run_of_the_commit_carried_or_skipped_it(BranchFailure of, bool skipping)
    {
        using var repo = await Merged();
        var tip = Branches(repo).Plan;
        string[] left = ["build", of == BranchFailure.ForLanding ? "process" : "test"];
        IReadOnlyList<CarriedCheck> carried = skipping ? [] : [.. left.Select(name => new CarriedCheck(name, "a1", 1))];
        var skipped = skipping ? left : null;
        Log(repo).Append(TimeProvider.System, _ => of == BranchFailure.ForLanding
            ? new LandingChecked { Gate = "b", Commit = tip, Carried = carried, Skipped = skipped }
            : new BranchChecked { Commit = tip, TaskId = of == BranchFailure.AfterTask ? "t" : "", Carried = carried, Skipped = skipped });
        await RecheckAll(repo, Checks(failing: Build));
        var failing = Checks(failing: Build);

        await Recheck(repo, failing);

        Assert.Equal([Build], failing.Table.CommandLines);
        var state = Log(repo).State();
        Assert.Equal(("build", tip), (state.FailureOf(of)?.Check, state.FailureOf(of)?.Commit));
        Assert.Null(state.Landing);
        var passing = Checks();

        var passed = Assert.Single(await Recheck(repo, passing));

        Assert.Equal([Build], passing.Table.CommandLines);
        Assert.Equal(["build"], passed.Checks);
        state = Log(repo).State();
        Assert.Null(state.FailureOf(of));
        Assert.Equal(of == BranchFailure.ForLanding ? new PlanLanding("b", tip) : null, state.Landing);
    }

    [Fact]
    public async Task A_full_run_of_a_held_landing_runs_the_landings_checks_and_keeps_its_gate_held()
    {
        using var repo = await Merged();
        var tip = Branches(repo).Plan;
        Log(repo).Append(TimeProvider.System, _ => new LandingChecked { Gate = "b", Commit = tip, Held = true });
        Assert.Equal(new PlanLanding("b", tip), Log(repo).State().HeldGate);
        var checks = Checks();

        var ran = Assert.Single(await RecheckAll(repo, checks));

        Assert.Equal(["build", "process"], ran.Checks);
        Assert.Equal((BranchFailure.ForLanding, "b"), (ran.Of, ran.Gate));
        Assert.Contains(Process, checks.Table.CommandLines);
        Assert.Null(Log(repo).State().Failing);
        Assert.Equal(new PlanLanding("b", tip), Log(repo).State().HeldGate);
    }

    [Fact]
    public async Task A_full_run_of_a_declined_plan_or_a_plan_running_its_checks_is_refused_with_the_reason()
    {
        using var repo = await Merged();
        using (Runner(repo, Checks()).BeginRecheckAll(Log(repo)))
        {
            var busy = Assert.Throws<SalonSetupException>(() => Runner(repo, Checks()).BeginRecheckAll(Log(repo)));
            Assert.Contains("running already", busy.Message);
        }

        Log(repo).Append(TimeProvider.System, _ => new PlanDeclined { Commit = "c", Tag = "t" });
        var declined = Assert.Throws<SalonSetupException>(() => Runner(repo, Checks()).BeginRecheckAll(Log(repo)));
        Assert.Contains("was declined", declined.Message);
    }

    [Fact]
    public async Task The_escalation_of_each_failed_check_names_the_command()
    {
        foreach (var of in Enum.GetValues<BranchFailure>())
        {
            using var repo = await Failed(of);

            var told = Assert.Single(Owner.Events(Log(repo).State(), null, [], _ => []), e => e.Key.StartsWith("branch:", StringComparison.Ordinal));

            Assert.Contains("from the plan's page", told.Text);
            Assert.DoesNotContain("salon plan", told.Text);
        }
    }
}
