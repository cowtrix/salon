using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanChecksHeldTests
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

    private static SalonConfig Ignoring(params string[] checks) => DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = PassingTest, ["process"] = Process },
        LandingOnly = new HashSet<string> { "process" },
        Landing = ["build", "process"],
        CheckIgnores = checks.ToDictionary(check => check, _ => (IReadOnlyList<string>)["notes/**"]),
    };

    private static readonly SalonConfig Notes = Ignoring("build", "process");

    /// <summary>A plan at its gate, the work of the step before it merged.</summary>
    private static async Task<SimulatedTestRepo> AtGate(SalonConfig config)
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

    private static PlanScheduler Scheduler(SimulatedTestRepo repo, SimulatedChecks checks) => TestEngine.PlanScheduler(repo.Root, repo.Source, checks);

    private static SimulatedChecks Checks(int process = 0)
    {
        var checks = new SimulatedChecks();
        checks.Table.Answers(Process, process, "said");
        return checks;
    }

    private static (SimulatedChecks Checks, TableCommandRunner.Held Held) Holding()
    {
        var checks = new SimulatedChecks();
        return (checks, checks.Table.Holds(Process));
    }

    private static async Task Reaches(SimulatedChecks checks)
    {
        using var late = new CancellationTokenSource(Soon);
        while (!checks.Table.CommandLines.Contains(Process))
        {
            await Task.Delay(5, late.Token);
        }
    }

    private static void MoveMain(SimulatedTestRepo repo, params string[] paths)
    {
        foreach (var path in paths)
        {
            repo.Write(path, $"moved {Guid.NewGuid():N}\n");
            repo.CommitPath(path, $"Change {path}");
        }
    }

    [Fact]
    public async Task A_landings_checks_that_read_nothing_incoming_end_and_the_taking_in_after_carries_what_passed()
    {
        using var repo = await AtGate(Notes);
        var was = Tip(repo);
        var (holding, held) = Holding();
        var run = Runner(repo, holding).CheckLandingAsync(Log(repo), "b", was);
        await Reaches(holding);
        MoveMain(repo, Ignored);
        var checks = Checks();
        var scheduler = Scheduler(repo, checks);

        Assert.Empty(scheduler.Next(Noon));
        Assert.Empty(scheduler.Next(Noon));

        Assert.Equal(was, Tip(repo));
        Assert.Equal([One], scheduler.Owed(Noon));
        await Task.Delay(TimeSpan.FromMilliseconds(50));
        Assert.False(run.IsCompleted);
        held.Release();
        await run.WaitAsync(Soon);
        Assert.Empty(Log(repo).Read().OfType<ChecksStopped>());
        Assert.Equal(new PlanLanding("b", was), Log(repo).State().Landing);

        // A gate shown stands until the landing is approved.
        scheduler.Next(Noon);
        Assert.Equal(was, Tip(repo));
        Assert.True(PlanLandings.Approve(Opened(repo), One, TimeProvider.System, repo.Source).Waits);
        scheduler.Next(Noon);
        Assert.NotEqual(was, Tip(repo));
        Assert.Null(await scheduler.CheckAsync(One));
        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
        scheduler.Next(Noon);

        Assert.DoesNotContain(Process, checks.Table.CommandLines);
        Assert.Equal(["test"], Log(repo).Read().OfType<BranchChecked>().Last().Passed);
        Assert.Equal([new CarriedCheck("build", was, 1), new CarriedCheck("process", was, 1)], Log(repo).Read().OfType<LandingChecked>().Last().Carried);
        // The finished plan's move to done/ stands on the landing.
        Assert.Equal([new PlanLanding("b", Opened(repo).Describe(repo.Head()).Parents[0])], Log(repo).State().Landed);
    }

    [Theory]
    [InlineData(true, Read)]
    [InlineData(true, Ignored, Read)]
    [InlineData(false, Ignored)]
    public async Task A_path_that_any_one_of_a_landings_checks_reads_is_taken_in_at_once_and_stops_the_run(bool bothIgnore, params string[] paths)
    {
        using var repo = await AtGate(bothIgnore ? Notes : Ignoring("build"));
        var was = Tip(repo);
        var (holding, _) = Holding();
        var run = Runner(repo, holding).CheckLandingAsync(Log(repo), "b", was);
        await Reaches(holding);
        MoveMain(repo, paths);

        Scheduler(repo, Checks()).Next(Noon);
        await run.WaitAsync(Soon);

        Assert.NotEqual(was, Tip(repo));
        Assert.Equal(was, Assert.Single(Log(repo).Read().OfType<ChecksStopped>()).Commit);
        Assert.Empty(Log(repo).Read().OfType<LandingChecked>());
    }

    [Fact]
    public async Task A_taking_in_is_not_held_back_where_the_configuration_cannot_be_read()
    {
        using var repo = await AtGate(Notes);
        var was = Tip(repo);
        var (holding, _) = Holding();
        var run = Runner(repo, holding).CheckLandingAsync(Log(repo), "b", was);
        await Reaches(holding);
        MoveMain(repo, Ignored);
        repo.Write(SalonConfig.RelativePath, "{");

        Scheduler(repo, Checks()).Next(Noon);
        await run.WaitAsync(Soon);

        Assert.NotEqual(was, Tip(repo));
    }

    [Fact]
    public async Task A_landings_checks_whose_runner_is_gone_hold_no_taking_in_back()
    {
        using var repo = await AtGate(Notes);
        var was = Tip(repo);
        Log(repo).Append(TimeProvider.System, _ => new ChecksBegun { Commit = was, Checks = ["build"], Why = BranchFailure.ForLanding, Gate = "b", Runner = new ChecksRunner(int.MaxValue, null) });
        MoveMain(repo, Ignored);

        Scheduler(repo, Checks()).Next(Noon);

        Assert.NotEqual(was, Tip(repo));
    }

    [Fact]
    public async Task A_failed_landing_check_run_again_holds_the_taking_in_back_and_shows_the_gate_when_it_passes()
    {
        using var repo = await AtGate(Notes);
        var was = Tip(repo);
        await Runner(repo, Checks(process: 1)).CheckLandingAsync(Log(repo), "b", was);
        var (holding, held) = Holding();
        using var recheck = Runner(repo, holding).BeginRecheck(Log(repo));
        var run = recheck.RunAsync();
        await Reaches(holding);
        MoveMain(repo, Ignored);

        Scheduler(repo, Checks()).Next(Noon);

        Assert.Equal(was, Tip(repo));
        held.Release();
        await run.WaitAsync(Soon);
        Assert.Equal(new PlanLanding("b", was), Log(repo).State().Landing);
    }

    [Fact]
    public async Task A_run_is_recorded_as_begun_before_its_worktree_is_made()
    {
        using var repo = await AtGate(Notes);
        var worktrees = Driver.WorktreeRootOf(repo.Root, One.ToString());
        Directory.CreateDirectory(Path.GetDirectoryName(worktrees)!);
        File.WriteAllText(worktrees, "");
        var made = Log(repo).Read().Count;

        await Assert.ThrowsAnyAsync<Exception>(() => Runner(repo, Checks()).CheckLandingAsync(Log(repo), "b", Tip(repo)));

        Assert.Equal([typeof(ChecksBegun), typeof(ChecksCutOff)], Log(repo).Read().Skip(made).Select(e => e.GetType()));
    }
}
