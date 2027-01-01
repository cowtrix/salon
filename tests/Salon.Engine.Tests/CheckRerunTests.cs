using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class CheckRerunTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
    private const string Build = "echo ok";
    private const string Whole = "run every test";
    // How the selection is quoted differs by shell.
    private const string Selected = "^run only .*A\\.FooTests\\.One";

    private static readonly SalonConfig Named = new()
    {
        Checks = new Dictionary<string, string> { ["test"] = Whole },
        CheckReaders = new Dictionary<string, string?> { ["test"] = DotnetTestReader.ReaderName },
        Tools = new ToolsConfig { Test = new ToolCommand { Selected = "run only {selection}", Each = "{name}", Join = "|" } },
    };

    private static readonly SalonConfig Planned = DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = PassingTest },
        Landing = ["build"],
    };

    private static string Failure(string name = "A.FooTests.One") =>
        $"  Failed {name} [3 ms]\n  Error Message:\n   no\n\nFailed!  - Failed: 1, Passed: 3, Skipped: 0, Total: 4, Duration: 1 s - A.Tests.dll (net10.0)";

    private const string OnePassed = "Passed!  - Failed: 0, Passed: 1, Skipped: 0, Total: 1, Duration: 1 s - A.Tests.dll (net10.0)";

    private static Task<CheckOutcome> Run(TableCommandRunner table, SalonConfig config, params string[] changed) =>
        CheckReruns.RunAsync(
            config,
            "test",
            selected => CheckRuns.RunAsync(config, "test", Path.GetTempPath(), Path.GetTempPath(), () => null, table, null, null, null, "task", "check", () => false, null, null, CancellationToken.None, selected: selected),
            () => changed);

    [Fact]
    public async Task Named_tests_that_pass_alone_count_as_a_pass_with_both_outputs_kept()
    {
        var table = new TableCommandRunner().Answers(Whole, 1, Failure()).AnswersMatching(Selected, 0, OnePassed);

        var outcome = await Run(table, Named);

        Assert.True(outcome.PassedUnchanged);
        Assert.Equal(2, table.CommandLines.Count);
        Assert.Matches(Selected, table.CommandLines[1]);
        Assert.Equal(["A.FooTests.One"], outcome.Rerun!.Tests);
        Assert.Contains("Failed A.FooTests.One", outcome.Rerun.First);
        Assert.Contains("Passed!", outcome.Rerun.Second);
    }

    [Fact]
    public async Task A_failed_test_the_project_would_filter_out_of_a_selection_is_still_run_again()
    {
        var config = Named with { Tools = new ToolsConfig { Test = Named.Tools.Test with { Within = "T!=slow&({selection})" } } };
        var table = new TableCommandRunner().Answers(Whole, 1, Failure()).AnswersMatching(Selected, 0, OnePassed);

        await Run(table, config);

        Assert.DoesNotContain("T!=slow", table.CommandLines[1]);
    }

    [Theory]
    [InlineData(1, "still failing")]
    [InlineData(0, "No test matches the given testcase filter.")]
    public async Task Named_tests_that_fail_again_or_never_ran_leave_the_first_failure_and_are_not_run_a_third_time(int exit, string said)
    {
        var table = new TableCommandRunner().Answers(Whole, 1, Failure()).AnswersMatching(Selected, exit, said);

        var outcome = await Run(table, Named);

        Assert.Equal(1, outcome.ExitCode);
        Assert.Contains("Failed A.FooTests.One", outcome.Output);
        Assert.Equal(said, outcome.Rerun!.Second);
        Assert.Equal(2, table.CommandLines.Count);
    }

    [Fact]
    public async Task Named_tests_are_not_run_again_where_selection_is_unset_or_refuses_a_name_or_their_file_changed()
    {
        foreach (var (config, output, changed) in new[]
        {
            (Named with { Tools = new ToolsConfig() }, Failure(), "x.cs"),
            (Named, Failure("A.FooTests.a sentence"), "x.cs"),
            (Named, Failure(), "src/Foo.cs"),
        })
        {
            var table = new TableCommandRunner().Answers(Whole, 1, output);

            var outcome = await Run(table, config, changed);

            Assert.Equal(1, outcome.ExitCode);
            Assert.Null(outcome.Rerun);
            Assert.Equal([Whole], table.CommandLines);
        }
    }

    [Theory]
    [InlineData("docs/salon/catalogue.json", true)]
    [InlineData("src/Salon.Engine/Catalogue.cs", false)]
    public async Task A_changed_file_the_check_ignores_does_not_keep_its_namesake_from_running_again(string changed, bool again)
    {
        var config = Named with { CheckIgnores = new Dictionary<string, IReadOnlyList<string>> { ["test"] = ["docs/salon/catalogue.json"] } };
        var table = new TableCommandRunner().Answers(Whole, 1, Failure("A.CatalogueTests.One")).AnswersMatching("^run only ", 0, OnePassed);

        var outcome = await Run(table, config, changed);

        Assert.Equal(again, outcome.PassedUnchanged);
    }

    [Fact]
    public async Task What_a_plans_branch_took_in_does_not_keep_a_test_from_running_again()
    {
        using var repo = await Merged(new SimulatedChecks());
        MoveMain(repo, "src/Salon.Engine/Catalogue.cs");
        Runner(repo, new SimulatedChecks()).TakeIn(Log(repo));
        // Not taken in, so no change of the plan's branch either.
        MoveMain(repo, "src/Later.cs");

        var changed = CheckReruns.Changed(Opened(repo), Log(repo).State(), Opened(repo).ResolveBranch("tst/pl-1"))!;

        Assert.Contains("src/ok.txt", changed);
        Assert.DoesNotContain("src/Salon.Engine/Catalogue.cs", changed);
        Assert.DoesNotContain("src/Later.cs", changed);
        var table = new TableCommandRunner().Answers(Whole, 1, Failure("A.CatalogueTests.One")).AnswersMatching("^run only ", 0, OnePassed);
        Assert.True((await Run(table, Named, [.. changed])).PassedUnchanged);
    }

    [Fact]
    public async Task A_rerun_that_faults_ends_it()
    {
        var table = new TableCommandRunner().TimesOut(Whole, "slow");

        var outcome = await Run(table, Named);

        Assert.NotEqual(0, outcome.ExitCode);
        Assert.NotNull(outcome.Rerun!.Fault);
        Assert.Equal([Whole, Whole], table.CommandLines);
    }

    [Fact]
    public async Task An_advisory_check_stopped_at_its_limit_is_not_run_again()
    {
        var table = new TableCommandRunner().TimesOut(Whole, "slow");

        var outcome = await Run(table, Named with { Advisory = new Dictionary<string, int> { ["test"] = 20 } });

        Assert.NotEqual(0, outcome.ExitCode);
        Assert.Null(outcome.Rerun);
        Assert.Equal([Whole], table.CommandLines);
    }

    [Fact]
    public async Task An_advisory_checks_named_failure_is_run_again()
    {
        var table = new TableCommandRunner().Answers(Whole, 1, Failure()).AnswersMatching(Selected, 0, OnePassed);

        var outcome = await Run(table, Named with { Advisory = new Dictionary<string, int> { ["test"] = 20 } });

        Assert.True(outcome.PassedUnchanged);
        Assert.Equal(2, table.CommandLines.Count);
    }

    private static async Task<SimulatedTestRepo> Merged(SimulatedChecks checks, SalonConfig? config = null)
    {
        var repo = new SimulatedTestRepo(config ?? Planned);
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        await repo.DriverWithChecks(new FakeProvider(Script(Passing)), checks).StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        return repo;
    }

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static IRepository Opened(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static PlanBranches Runner(SimulatedTestRepo repo, SimulatedChecks checks) =>
        TestEngine.Branches(Opened(repo), repo.Source, checks, watchEvery: TimeSpan.FromMilliseconds(5));

    private static void MoveMain(SimulatedTestRepo repo, string file)
    {
        repo.Write(file, "moved\n");
        repo.CommitPath(file, "Change " + file);
    }

    /// <summary>The build is stopped at its limit, then passes or is stopped again.</summary>
    private static SimulatedChecks Faulting(bool again)
    {
        var checks = new SimulatedChecks();
        checks.Table.TimesOutOnce(Build, "slow");
        if (again)
        {
            checks.Table.TimesOutOnce(Build, "slower");
        }

        return checks;
    }

    private static void AssertRecorded(SimulatedTestRepo repo, BranchFailure of, bool again)
    {
        var state = Log(repo).State();
        if (again)
        {
            Assert.NotNull(state.FailureOf(of)?.Rerun);
            Assert.Contains("slower", state.FailureOf(of)!.Rerun!.Second);
            Assert.Empty(state.PassedUnchanged);
            Assert.Contains(Owner.Events(state, null, [], _ => []), e => e.Text.Contains("failed both times", StringComparison.Ordinal));
        }
        else
        {
            Assert.Null(state.Escalation);
            var passed = Assert.Single(state.PassedUnchanged);
            Assert.Equal("build", passed.Rerun.Check);
            Assert.Contains("slow", passed.Rerun.First);
            Assert.Single(Owner.Events(state, null, [], _ => []), e => e.Text.Contains("passed unchanged", StringComparison.Ordinal));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_faulted_check_after_a_task_is_run_once_more(bool again)
    {
        var checks = new SimulatedChecks();
        // The first is the task's own check step.
        checks.Table.AnswersOnce(Build, 0, "ok").TimesOutOnce(Build, "slow");
        if (again)
        {
            checks.Table.TimesOutOnce(Build, "slower");
        }

        using var repo = await Merged(checks);

        Assert.Equal(3, checks.Table.CommandLines.Count(line => line == Build));
        AssertRecorded(repo, BranchFailure.AfterTask, again);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Named_tests_that_fail_after_a_task_are_run_again_with_the_selected_command(bool again)
    {
        var config = Planned with { Checks = Named.Checks.Append(new("build", Build)).ToDictionary(), CheckReaders = Named.CheckReaders, Tools = Named.Tools };
        var checks = new SimulatedChecks();
        // The first is the task's own check step.
        checks.Table.AnswersOnce(Whole, 0, OnePassed).AnswersOnce(Whole, 1, Failure())
            .AnswersMatching(Selected, again ? 1 : 0, again ? Failure() : OnePassed);

        using var repo = await Merged(checks, config);

        var tests = checks.Table.CommandLines.Where(line => line != Build).ToList();
        Assert.Equal(3, tests.Count);
        Assert.Equal([Whole, Whole], tests[..2]);
        Assert.Matches(Selected, tests[2]);
        var state = Log(repo).State();
        var rerun = again ? state.FailureOf(BranchFailure.AfterTask)!.Rerun! : Assert.Single(state.PassedUnchanged).Rerun;
        Assert.Equal(["A.FooTests.One"], rerun.Tests);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_faulted_check_after_taking_in_is_run_once_more(bool again)
    {
        using var repo = await Merged(new SimulatedChecks());
        MoveMain(repo, "notes.txt");
        Runner(repo, new SimulatedChecks()).TakeIn(Log(repo));
        var checks = Faulting(again);

        await Runner(repo, checks).CheckAsync(Log(repo));

        Assert.Equal(2, checks.Table.CommandLines.Count);
        AssertRecorded(repo, BranchFailure.AfterTakingIn, again);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_faulted_check_of_a_landing_is_run_once_more(bool again)
    {
        using var repo = await Merged(new SimulatedChecks());
        var checks = Faulting(again);
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, checks);
        scheduler.Next(Noon);

        await scheduler.CheckAsync(One);

        Assert.Equal(2, checks.Table.CommandLines.Count);
        AssertRecorded(repo, BranchFailure.ForLanding, again);
        Assert.Equal(!again, Log(repo).State().Landing is not null);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_faulted_check_run_on_asking_is_run_once_more(bool again)
    {
        using var repo = await Merged(new SimulatedChecks());
        var tip = Opened(repo).ResolveBranch("tst/pl-1");
        Log(repo).Append(TimeProvider.System, _ => new BranchChecked { Commit = tip, TaskId = "t", Failed = "build", Output = "broke" });
        var checks = Faulting(again);

        using var recheck = Runner(repo, checks).BeginRecheck(Log(repo));
        var ran = Assert.Single(await recheck.RunAsync());

        Assert.Equal(again, ran.Failed is not null);
        Assert.Equal(2, checks.Table.CommandLines.Count);
        AssertRecorded(repo, BranchFailure.AfterTask, again);
    }

    [Fact]
    public async Task A_branch_that_moves_during_a_rerun_stops_it_and_records_no_result()
    {
        using var repo = await Merged(new SimulatedChecks());
        MoveMain(repo, "notes.txt");
        Runner(repo, new SimulatedChecks()).TakeIn(Log(repo));
        var checks = new SimulatedChecks();
        checks.Table.TimesOutOnce(Build, "slow");
        checks.Table.Holds(Build);
        var before = Log(repo).Read().OfType<BranchChecked>().Count();

        var running = Runner(repo, checks).CheckAsync(Log(repo));
        await checks.Table.ArrivedAsync(TimeSpan.FromMinutes(1));
        await checks.Table.ArrivedAsync(TimeSpan.FromMinutes(1));
        MoveMain(repo, "more.txt");
        Runner(repo, new SimulatedChecks()).TakeIn(Log(repo));
        await running.WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Equal(2, checks.Table.CommandLines.Count);
        Assert.Equal(before, Log(repo).Read().OfType<BranchChecked>().Count());
        Assert.Empty(Log(repo).State().PassedUnchanged);
        Assert.Single(Log(repo).Read().OfType<ChecksStopped>());
    }
}
