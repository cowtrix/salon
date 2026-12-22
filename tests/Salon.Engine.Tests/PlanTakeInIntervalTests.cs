using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanTakeInIntervalTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a} Two.\n- [ ] [[c]] {after b; gate} Land.\n";

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static int TakenIn(SimulatedTestRepo repo) => Log(repo).Read().OfType<BranchTookIn>().Count();

    private static void MoveMain(SimulatedTestRepo repo, string file)
    {
        repo.Write(file, "moved\n");
        repo.CommitPath(file, "Change " + file);
    }

    /// <summary>A plan whose branch has just taken main in and been checked, with main moved again since.</summary>
    private static async Task<(SimulatedTestRepo Repo, PlanScheduler Scheduler, DateTimeOffset At)> TookIn(SalonConfig config)
    {
        // Checks that pass before any step has been done.
        var repo = new SimulatedTestRepo(config with { Checks = new Dictionary<string, string> { ["build"] = "echo ok", ["test"] = "echo ok" } });
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        MoveMain(repo, "notes.txt");
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        scheduler.Next(DateTimeOffset.UtcNow);
        Assert.Null(await scheduler.CheckAsync(One));
        var at = Log(repo).State().TookInAt!.Value;
        MoveMain(repo, "more.txt");
        return (repo, scheduler, at);
    }

    [Theory]
    [InlineData(null, 5, false)]
    [InlineData(null, 30, true)]
    [InlineData(10, 10, true)]
    [InlineData(0, 0, true)]
    public async Task A_ready_step_takes_main_in_first_only_once_the_interval_has_passed(int? minutes, int later, bool takes)
    {
        var (repo, scheduler, at) = await TookIn(DefaultConfig with { TakeInIntervalMinutes = minutes });
        using var disposed = repo;

        var started = scheduler.Next(at.AddMinutes(later));

        Assert.Equal(takes ? 2 : 1, TakenIn(repo));
        Assert.Equal(takes ? [] : ["TST-PL-1a"], started.Select(step => step.Step));
    }

    [Fact]
    public async Task A_step_started_as_it_was_takes_main_in_once_the_interval_passes_with_nothing_moved()
    {
        var (repo, scheduler, at) = await TookIn(DefaultConfig);
        using var disposed = repo;
        Assert.Single(scheduler.Next(at.AddMinutes(5)));

        Assert.Empty(scheduler.Next(at.AddMinutes(31)));

        Assert.Equal(2, TakenIn(repo));
    }

    [Fact]
    public async Task A_task_started_without_taking_main_in_records_when_it_was_last_taken_in()
    {
        var (repo, _, at) = await TookIn(DefaultConfig);
        using var disposed = repo;

        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });

        Assert.Equal(at, Assert.Single(Log(repo).Read().OfType<TaskDispatched>()).TookInAt);
    }

    private static readonly Address Two = new("TST", "PL", 2);
    private const string LaterDocument = "docs/salon/plans/TST-PL-2-a-later-plan.md";
    private const string FirstText = "- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
    private const string LaterText = "- [ ] [[a]] {after TST-PL-1a; human} Decide.\n- [ ] [[b]] {after a} Work.\n- [ ] [[c]] {after b; gate} Land.\n";

    /// <summary>TST-PL-2 comes after a step of TST-PL-1, which has not landed.</summary>
    private static SimulatedTestRepo TwoPlans()
    {
        var repo = new SimulatedTestRepo(DefaultConfig with { Checks = new Dictionary<string, string> { ["build"] = "echo ok", ["test"] = "echo ok" } });
        repo.ConfigureUserName("test");
        repo.Write(Document, FirstText);
        repo.Write(LaterDocument, LaterText);
        repo.CommitPath(Document, "Plans");
        repo.CommitPath(LaterDocument, "Plans");
        foreach (var plan in new[] { One, Two })
        {
            PlanApprovals.Approve(repo.Root, repo.Source, plan, 1000, ["src/**", "tests/**"], TimeProvider.System);
        }

        return repo;
    }

    private static StepMarkedDone MarkTwo(SimulatedTestRepo repo) =>
        PlanMarksDone.Mark(PlanLandings.Open(repo.Root, repo.Source), repo.Source, Two, "a", PlanMarksDone.ByCommand, "", TimeProvider.System);

    private static async Task LandOneAsync(SimulatedTestRepo repo, PlanScheduler scheduler)
    {
        await repo.DriverWithChecks(new FakeProvider(Script(Writes("src/one.txt", "one")))).StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        scheduler.Next(DateTimeOffset.UtcNow);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.NotNull(PlanLandings.Approve(PlanLandings.Open(repo.Root, repo.Source), One, TimeProvider.System, repo.Source).Commit);
    }

    [Fact]
    public async Task A_human_step_after_another_plans_step_is_marked_once_that_has_landed_on_main_though_the_plans_branch_lacks_it()
    {
        using var repo = TwoPlans();
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        var events = new PlanLog(repo.Root, Two).Read().Count;
        Assert.Contains("comes after what is not done: TST-PL-1a", Assert.Throws<SalonSetupException>(() => MarkTwo(repo)).Message);
        Assert.Equal(events, new PlanLog(repo.Root, Two).Read().Count);

        await LandOneAsync(repo, scheduler);
        var marked = MarkTwo(repo);

        Assert.Equal(Two.Branch, marked.Branch);
        Assert.Equal("a", Assert.Single(new PlanLog(repo.Root, Two).State().Marked).Letter);
    }

    [Fact]
    public async Task A_step_after_a_marked_human_step_takes_main_in_first_where_only_main_holds_what_that_waited_on()
    {
        using var repo = TwoPlans();
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        await LandOneAsync(repo, scheduler);
        MarkTwo(repo);
        var log = new PlanLog(repo.Root, Two);
        var source = PlanLandings.Open(repo.Root, repo.Source);
        // The log says main was taken in a moment ago, though the plan's branch does not hold the landing.
        log.Append(TimeProvider.System, _ => new BranchTookIn { At = DateTimeOffset.UtcNow, From = repo.Head(), Commit = source.ResolveBranch(Two.Branch) });
        log.Append(TimeProvider.System, _ => new BranchChecked { Commit = source.ResolveBranch(Two.Branch) });
        var before = log.Read().OfType<BranchTookIn>().Count();

        var started = scheduler.Next(DateTimeOffset.UtcNow);

        Assert.DoesNotContain("TST-PL-2b", started.Select(step => step.Step));
        Assert.Equal(before + 1, log.Read().OfType<BranchTookIn>().Count());
    }

    [Fact]
    public async Task A_landing_takes_main_in_however_recently_it_was_taken_in()
    {
        var (repo, scheduler, at) = await TookIn(DefaultConfig);
        using var disposed = repo;
        foreach (var (task, step) in new[] { ("t", "TST-PL-1a"), ("u", "TST-PL-1b") })
        {
            await repo.DriverWithChecks(new FakeProvider(Script(Writes($"src/{task}.txt", task)))).StartAsync(Direct, new TaskOptions { TaskId = task, Steps = [step] });
        }

        scheduler.Next(at.AddMinutes(5));

        Assert.Equal(2, TakenIn(repo));
    }
}
