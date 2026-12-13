using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class UnchangedPassStoreTests : IDisposable
{
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
    private const string Build = "echo built";
    private const string Whole = "run every test";
    private const string Selected = "^run only .*A\\.FooTests\\.One";
    private const string Passed = "Passed!  - Failed: 0, Passed: 1, Skipped: 0, Total: 1, Duration: 1 s - A.Tests.dll (net10.0)";
    private const string Failure =
        "  Failed A.FooTests.One [3 ms]\n  Error Message:\n   no\n\nFailed!  - Failed: 1, Passed: 3, Skipped: 0, Total: 4, Duration: 1 s - A.Tests.dll (net10.0)";

    private static readonly SalonConfig Config = DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = Whole },
        CheckReaders = new Dictionary<string, string?> { ["test"] = DotnetTestReader.ReaderName },
        Tools = new ToolsConfig { Test = new ToolCommand { Selected = "run only {selection}", Each = "{name}", Join = "|" } },
        Landing = ["test"],
    };

    private readonly string _data = Directory.CreateTempSubdirectory("salon-passes-").FullName;

    public void Dispose() => Directory.Delete(_data, recursive: true);

    private static SimulatedChecks Checks()
    {
        var checks = new SimulatedChecks();
        checks.Table.Answers(Build, 0, "built");
        return checks;
    }

    private static SimulatedChecks AllPass()
    {
        var checks = Checks();
        checks.Table.Answers(Whole, 0, Passed);
        return checks;
    }

    /// <summary>The test check fails, naming a test, and the named test passes alone or fails again.</summary>
    private static SimulatedChecks Failing(bool again, int passingFirst = 0)
    {
        var checks = Checks();
        for (var i = 0; i < passingFirst; i++)
        {
            checks.Table.AnswersOnce(Whole, 0, Passed);
        }

        checks.Table.AnswersOnce(Whole, 1, Failure).Answers(Whole, 0, Passed).AnswersMatching(Selected, again ? 1 : 0, again ? Failure : Passed);
        return checks;
    }

    private async Task<SimulatedTestRepo> Task_(SimulatedChecks checks, string? data = null)
    {
        var repo = new SimulatedTestRepo(Config);
        repo.ConfigureUserName("test");
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)), checks);
        driver.DataFolder = data ?? _data;
        await driver.StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "t" });
        return repo;
    }

    private async Task<SimulatedTestRepo> Merged(SimulatedChecks checks)
    {
        var repo = new SimulatedTestRepo(Config);
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)), checks);
        driver.DataFolder = _data;
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        return repo;
    }

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static IRepository Opened(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private PlanBranches Runner(SimulatedTestRepo repo, SimulatedChecks checks) =>
        new(Opened(repo), repo.Source) { Commands = checks, WatchEvery = TimeSpan.FromMilliseconds(5), DataFolder = _data };

    private static void MoveMain(SimulatedTestRepo repo)
    {
        repo.Write("notes.txt", "moved\n");
        repo.CommitPath("notes.txt", "Notes");
    }

    private IReadOnlyList<UnchangedPass> Kept(SimulatedTestRepo repo) => new UnchangedPassStore(_data).Of(repo.Root)!;

    private static void AssertOne(UnchangedPass pass, string? task)
    {
        Assert.Equal(("test", "A.FooTests.One", task), (pass.Check, pass.Test, pass.TaskId));
        Assert.NotEmpty(pass.Commit);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_test_of_a_check_step_is_kept_only_where_it_passes_unchanged(bool again)
    {
        using var repo = await Task_(Failing(again));

        if (again)
        {
            Assert.Empty(Kept(repo));
        }
        else
        {
            AssertOne(Assert.Single(Kept(repo)), "t");
        }
    }

    [Fact]
    public async Task A_run_that_faults_and_names_no_test_keeps_none()
    {
        var checks = Checks();
        checks.Table.TimesOutOnce(Whole, "slow").Answers(Whole, 0, Passed);

        using var repo = await Task_(checks);

        Assert.True(Assert.Single(repo.Events("t").OfType<CheckResult>(), c => c.Name == "test").PassedUnchanged);
        Assert.Empty(Kept(repo));
    }

    [Fact]
    public async Task A_test_that_passes_unchanged_after_a_task_is_merged_is_kept_for_the_task()
    {
        using var repo = await Merged(Failing(again: false, passingFirst: 1));

        AssertOne(Assert.Single(Kept(repo)), "t");
    }

    [Fact]
    public async Task A_test_that_passes_unchanged_after_taking_in_is_kept_once()
    {
        using var repo = await Merged(AllPass());
        MoveMain(repo);
        Runner(repo, Checks()).TakeIn(Log(repo));

        await Runner(repo, Failing(again: false)).CheckAsync(Log(repo));
        await Runner(repo, Checks()).CheckAsync(Log(repo));

        AssertOne(Assert.Single(Kept(repo)), null);
    }

    [Fact]
    public async Task A_test_that_passes_unchanged_for_a_landing_is_kept()
    {
        using var repo = await Merged(AllPass());
        var scheduler = new PlanScheduler(repo.Root, repo.Source) { Commands = Failing(again: false), DataFolder = _data };
        scheduler.Next(Noon);

        await scheduler.CheckAsync(One);

        AssertOne(Assert.Single(Kept(repo)), null);
    }

    [Fact]
    public async Task A_recheck_that_passes_keeps_the_tests_that_failed_on_the_commit_before()
    {
        var checks = Failing(again: true, passingFirst: 1);
        using var repo = await Merged(checks);
        Assert.Empty(Kept(repo));
        Assert.Equal(["A.FooTests.One"], Log(repo).Read().OfType<BranchChecked>().Last().FailedTests);

        using var recheck = Runner(repo, AllPass()).BeginRecheck(Log(repo));
        await recheck.RunAsync();

        AssertOne(Assert.Single(Kept(repo)), "t");
    }

    [Fact]
    public async Task A_test_that_passes_on_a_rerun_within_a_recheck_is_counted_once()
    {
        using var repo = await Merged(Failing(again: true, passingFirst: 1));

        using var recheck = Runner(repo, Failing(again: false)).BeginRecheck(Log(repo));
        await recheck.RunAsync();

        AssertOne(Assert.Single(Kept(repo)), "t");
    }

    [Fact]
    public async Task A_damaged_store_leaves_the_check_passed_and_the_file_as_it_was()
    {
        var file = new UnchangedPassStore(_data).FilePath;
        File.WriteAllText(file, "{ damaged");

        using var repo = await Task_(Failing(again: false));

        Assert.True(Assert.Single(repo.Events("t").OfType<CheckResult>(), c => c.Name == "test").PassedUnchanged);
        Assert.Equal("{ damaged", File.ReadAllText(file));
        Assert.Null(new UnchangedPassStore(_data).Of(repo.Root));
    }

    [Fact]
    public async Task A_store_that_cannot_be_written_leaves_the_check_passed()
    {
        // A file stands where the data folder would be.
        var file = Path.Combine(_data, "taken");
        File.WriteAllText(file, "");

        using var repo = await Task_(Failing(again: false), file);

        Assert.True(Assert.Single(repo.Events("t").OfType<CheckResult>(), c => c.Name == "test").PassedUnchanged);
    }

    [Fact]
    public void Passes_are_counted_by_repository_check_and_test()
    {
        UnchangedPass Pass(string repository, string check, int minutes) => new(repository, check, "A.B", $"c{minutes}", Noon.AddMinutes(minutes));

        var tests = UnchangedPasses.ByTest([Pass("one", "test", 2), Pass("one", "test", 1), Pass("one", "slow", 3), Pass("two", "test", 0)]);

        Assert.Equal(3, tests.Count);
        Assert.Equal(new UnchangedTest("one", "test", "A.B", 2, Noon.AddMinutes(2), "c2"), tests[0]);
    }

    [Fact]
    public async Task A_task_status_names_the_tests_that_passed_unchanged_and_says_nothing_of_none()
    {
        using var repo = await Task_(Failing(again: false));
        var task = TaskView.Build("t", Templates.Load("reviewed"), repo.Events("t"), Config);

        Assert.Contains("A.FooTests.One (check `test`, 1 time", Desk.Status(task, null, unchanged: Kept(repo)));
        Assert.DoesNotContain("passed unchanged:", Desk.Status(task, null, unchanged: []));
    }
}
