using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A task's merge into its plan's branch carries the checks of the task's own check step where the rule allows, and runs the rest.</summary>
public class PlanTaskCarryTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
    private const string Build = "echo ok";
    /// <summary>What a merge adds to the task's work: the plan's tick and the task's own record.</summary>
    private static readonly string[] Plans = ["docs/salon/plans/**", "docs/salon/tasks/**"];

    private static SalonConfig Ignoring(params (string Check, string[] Patterns)[] ignores) => DefaultConfig with
    {
        CheckIgnores = ignores.ToDictionary(i => i.Check, i => (IReadOnlyList<string>)i.Patterns),
    };

    private static SimulatedTestRepo Planned(SalonConfig config)
    {
        var repo = new SimulatedTestRepo(config);
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    private static Task Start(SimulatedTestRepo repo, SimulatedChecks checks) =>
        repo.DriverWithChecks(new FakeProvider(Script(Passing)), checks).StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static BranchChecked LastOfBranch(SimulatedTestRepo repo) => Log(repo).Read().OfType<BranchChecked>().Last();

    private static int Builds(SimulatedChecks checks) => checks.Table.CommandLines.Count(line => line == Build);

    [Fact]
    public async Task A_merge_that_only_ticks_the_plan_carries_what_the_tasks_check_step_passed_and_runs_no_check_command()
    {
        using var repo = Planned(Ignoring(("build", Plans), ("test", Plans)));
        var checks = new SimulatedChecks();

        await Start(repo, checks);

        Assert.Equal(1, Builds(checks));
        var made = LastOfBranch(repo);
        Assert.Equal("t", made.TaskId);
        Assert.Empty(made.Passed);
        Assert.Null(made.Failed);
        Assert.Equal(["build", "test"], made.Carried.Select(c => c.Check));
        Assert.All(made.Carried, c => Assert.Equal("t", c.Task));
        Assert.Equal(repo.Events("t").OfType<Merged>().Last().Commit, made.Commit);
        Assert.Contains(made.Commit, Log(repo).State().Checked);
    }

    [Fact]
    public async Task A_check_without_ignores_runs_on_the_merge_beside_one_carried()
    {
        using var repo = Planned(Ignoring(("build", Plans)));
        var checks = new SimulatedChecks();

        await Start(repo, checks);

        Assert.Equal(1, Builds(checks));
        var made = LastOfBranch(repo);
        Assert.Equal(["test"], made.Passed);
        Assert.Equal(["build"], made.Carried.Select(c => c.Check));
    }

    [Fact]
    public async Task A_check_the_step_skipped_runs_on_the_merge()
    {
        using var repo = Planned(Ignoring(("build", [.. Plans, "src/**"])));
        // A change of the plan's own that the build reads and the task's work is not part of.
        repo.MoveBranch("tst/pl-1", repo.MakeCommit(repo.Rev("tst/pl-1"), new Dictionary<string, string?> { ["other.txt"] = "the plan's\n" }, "A change of the plan's branch"));
        var checks = new SimulatedChecks();

        await Start(repo, checks);

        Assert.Single(repo.Events("t").OfType<CheckSkipped>());
        Assert.Equal(1, Builds(checks));
        var made = LastOfBranch(repo);
        Assert.Equal(["build", "test"], made.Passed);
        Assert.Empty(made.Carried);
    }

    [Fact]
    public async Task A_plans_branch_that_moved_in_src_after_the_check_step_passed_has_its_checks_run_on_the_merge()
    {
        using var repo = Planned(Ignoring(("build", Plans), ("test", Plans)));
        var checks = new SimulatedChecks();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)), checks);
        var moved = false;
        driver.Probe = (point, step, _) =>
        {
            if (point == DriverPoint.AfterStepStarted && step == "review" && !moved)
            {
                moved = true;
                repo.MoveBranch("tst/pl-1", repo.MakeCommit(repo.Rev("tst/pl-1"), new Dictionary<string, string?> { ["src/elsewhere.txt"] = "elsewhere\n" }, "Another change of the plan's branch"));
            }

            return false;
        };

        await driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });

        Assert.True(moved);
        Assert.Equal(2, Builds(checks));
        var made = LastOfBranch(repo);
        Assert.Empty(made.Carried);
        Assert.Equal(["build", "test"], made.Passed);
    }

    [Fact]
    public async Task After_a_loop_back_to_its_author_a_check_that_passed_at_the_older_commit_is_carried_only_from_the_newest_head()
    {
        const string Whole = "run every test";
        const string Failure =
            "  Failed A.FooTests.One [3 ms]\n  Error Message:\n   no\n\nFailed!  - Failed: 1, Passed: 3, Skipped: 0, Total: 4, Duration: 1 s - A.Tests.dll (net10.0)";
        const string Passed = "Passed!  - Failed: 0, Passed: 1, Skipped: 0, Total: 1, Duration: 1 s - A.Tests.dll (net10.0)";
        var config = Ignoring(("build", Plans), ("test", Plans)) with
        {
            Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = Whole },
            CheckReaders = new Dictionary<string, string?> { ["test"] = DotnetTestReader.ReaderName },
            Tools = new ToolsConfig { Test = new ToolCommand { Selected = "run only {selection}", Each = "{name}", Join = "|" } },
        };
        using var repo = Planned(config);
        var checks = new SimulatedChecks();
        // Build passes at both heads; the test fails at the first, also when its named test is run alone.
        checks.Table.AnswersOnce(Whole, 1, Failure).Answers(Whole, 0, Passed).AnswersMatching("^run only .*A\\.FooTests\\.One", 1, Failure);

        await repo.DriverWithChecks(new FakeProvider(Script(Passing)), checks).StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });

        Assert.Single(repo.Events("t").OfType<LoopIteration>());
        var results = repo.Events("t").OfType<CheckResult>().ToList();
        var olderHead = results.First(c => c.Name == "test" && c.ExitCode != 0).Commit;
        var newestHead = results.Last(c => c.Name == "test" && c.ExitCode == 0).Commit;
        Assert.NotEqual(olderHead, newestHead);
        // Build passed at both heads, so the older pass could have been carried.
        Assert.Contains(results, c => c.Name == "build" && c.ExitCode == 0 && c.Commit == olderHead);
        Assert.Contains(results, c => c.Name == "build" && c.ExitCode == 0 && c.Commit == newestHead);
        var made = LastOfBranch(repo);
        Assert.Empty(made.Passed);
        Assert.Equal(["build", "test"], made.Carried.Select(c => c.Check));
        Assert.DoesNotContain(made.Carried, c => c.From == olderHead);
        Assert.All(made.Carried, c => Assert.Equal(newestHead, c.From));
    }

    [Fact]
    public async Task A_check_that_passed_unchanged_on_a_rerun_is_run_again_on_the_merge()
    {
        const string Whole = "run every test";
        var config = Ignoring(("build", Plans), ("test", Plans)) with
        {
            Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = Whole },
            CheckReaders = new Dictionary<string, string?> { ["test"] = DotnetTestReader.ReaderName },
        };
        using var repo = Planned(config);
        var checks = new SimulatedChecks();
        checks.Table.TimesOutOnce(Whole, "slow").Answers(Whole, 0, "Passed!  - Failed: 0, Passed: 1, Skipped: 0, Total: 1, Duration: 1 s - A.Tests.dll (net10.0)");

        await Start(repo, checks);

        var check = Assert.Single(repo.Events("t").OfType<CheckResult>(), c => c.Name == "test");
        Assert.NotNull(check.Rerun);
        // The fault and its rerun on the task's check step, then the merge.
        Assert.Equal(3, checks.Table.CommandLines.Count(line => line == Whole));
        var made = LastOfBranch(repo);
        Assert.Equal(["test"], made.Passed);
        Assert.Equal(["build"], made.Carried.Select(c => c.Check));
    }

    [Fact]
    public async Task A_check_the_step_skipped_is_carried_from_an_earlier_run_of_the_plans_branch_with_no_task_named()
    {
        using var repo = Planned(Ignoring(("build", [.. Plans, "src/**"])));
        var earlier = repo.Rev("tst/pl-1");
        Log(repo).Append(TimeProvider.System, _ => new BranchChecked { Commit = earlier, Passed = ["build", "test"] });
        var checks = new SimulatedChecks();

        await Start(repo, checks);

        Assert.Single(repo.Events("t").OfType<CheckSkipped>());
        Assert.Equal(0, Builds(checks));
        var made = LastOfBranch(repo);
        Assert.Equal("t", made.TaskId);
        Assert.Equal(["test"], made.Passed);
        var carried = Assert.Single(made.Carried);
        Assert.Equal(("build", earlier, null), (carried.Check, carried.From, carried.Task));
    }

    [Fact]
    public async Task A_merge_that_carried_every_check_leaves_the_branch_checked_so_asking_for_it_again_runs_nothing()
    {
        using var repo = Planned(Ignoring(("build", Plans), ("test", Plans)));
        var main = repo.CheckedOutBranch()!;
        repo.CheckOutBranch("tst/pl-1");
        var checks = new SimulatedChecks();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)), checks);
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        repo.CheckOutBranch(main);
        var driven = 0;
        driver.Driving = (_, _) => driven++;

        await driver.MergeAsync("t");

        // The merge was owed its checks, which the task's own run carried.
        Assert.Equal(1, driven);
        Assert.Equal(1, Builds(checks));
        var made = LastOfBranch(repo);
        Assert.Empty(made.Passed);
        Assert.Contains(made.Commit, Log(repo).State().Checked);

        await driver.MergeAsync("t");

        Assert.Equal(1, driven);
        Assert.Equal(1, Builds(checks));
        Assert.Single(Log(repo).Read().OfType<BranchChecked>());
    }

    [Fact]
    public async Task A_recheck_after_a_merge_that_carried_a_check_and_failed_another_does_not_run_the_carried_one()
    {
        using var repo = Planned(Ignoring(("test", Plans)));
        var checks = new SimulatedChecks();
        checks.Table.AnswersOnce(Build, 0, "ok").Answers(Build, 1, "broke");

        await Start(repo, checks);

        var made = LastOfBranch(repo);
        Assert.Equal("build", made.Failed);
        Assert.Equal(["test"], made.Carried.Select(c => c.Check));
        var again = new SimulatedChecks();
        again.Table.Answers(Build, 0, "ok");
        using var recheck = TestEngine.Branches(repo.Source.Open(repo.Root, new("test", "test@localhost")), repo.Source, again, watchEvery: TimeSpan.FromMilliseconds(5)).BeginRecheck(Log(repo));
        var ran = Assert.Single(await recheck.RunAsync());

        Assert.Equal(["build"], ran.Checks);
    }
}
