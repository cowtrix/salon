using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanCarryTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(30);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
    private const string Build = "echo ok";
    private const string Process = "run the process tier";
    private const string Ignored = "notes/a.md";
    private const string Read = "other.txt";

    private static SalonConfig Ignoring(params (string Check, string Pattern)[] ignores) => DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = PassingTest, ["process"] = Process },
        LandingOnly = new HashSet<string> { "process" },
        Landing = ["build", "process"],
        CheckIgnores = ignores.ToDictionary(i => i.Check, i => (IReadOnlyList<string>)[i.Pattern]),
    };

    private static readonly SalonConfig Notes = Ignoring(("build", "notes/**"), ("process", "notes/**"));

    private static readonly SalonConfig AllNotes = Ignoring(("build", "notes/**"), ("test", "notes/**"), ("process", "notes/**"));

    private static readonly SalonConfig Advising = Notes with { Advisory = new Dictionary<string, int> { ["process"] = 20 } };

    // As Advising, but build ignores nothing, so no landing carries it.
    private static readonly SalonConfig AdvisingAfresh = Ignoring(("process", "notes/**")) with { Advisory = Advising.Advisory };

    /// <summary>A plan with the work of its first step merged and checked: build and test passed on that commit.</summary>
    private static async Task<SimulatedTestRepo> Merged(SalonConfig config)
    {
        var repo = new SimulatedTestRepo(config);
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        return repo;
    }

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static IRepository Opened(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static string Tip(SimulatedTestRepo repo) => Opened(repo).ResolveBranch("tst/pl-1");

    private static PlanBranches Runner(SimulatedTestRepo repo, SimulatedChecks checks) =>
        TestEngine.Branches(Opened(repo), repo.Source, checks, watchEvery: TimeSpan.FromMilliseconds(5));

    private static SimulatedChecks Checks(string? failing = null)
    {
        var checks = new SimulatedChecks();
        checks.Table.Answers(Process, failing == Process ? 1 : 0, "said");
        if (failing == Build)
        {
            checks.Table.Answers(Build, 1, "broke");
        }

        return checks;
    }

    private static void MoveMain(SimulatedTestRepo repo, params string[] paths)
    {
        foreach (var path in paths)
        {
            repo.Write(path, $"moved {Guid.NewGuid():N}\n");
            repo.CommitPath(path, $"Change {path}");
        }
    }

    /// <summary>The plan's branch after it took in changes of those paths, its checks owed.</summary>
    private static string TookIn(SimulatedTestRepo repo, params string[] paths)
    {
        MoveMain(repo, paths);
        Runner(repo, Checks()).TakeIn(Log(repo));
        return Log(repo).State().Owed!;
    }

    private static BranchChecked LastOfBranch(SimulatedTestRepo repo) => Log(repo).Read().OfType<BranchChecked>().Last();

    private static LandingChecked LastOfLanding(SimulatedTestRepo repo) => Log(repo).Read().OfType<LandingChecked>().Last();

    /// <summary>Puts a file where the plan's checks would have their worktrees, so that none can be made.</summary>
    private static string NoWorktrees(SimulatedTestRepo repo)
    {
        var folder = Driver.WorktreeRootOf(repo.Root, One.ToString());
        Directory.CreateDirectory(Path.GetDirectoryName(folder)!);
        File.WriteAllText(folder, "");
        return folder;
    }

    [Fact]
    public async Task A_change_only_to_ignored_paths_carries_a_check_and_a_check_without_ignores_runs()
    {
        using var repo = await Merged(Notes);
        var passed = Tip(repo);
        Assert.Equal(["build", "test"], LastOfBranch(repo).Passed);
        var commit = TookIn(repo, Ignored);
        var checks = Checks();

        await Runner(repo, checks).CheckAsync(Log(repo));

        Assert.Empty(checks.Table.CommandLines);
        var made = LastOfBranch(repo);
        Assert.Equal((commit, null), (made.Commit, made.Failed));
        Assert.Equal(["test"], made.Passed);
        Assert.Equal([new CarriedCheck("build", passed, 1)], made.Carried);
        Assert.Null(Log(repo).State().Owed);
    }

    [Fact]
    public async Task The_catalogue_moved_by_an_address_stops_no_check_from_being_carried()
    {
        using var repo = await Merged(Notes);
        var passed = Tip(repo);
        new Catalogue(repo.Root, "TST", repo.Source).Mint(Addresses.Task);
        TookIn(repo, Ignored);
        Assert.Contains(Catalogue.RelativePath, Opened(repo).PathsChanged(passed, Tip(repo)));

        await Runner(repo, Checks()).CheckAsync(Log(repo));

        Assert.Equal([new CarriedCheck("build", passed, 1)], LastOfBranch(repo).Carried);
    }

    [Fact]
    public async Task One_changed_path_a_check_does_not_ignore_has_it_run()
    {
        using var repo = await Merged(Notes);
        TookIn(repo, Ignored, Read);
        var checks = Checks();

        await Runner(repo, checks).CheckAsync(Log(repo));

        Assert.Equal([Build], checks.Table.CommandLines);
        Assert.Empty(LastOfBranch(repo).Carried);
        Assert.Equal(["build", "test"], LastOfBranch(repo).Passed);
    }

    [Fact]
    public async Task A_check_carried_twice_is_carried_from_the_commit_it_ran_at_with_every_path_changed_since_counted()
    {
        using var repo = await Merged(Notes);
        var passed = Tip(repo);
        TookIn(repo, Ignored);
        await Runner(repo, Checks()).CheckAsync(Log(repo));
        TookIn(repo, "notes/b.md");

        await Runner(repo, Checks()).CheckAsync(Log(repo));

        Assert.Equal([new CarriedCheck("build", passed, 2)], LastOfBranch(repo).Carried);
    }

    [Fact]
    public async Task A_check_that_failed_is_not_carried()
    {
        using var repo = await Merged(Notes);
        TookIn(repo, Read);
        await Runner(repo, Checks(failing: Build)).CheckAsync(Log(repo));
        TookIn(repo, Ignored);
        var checks = Checks();

        await Runner(repo, checks).CheckAsync(Log(repo));

        Assert.Equal([Build], checks.Table.CommandLines);
        Assert.Empty(LastOfBranch(repo).Carried);
    }

    [Fact]
    public async Task An_older_pass_recorded_after_a_failure_is_not_what_a_check_is_carried_from()
    {
        using var repo = await Merged(Notes);
        var older = Tip(repo);
        var failed = TookIn(repo, Read);
        Log(repo).Append(TimeProvider.System, _ => new BranchChecked { Commit = failed, Failed = "build" });
        Log(repo).Append(TimeProvider.System, _ => new BranchChecked { Commit = older, TaskId = "late", Passed = ["build"], Overtaken = true });
        TookIn(repo, Ignored);
        var checks = Checks();

        await Runner(repo, checks).CheckAsync(Log(repo));

        Assert.Equal([Build], checks.Table.CommandLines);
        Assert.Empty(LastOfBranch(repo).Carried);
    }

    [Fact]
    public async Task A_pass_on_a_commit_that_is_not_an_ancestor_is_not_carried()
    {
        using var repo = await Merged(Ignoring(("process", "**")));
        MoveMain(repo, Ignored);
        var aside = repo.Head();
        Log(repo).Append(TimeProvider.System, _ => new LandingChecked { Gate = "b", Commit = aside, Passed = ["build", "process"] });
        var checks = Checks();

        await Runner(repo, checks).CheckLandingAsync(Log(repo), "b", Tip(repo));

        Assert.Equal([Build, Process], checks.Table.CommandLines);
        Assert.Empty(LastOfLanding(repo).Carried);
    }

    [Fact]
    public async Task A_pass_of_the_branchs_checks_is_carried_to_a_landing_but_a_check_for_landings_only_runs()
    {
        using var repo = await Merged(Ignoring(("build", "**"), ("process", "**")));
        var passed = Tip(repo);
        var checks = Checks();

        await Runner(repo, checks).CheckLandingAsync(Log(repo), "b", passed);

        Assert.Equal([Process], checks.Table.CommandLines);
        Assert.Equal([new CarriedCheck("build", passed, 0)], LastOfLanding(repo).Carried);
    }

    private static IReadOnlyList<CarriedCheck> Carry(SimulatedTestRepo repo, SalonConfig config, string commit, bool landing = false, IReadOnlyList<PlanBranches.CheckRun>? taskRuns = null) =>
        PlanBranches.Carried(Opened(repo), Log(repo), landing, config, landing ? config.Landing! : config.OrdinaryChecks, commit, "task-1", taskRuns);

    private static PlanBranches.CheckRun Ran(string commit, string? failed = null, params string[] passed) => new(commit, passed, failed);

    [Fact]
    public async Task A_task_result_carries_to_a_merge_whose_only_change_is_the_plans_document_and_names_the_task()
    {
        var config = Ignoring(("build", "docs/salon/plans/**"));
        using var repo = await Merged(config);
        var source = repo.Head();
        MoveMain(repo, Document);

        var carried = Carry(repo, config, repo.Head(), taskRuns: [Ran(source, null, "build", "test")]);

        Assert.Equal([new CarriedCheck("build", source, 1) { Task = "task-1" }], carried);
    }

    [Fact]
    public async Task A_task_result_does_not_carry_where_the_branch_moved_in_a_source_path()
    {
        var config = Ignoring(("build", "docs/salon/plans/**"));
        using var repo = await Merged(config);
        var source = repo.Head();
        MoveMain(repo, Document, "src/a.cs");

        Assert.Empty(Carry(repo, config, repo.Head(), taskRuns: [Ran(source, null, "build")]));
    }

    [Fact]
    public async Task A_task_result_carries_where_the_branch_moved_only_in_ignored_paths()
    {
        using var repo = await Merged(Notes);
        var source = repo.Head();
        MoveMain(repo, Ignored, "notes/b.md");

        var carried = Carry(repo, Notes, repo.Head(), taskRuns: [Ran(source, null, "build")]);

        Assert.Equal([new CarriedCheck("build", source, 2) { Task = "task-1" }], carried);
    }

    [Fact]
    public async Task A_task_pass_at_an_older_commit_is_not_carried_past_a_task_failure_at_a_newer_one()
    {
        using var repo = await Merged(Notes);
        var older = repo.Head();
        MoveMain(repo, Ignored);
        var newer = repo.Head();
        MoveMain(repo, "notes/b.md");

        var passed = Carry(repo, Notes, repo.Head(), taskRuns: [Ran(newer, null, "build"), Ran(older, null, "build")]);
        Assert.Equal([new CarriedCheck("build", newer, 1) { Task = "task-1" }], passed);
        Assert.Empty(Carry(repo, Notes, repo.Head(), taskRuns: [Ran(newer, "build"), Ran(older, null, "build")]));
    }

    [Fact]
    public async Task A_check_without_ignores_is_not_carried_from_a_task_result()
    {
        using var repo = await Merged(Notes);
        var source = repo.Head();
        MoveMain(repo, Ignored);

        var carried = Carry(repo, Notes, repo.Head(), taskRuns: [Ran(source, null, "build", "test")]);

        Assert.Equal(["build"], carried.Select(c => c.Check));
    }

    [Fact]
    public async Task A_landing_carries_an_ordinary_check_from_the_branchs_pass_and_leaves_the_plans_carries_without_a_task()
    {
        using var repo = await Merged(Ignoring(("build", "**"), ("process", "**")));
        var passed = Tip(repo);
        Log(repo).Append(TimeProvider.System, _ => new BranchChecked { Commit = passed, Passed = ["build", "test", "process"] });

        var carried = Carry(repo, Ignoring(("build", "**"), ("process", "**")), passed, landing: true);

        Assert.Equal([new CarriedCheck("build", passed, 0)], carried);
        Assert.All(carried, c => Assert.Null(c.Task));
    }

    [Fact]
    public async Task A_change_to_the_repositorys_config_between_the_pass_and_the_landing_has_the_check_run()
    {
        var config = Ignoring(("build", "notes/**"));
        using var repo = await Merged(config);
        var passed = Tip(repo);
        var aside = TookIn(repo, Ignored);
        Assert.Equal([new CarriedCheck("build", passed, 1)], Carry(repo, config, aside, landing: true));

        var target = TookIn(repo, "docs/salon/salon.json");

        Assert.Empty(Carry(repo, config, target, landing: true));
    }

    [Fact]
    public async Task A_failed_branch_run_is_no_source_for_a_landing()
    {
        var config = Ignoring(("build", "notes/**"));
        using var repo = await Merged(config);
        var passed = Tip(repo);
        var failed = TookIn(repo, Ignored);
        var target = TookIn(repo, "notes/b.md");
        Assert.Equal([new CarriedCheck("build", passed, 2)], Carry(repo, config, target, landing: true));
        Log(repo).Append(TimeProvider.System, _ => new BranchChecked { Commit = failed, Failed = "build" });

        Assert.Empty(Carry(repo, config, target, landing: true));
    }

    [Fact]
    public async Task Nothing_is_carried_from_a_run_that_was_stopped()
    {
        using var repo = await Merged(Ignoring(("process", "**")));
        var holding = Checks();
        holding.Table.Holds(Process);
        var run = Runner(repo, holding).CheckLandingAsync(Log(repo), "b", Tip(repo));
        await holding.Table.ArrivedAsync(Soon);
        while (!holding.Table.CommandLines.Contains(Process))
        {
            await Task.Delay(5);
        }

        TookIn(repo, Ignored);
        await run.WaitAsync(Soon);
        Assert.Single(Log(repo).Read().OfType<ChecksStopped>());
        await Runner(repo, Checks()).CheckAsync(Log(repo));
        var checks = Checks();

        await Runner(repo, checks).CheckLandingAsync(Log(repo), "b", Tip(repo));

        Assert.Equal([Build, Process], checks.Table.CommandLines);
        Assert.Empty(LastOfLanding(repo).Carried);
    }

    [Fact]
    public async Task A_check_that_passed_on_asking_may_be_carried_from_there()
    {
        using var repo = await Merged(Notes);
        var commit = Tip(repo);
        await Runner(repo, Checks(failing: Process)).CheckLandingAsync(Log(repo), "b", commit);
        using (var recheck = Runner(repo, Checks()).BeginRecheck(Log(repo)))
        {
            Assert.Equal(["process"], Assert.Single(await recheck.RunAsync()).Passed);
        }

        TookIn(repo, Ignored);
        await Runner(repo, Checks()).CheckAsync(Log(repo));
        var checks = Checks();

        await Runner(repo, checks).CheckLandingAsync(Log(repo), "b", Tip(repo));

        Assert.Empty(checks.Table.CommandLines);
        Assert.Equal([new CarriedCheck("build", commit, 1), new CarriedCheck("process", commit, 1)], LastOfLanding(repo).Carried);
    }

    [Fact]
    public async Task A_check_that_failed_again_on_asking_is_not_carried()
    {
        using var repo = await Merged(Notes);
        await Runner(repo, Checks(failing: Process)).CheckLandingAsync(Log(repo), "b", Tip(repo));
        using (var recheck = Runner(repo, Checks(failing: Process)).BeginRecheck(Log(repo)))
        {
            Assert.Empty(Assert.Single(await recheck.RunAsync()).Passed);
        }

        TookIn(repo, Ignored);
        await Runner(repo, Checks()).CheckAsync(Log(repo));
        var checks = Checks();

        await Runner(repo, checks).CheckLandingAsync(Log(repo), "b", Tip(repo));

        Assert.Equal([Process], checks.Table.CommandLines);
        Assert.Equal(["build"], LastOfLanding(repo).Carried.Select(c => c.Check));
    }

    [Fact]
    public async Task Asking_again_does_not_run_what_the_failed_run_carried()
    {
        // The landing's first check fails for want of a pass to carry, and its second is carried.
        var config = Ignoring(("process", "notes/**")) with { Landing = ["build", "process"] };
        using var repo = await Merged(config);
        await Runner(repo, Checks()).CheckLandingAsync(Log(repo), "b", Tip(repo));
        TookIn(repo, Ignored);
        await Runner(repo, Checks()).CheckAsync(Log(repo));
        await Runner(repo, Checks(failing: Build)).CheckLandingAsync(Log(repo), "b", Tip(repo));
        var checks = Checks();

        using var recheck = Runner(repo, checks).BeginRecheck(Log(repo));
        var ran = Assert.Single(await recheck.RunAsync());

        Assert.Equal(["build"], ran.Checks);
        Assert.Equal([Build], checks.Table.CommandLines);
        Assert.Equal("b", ran.Gate);
    }

    [Theory]
    [InlineData(AdvisedOutcome.Failed)]
    [InlineData(AdvisedOutcome.TimedOut)]
    public async Task An_advisory_check_that_does_not_pass_leaves_the_gate_shown_and_is_recorded_as_how_it_ended(AdvisedOutcome outcome)
    {
        using var repo = await Merged(Advising);
        var commit = Tip(repo);
        var checks = Checks(failing: Process);
        if (outcome == AdvisedOutcome.TimedOut)
        {
            checks.Table.TimesOut(Process, "said");
        }

        await Runner(repo, checks).CheckLandingAsync(Log(repo), "b", commit);

        var made = LastOfLanding(repo);
        Assert.Null(made.Failed);
        Assert.Empty(made.Passed);
        var advised = Assert.Single(made.Advised!);
        Assert.Equal(("process", outcome), (advised.Check, advised.Outcome));
        Assert.Contains("said", advised.Output);
        var state = Log(repo).State();
        Assert.Equal(new PlanLanding("b", commit), state.Landing);
        Assert.Null(state.LandingEscalation);
        Assert.Equal(PlanRunEnd.Passed, state.LatestRun!.End);
        var row = state.LatestRun.Checks.Single(r => r.Name == "process");
        Assert.Equal((PlanCheckState.Failed, outcome, outcome == AdvisedOutcome.TimedOut ? -1 : 1), (row.State, row.Advisory, row.ExitCode));
        Assert.Equal(advised.Output, row.Output);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public async Task A_blocking_check_after_an_advisory_one_runs_and_alone_says_whether_the_landing_failed(int advisory, int blocking)
    {
        using var repo = await Merged(AdvisingAfresh with { Landing = ["process", "build"] });
        var checks = Checks();
        checks.Table.Answers(Process, advisory, "said").Answers(Build, blocking, "broke");

        await Runner(repo, checks).CheckLandingAsync(Log(repo), "b", Tip(repo));

        var made = LastOfLanding(repo);
        Assert.Equal(blocking == 0 ? null : "build", made.Failed);
        Assert.Equal(blocking == 0 ? ["build"] : [], made.Passed);
        Assert.Equal(advisory == 0 ? AdvisedOutcome.Passed : AdvisedOutcome.Failed, Assert.Single(made.Advised!).Outcome);
        Assert.Equal(blocking == 0, Log(repo).State().Landing is not null);
        Assert.Equal(["process", "build"], Log(repo).State().LatestRun!.Checks.Select(r => r.Name));
    }

    [Fact]
    public async Task An_advisory_check_that_failed_is_not_named_as_running_while_a_later_check_runs()
    {
        using var repo = await Merged(AdvisingAfresh with { Landing = ["process", "build"] });
        var checks = Checks(failing: Process);
        var held = checks.Table.Holds(Build);

        var run = Runner(repo, checks).CheckLandingAsync(Log(repo), "b", Tip(repo));
        while (!checks.Table.CommandLines.Contains(Build))
        {
            await checks.Table.ArrivedAsync(Soon);
        }

        var state = Log(repo).State();
        held.Release();
        await run.WaitAsync(Soon);

        Assert.Equal("build", state.Checking!.Running);
        Assert.Equal(
            [("process", PlanCheckState.Failed), ("build", PlanCheckState.Running)],
            state.LatestRun!.Checks.Select(r => (r.Name, r.State)));
    }

    [Theory]
    [InlineData(20, 20)]
    [InlineData(int.MaxValue, SalonConfig.LongestStepTimeoutMinutes)]
    public async Task An_advisory_check_is_stopped_after_its_own_minutes_and_a_blocking_one_after_the_ordinary_limit(int given, int minutes)
    {
        using var repo = await Merged(AdvisingAfresh with { Advisory = new Dictionary<string, int> { ["process"] = given } });
        var checks = Checks();

        await Runner(repo, checks).CheckLandingAsync(Log(repo), "b", Tip(repo));

        Assert.Equal(
            [(Build, TimeSpan.FromMinutes(SalonConfig.DefaultCheckTimeoutMinutes)), (Process, TimeSpan.FromMinutes(minutes))],
            checks.Table.Requests.Select(r => (r.CommandLine, r.Timeout)));
    }

    [Fact]
    public async Task An_advisory_check_that_passed_is_carried_to_the_next_landing()
    {
        using var repo = await Merged(Advising);
        var passed = Tip(repo);
        await Runner(repo, Checks()).CheckLandingAsync(Log(repo), "b", passed);
        var commit = TookIn(repo, Ignored);
        await Runner(repo, Checks()).CheckAsync(Log(repo));
        var checks = Checks();

        await Runner(repo, checks).CheckLandingAsync(Log(repo), "b", commit);

        Assert.Empty(checks.Table.CommandLines);
        Assert.Contains(new CarriedCheck("process", passed, 1), LastOfLanding(repo).Carried);
    }

    [Theory]
    [InlineData(AdvisedOutcome.Failed)]
    [InlineData(AdvisedOutcome.TimedOut)]
    public async Task An_advisory_check_that_did_not_pass_at_a_landing_is_not_carried_from_an_older_pass(AdvisedOutcome outcome)
    {
        using var repo = await Merged(Advising);
        await Runner(repo, Checks()).CheckLandingAsync(Log(repo), "b", Tip(repo));
        var failed = TookIn(repo, Ignored);
        await Runner(repo, Checks()).CheckAsync(Log(repo));
        Log(repo).Append(TimeProvider.System, _ => new LandingChecked { Gate = "b", Commit = failed, Advised = [new AdvisedCheck(outcome, new CheckTook("process", 1, 0))] });
        var commit = TookIn(repo, "notes/b.md");
        await Runner(repo, Checks()).CheckAsync(Log(repo));
        var checks = Checks();

        await Runner(repo, checks).CheckLandingAsync(Log(repo), "b", commit);

        Assert.Equal([Process], checks.Table.CommandLines);
    }

    [Fact]
    public async Task An_advisory_check_that_failed_on_asking_runs_again_at_the_next_landing_though_an_older_commit_passed()
    {
        using var repo = await Merged(Advising);
        await Runner(repo, Checks()).CheckLandingAsync(Log(repo), "b", Tip(repo));
        var asked = TookIn(repo, Ignored);
        await Runner(repo, Checks()).CheckAsync(Log(repo));
        await Runner(repo, Checks()).CheckLandingAsync(Log(repo), "b", asked);
        using (var recheck = Runner(repo, Checks(failing: Process)).BeginRecheckAll(Log(repo)))
        {
            Assert.Null(Assert.Single(await recheck.RunAsync()).Failed);
        }

        var commit = TookIn(repo, "notes/b.md");
        await Runner(repo, Checks()).CheckAsync(Log(repo));
        var checks = Checks();

        await Runner(repo, checks).CheckLandingAsync(Log(repo), "b", commit);

        Assert.Equal([Process], checks.Table.CommandLines);
    }

    [Fact]
    public async Task An_advisory_check_that_first_runs_and_fails_on_asking_again_is_recorded_and_the_gate_is_shown()
    {
        using var repo = await Merged(AdvisingAfresh);
        var commit = Tip(repo);
        await Runner(repo, Checks(failing: Build)).CheckLandingAsync(Log(repo), "b", commit);
        Assert.Null(LastOfLanding(repo).Advised);

        using var recheck = Runner(repo, Checks(failing: Process)).BeginRecheck(Log(repo));
        var ran = Assert.Single(await recheck.RunAsync());

        Assert.Null(ran.Failed);
        Assert.Equal(["build"], ran.Passed);
        var advised = Assert.Single(ran.Advised!);
        Assert.Equal(("process", AdvisedOutcome.Failed, "said"), (advised.Check, advised.Outcome, advised.Output));
        var state = Log(repo).State();
        Assert.Equal(new PlanLanding("b", commit), state.Landing);
        Assert.Equal(
            [("build", PlanCheckState.Passed, null), ("process", PlanCheckState.Failed, AdvisedOutcome.Failed)],
            state.LatestRun!.Checks.Select(r => (r.Name, r.State, r.Advisory)));
    }

    [Fact]
    public async Task Where_every_check_is_carried_nothing_runs_no_worktree_is_made_and_the_gate_is_shown()
    {
        using var repo = await Merged(AllNotes);
        await Runner(repo, Checks()).CheckLandingAsync(Log(repo), "b", Tip(repo));
        var commit = TookIn(repo, Ignored);
        NoWorktrees(repo);
        var checks = Checks();

        await Runner(repo, checks).CheckAsync(Log(repo));
        await Runner(repo, checks).CheckLandingAsync(Log(repo), "b", commit);

        Assert.Empty(checks.Table.CommandLines);
        Assert.Empty(LastOfBranch(repo).Passed);
        Assert.Equal(["build", "test"], LastOfBranch(repo).Carried.Select(c => c.Check));
        Assert.Empty(LastOfLanding(repo).Passed);
        Assert.Equal(["build", "process"], LastOfLanding(repo).Carried.Select(c => c.Check));
        Assert.Equal(new PlanLanding("b", commit), Log(repo).State().Landing);
    }

    [Fact]
    public async Task Showing_a_plan_names_what_its_waiting_landing_carried()
    {
        using var repo = await Merged(AllNotes);
        await Runner(repo, Checks()).CheckLandingAsync(Log(repo), "b", Tip(repo));
        var passed = Tip(repo)[..12];
        var commit = TookIn(repo, Ignored);
        await Runner(repo, Checks()).CheckAsync(Log(repo));
        await Runner(repo, Checks()).CheckLandingAsync(Log(repo), "b", commit);
        var shown = new StringWriter();

        TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);

        Assert.Contains("has the landing's checks carried to it.", shown.ToString());
        Assert.Contains($"No check was run there. Carried: 'build' passed at {passed} (1 path changed since); 'process' passed at {passed} (1 path changed since).", shown.ToString());
    }

    [Fact]
    public async Task An_approved_landing_whose_checks_are_all_carried_lands()
    {
        using var repo = await Merged(AllNotes);
        var checks = Checks();
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, checks);
        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
        var ran = checks.Table.CommandLines.Count;
        MoveMain(repo, Ignored);
        Assert.True(PlanLandings.Approve(Opened(repo), One, TimeProvider.System, repo.Source).Waits);

        scheduler.Next(Noon);
        var blocked = NoWorktrees(repo);
        Assert.Null(await scheduler.CheckAsync(One));
        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
        File.Delete(blocked);
        scheduler.Next(Noon);

        Assert.Equal(ran, checks.Table.CommandLines.Count);
        // The finished plan's move to done/ stands on the landing.
        Assert.Equal([new PlanLanding("b", Opened(repo).Describe(repo.Head()).Parents[0])], Log(repo).State().Landed);
    }

    [Fact]
    public async Task An_approved_landing_that_takes_the_branch_in_runs_no_advisory_check_and_lands()
    {
        using var repo = await Merged(AdvisingAfresh);
        var checks = Checks();
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, checks);
        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
        MoveMain(repo, Read);
        Assert.True(PlanLandings.Approve(Opened(repo), One, TimeProvider.System, repo.Source).Waits);
        var before = checks.Table.CommandLines.Count;

        for (var turn = 0; turn < 3; turn++)
        {
            scheduler.Next(Noon);
            Assert.Null(await scheduler.CheckAsync(One));
        }

        var since = checks.Table.CommandLines.Skip(before).ToList();
        Assert.Contains(Build, since);
        Assert.DoesNotContain(Process, since);
        Assert.Single(Log(repo).State().Landed);
    }

    [Fact]
    public async Task A_landing_not_approved_runs_its_advisory_checks_after_taking_the_branch_in()
    {
        using var repo = await Merged(AdvisingAfresh);
        await Runner(repo, Checks()).CheckLandingAsync(Log(repo), "b", Tip(repo));
        var commit = TookIn(repo, Read);
        await Runner(repo, Checks()).CheckAsync(Log(repo));
        var checks = Checks();

        await Runner(repo, checks).CheckLandingAsync(Log(repo), "b", commit);

        Assert.Contains(Process, checks.Table.CommandLines);
        Assert.Null(LastOfLanding(repo).LeftOut);
    }

    /// <summary>A landing approved at a shown gate, whose branch then took the repository's branch in.</summary>
    private static async Task<string> ApprovedAndTakenIn(SimulatedTestRepo repo)
    {
        await Runner(repo, Checks()).CheckLandingAsync(Log(repo), "b", Tip(repo));
        MoveMain(repo, Read);
        PlanLandings.Approve(Opened(repo), One, TimeProvider.System, repo.Source);
        Runner(repo, Checks()).TakeIn(Log(repo));
        await Runner(repo, Checks()).CheckAsync(Log(repo));
        return Tip(repo);
    }

    private static void Withdraw(SimulatedTestRepo repo) =>
        Log(repo).Append(TimeProvider.System, _ => new LandingWithdrawn { Gate = "b", Reason = "Barred.", Shown = true });

    [Fact]
    public async Task An_approval_withdrawn_before_the_landings_checks_has_the_advisory_ones_run()
    {
        using var repo = await Merged(AdvisingAfresh);
        var commit = await ApprovedAndTakenIn(repo);
        Withdraw(repo);
        var checks = Checks();

        await Runner(repo, checks).CheckLandingAsync(Log(repo), "b", commit);

        Assert.Contains(Process, checks.Table.CommandLines);
        Assert.Null(LastOfLanding(repo).LeftOut);
        Assert.Empty(Log(repo).State().LeftOutAt(commit));
    }

    [Fact]
    public async Task A_gate_shown_again_after_a_withdrawn_approval_says_which_advisory_checks_were_not_run_until_they_are()
    {
        using var repo = await Merged(AdvisingAfresh);
        var commit = await ApprovedAndTakenIn(repo);
        await Runner(repo, Checks()).CheckLandingAsync(Log(repo), "b", commit);
        Withdraw(repo);

        var state = Log(repo).State();
        Assert.Equal(new PlanLanding("b", commit), state.Landing);
        Assert.Equal(["process"], state.LeftOutAt(commit));
        Assert.Equal(["build"], state.LatestRun!.Checks.Select(r => r.Name));
        Assert.Equal(["process"], PlanView.Of(Plans.Read(One, Text), state, "A plan", tip: commit).Landing!.LeftOut);
        var shown = new StringWriter();
        TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
        Assert.Contains("Advisory, not run on this commit: 'process'.", shown.ToString());

        var checks = Checks();
        using (var recheck = Runner(repo, checks).BeginRecheckAll(Log(repo)))
        {
            await recheck.RunAsync();
        }

        Assert.Contains(Process, checks.Table.CommandLines);
        Assert.Empty(Log(repo).State().LeftOutAt(commit));
    }
}
