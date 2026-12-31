using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A check of a plan's branch is skipped where the branch differs from the repository's only in paths it ignores.</summary>
public class PlanSkipTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[c]] Two.\n- [ ] [[b]] {after a, c; gate} Land.\n";
    private const string Build = "echo ok";
    private const string Tests = "run the tests";
    private const string Process = "run the process tier";

    private static SalonConfig Ignoring(params string[] checks) => DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = Tests },
        Landing = ["build", "test"],
        CheckIgnores = checks.ToDictionary(check => check, _ => (IReadOnlyList<string>)["docs/salon/plans/**", "docs/salon/tasks/**", "notes/**"]),
    };

    private static readonly SalonConfig Documents = Ignoring("build", "test");

    private static SimulatedTestRepo Planned(SalonConfig config)
    {
        var repo = new SimulatedTestRepo(config);
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "notes/**"], TimeProvider.System);
        return repo;
    }

    private static Task Merge(SimulatedTestRepo repo, SimulatedChecks checks, string task, string step, string path) =>
        repo.DriverWithChecks(new FakeProvider(Script(Writes(path, "a note\n"))), checks).StartAsync(Direct, new TaskOptions { TaskId = task, Steps = [step] });

    /// <summary>A plan of documents only, both its tasks merged.</summary>
    private static async Task<SimulatedTestRepo> Merged(SalonConfig config)
    {
        var repo = Planned(config);
        await Merge(repo, Checks(), "t", "TST-PL-1a", "notes/a.md");
        await Merge(repo, Checks(), "u", "TST-PL-1c", "notes/b.md");
        return repo;
    }

    private static SimulatedChecks Checks()
    {
        var checks = new SimulatedChecks();
        checks.Table.Answers(Tests, 0, "ok").Answers(Process, 0, "ok");
        return checks;
    }

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static IRepository Opened(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static string Tip(SimulatedTestRepo repo) => Opened(repo).ResolveBranch("tst/pl-1");

    private static PlanBranches Runner(SimulatedTestRepo repo, SimulatedChecks checks) =>
        TestEngine.Branches(Opened(repo), repo.Source, checks, watchEvery: TimeSpan.FromMilliseconds(5));

    private static void MoveMain(SimulatedTestRepo repo, string path)
    {
        repo.Write(path, "moved\n");
        repo.CommitPath(path, $"Change {path}");
    }

    /// <summary>The plan's branch after it took in a change of the path, its checks owed.</summary>
    private static string TookIn(SimulatedTestRepo repo, string path)
    {
        MoveMain(repo, path);
        Runner(repo, Checks()).TakeIn(Log(repo));
        return Log(repo).State().Owed!;
    }

    private static BranchChecked LastOfBranch(SimulatedTestRepo repo) => Log(repo).Read().OfType<BranchChecked>().Last();

    private static LandingChecked LastOfLanding(SimulatedTestRepo repo) => Log(repo).Read().OfType<LandingChecked>().Last();

    private static IReadOnlyList<string>? Skipped(SimulatedTestRepo repo, string commit) =>
        PlanBranches.NotRun(Opened(repo), Log(repo), false, Documents, Documents.OrdinaryChecks, commit).Skipped;

    [Fact]
    public async Task A_plan_of_documents_only_merges_its_tasks_and_lands_with_no_check_run()
    {
        using var repo = Planned(Documents);
        var checks = Checks();
        await Merge(repo, checks, "t", "TST-PL-1a", "notes/a.md");
        await Merge(repo, checks, "u", "TST-PL-1c", "notes/b.md");
        Assert.Equal(["build", "test"], LastOfBranch(repo).Skipped);
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, checks);
        // A file where the checks' worktrees would go, so that none can be made.
        var blocked = Driver.WorktreeRootOf(repo.Root, One.ToString());
        Directory.CreateDirectory(Path.GetDirectoryName(blocked)!);
        File.WriteAllText(blocked, "");

        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(new PlanLanding("b", Tip(repo)), Log(repo).State().Landing);
        File.Delete(blocked);
        PlanLandings.Approve(Opened(repo), One, TimeProvider.System, repo.Source);
        scheduler.Next(Noon);

        Assert.Single(Log(repo).State().Landed);
        Assert.Empty(checks.Table.CommandLines);
    }

    [Fact]
    public async Task Code_taken_in_from_the_repositorys_branch_has_no_check_run()
    {
        using var repo = await Merged(Documents);
        var commit = TookIn(repo, "src/a.cs");
        var checks = Checks();

        await Runner(repo, checks).CheckAsync(Log(repo));

        Assert.Empty(checks.Table.CommandLines);
        var made = LastOfBranch(repo);
        Assert.Equal((commit, null), (made.Commit, made.Failed));
        Assert.Empty(made.Passed);
        // The merges' skips are no passes, so there is nothing to carry.
        Assert.Empty(made.Carried);
        Assert.Equal(["build", "test"], made.Skipped);
        Assert.Null(Log(repo).State().Owed);
    }

    [Theory]
    [InlineData("src/a.cs")]
    [InlineData("docs/salon/salon.json")]
    public async Task A_path_of_the_plans_own_that_the_checks_read_has_them_run(string path)
    {
        using var repo = await Merged(Documents);
        repo.MoveBranch("tst/pl-1", repo.MakeCommit(Tip(repo), new Dictionary<string, string?> { [path] = "changed\n" }, "A change of the plan's branch"));
        var checks = Checks();

        await Runner(repo, checks).CheckLandingAsync(Log(repo), "b", Tip(repo));

        Assert.Equal([Build, Tests], checks.Table.CommandLines);
        Assert.Null(LastOfLanding(repo).Skipped);
    }

    [Fact]
    public async Task A_check_without_ignores_runs_beside_one_skipped()
    {
        using var repo = Planned(Ignoring("test"));
        var checks = Checks();

        await Merge(repo, checks, "t", "TST-PL-1a", "notes/a.md");

        var made = LastOfBranch(repo);
        Assert.Equal(["build"], made.Passed);
        Assert.Equal(["test"], made.Skipped);
        Assert.DoesNotContain(Tests, checks.Table.CommandLines);
    }

    [Fact]
    public async Task A_check_that_failed_at_an_earlier_commit_runs_though_only_documents_differ()
    {
        using var repo = await Merged(Documents);
        var failed = Tip(repo);
        Log(repo).Append(TimeProvider.System, _ => new BranchChecked { Commit = failed, Failed = "build" });
        TookIn(repo, "notes/c.md");
        var checks = Checks();

        await Runner(repo, checks).CheckAsync(Log(repo));

        Assert.Equal([Build], checks.Table.CommandLines);
        Assert.Equal(["test"], LastOfBranch(repo).Skipped);
    }

    [Fact]
    public async Task A_pass_that_needed_a_rerun_is_not_carried_and_does_not_stop_a_skip()
    {
        using var repo = await Merged(Documents);
        var faulting = Checks();
        faulting.Table.TimesOutOnce(Build, "slow");
        using (var recheck = Runner(repo, faulting).BeginRecheckAll(Log(repo)))
        {
            await recheck.RunAsync();
        }

        Assert.Single(Log(repo).State().PassedUnchanged);
        TookIn(repo, "notes/c.md");
        var checks = Checks();

        await Runner(repo, checks).CheckAsync(Log(repo));

        Assert.Empty(checks.Table.CommandLines);
        Assert.Equal(["build"], LastOfBranch(repo).Skipped);
        // A check with a pass to carry is carried, not skipped.
        Assert.Equal(["test"], LastOfBranch(repo).Carried.Select(c => c.Check));
    }

    [Fact]
    public async Task A_mend_is_judged_against_the_commit_it_takes_in_before_that_is_recorded()
    {
        using var repo = await Merged(Documents);
        MoveMain(repo, "src/theirs.cs");
        var from = repo.Head();
        var tip = Tip(repo);
        Log(repo).Append(TimeProvider.System, _ => new BranchConflicted { Tip = tip, From = from, Paths = ["notes/a.md"] });
        var mended = repo.MakeMerge(tip, from, new Dictionary<string, string?> { ["notes/a.md"] = "both\n" }, "A mend");

        Assert.Equal(["build", "test"], Skipped(repo, mended));
        // Without the conflicting commit, it is judged against what the plan's branch holds.
        Assert.Equal(["build", "test"], Skipped(repo, tip));
    }

    [Fact]
    public async Task Where_the_paths_cannot_be_compared_the_checks_run()
    {
        using var repo = await Merged(Documents);
        var tip = Tip(repo);
        Log(repo).Append(TimeProvider.System, _ => new BranchTookIn { From = new string('0', 40), Commit = tip });
        var checks = Checks();

        await Runner(repo, checks).CheckAsync(Log(repo));

        Assert.Equal([Build, Tests], checks.Table.CommandLines);
        Assert.Null(LastOfBranch(repo).Skipped);
    }

    [Fact]
    public async Task An_advisory_check_skipped_at_an_approved_landing_is_not_recorded_as_left_out()
    {
        using var repo = await Merged(Ignoring("build", "process") with
        {
            Checks = new Dictionary<string, string> { ["build"] = Build, ["process"] = Process },
            LandingOnly = new HashSet<string> { "process" },
            Landing = ["build", "process"],
            Advisory = new Dictionary<string, int> { ["process"] = 20 },
        });
        await Runner(repo, Checks()).CheckLandingAsync(Log(repo), "b", Tip(repo));
        MoveMain(repo, "src/a.cs");
        Assert.True(PlanLandings.Approve(Opened(repo), One, TimeProvider.System, repo.Source).Waits);
        Runner(repo, Checks()).TakeIn(Log(repo));
        await Runner(repo, Checks()).CheckAsync(Log(repo));

        await Runner(repo, Checks()).CheckLandingAsync(Log(repo), "b", Tip(repo));

        Assert.Equal(["build", "process"], LastOfLanding(repo).Skipped);
        Assert.Null(LastOfLanding(repo).LeftOut);
    }

    [Theory]
    [InlineData(false, new[] { "build" })]
    [InlineData(true, new[] { "build", "test" })]
    public async Task Asking_again_runs_a_skipped_check_only_where_every_check_is_asked_for(bool all, string[] run)
    {
        using var repo = Planned(Ignoring("test"));
        var failing = Checks();
        failing.Table.AnswersOnce(Build, 0, "ok").Answers(Build, 1, "broke");
        await Merge(repo, failing, "t", "TST-PL-1a", "notes/a.md");
        Assert.Equal(("build", "test"), (LastOfBranch(repo).Failed, Assert.Single(LastOfBranch(repo).Skipped!)));
        var runner = Runner(repo, Checks());

        using var recheck = all ? runner.BeginRecheckAll(Log(repo)) : runner.BeginRecheck(Log(repo));
        var ran = Assert.Single(await recheck.RunAsync());

        Assert.Equal(run, ran.Checks);
    }

    [Fact]
    public async Task Showing_a_plan_does_not_say_a_skipped_check_passed_or_was_carried()
    {
        using var repo = await Merged(Documents);
        var tip = Tip(repo);
        // The build has a pass to carry and the test has none, so nothing is run and one is skipped.
        Log(repo).Append(TimeProvider.System, _ => new BranchChecked { Commit = tip, Passed = ["build"] });
        await Runner(repo, Checks()).CheckLandingAsync(Log(repo), "b", tip);
        Assert.Equal(["test"], LastOfLanding(repo).Skipped);
        var shown = new StringWriter();

        TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);

        Assert.Contains("had no check run on it for the landing.", shown.ToString());
        Assert.Contains("Carried: 'build' passed at", shown.ToString());
        Assert.Contains("Skipped: 'test' (nothing it reads changed).", shown.ToString());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task After_every_check_was_run_on_asking_nothing_is_said_to_be_skipped_there(bool passes)
    {
        // Only the test ignores the paths that changed.
        using var repo = await Merged(Ignoring("test"));
        var tip = Tip(repo);
        await Runner(repo, Checks()).CheckLandingAsync(Log(repo), "b", tip);
        string Show()
        {
            var shown = new StringWriter();
            TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
            return shown.ToString();
        }

        // The build ran and the test was skipped.
        Assert.Contains("passed the landing's checks that were run.", Show());
        var asked = Checks();
        asked.Table.Answers(Tests, passes ? 0 : 1, passes ? "ok" : "broke");
        using (var recheck = Runner(repo, asked).BeginRecheckAll(Log(repo)))
        {
            await recheck.RunAsync();
        }

        var after = Show();
        Assert.Contains(passes ? "passed the landing's checks." : "The check 'test' failed", after);
        Assert.DoesNotContain("kipped", after);
    }
}
