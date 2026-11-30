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

    private static PlanScheduler Scheduler(SimulatedTestRepo repo, TimeProvider? time = null) =>
        new(repo.Root, repo.Source, time) { Commands = new SimulatedChecks() };

    private static PlanState Plan(SimulatedTestRepo repo) => new PlanLog(repo.Root, One).State();

    /// <summary>A commit on the repository's branch, made after the plan was approved.</summary>
    private static string CommitOnMain(SimulatedTestRepo repo, string path, string content)
    {
        repo.Write(path, content);
        repo.CommitPath(path, $"Change {path}");
        return repo.Head();
    }

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }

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

        var scheduler = Scheduler(early);
        Assert.Empty(Next(scheduler));
        Assert.Null(Plan(early).Owed);
        await driver.DecideAsync("t", approve: true);
        var merge = TaskState.Fold(early.Events("t")).Merge!.Commit!;

        // The task's merge is in the repository's branch, which the plan's branch takes in before the step starts.
        Assert.Empty(Next(scheduler));
        Assert.Equal(early.Source.Open(early.Root, new("test", "test@localhost")).ResolveBranch("tst/pl-1"), Plan(early).Owed);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(["TST-PL-1a"], Next(scheduler));
        Assert.True(early.Source.Open(early.Root, new("test", "test@localhost")).IsAncestor(merge, Plan(early).Checked[^1]));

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
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        Approve(repo, new Address("TST", "PL", 2), two, "# Another\n\n- [ ] **a** First.\n- [ ] **b** (gate) Land.\n");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);

        Assert.Equal(["TST-PL-2a", "TST-PL-1b", "TST-PL-1d"], Next(Scheduler(repo)));
    }

    [Fact]
    public async Task Before_a_step_starts_the_plans_branch_takes_in_the_repositorys_branch_and_the_step_waits_for_the_checks()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        await Start(repo, "t", Passing, "TST-PL-1b");
        var before = repo.Tree("tst/pl-1");
        var main = CommitOnMain(repo, "notes.txt", "moved\n");
        var source = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var was = source.ResolveBranch("tst/pl-1");
        var status = repo.Status();

        Assert.Empty(Next(scheduler));

        var tip = source.ResolveBranch("tst/pl-1");
        Assert.Equal([was, main], source.Describe(tip).Parents);
        Assert.Equal("moved", repo.Show("tst/pl-1", "notes.txt").Trim());
        Assert.NotEqual(before, repo.Tree("tst/pl-1"));
        Assert.Contains("- [x] **b** Two.", repo.Show("tst/pl-1", Document));
        Assert.Equal(main, repo.Head());
        Assert.Equal(status, repo.Status());
        var took = Assert.Single(new PlanLog(repo.Root, One).Read().OfType<BranchTookIn>());
        Assert.Equal((main, tip), (took.From, took.Commit));
        Assert.Equal(tip, Plan(repo).Owed);
        Assert.Equal([One], scheduler.Owed(Noon));

        Assert.Empty(Next(scheduler));
        Assert.Single(new PlanLog(repo.Root, One).Read().OfType<BranchTookIn>());

        Assert.Null(await scheduler.CheckAsync(One));

        var state = Plan(repo);
        Assert.Null(state.Owed);
        Assert.Null(state.Escalation);
        var check = new PlanLog(repo.Root, One).Read().OfType<BranchChecked>().Last();
        Assert.Equal((tip, "", null), (check.Commit, check.TaskId, check.Failed));
        Assert.Equal(["TST-PL-1c", "TST-PL-1d"], Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        Assert.Equal(0, repo.WorkingCopyCount());
    }

    [Fact]
    public async Task A_plans_branch_with_no_work_of_its_own_is_moved_up_to_the_repositorys_branch_and_checked()
    {
        using var repo = Approved();
        var main = CommitOnMain(repo, "src/ok.txt", "pass\n");
        var first = Scheduler(repo);

        // Taking in asks nothing of the machine's queue: only the checks do.
        first.Resources = () => throw new ResourceQueueException("The budget cannot be understood.");

        Assert.Empty(Next(first));

        Assert.Equal(main, repo.Source.Open(repo.Root, new("test", "test@localhost")).ResolveBranch("tst/pl-1"));
        Assert.Equal(main, Plan(repo).Owed);

        // Another server finds the checks owed and runs them.
        var later = Scheduler(repo);
        Assert.Empty(Next(later));
        Assert.Equal([One], later.Owed(Noon));
        Assert.Null(await later.CheckAsync(One));
        Assert.Equal(["TST-PL-1b", "TST-PL-1d"], Next(later));
    }

    [Fact]
    public async Task Taking_the_repositorys_branch_in_cleanly_and_failing_the_checks_is_an_escalation_and_nothing_starts()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        CommitOnMain(repo, "notes.txt", "moved\n");
        Assert.Empty(Next(scheduler));
        var tip = Plan(repo).Owed;

        Assert.Null(await scheduler.CheckAsync(One));

        var state = Plan(repo);
        Assert.Null(state.Owed);
        Assert.Equal((tip, "", "test"), (state.Escalation?.Commit, state.Escalation?.TaskId, state.Escalation?.Check));
        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        Assert.Empty(Next(Scheduler(repo)));
    }

    [Fact]
    public void A_commit_on_the_repositorys_branch_brings_nothing_about_while_no_step_is_ready()
    {
        const string text = "# A plan\n\n- [ ] **a** One.\n- [ ] **b** (after a) Two.\n- [ ] **c** (gate) Land.\n";
        using var repo = Approved(text);
        var scheduler = Scheduler(repo);
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "t", Address = "TST-TK-1", Steps = ["a"] });
        repo.Write("docs/salon/tasks/t/events.jsonl", "");
        var source = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var was = source.ResolveBranch("tst/pl-1");
        var seq = Plan(repo).LastSeq;

        CommitOnMain(repo, "src/ok.txt", "pass\n");

        Assert.Empty(Next(scheduler));
        Assert.Empty(Next(Scheduler(repo)));
        Assert.Equal(was, source.ResolveBranch("tst/pl-1"));
        Assert.Equal(seq, Plan(repo).LastSeq);
        Assert.Empty(scheduler.Owed(Noon));
    }

    [Fact]
    public void A_repositorys_branch_that_conflicts_with_the_plans_is_not_taken_in_and_no_step_starts()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        var main = repo.CheckedOutBranch()!;
        repo.CheckOutBranch("tst/pl-1");
        repo.Write("src/existing.txt", "the plan's\n");
        repo.CommitPath("src/existing.txt", "The plan's change");
        var was = repo.Head();
        repo.CheckOutBranch(main);
        CommitOnMain(repo, "src/existing.txt", "the repository's\n");

        Assert.Empty(Next(scheduler));

        // What was found holds until a branch or the log moves: the plan's lock is not asked for again.
        using (new FileStream(Path.Combine(repo.Root, "docs", "salon", "plan-runs", "TST-PL-1", PlanLog.LockFile), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
        {
            var asked = System.Diagnostics.Stopwatch.StartNew();
            Assert.Empty(Next(scheduler));
            Assert.True(asked.Elapsed < TimeSpan.FromSeconds(5), "The plan's lock was waited for.");
        }

        Assert.Equal(was, repo.Source.Open(repo.Root, new("test", "test@localhost")).ResolveBranch("tst/pl-1"));
        Assert.Empty(new PlanLog(repo.Root, One).Read().OfType<BranchTookIn>());
        Assert.Empty(scheduler.Owed(Noon));
    }

    [Fact]
    public void A_plans_branch_that_is_checked_out_is_not_moved_and_takes_the_repositorys_branch_in_once_it_is_not()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        var main = repo.CheckedOutBranch()!;
        var moved = CommitOnMain(repo, "src/ok.txt", "pass\n");
        var source = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var was = source.ResolveBranch("tst/pl-1");

        repo.CheckOutBranch("tst/pl-1");
        Assert.Empty(Next(scheduler));
        Assert.Equal(was, source.ResolveBranch("tst/pl-1"));

        repo.CheckOutBranch(main);
        Assert.Empty(Next(scheduler));
        Assert.Equal(moved, source.ResolveBranch("tst/pl-1"));
    }

    [Fact]
    public async Task Checks_that_cannot_be_run_are_left_for_a_while_and_are_still_owed()
    {
        using var repo = Approved();
        var clock = new Clock(Noon);
        var scheduler = Scheduler(repo, clock);
        CommitOnMain(repo, "src/ok.txt", "pass\n");
        Assert.Empty(Next(scheduler));
        scheduler.Commands = new Broken();

        Assert.Contains("no shell", await scheduler.CheckAsync(One));

        Assert.NotNull(Plan(repo).Owed);
        Assert.Empty(scheduler.Owed(Noon + PlanScheduler.Patience - TimeSpan.FromSeconds(1)));
        Assert.Equal([One], scheduler.Owed(Noon + PlanScheduler.Patience));
        Assert.Equal(0, repo.WorkingCopyCount());

        scheduler.Commands = new SimulatedChecks();
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(["TST-PL-1b", "TST-PL-1d"], Next(scheduler));
    }

    [Fact]
    public async Task A_failure_of_the_checks_owed_stands_though_a_later_commit_was_checked_and_passed()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        var main = repo.CheckedOutBranch()!;
        CommitOnMain(repo, "notes.txt", "moved\n");
        Assert.Empty(Next(scheduler));
        var owed = Plan(repo).Owed!;
        repo.CheckOutBranch("tst/pl-1");
        repo.Write("src/more.txt", "more\n");
        repo.CommitPath("src/more.txt", "A task's merge");
        var later = repo.Head();
        repo.CheckOutBranch(main);
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new BranchChecked { Commit = later, TaskId = "t" });

        Assert.Null(await scheduler.CheckAsync(One));

        var state = Plan(repo);
        Assert.Null(state.Owed);
        Assert.Equal((owed, "test"), (state.Escalation?.Commit, state.Escalation?.Check));
        Assert.Empty(Next(scheduler));
    }

    [Fact]
    public async Task Checks_owed_that_pass_after_a_later_commit_failed_do_not_end_that_escalation()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        var main = repo.CheckedOutBranch()!;
        CommitOnMain(repo, "src/ok.txt", "pass\n");
        Assert.Empty(Next(scheduler));
        repo.CheckOutBranch("tst/pl-1");
        repo.Write("src/more.txt", "more\n");
        repo.CommitPath("src/more.txt", "A task's merge");
        var later = repo.Head();
        repo.CheckOutBranch(main);
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new BranchChecked { Commit = later, TaskId = "t", Failed = "build" });

        Assert.Null(await scheduler.CheckAsync(One));

        var state = Plan(repo);
        Assert.Null(state.Owed);
        Assert.Equal((later, "build"), (state.Escalation?.Commit, state.Escalation?.Check));
    }

    [Fact]
    public async Task A_branch_whose_checks_failed_after_taking_in_takes_the_repositorys_branch_in_again_when_it_has_moved()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        CommitOnMain(repo, "notes.txt", "moved\n");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.NotNull(Plan(repo).Escalation);
        Assert.Empty(Next(scheduler));
        Assert.Null(Plan(repo).Owed);

        var mended = CommitOnMain(repo, "src/ok.txt", "pass\n");

        Assert.Empty(Next(scheduler));
        Assert.Equal(mended, Plan(repo).Owed);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Null(Plan(repo).Escalation);
        Assert.Equal(["TST-PL-1b", "TST-PL-1d"], Next(scheduler));
    }

    [Fact]
    public async Task An_escalation_left_by_a_tasks_merge_is_not_ended_by_the_repositorys_branch_moving()
    {
        using var repo = Approved();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        driver.Commands = new FailsOnThePlansBranch();
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1b"] });
        var seq = Plan(repo).LastSeq;

        CommitOnMain(repo, "notes.txt", "moved\n");

        Assert.Equal("t", Plan(repo).Escalation?.TaskId);
        Assert.Empty(Next(Scheduler(repo)));
        Assert.Equal(seq, Plan(repo).LastSeq);
    }

    [Fact]
    public async Task A_tasks_failed_check_recorded_while_the_checks_of_taking_in_ran_stands_when_those_pass()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        var main = repo.CheckedOutBranch()!;
        CommitOnMain(repo, "src/ok.txt", "pass\n");
        Assert.Empty(Next(scheduler));
        repo.CheckOutBranch("tst/pl-1");
        repo.Write("src/more.txt", "more\n");
        repo.CommitPath("src/more.txt", "A task's merge");
        var later = repo.Head();
        repo.CheckOutBranch(main);
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new BranchChecked { Commit = later, TaskId = "t", Failed = "test" });

        Assert.Null(await scheduler.CheckAsync(One));

        var state = Plan(repo);
        Assert.Null(state.Owed);
        Assert.True(new PlanLog(repo.Root, One).Read().OfType<BranchChecked>().Last().Overtaken);
        Assert.Equal((later, "t"), (state.Escalation?.Commit, state.Escalation?.TaskId));
        Assert.Empty(Next(scheduler));
    }

    [Fact]
    public async Task Nothing_is_taken_in_while_the_limit_on_running_tasks_leaves_no_room_for_a_step()
    {
        using var repo = Approved(config: DefaultConfig with { Running = 1 });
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
        CommitOnMain(repo, "notes.txt", "moved\n");
        var running = Task.Run(() => driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1b"] }));
        Assert.True(reached.Wait(TimeSpan.FromSeconds(30)));
        var seq = Plan(repo).LastSeq;

        Assert.Empty(Next(scheduler));
        Assert.Empty(Next(scheduler));
        Assert.Equal(seq, Plan(repo).LastSeq);

        release.Set();
        await running;
    }

    [Fact]
    public void Nothing_is_taken_in_while_the_only_step_to_start_is_left_after_a_failed_start()
    {
        using var repo = Approved("# A plan\n\n- [ ] **a** One.\n- [ ] **b** (gate) Land.\n");
        var scheduler = Scheduler(repo);
        scheduler.Failed(Assert.Single(scheduler.Next(Noon)), Noon);
        var moved = CommitOnMain(repo, "src/ok.txt", "pass\n");

        Assert.Empty(Next(scheduler));
        Assert.Null(Plan(repo).Owed);

        Assert.Empty(Next(scheduler, Noon + PlanScheduler.Patience));
        Assert.Equal(moved, Plan(repo).Owed);
    }

    [Fact]
    public async Task With_no_checks_in_the_settings_the_branch_taken_in_is_recorded_as_checked_and_the_steps_start()
    {
        using var repo = Approved(config: DefaultConfig with { Checks = new Dictionary<string, string>() });
        var scheduler = Scheduler(repo);
        var moved = CommitOnMain(repo, "notes.txt", "moved\n");
        Assert.Empty(Next(scheduler));

        Assert.Null(await scheduler.CheckAsync(One));

        Assert.Equal([moved], Plan(repo).Checked);
        Assert.Equal(["TST-PL-1b", "TST-PL-1d"], Next(scheduler));
    }

    [Fact]
    public void A_plan_whose_repositorys_branch_is_gone_takes_nothing_in_and_its_steps_go_on()
    {
        using var repo = Approved();
        var main = repo.CheckedOutBranch()!;
        repo.CheckOutBranch("tst/pl-1");
        repo.RenameBranch(main, "elsewhere");

        Assert.Equal(["TST-PL-1b", "TST-PL-1d"], Next(Scheduler(repo)));
        Assert.Empty(new PlanLog(repo.Root, One).Read().OfType<BranchTookIn>());
    }

    private sealed class Broken : ICommandRunner
    {
        public Task<ToolProcessResult> RunAsync(CommandRequest request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("There is no shell.");
    }

    [Fact]
    public void A_plan_whose_log_cannot_be_read_starts_nothing()
    {
        using var repo = Approved();
        File.WriteAllText(Path.Combine(repo.Root, "docs", "salon", "plan-runs", "TST-PL-1", "events.jsonl"), "not json\n");

        Assert.Empty(Next(Scheduler(repo)));
    }
}
