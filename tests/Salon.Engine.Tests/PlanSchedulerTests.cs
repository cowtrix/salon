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
    private const string Text = "# A plan\n\n- [x] [[a]] Done.\n- [ ] [[b]] Two.\n- [ ] [[c]] {after b} Three.\n- [ ] [[d]] Four.\n- [ ] [[e]] {gate} Land.\n";

    // No interval, so that a plan just approved takes main in before its next step as soon as main has moved.
    private static SimulatedTestRepo Approved(string text = Text, SalonConfig? config = null)
    {
        var repo = new SimulatedTestRepo((config ?? DefaultConfig) with { TakeInIntervalMinutes = 0 });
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
        TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks(), time: time);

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
    public async Task A_split_steps_part_is_started_with_its_steps_line_and_its_merge_ticks_the_step_with_it()
    {
        var split = Text.Replace("- [ ] [[c]]", "  - [x] [[b.1]] Half.\n  - [ ] [[b.2]] The other half.\n- [ ] [[c]]");
        using var repo = Approved(split);
        var scheduler = Scheduler(repo);

        var next = scheduler.Next(Noon);

        Assert.Equal(["TST-PL-1b.2", "TST-PL-1d"], next.Select(s => s.Step));
        Assert.Equal(("The other half.", "Two."), (next[0].Text, next[0].Of));
        Assert.StartsWith("The other half.\n\nThis is part TST-PL-1b.2 of step TST-PL-1b of the plan in", next[0].Description);
        Assert.EndsWith("The step's line, as the user approved it: Two.", next[0].Description);

        await Start(repo, "t", Passing, "TST-PL-1b.2");

        Assert.Contains("- [x] [[b]] Two.\n  - [x] [[b.1]] Half.\n  - [x] [[b.2]] {by TST-TK-1} The other half.", repo.Show("tst/pl-1", Document));
        Assert.Equal(["TST-PL-1c", "TST-PL-1d"], Next(scheduler));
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

        // With no branch checked out the summary is not committed, so the plan's branch has nothing to take in first.
        repo.DetachHead();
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
        const string text = "# A plan\n\n- [ ] [[a]] {human} Decide.\n- [ ] [[b]] {after a} Build.\n- [ ] [[c]] {gate} Land.\n";
        using var repo = Approved(text);
        var scheduler = Scheduler(repo);
        Assert.Empty(Next(scheduler));
        var main = repo.CheckedOutBranch()!;

        repo.CheckOutBranch("tst/pl-1");
        repo.Write(Document, text.Replace("- [ ] [[a]]", "- [x] [[a]]"));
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

        scheduler.Failed(first, Noon, "It could not be started.");

        Assert.Equal(["TST-PL-1d"], Next(scheduler, Noon + PlanScheduler.Patience - TimeSpan.FromSeconds(1)));
        Assert.Equal(["TST-PL-1b", "TST-PL-1d"], Next(scheduler, Noon + PlanScheduler.Patience));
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
        const string text = "# A plan\n\n- [ ] [[a]] {after TST-TK-1} Build on it.\n- [ ] [[b]] {gate} Land.\n";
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
    public void A_step_after_a_step_of_a_plan_that_is_not_approved_is_not_started_though_that_step_is_ticked()
    {
        const string two = "docs/salon/plans/TST-PL-2-another.md";
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(two, "# Another\n\n- [x] [[z]] Done before.\n- [ ] [[a]] First.\n- [ ] [[b]] {gate} Land.\n");
        repo.CommitPath(two, "Another plan");
        Approve(repo, One, Document, "# A plan\n\n- [ ] [[a]] {after TST-PL-2a} Build on it.\n- [ ] [[b]] Alone.\n- [ ] [[c]] {after TST-PL-2z} After what was done.\n- [ ] [[d]] {gate} Land.\n");
        var scheduler = Scheduler(repo);

        Assert.Equal(["TST-PL-1b"], Next(scheduler));

        PlanApprovals.Approve(repo.Root, repo.Source, new("TST", "PL", 2), 1000, ["src/**", "tests/**"], TimeProvider.System);

        Assert.Equal(["TST-PL-1b", "TST-PL-1c", "TST-PL-2a"], Next(scheduler));
    }

    [Fact]
    public void A_paused_plan_takes_no_room_from_another_plans_steps()
    {
        const string two = "docs/salon/plans/TST-PL-2-another.md";
        using var repo = new SimulatedTestRepo(SimulatedTestRepo.DefaultConfig with { Running = 1 });
        repo.ConfigureUserName("test");
        repo.Write(two, "# Another\n\n- [ ] [[a]] Second.\n- [ ] [[b]] {gate} Land.\n");
        repo.CommitPath(two, "Another plan");
        Approve(repo, One, Document, "# A plan\n\n- [ ] [[a]] First.\n- [ ] [[b]] {gate} Land.\n");
        PlanApprovals.Approve(repo.Root, repo.Source, new("TST", "PL", 2), 1000, ["src/**", "tests/**"], TimeProvider.System);
        var scheduler = Scheduler(repo);
        scheduler.Paused = plan => plan == One;


        Assert.Equal(["TST-PL-2a"], Next(scheduler));
    }

    [Fact]
    public void The_steps_of_the_plan_approved_first_come_before_another_plans()
    {
        const string two = "docs/salon/plans/TST-PL-2-another.md";
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        Approve(repo, new Address("TST", "PL", 2), two, "# Another\n\n- [ ] [[a]] First.\n- [ ] [[b]] {gate} Land.\n");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);

        Assert.Equal(["TST-PL-2a", "TST-PL-1b", "TST-PL-1d"], Next(Scheduler(repo)));
    }

    [Fact]
    public async Task Before_a_step_starts_the_plans_branch_takes_in_the_repositorys_branch_and_the_step_starts_while_the_checks_are_owed()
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
        Assert.Contains("- [x] [[b]] {by TST-TK-1} Two.", repo.Show("tst/pl-1", Document));
        Assert.Equal(main, repo.Head());
        Assert.Equal(status, repo.Status());
        var took = Assert.Single(new PlanLog(repo.Root, One).Read().OfType<BranchTookIn>());
        Assert.Equal((main, tip), (took.From, took.Commit));
        Assert.Equal(tip, Plan(repo).Owed);
        Assert.Equal([One], scheduler.Owed(Noon));

        // The next look starts the steps, with the checks still owed and still to be run.
        Assert.Equal(["TST-PL-1c", "TST-PL-1d"], Next(scheduler));
        Assert.Single(new PlanLog(repo.Root, One).Read().OfType<BranchTookIn>());
        Assert.Equal(tip, Plan(repo).Owed);
        Assert.Equal([One], scheduler.Owed(Noon));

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
        Assert.Equal(["TST-PL-1b", "TST-PL-1d"], Next(later));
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
        const string text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a} Two.\n- [ ] [[c]] {gate} Land.\n";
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

    /// <summary>The plan's branch and the repository's each change one file their own way. Gives the commit each is left at.</summary>
    private static (string Plan, string Main) Conflicting(SimulatedTestRepo repo, string path = "src/existing.txt", string before = "")
    {
        var main = repo.CheckedOutBranch()!;
        repo.CheckOutBranch("tst/pl-1");
        repo.Write(path, $"{before}the plan's\n");
        repo.CommitPath(path, "The plan's change");
        var plan = repo.Head();
        repo.CheckOutBranch(main);
        return (plan, CommitOnMain(repo, path, $"{before}the repository's\n"));
    }

    private static Salon.SourceControl.IRepository Repository(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static Task<TaskResult> Mend(SimulatedTestRepo repo, string id, FakeAttempt attempt) =>
        repo.DriverWithChecks(new FakeProvider(Script(attempt))).StartAsync(Direct, new TaskOptions { TaskId = id, Mend = "TST-PL-1" });

    [Fact]
    public void A_repositorys_branch_that_conflicts_with_the_plans_is_recorded_once_and_what_starts_is_one_mend()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        var (was, main) = Conflicting(repo);

        var next = scheduler.Next(Noon);

        var mend = Assert.Single(next);
        Assert.True(mend.Mend);
        Assert.Equal((One, "TST-PL-1", "reviewed"), (mend.Plan, mend.Step, mend.Workflow));
        Assert.Contains("src/existing.txt", mend.Description);
        Assert.Contains("tst/pl-1", mend.Description);
        var conflict = Plan(repo).Conflict;
        Assert.Equal((was, main), (conflict?.Tip, conflict?.From));
        Assert.Equal(["src/existing.txt"], conflict!.Paths);
        Assert.Equal(["TST-PL-1"], Next(scheduler));

        // What was found holds until a branch or the log moves: the plan's lock is not asked for again.
        using (new FileStream(Path.Combine(repo.Root, "docs", "salon", "plan-runs", "TST-PL-1", PlanLog.LockFile), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
        {
            var asked = System.Diagnostics.Stopwatch.StartNew();
            Assert.Equal(["TST-PL-1"], Next(scheduler));
            Assert.True(asked.Elapsed < PlanLog.LockWait - TimeSpan.FromSeconds(5), "The plan's lock was waited for.");
        }

        Assert.Equal(["TST-PL-1"], Next(Scheduler(repo)));
        Assert.Equal(was, Repository(repo).ResolveBranch("tst/pl-1"));
        var log = new PlanLog(repo.Root, One).Read();
        Assert.Single(log.OfType<BranchConflicted>());
        Assert.Empty(log.OfType<BranchTookIn>());
        Assert.Empty(scheduler.Owed(Noon));
    }

    [Fact]
    public async Task A_mend_starts_from_the_merge_with_the_marks_left_and_its_merge_ends_the_conflict_once_checked()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        var (was, main) = Conflicting(repo);
        Assert.Equal(["TST-PL-1"], Next(scheduler));

        var result = await Mend(repo, "m", new FakeAttempt { Files = { ["src/existing.txt"] = "both\n", ["src/ok.txt"] = "pass" } });

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        var git = Repository(repo);
        var started = Assert.IsType<TaskStarted>(repo.Events("m")[0]);
        Assert.Equal(("TST-PL-1", main), (started.Plan, started.Mend));
        Assert.Null(started.Steps);
        Assert.Equal([was, main], git.Describe(started.BaseCommit).Parents);
        var begun = git.ReadFileAt(started.BaseCommit, "src/existing.txt")!;
        Assert.StartsWith("<<<<<<< ", begun);
        Assert.Contains("the plan's\n=======\nthe repository's\n>>>>>>> ", begun);
        var tip = git.ResolveBranch("tst/pl-1");
        Assert.True(git.IsAncestor(main, tip));
        Assert.Equal("both\n", git.ReadFileAt(tip, "src/existing.txt"));
        Assert.Equal(Text, git.ReadFileAt(tip, Document));
        var task = Assert.Single(Plan(repo).Tasks);
        Assert.Equal((main, tip), (task.Mend, task.Merged));
        Assert.Equal(["src/existing.txt"], task.Marked);
        Assert.NotNull(Plan(repo).Conflict);

        Assert.Empty(Next(scheduler));

        var took = Assert.Single(new PlanLog(repo.Root, One).Read().OfType<BranchTookIn>());
        Assert.Equal((main, tip), (took.From, took.Commit));
        Assert.Null(Plan(repo).Conflict);
        Assert.Equal(tip, Plan(repo).Owed);
        Assert.Equal([One], scheduler.Owed(Noon));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Null(Plan(repo).Escalation);
        Assert.Equal(["TST-PL-1b", "TST-PL-1d"], Next(scheduler));
    }

    [Fact]
    public async Task A_mend_that_leaves_a_mark_in_a_file_escalates_and_is_not_merged()
    {
        using var repo = Approved();
        var (was, _) = Conflicting(repo);
        Assert.Equal(["TST-PL-1"], Next(Scheduler(repo)));

        var result = await Mend(repo, "m", Passing);

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Contains("marks of the merge are still in src/existing.txt", repo.Events("m").OfType<Escalated>().Last().Reason);
        Assert.Equal(was, Repository(repo).ResolveBranch("tst/pl-1"));
        Assert.NotNull(Plan(repo).Conflict);
        Assert.Null(Plan(repo).Mending!.Merged);
    }

    [Fact]
    public async Task A_mend_is_started_only_for_a_branch_in_conflict_and_only_one_at_a_time()
    {
        using var repo = Approved();

        var none = await Assert.ThrowsAsync<SalonSetupException>(() => Mend(repo, "m", Passing));
        Assert.Contains("in no conflict", none.Message);
        var both = await Assert.ThrowsAsync<SalonSetupException>(() =>
            repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "m", Mend = "TST-PL-1", Steps = ["TST-PL-1b"] }));
        Assert.Contains("not both", both.Message);
        var noPlan = await Assert.ThrowsAsync<SalonSetupException>(() =>
            repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "m", Mend = "TST-PL-1b" }));
        Assert.Contains("for a plan", noPlan.Message);

        var (_, main) = Conflicting(repo);
        var scheduler = Scheduler(repo);
        Assert.Equal(["TST-PL-1"], Next(scheduler));
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "other", Address = "TST-TK-9", Steps = [], Mend = main });
        repo.Write("docs/salon/tasks/other/events.jsonl", "");

        var second = await Assert.ThrowsAsync<SalonSetupException>(() => Mend(repo, "m", Passing));
        Assert.Contains("is being mended by TST-TK-9", second.Message);
        Assert.False(Directory.Exists(Path.Combine(repo.TasksDirectory, "m")));
    }

    [Fact]
    public void While_a_mend_runs_nothing_starts_and_nothing_more_is_taken_in_or_recorded()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        var (was, main) = Conflicting(repo);
        Assert.Equal(["TST-PL-1"], Next(scheduler));
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "m", Address = "TST-TK-1", Steps = [], Mend = main });
        repo.Write("docs/salon/tasks/m/events.jsonl", "");

        Assert.Empty(Next(scheduler));
        CommitOnMain(repo, "src/more.txt", "more\n");
        Assert.Empty(Next(scheduler));
        Assert.Empty(Next(Scheduler(repo)));

        Assert.Equal(was, Repository(repo).ResolveBranch("tst/pl-1"));
        Assert.Single(new PlanLog(repo.Root, One).Read().OfType<BranchConflicted>());
    }

    [Fact]
    public void A_mend_that_was_dropped_is_not_started_again_and_one_never_begun_is()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        var (_, main) = Conflicting(repo);
        Assert.Equal(["TST-PL-1"], Next(scheduler));
        var log = new PlanLog(repo.Root, One);

        log.Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "cut", Address = "TST-TK-1", Steps = [], Mend = main });
        Assert.Equal(["TST-PL-1"], Next(scheduler));
        Assert.True(Assert.Single(Plan(repo).Tasks).NeverBegan);

        log.Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "m", Address = "TST-TK-2", Steps = [], Mend = main });
        log.Append(TimeProvider.System, _ => new TaskDropped { TaskId = "m", Reason = "It was declined." });

        Assert.Empty(Next(scheduler));
        Assert.Empty(Next(Scheduler(repo)));
        Assert.NotNull(Plan(repo).Conflict);
    }

    [Fact]
    public void No_mend_is_started_for_a_conflict_in_a_file_no_task_of_the_plan_may_write()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        Conflicting(repo, "README.md");

        Assert.Empty(Next(scheduler));
        Assert.Empty(Next(scheduler));

        Assert.Equal(["README.md"], Plan(repo).Conflict?.Paths);

        using var ofDocument = Approved();
        Conflicting(ofDocument, Document, Text);
        Assert.Empty(Next(Scheduler(ofDocument)));
        Assert.Equal([Document], Plan(ofDocument).Conflict?.Paths);
    }

    [Fact]
    public async Task A_conflict_merged_by_hand_into_the_plans_branch_is_over_and_its_checks_are_owed()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        var (was, main) = Conflicting(repo, "README.md");
        CommitOnMain(repo, "src/ok.txt", "pass\n");
        main = repo.Head();
        Assert.Empty(Next(scheduler));
        var git = Repository(repo);
        var byHand = git.MergeMarked(was, main, TestMessages.Said("By hand"))!;
        git.AdvanceBranch("tst/pl-1", byHand, was);

        Assert.Empty(Next(scheduler));

        var state = Plan(repo);
        Assert.Null(state.Conflict);
        Assert.Equal(byHand, state.Owed);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(["TST-PL-1b", "TST-PL-1d"], Next(scheduler));
    }

    [Fact]
    public async Task A_conflict_ends_when_the_repositorys_branch_moves_to_where_the_merge_is_clean()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        var (was, first) = Conflicting(repo);
        Assert.Equal(["TST-PL-1"], Next(scheduler));

        // A second commit that still conflicts is a conflict of its own, with a mend of its own.
        var second = CommitOnMain(repo, "src/existing.txt", "the repository's, again\n");
        Assert.Equal(["TST-PL-1"], Next(scheduler));
        Assert.Equal((was, second), (Plan(repo).Conflict?.Tip, Plan(repo).Conflict?.From));
        Assert.NotEqual(first, second);

        CommitOnMain(repo, "src/ok.txt", "pass\n");
        CommitOnMain(repo, "src/existing.txt", "the plan's\n");

        Assert.Empty(Next(scheduler));

        var state = Plan(repo);
        Assert.Null(state.Conflict);
        Assert.NotNull(state.Owed);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(["TST-PL-1b", "TST-PL-1d"], Next(scheduler));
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

    /// <summary>
    /// A task's merge and its checks, made as the first check of the plan's branch is answered: those checks end
    /// before the move of the branch is seen.
    /// </summary>
    private sealed class MergedAsTheChecksEnd(SimulatedTestRepo repo, string? failed) : ICommandRunner
    {
        private readonly SimulatedChecks _checks = new();

        public string? Later { get; private set; }

        public Task<ToolProcessResult> RunAsync(CommandRequest request, CancellationToken cancellationToken)
        {
            if (Later is null)
            {
                var main = repo.CheckedOutBranch()!;
                repo.CheckOutBranch("tst/pl-1");
                repo.Write("src/more.txt", "more\n");
                repo.CommitPath("src/more.txt", "A task's merge");
                Later = repo.Head();
                repo.CheckOutBranch(main);
                new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new BranchChecked { Commit = Later, TaskId = "t", Failed = failed });
            }

            return _checks.RunAsync(request, cancellationToken);
        }
    }

    [Fact]
    public async Task A_failure_of_the_checks_owed_stands_though_a_later_commit_was_checked_and_passed()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        CommitOnMain(repo, "notes.txt", "moved\n");
        Assert.Empty(Next(scheduler));
        var owed = Plan(repo).Owed!;
        scheduler.Commands = new MergedAsTheChecksEnd(repo, null);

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
        CommitOnMain(repo, "src/ok.txt", "pass\n");
        Assert.Empty(Next(scheduler));
        var merged = new MergedAsTheChecksEnd(repo, "build");
        scheduler.Commands = merged;

        Assert.Null(await scheduler.CheckAsync(One));

        var state = Plan(repo);
        Assert.Null(state.Owed);
        Assert.True(new PlanLog(repo.Root, One).Read().OfType<BranchChecked>().Last().Overtaken);
        Assert.Equal((merged.Later, "t", "build"), (state.Escalation?.Commit, state.Escalation?.TaskId, state.Escalation?.Check));
        Assert.Empty(Next(scheduler));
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

        // The failure holds the steps until a pass is recorded, and main moving again takes nothing from that run.
        Assert.Empty(Next(scheduler));
        CommitOnMain(repo, "later.txt", "moved\n");
        Assert.Empty(Next(scheduler));
        Assert.Equal(mended, Plan(repo).Owed);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Null(Plan(repo).Escalation);
        Assert.Empty(Next(scheduler));
        Assert.Equal(["TST-PL-1b", "TST-PL-1d"], Next(scheduler));
    }

    [Fact]
    public async Task A_gate_is_not_shown_while_the_checks_of_a_taking_in_are_owed()
    {
        using var repo = Approved("# A plan\n\n- [x] [[a]] Done.\n- [ ] [[b]] {after a; gate} Land.\n");
        var scheduler = Scheduler(repo);
        CommitOnMain(repo, "src/ok.txt", "pass\n");

        Assert.Empty(Next(scheduler));
        Assert.Empty(Next(scheduler));

        Assert.NotNull(Plan(repo).Owed);
        Assert.Null(Plan(repo).Landing);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Null(Plan(repo).Landing);

        // With the checks recorded the landing is due, and its own checks show it.
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal("b", Plan(repo).Landing?.Gate);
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
    public async Task A_paused_plan_holds_its_task_against_a_resume_and_takes_no_new_one()
    {
        using var repo = Approved();
        var pauses = new InMemoryPauses();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        driver.Pauses = pauses;
        pauses.Pause(repo.Source.Open(repo.Root, new("test", "test@localhost")), PauseNode.Plan("TST-PL-1"));
        var started = await Assert.ThrowsAsync<SalonSetupException>(() => driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1b"] }));
        Assert.Contains("plan TST-PL-1", started.Message, StringComparison.Ordinal);

        pauses.Resume(repo.Source.Open(repo.Root, new("test", "test@localhost")), PauseNode.Plan("TST-PL-1"));
        driver.Probe = (point, step, _) =>
        {
            if (point == DriverPoint.AfterStepStarted && step == "implement")
            {
                pauses.Pause(repo.Source.Open(repo.Root, new("test", "test@localhost")), PauseNode.Plan("TST-PL-1"));
            }

            return false;
        };
        Assert.Equal(TaskOutcome.Paused, (await driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1b"] })).Outcome);

        var resumed = await Assert.ThrowsAsync<SalonSetupException>(() => driver.ResumeAsync("t", liftPause: true));
        Assert.Contains("held by plan TST-PL-1", resumed.Message, StringComparison.Ordinal);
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
        using var repo = Approved("# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {gate} Land.\n");
        var scheduler = Scheduler(repo);
        scheduler.Failed(Assert.Single(scheduler.Next(Noon)), Noon, "It could not be started.");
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
