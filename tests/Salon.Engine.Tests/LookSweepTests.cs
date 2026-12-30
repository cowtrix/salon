using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class LookSweepTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Week = TimeSpan.FromDays(7);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {gate} Land.\n";

    private static readonly SalonConfig Squashing = DefaultConfig with { LandAs = SalonConfig.Squash };

    private static Salon.SourceControl.IRepository Source(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static Driver Driver(SimulatedTestRepo repo, string path = "src/ok.txt", string content = "pass") =>
        repo.DriverWithChecks(new FakeProvider(Script(Writes(path, content))));

    private static PlanScheduler Scheduler(SimulatedTestRepo repo) => TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());

    private static string Looks(SimulatedTestRepo repo, string taskId) => Path.Combine(repo.TasksDirectory, taskId, "looks");

    private static string LogOf(SimulatedTestRepo repo, string taskId) => Path.Combine(repo.TasksDirectory, taskId, "events.jsonl");

    private static string Picture(SimulatedTestRepo repo, string taskId)
    {
        var folder = Directory.CreateDirectory(Looks(repo, taskId)).FullName;
        File.WriteAllText(Path.Combine(folder, ".gitignore"), "*\n");
        var picture = Path.Combine(folder, "1-1.png");
        File.WriteAllText(picture, "a picture");
        return picture;
    }

    private static void SweepAt(SimulatedTestRepo repo, DateTimeOffset now) =>
        TestEngine.Of<LookSweep>(repo.Source, new HandTime { From = now }).Sweep(repo.Root);

    private static DateTimeOffset LongAfter => DateTimeOffset.UtcNow.AddDays(30);

    /// <summary>A task that waits at its gate, with a picture kept.</summary>
    private static async Task<(Driver Driver, TaskResult Task)> AtGate(SimulatedTestRepo repo)
    {
        var driver = Driver(repo);
        var task = await driver.StartAsync(Direct, new TaskOptions());
        Picture(repo, task.TaskId);
        return (driver, task);
    }

    /// <summary>A plan whose first gate is shown, its task <c>t</c> merged into the plan's branch with a picture kept.</summary>
    private static async Task<(SimulatedTestRepo Repo, PlanScheduler Scheduler)> Shown(SalonConfig config)
    {
        var repo = new SimulatedTestRepo(config);
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        var scheduler = Scheduler(repo);
        await Driver(repo).StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        Picture(repo, "t");
        await Show(repo, scheduler);
        return (repo, scheduler);
    }

    private static async Task Show(SimulatedTestRepo repo, PlanScheduler scheduler)
    {
        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.NotNull(Log(repo).State().Landing);
    }

    private static void Approve(SimulatedTestRepo repo) => PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);

    /// <summary>Every file of a task's folder outside <c>looks/</c>, with what it holds.</summary>
    private static Dictionary<string, string> Kept(SimulatedTestRepo repo, string taskId) =>
        Directory.GetFiles(Path.Combine(repo.TasksDirectory, taskId), "*", SearchOption.AllDirectories)
            .Where(file => !file.StartsWith(Looks(repo, taskId), StringComparison.Ordinal))
            .ToDictionary(file => file, file => Convert.ToBase64String(File.ReadAllBytes(file)));

    [Fact]
    public async Task A_task_of_no_plan_keeps_its_pictures_at_its_gate_and_loses_them_as_it_is_merged()
    {
        using var repo = new SimulatedTestRepo();
        var (driver, task) = await AtGate(repo);
        SweepAt(repo, LongAfter);
        Assert.True(Directory.Exists(Looks(repo, task.TaskId)));

        await driver.DecideAsync(task.TaskId, approve: true);

        Assert.False(Directory.Exists(Looks(repo, task.TaskId)));
        Assert.True(File.Exists(LogOf(repo, task.TaskId)));
    }

    [Theory]
    [InlineData("rejected at its gate")]
    [InlineData("given up")]
    public async Task A_declined_task_keeps_its_pictures_for_seven_days(string how)
    {
        using var repo = new SimulatedTestRepo();
        var (driver, task) = await AtGate(repo);
        if (how == "given up")
        {
            await driver.GiveUpAsync(task.TaskId, "not wanted");
        }
        else
        {
            await driver.DecideAsync(task.TaskId, approve: false);
        }

        var events = repo.Events(task.TaskId);
        var ended = how == "given up" ? events.OfType<GivenUp>().Single().At : events.OfType<TaskFinished>().Single().At;
        SweepAt(repo, ended + Week - TimeSpan.FromSeconds(1));
        Assert.True(Directory.Exists(Looks(repo, task.TaskId)));

        SweepAt(repo, ended + Week);

        Assert.False(Directory.Exists(Looks(repo, task.TaskId)));
    }

    [Fact]
    public async Task A_task_whose_merge_is_held_keeps_its_pictures()
    {
        using var repo = new SimulatedTestRepo();
        var (driver, task) = await AtGate(repo);
        repo.DetachHead();
        await driver.DecideAsync(task.TaskId, approve: true);

        SweepAt(repo, LongAfter);

        Assert.True(Directory.Exists(Looks(repo, task.TaskId)));
    }

    [Fact]
    public async Task An_approved_task_with_no_merge_recorded_keeps_its_pictures_until_it_is_merged()
    {
        using var repo = new SimulatedTestRepo();
        var (driver, task) = await AtGate(repo);
        repo.DetachHead();
        await driver.DecideAsync(task.TaskId, approve: true);
        repo.CheckOutBranch("main");
        // As a process leaves it that ended before the merge was made or held.
        File.WriteAllLines(LogOf(repo, task.TaskId), [.. File.ReadAllLines(LogOf(repo, task.TaskId))
            .Where(line => !line.Contains("\"outcomeRecorded\"", StringComparison.Ordinal) && !line.Contains("\"mergeHeld\"", StringComparison.Ordinal))]);

        SweepAt(repo, LongAfter);
        Assert.True(Directory.Exists(Looks(repo, task.TaskId)));

        await driver.MergeAsync(task.TaskId);
        Assert.False(Directory.Exists(Looks(repo, task.TaskId)));
    }

    [Fact]
    public async Task A_task_that_was_declined_and_then_retried_keeps_its_pictures()
    {
        using var repo = new SimulatedTestRepo();
        var (_, task) = await AtGate(repo);
        var log = new EventStore(LogOf(repo, task.TaskId));
        log.Append(new GivenUp { By = "test", Reason = "not wanted" });
        log.Append(new Retried { StepId = "implement", From = "implement", Note = "", By = "test" });

        SweepAt(repo, LongAfter);

        Assert.True(Directory.Exists(Looks(repo, task.TaskId)));
    }

    [Fact]
    public async Task A_sweep_removes_only_the_pictures_and_waits_for_the_tasks_lock()
    {
        using var repo = new SimulatedTestRepo();
        var (driver, task) = await AtGate(repo);
        await driver.DecideAsync(task.TaskId, approve: true);
        Picture(repo, task.TaskId);
        var before = Kept(repo, task.TaskId);

        // Salon inside a step writes no record and removes nothing.
        new LookSweep(TimeProvider.System, new TaskArchiveFactory(repo.Source), () => false).Sweep(repo.Root);
        using (TaskLock.TryTakeForRecord(task.TaskDirectory))
        {
            SweepAt(repo, LongAfter);
        }

        Assert.True(Directory.Exists(Looks(repo, task.TaskId)));
        SweepAt(repo, LongAfter);
        Assert.False(Directory.Exists(Looks(repo, task.TaskId)));
        Assert.Equal(before, Kept(repo, task.TaskId));
    }

    [Fact]
    public async Task Pictures_that_cannot_be_removed_stay_out_of_git_and_go_at_a_later_sweep()
    {
        using var repo = new SimulatedTestRepo();
        var (driver, task) = await AtGate(repo);
        await driver.DecideAsync(task.TaskId, approve: true);
        var picture = Picture(repo, task.TaskId);

        using (new FileStream(picture, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            SweepAt(repo, LongAfter);
            // Only Windows refuses to delete a file that is open.
            if (OperatingSystem.IsWindows())
            {
                Assert.True(File.Exists(Path.Combine(Looks(repo, task.TaskId), ".gitignore")));
                Assert.True(File.Exists(picture));
            }
        }

        SweepAt(repo, LongAfter);
        Assert.False(Directory.Exists(Looks(repo, task.TaskId)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_task_of_a_plan_keeps_its_pictures_until_a_landing_that_holds_its_merge(bool squashed)
    {
        var (repo, _) = await Shown(squashed ? Squashing : DefaultConfig);
        using var disposed = repo;
        SweepAt(repo, LongAfter);
        Assert.True(Directory.Exists(Looks(repo, "t")));

        Approve(repo);

        Assert.False(Directory.Exists(Looks(repo, "t")));
    }

    [Fact]
    public async Task A_landing_that_was_cut_off_removes_the_pictures_once_it_is_finished()
    {
        var (repo, _) = await Shown(Squashing);
        using var disposed = repo;
        Approve(repo);
        // As a process leaves it that ended between the merge and its record.
        File.WriteAllLines(Log(repo).File, [.. File.ReadAllLines(Log(repo).File).Where(line => !line.Contains("\"landingMerged\"", StringComparison.Ordinal))]);
        Picture(repo, "t");
        SweepAt(repo, LongAfter);
        Assert.True(Directory.Exists(Looks(repo, "t")));

        Scheduler(repo).Next(Noon);

        Assert.False(Directory.Exists(Looks(repo, "t")));
    }

    [Fact]
    public async Task A_task_of_a_later_gate_keeps_its_pictures_when_an_earlier_gate_lands()
    {
        var (repo, scheduler) = await Shown(Squashing);
        using var disposed = repo;
        Approve(repo);
        scheduler.Next(Noon);
        await Driver(repo, "src/u.txt", "more").StartAsync(Direct, new TaskOptions { TaskId = "u", Steps = ["TST-PL-1c"] });
        Picture(repo, "u");

        SweepAt(repo, LongAfter);
        Assert.True(Directory.Exists(Looks(repo, "u")));

        await Show(repo, scheduler);
        Approve(repo);
        Assert.False(Directory.Exists(Looks(repo, "u")));
    }

    [Theory]
    [InlineData("rejected")]
    [InlineData("declined")]
    public async Task A_task_of_a_plan_set_back_or_declined_keeps_its_pictures_for_seven_days(string how)
    {
        var (repo, _) = await Shown(Squashing);
        using var disposed = repo;
        if (how == "rejected")
        {
            PlanLandings.Reject(Source(repo), One, null, TimeProvider.System);
        }
        else
        {
            PlanDeclines.Decline(Source(repo), One, null, TimeProvider.System);
        }

        var at = Log(repo).Read().Single(e => e is LandingRejected or PlanDeclined).At;
        SweepAt(repo, at + Week - TimeSpan.FromSeconds(1));
        Assert.True(Directory.Exists(Looks(repo, "t")));

        SweepAt(repo, at + Week);

        Assert.False(Directory.Exists(Looks(repo, "t")));
    }

    [Fact]
    public async Task Work_started_before_a_gate_landed_and_merged_after_it_loses_its_pictures_seven_days_after_it_is_set_back()
    {
        var (repo, scheduler) = await Shown(Squashing);
        using var disposed = repo;
        // Its check fails, so it is not merged until it is retried.
        await Driver(repo, content: "nope").StartAsync(Direct, new TaskOptions { TaskId = "u", Steps = ["TST-PL-1c"] });
        Approve(repo);
        await Driver(repo, content: "pass, and more").RetryAsync("u");
        Picture(repo, "u");
        await Show(repo, scheduler);
        PlanLandings.Reject(Source(repo), One, null, TimeProvider.System);
        Assert.Equal(["u"], Log(repo).State().Tasks.Where(task => task.Discarded).Select(task => task.TaskId));

        var at = Log(repo).Read().OfType<LandingRejected>().Single().At;
        SweepAt(repo, at + Week - TimeSpan.FromSeconds(1));
        Assert.True(Directory.Exists(Looks(repo, "u")));

        SweepAt(repo, at + Week);

        Assert.False(Directory.Exists(Looks(repo, "u")));
    }
}
