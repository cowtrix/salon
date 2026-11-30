using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanSchedulerTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [x] **a** Done.\n- [ ] **b** Two.\n- [ ] **c** (after b) Three.\n- [ ] **d** Four.\n- [ ] **e** (gate) Land.\n";

    private static SimulatedTestRepo Approved(string text = Text, SalonConfig? config = null)
    {
        var repo = new SimulatedTestRepo(config);
        repo.ConfigureUserName("test");
        Approve(repo, One, Document, text);
        return repo;
    }

    private static void Approve(SimulatedTestRepo repo, Address plan, string document, string text)
    {
        repo.Write(document, text);
        repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, plan, 1000, ["src/**", "tests/**"], TimeProvider.System);
    }

    private static PlanScheduler Scheduler(SimulatedTestRepo repo) => new(repo.Root, repo.Source);

    private static string[] Next(PlanScheduler scheduler, DateTimeOffset? now = null) => [.. scheduler.Next(now ?? Noon).Select(s => s.Step)];

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, FakeAttempt attempt, params string[] steps) =>
        repo.DriverWithChecks(new FakeProvider(Script(attempt))).StartAsync(Direct, new TaskOptions { TaskId = id, Steps = steps });

    [Fact]
    public void A_repository_with_no_approved_plan_has_nothing_to_start()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");

        Assert.Empty(Next(Scheduler(repo)));
    }

    [Fact]
    public void The_ready_steps_of_an_approved_plan_are_to_start_each_with_its_line_and_a_reviewed_workflow()
    {
        using var repo = Approved();

        var next = Scheduler(repo).Next(Noon);

        Assert.Equal(["TST-PL-1b", "TST-PL-1d"], next.Select(s => s.Step));
        Assert.All(next, s => Assert.Equal((One, "reviewed"), (s.Plan, s.Workflow)));
        Assert.StartsWith("Two.", next[0].Description);
        Assert.Contains($"step TST-PL-1b of the plan in {Document}", next[0].Description);
    }

    [Fact]
    public async Task A_step_follows_once_the_one_before_it_is_merged_and_ticked_on_the_plans_branch()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        Assert.Equal(["TST-PL-1b", "TST-PL-1d"], Next(scheduler));

        await Start(repo, "t", Passing, "TST-PL-1b");

        Assert.Equal(["TST-PL-1c", "TST-PL-1d"], Next(scheduler));
        Assert.Equal(["TST-PL-1c", "TST-PL-1d"], Next(Scheduler(repo)));
    }

    [Fact]
    public void A_step_a_task_was_started_for_is_not_started_again_by_this_scheduler_or_another()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        Assert.Equal(["TST-PL-1b", "TST-PL-1d"], Next(scheduler));

        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "t", Address = "TST-TK-1", Steps = ["b"] });
        repo.Write("docs/salon/tasks/t/events.jsonl", "");

        Assert.Equal(["TST-PL-1d"], Next(scheduler));
        Assert.Equal(["TST-PL-1d"], Next(Scheduler(repo)));
    }

    [Fact]
    public async Task A_step_whose_task_was_declined_is_not_started_again()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Failing)));
        var escalated = await driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1b"] });
        Assert.Equal(TaskOutcome.Escalated, escalated.Outcome);
        Assert.Equal(["TST-PL-1d"], Next(scheduler));

        await driver.GiveUpAsync("t");

        Assert.Null(new PlanLog(repo.Root, One).State().TaskOf("b"));
        Assert.Equal(["TST-PL-1d"], Next(scheduler));
        Assert.Equal(["TST-PL-1d"], Next(Scheduler(repo)));
    }

    [Fact]
    public void A_start_cut_off_after_the_plans_log_had_it_gives_its_step_back_to_be_started()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "gone", Address = "TST-TK-1", Steps = ["b"] });
        Directory.CreateDirectory(Path.Combine(repo.TasksDirectory, "gone"));

        Assert.Equal(["TST-PL-1b", "TST-PL-1d"], Next(scheduler));

        var dropped = Assert.Single(new PlanLog(repo.Root, One).State().Tasks);
        Assert.True(dropped is { Dropped: true, NeverBegan: true });
    }

    [Fact]
    public void A_step_ticked_on_the_plans_branch_by_hand_is_seen_though_the_plans_log_says_nothing()
    {
        const string text = "# A plan\n\n- [ ] **a** (human) Decide.\n- [ ] **b** (after a) Build.\n- [ ] **c** (gate) Land.\n";
        using var repo = Approved(text);
        var scheduler = Scheduler(repo);
        Assert.Empty(Next(scheduler));
        var main = repo.CheckedOutBranch()!;

        repo.CheckOutBranch("tst/pl-1");
        repo.Write(Document, text.Replace("- [ ] **a**", "- [x] **a**"));
        repo.CommitPath(Document, "Decided");
        repo.CheckOutBranch(main);

        Assert.Equal(["TST-PL-1b"], Next(scheduler));
    }

    [Fact]
    public async Task No_more_is_started_than_the_limit_on_running_tasks_leaves_room_for()
    {
        using var repo = Approved(config: DefaultConfig with { Running = 2 });
        using var release = new ManualResetEventSlim();
        using var reached = new ManualResetEventSlim();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        driver.Probe = (point, _, _) =>
        {
            if (point == DriverPoint.AfterStepStarted && !reached.IsSet)
            {
                reached.Set();
                release.Wait(TimeSpan.FromSeconds(30));
            }

            return false;
        };
        var scheduler = Scheduler(repo);
        Assert.Equal(["TST-PL-1b", "TST-PL-1d"], Next(scheduler));
        repo.WriteConfig(DefaultConfig with { Running = 1 });
        Assert.Equal(["TST-PL-1b"], Next(scheduler));

        var running = Task.Run(() => driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1b"] }));
        Assert.True(reached.Wait(TimeSpan.FromSeconds(30)));

        Assert.Empty(Next(scheduler));
        repo.WriteConfig(DefaultConfig with { Running = 2 });
        Assert.Equal(["TST-PL-1d"], Next(scheduler));

        release.Set();
        await running;
        repo.WriteConfig(DefaultConfig with { Running = 1 });
        Assert.Equal(["TST-PL-1c"], Next(scheduler));
    }

    [Fact]
    public void A_step_whose_start_failed_is_left_for_a_while_and_then_tried_again()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        var first = scheduler.Next(Noon)[0];

        scheduler.Failed(first, Noon);

        Assert.Equal(["TST-PL-1d"], Next(scheduler, Noon + PlanScheduler.Patience - TimeSpan.FromSeconds(1)));
        Assert.Equal(["TST-PL-1b", "TST-PL-1d"], Next(scheduler, Noon + PlanScheduler.Patience));
    }

    [Fact]
    public async Task Nothing_is_started_while_the_plans_branch_has_an_escalation()
    {
        using var repo = Approved();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        driver.Commands = new FailsOnThePlansBranch();

        await driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1b"] });

        Assert.NotNull(new PlanLog(repo.Root, One).State().Escalation);
        Assert.Empty(Next(Scheduler(repo)));
    }

    private sealed class FailsOnThePlansBranch : ICommandRunner
    {
        private readonly SimulatedChecks _inner = new();

        public Task<ToolProcessResult> RunAsync(CommandRequest request, CancellationToken cancellationToken) =>
            Path.GetFileName(request.WorkingDirectory).StartsWith("plan-", StringComparison.Ordinal)
                ? Task.FromResult(new ToolProcessResult(3, "it broke\n", TimeSpan.Zero, ToolProcessEnd.Completed))
                : _inner.RunAsync(request, cancellationToken);
    }

    [Fact]
    public async Task A_step_after_a_task_waits_until_the_plans_branch_holds_that_tasks_merge()
    {
        const string text = "# A plan\n\n- [ ] **a** (after TST-TK-1) Build on it.\n- [ ] **b** (gate) Land.\n";
        using var early = new SimulatedTestRepo();
        early.ConfigureUserName("test");
        var driver = early.DriverWithChecks(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "t" });
        Approve(early, One, Document, text);

        Assert.Empty(Next(Scheduler(early)));
        await driver.DecideAsync("t", approve: true);
        Assert.NotNull(TaskState.Fold(early.Events("t")).Merge?.Commit);
        Assert.Empty(Next(Scheduler(early)));

        using var late = new SimulatedTestRepo();
        late.ConfigureUserName("test");
        var merged = late.DriverWithChecks(new FakeProvider(Script(Passing)));
        await merged.StartAsync(Direct, new TaskOptions { TaskId = "t" });
        await merged.DecideAsync("t", approve: true);
        Approve(late, One, Document, text);

        Assert.Equal(["TST-PL-1a"], Next(Scheduler(late)));
    }

    [Fact]
    public void A_step_after_another_plans_step_is_not_started()
    {
        const string two = "docs/salon/plans/TST-PL-2-another.md";
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(two, "# Another\n\n- [ ] **a** First.\n- [ ] **b** (gate) Land.\n");
        repo.CommitPath(two, "Another plan");
        Approve(repo, One, Document, "# A plan\n\n- [ ] **a** (after TST-PL-2a) Build on it.\n- [ ] **b** Alone.\n- [ ] **c** (gate) Land.\n");

        Assert.Equal(["TST-PL-1b"], Next(Scheduler(repo)));
    }

    [Fact]
    public void The_steps_of_the_plan_approved_first_come_before_another_plans()
    {
        const string two = "docs/salon/plans/TST-PL-2-another.md";
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        Approve(repo, new Address("TST", "PL", 2), two, "# Another\n\n- [ ] **a** First.\n- [ ] **b** (gate) Land.\n");
        Approve(repo, One, Document, Text);

        Assert.Equal(["TST-PL-2a", "TST-PL-1b", "TST-PL-1d"], Next(Scheduler(repo)));
    }

    [Fact]
    public void A_plan_whose_log_cannot_be_read_starts_nothing()
    {
        using var repo = Approved();
        File.WriteAllText(Path.Combine(repo.Root, "docs", "salon", "plan-runs", "TST-PL-1", "events.jsonl"), "not json\n");

        Assert.Empty(Next(Scheduler(repo)));
    }
}
