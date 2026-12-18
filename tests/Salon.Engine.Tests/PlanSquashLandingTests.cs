using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanSquashLandingTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {gate} Land.\n";
    private const string Plan = "tst/pl-1";

    private static readonly SalonConfig Squashing = DefaultConfig with { LandAs = SalonConfig.Squash };

    private static Salon.SourceControl.IRepository Source(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static string Tip(SimulatedTestRepo repo) => Source(repo).ResolveBranch(Plan);

    private static Driver Driver(SimulatedTestRepo repo, string path, string content) =>
        repo.DriverWithChecks(new FakeProvider(Script(Writes(path, content))));

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, string step, string path = "src/ok.txt", string content = "pass") =>
        Driver(repo, path, content).StartAsync(Direct, new TaskOptions { TaskId = id, Steps = [step] });

    private static PlanScheduler Scheduler(SimulatedTestRepo repo) => TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());

    private static async Task Show(SimulatedTestRepo repo, PlanScheduler scheduler)
    {
        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.NotNull(Log(repo).State().Landing);
    }

    /// <summary>A plan whose first gate is shown.</summary>
    private static async Task<(SimulatedTestRepo Repo, PlanScheduler Scheduler)> Shown(SalonConfig config)
    {
        var repo = new SimulatedTestRepo(config);
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        var scheduler = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        await Show(repo, scheduler);
        return (repo, scheduler);
    }

    private static Landed Approve(SimulatedTestRepo repo) => PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);

    [Fact]
    public async Task Each_gate_lands_as_one_commit_of_one_parent_with_the_plans_branch_at_a_join_and_its_stretch_tagged()
    {
        var (repo, scheduler) = await Shown(Squashing);
        using var _ = repo;
        var git = Source(repo);
        var first = repo.Head();

        Approve(repo);

        var landed = Assert.Single(Log(repo).Read().OfType<LandingMerged>());
        Assert.Equal([first], git.Describe(repo.Head()).Parents);
        Assert.Equal(repo.Head(), landed.Commit);
        Assert.Equal(Tip(repo), landed.Join);
        Assert.Equal([landed.Stretch!, landed.Commit], git.Describe(landed.Join!).Parents);
        Assert.StartsWith("salon/landed/tst/pl-1-2", git.Tag("salon/landed/tst/pl-1", first));
        Assert.Contains("Land", git.Describe(repo.Head()).Subject);

        // Nothing is made for a landing that is recorded.
        var head = repo.Head();
        PlanLandings.Land(git, Log(repo), TimeProvider.System, repo.Source, TestEngine.Spending(repo.Root, null, repo.Source));
        Assert.Equal(head, repo.Head());

        Assert.Equal(["TST-PL-1c"], scheduler.Next(Noon).Select(step => step.Step));
        await Start(repo, "u", "TST-PL-1c", "src/u.txt", "more");
        await Show(repo, scheduler);
        // Salon may have committed the catalogue on the branch since the first gate.
        var before = repo.Head();
        Approve(repo);

        Assert.Equal([before], git.Describe(repo.Head()).Parents);
        for (var commit = before; commit != head; commit = git.Describe(commit).Parents[0])
        {
            Assert.Single(git.Describe(commit).Parents);
        }

        Assert.Equal(2, Log(repo).Read().OfType<LandingMerged>().Count());
    }

    [Fact]
    public async Task A_task_begun_before_a_gate_and_merged_after_it_landed_does_not_conflict_with_its_plans_own_work()
    {
        var (repo, _) = await Shown(Squashing);
        using var _1 = repo;
        var begun = Driver(repo, "src/ok.txt", "pass and more");
        begun.Probe = (point, _, _) => point == DriverPoint.AfterStepStarted;
        await Assert.ThrowsAsync<DriverInterruptedException>(() => begun.StartAsync(Direct, new TaskOptions { TaskId = "u", Steps = ["TST-PL-1c"] }));
        Approve(repo);

        await Driver(repo, "src/ok.txt", "pass and more").ResumeAsync("u");

        Assert.NotNull(Log(repo).State().Tasks.Single(task => task.TaskId == "u").Merged);
    }

    /// <summary>Leaves the log as a landing cut off before it was recorded leaves it.</summary>
    private static void Forget(SimulatedTestRepo repo) =>
        File.WriteAllLines(Log(repo).File, File.ReadAllLines(Log(repo).File).Where(line => !line.Contains("\"landingMerged\"", StringComparison.Ordinal)).ToArray());

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_landing_cut_off_after_a_branch_moved_is_finished_and_is_neither_withdrawn_nor_reverted(bool planMoved)
    {
        var (repo, _) = await Shown(Squashing);
        using var _1 = repo;
        var approved = Tip(repo);
        Approve(repo);
        var head = repo.Head();
        var join = Tip(repo);
        Forget(repo);
        if (!planMoved)
        {
            repo.MoveBranch(Plan, approved);
        }

        Assert.Throws<SalonSetupException>(() => PlanLandings.Reject(Source(repo), One, null, TimeProvider.System));
        Scheduler(repo).Next(Noon);

        Assert.Equal(head, repo.Head());
        Assert.Equal(join, Tip(repo));
        Assert.Equal(head, Assert.Single(Log(repo).Read().OfType<LandingMerged>()).Commit);
        Assert.Empty(Log(repo).Read().OfType<LandingWithdrawn>());
        Assert.Null(Log(repo).State().Rejected);
    }

    [Fact]
    public async Task With_no_landAs_a_landing_is_merged_and_both_branches_stand_at_it()
    {
        var (repo, _) = await Shown(DefaultConfig);
        using var _1 = repo;

        Approve(repo);

        var landed = Assert.Single(Log(repo).Read().OfType<LandingMerged>());
        Assert.Equal((repo.Head(), Tip(repo)), (landed.Commit, landed.Commit));
        Assert.Null(landed.Stretch);
        Assert.Null(landed.Join);
        Assert.Empty(Log(repo).Read().OfType<LandingSquashed>());
    }
}
