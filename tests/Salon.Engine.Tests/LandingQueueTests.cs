using System.Text.Json;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class LandingQueueTests : IDisposable
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static Workflow Reviewed => Templates.Load("reviewed");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly Address Two = new("TST", "PL", 2);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {gate} Land.\n";

    private readonly TempFolder _data = new();
    private readonly SimulatedTestRepo _repo = new(DefaultConfig);
    private readonly SimulatedChecks _checks = new();
    private readonly HashSet<Address> _paused = [];
    private readonly HashSet<string> _pausedTasks = [];
    private readonly PlanScheduler _scheduler;

    public LandingQueueTests()
    {
        _repo.ConfigureUserName("test");
        _repo.Write("src/ok.txt", "pass\n");
        _repo.CommitPath("src/ok.txt", "What the test looks for");
        _scheduler = Scheduler();
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private PlanScheduler Scheduler()
    {
        var scheduler = TestEngine.PlanScheduler(_repo.Root, _repo.Source, _checks, dataFolder: _data.Path);
        scheduler.Paused = _paused.Contains;
        scheduler.TaskHeld = _pausedTasks.Contains;
        return scheduler;
    }

    private Salon.SourceControl.IRepository Source => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private MergeQueueFile Queues => new(_data.Path);

    private string[] Holders() => [.. Queues.Read(Source).SelectMany(q => q.Places).Select(p => p.Holder)];

    private PlanState Plan(Address plan) => new PlanLog(_repo.Root, plan).State();

    private string[] Mends() => [.. _scheduler.Next(Noon).Where(s => s.Mend).Select(s => s.Plan.ToString())];

    /// <summary>A plan whose first gate is reached, its one task having written <paramref name="path"/>.</summary>
    private async Task Reach(Address plan, string path)
    {
        var document = $"docs/salon/plans/{plan}-a-plan.md";
        _repo.Write(document, Text);
        _repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, plan, 1000, ["src/**", "tests/**"], TimeProvider.System);
        await _repo.DriverWithChecks(new FakeProvider(Script(Writes(path, "the plan's\n"))))
            .StartAsync(Direct, new TaskOptions { TaskId = $"t{plan.Number}", Steps = [$"{plan}a"] });
    }

    /// <summary>A plan whose first gate is shown.</summary>
    private async Task Show(Address plan, string path)
    {
        await Reach(plan, path);
        for (var look = 0; look < 3 && Plan(plan).Landing is null; look++)
        {
            _scheduler.Next(Noon);
            await _scheduler.CheckAsync(plan);
        }

        Assert.NotNull(Plan(plan).Landing);
        _scheduler.Next(Noon);
    }

    private Landed Approve(Address plan) => PlanLandings.Approve(Source, plan, TimeProvider.System, _repo.Source, dataFolder: _data.Path);

    private async Task Look(params Address[] plans)
    {
        for (var look = 0; look < 4; look++)
        {
            _scheduler.Next(Noon);
            foreach (var plan in plans)
                await _scheduler.CheckAsync(plan);
        }
    }

    private Task<TaskResult> Mend(Address plan, string id, params string[] paths) =>
        _repo.DriverWithChecks(new FakeProvider(Script(new FakeAttempt { Files = paths.ToDictionary(p => p, _ => "both\n") })))
            .StartAsync(Direct, new TaskOptions { TaskId = id, Mend = plan.ToString() });

    private Driver MendDriver(IReadOnlyDictionary<string, string> writes, long tokens = 0)
    {
        var author = new FakeAttempt { Files = new Dictionary<string, string>(writes), InputTokens = tokens };
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(author, author, author, author, author)));
        driver.MergeQueues = Queues;
        driver.RunningPoll = TimeSpan.FromMilliseconds(20);
        return driver;
    }

    private void MoveMain(params string[] paths)
    {
        foreach (var path in paths)
        {
            _repo.Write(path, "the repository's\n");
            _repo.CommitPath(path, $"Change {path}");
        }
    }

    /// <summary>A task of no plan that has the head, held by this process.</summary>
    private void Occupy() => Queues.Join(Source, _repo.CheckedOutBranch()!, "other", gate: null);

    private void Free() => Queues.Leave(Source, _repo.CheckedOutBranch()!, "other");

    [Fact]
    public async Task A_shown_gate_holds_no_place()
    {
        await Show(One, "src/a.txt");

        Assert.Empty(Holders());
    }

    [Fact]
    public async Task Of_two_approved_landings_that_conflict_the_second_mends_once_and_only_after_the_first_has_merged()
    {
        await Show(One, "src/a.txt");
        await Show(Two, "src/b.txt");
        MoveMain("src/a.txt", "src/b.txt");
        Assert.False(Approve(One).Queued);
        Assert.True(Approve(Two).Queued);

        Assert.Equal([One.ToString()], Mends());
        Assert.Null(Plan(Two).Conflict);
        await Mend(One, "m1", "src/a.txt");
        await Look(One);

        // The approval stood through the conflict: no second gate.
        Assert.Single(Plan(One).Landed);
        Assert.Equal([Two.ToString()], Mends());
        await Mend(Two, "m2", "src/b.txt");
        await Look(Two);

        Assert.Single(Plan(Two).Landed);
        Assert.Single(new PlanLog(_repo.Root, Two).Read().OfType<BranchConflicted>());
        Assert.Empty(Holders());
    }

    [Fact]
    public async Task A_landing_behind_a_task_of_no_plan_takes_nothing_in_until_the_task_has_left()
    {
        await Show(One, "src/a.txt");
        MoveMain("src/a.txt");
        Occupy();
        Assert.True(Approve(One).Queued);

        Assert.Empty(Mends());
        Assert.Null(Plan(One).Conflict);
        Free();

        Assert.Equal([One.ToString()], Mends());
    }

    [Fact]
    public async Task A_merge_that_arrives_while_a_reached_gates_mend_runs_waits_so_one_mend_is_enough()
    {
        // Two's gate is shown, and One then reaches its own on a branch that conflicts.
        await Show(Two, "src/b.txt");
        var document = $"docs/salon/plans/{One}-a-plan.md";
        _repo.Write(document, Text);
        _repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        await _repo.DriverWithChecks(new FakeProvider(Script(Writes("src/a.txt", "the plan's\n"))))
            .StartAsync(Direct, new TaskOptions { TaskId = "t1", Steps = [$"{One}a"] });
        MoveMain("src/a.txt");
        Assert.Equal([One.ToString()], Mends());

        Assert.True(Approve(Two).Queued);
        _scheduler.Next(Noon);
        Assert.Empty(Plan(Two).Landed);
        await Mend(One, "m1", "src/a.txt");
        await Look(One);

        Assert.NotNull(Plan(One).Landing);
        Assert.Single(new PlanLog(_repo.Root, One).Read().OfType<BranchConflicted>());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_mend_that_stops_for_good_withdraws_the_approval(bool declined)
    {
        await Show(One, "src/a.txt");
        MoveMain("src/a.txt");
        Approve(One);
        Assert.Equal([One.ToString()], Mends());
        var cut = MendDriver(Failing.Files!);
        cut.Probe = (point, _, _) => point == DriverPoint.AfterStepStarted;
        await Assert.ThrowsAsync<DriverInterruptedException>(
            () => cut.StartAsync(Reviewed, new TaskOptions { TaskId = "m1", Mend = One.ToString() }));

        // The scheduler that goes on looking has seen the mend running.
        _scheduler.Next(Noon);
        Assert.NotNull(Plan(One).Approving);
        if (declined)
            await MendDriver(Failing.Files!).GiveUpAsync("m1");
        else
            Assert.Equal(TaskOutcome.Escalated, (await MendDriver(Failing.Files!).ResumeAsync("m1")).Outcome);
        _scheduler.Next(Noon);

        Assert.Null(Plan(One).Approving);
        Assert.Equal(
            $"The mend of the conflict with main, m1, {(declined ? "was given up" : "did not end in a merge")}.",
            Assert.Single(new PlanLog(_repo.Root, One).Read().OfType<LandingWithdrawn>()).Why);
        Assert.Empty(Holders());
    }

    [Fact]
    public async Task The_heads_mend_starts_and_runs_past_the_running_limit()
    {
        _repo.WriteConfig(DefaultConfig with { Running = 1 });
        _repo.Commit("run one task at a time");
        await Show(One, "src/a.txt");
        MoveMain("src/a.txt");
        using var release = new ManualResetEventSlim();
        using var running = new ManualResetEventSlim();
        var busy = MendDriver(Passing.Files!);
        busy.Probe = (point, _, _) =>
        {
            if (point == DriverPoint.AfterStepStarted)
            {
                running.Set();
                release.Wait(TimeSpan.FromMinutes(2));
            }

            return false;
        };
        var other = Task.Run(() => busy.StartAsync(Direct, new TaskOptions { TaskId = "busy" }));
        Assert.True(running.Wait(TimeSpan.FromMinutes(2)));
        Approve(One);

        Assert.Equal([One.ToString()], Mends());
        var mend = MendDriver(new Dictionary<string, string> { ["src/a.txt"] = "both\n" });
        await mend.StartAsync(Direct, new TaskOptions { TaskId = "m1", Mend = One.ToString() }).WaitAsync(TimeSpan.FromMinutes(2));

        Assert.DoesNotContain(new EventStore(Path.Combine(_repo.TasksDirectory, "m1", "events.jsonl")).ReadFrom(0).Events, e => e is StartQueued);
        release.Set();
        await other;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_server_started_again_in_the_middle_of_a_mend_neither_mends_nor_lands_twice(bool claimed)
    {
        await Show(One, "src/a.txt");
        MoveMain("src/a.txt");
        Approve(One);
        Assert.Equal([One.ToString()], Mends());
        var both = new Dictionary<string, string> { ["src/a.txt"] = "both\n" };
        var cut = MendDriver(both);
        cut.Probe = (point, _, _) => point == DriverPoint.AfterStepStarted;
        await Assert.ThrowsAsync<DriverInterruptedException>(
            () => cut.StartAsync(Direct, new TaskOptions { TaskId = "m1", Mend = One.ToString() }));

        var restarted = Scheduler();
        if (claimed)
            restarted.Claim(_ => false);
        Assert.DoesNotContain(restarted.Next(Noon), step => step.Mend);
        await MendDriver(both).ResumeAsync("m1");
        for (var look = 0; look < 4; look++)
        {
            Assert.DoesNotContain(restarted.Next(Noon), step => step.Mend);
            await restarted.CheckAsync(One);
        }

        Assert.Single(new PlanLog(_repo.Root, One).Read().OfType<BranchConflicted>());
        Assert.Single(new PlanLog(_repo.Root, One).Read().OfType<LandingMerged>());
    }

    [Fact]
    public async Task An_approval_given_from_a_command_takes_its_place_for_the_running_server()
    {
        await Show(One, "src/a.txt");
        Occupy();

        // The first id is no process of this test's: it stands for the server's.
        TestEngine.Of<PlanLandings>(_repo.Source, TimeProvider.System)
            .Approve(Source, One, TestEngine.Counting(_repo.Root, _repo.Source, TimeProvider.System), _data.Path, server: (int.MaxValue, null));

        var place = Queues.Read(Source).SelectMany(q => q.Places).Single(p => p.Holder == One.ToString());
        Assert.Equal(int.MaxValue, place.ProcessId);
    }

    [Fact]
    public async Task A_landing_whose_plans_branch_is_checked_out_holds_nobody_up()
    {
        await Show(Two, "src/b.txt");
        await Show(One, "src/a.txt");
        _repo.CheckOutBranch(Plan(One).Branch!);

        Assert.NotNull(Approve(One).Held);
        Approve(Two);
        await Look(Two);

        Assert.Single(Plan(Two).Landed);
    }

    [Fact]
    public async Task A_landing_whose_plans_branch_was_checked_out_merges_as_soon_as_it_is_let_go()
    {
        await Show(One, "src/a.txt");
        var main = _repo.CheckedOutBranch()!;
        _repo.CheckOutBranch(Plan(One).Branch!);
        Assert.NotNull(Approve(One).Held);
        _scheduler.Next(Noon);

        _repo.CheckOutBranch(main);
        _scheduler.Next(Noon);

        Assert.Single(Plan(One).Landed);
    }

    [Fact]
    public async Task A_reached_gate_whose_plans_branch_was_checked_out_is_shown_as_soon_as_it_is_let_go()
    {
        var document = $"docs/salon/plans/{One}-a-plan.md";
        _repo.Write(document, Text);
        _repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        await _repo.DriverWithChecks(new FakeProvider(Script(Writes("src/a.txt", "the plan's\n"))))
            .StartAsync(Direct, new TaskOptions { TaskId = "t1", Steps = [$"{One}a"] });
        MoveMain("notes.txt");
        var main = _repo.CheckedOutBranch()!;
        _repo.CheckOutBranch(Plan(One).Branch!);
        await Look(One);

        _repo.CheckOutBranch(main);
        await Look(One);

        Assert.NotNull(Plan(One).Landing);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_checked_out_plans_branch_with_a_recorded_conflict_holds_nobody_up(bool approved)
    {
        await Show(Two, "src/b.txt");
        await Reach(One, "src/a.txt");
        var main = _repo.CheckedOutBranch()!;
        // Outside the plan's territory, so that salon mends nothing.
        _repo.CheckOutBranch(Plan(One).Branch!);
        _repo.Write("hand.txt", "the plan's\n");
        _repo.CommitPath("hand.txt", "By hand");
        _repo.CheckOutBranch(main);
        if (approved)
            await Look(One);
        MoveMain("hand.txt");
        if (approved)
            Approve(One);
        await Look(One);
        Assert.NotNull(Plan(One).Conflict);
        MoveMain("more.txt");
        _repo.CheckOutBranch(Plan(One).Branch!);
        _scheduler.Next(Noon);

        Approve(Two);
        await Look(Two);
        Assert.Single(Plan(Two).Landed);

        Occupy();
        _repo.CheckOutBranch(main);
        _scheduler.Next(Noon);

        Assert.Equal(["other", One.ToString()], Holders());
        Assert.Equal(approved, Plan(One).Approving is not null);
    }

    [Fact]
    public async Task A_head_git_cannot_merge_for_gives_up_its_place_though_an_older_conflict_is_recorded()
    {
        await Reach(One, "src/a.txt");
        var main = _repo.CheckedOutBranch()!;
        _repo.CheckOutBranch(Plan(One).Branch!);
        _repo.Write("hand.txt", "the plan's\n");
        _repo.CommitPath("hand.txt", "By hand");
        _repo.CheckOutBranch(main);
        MoveMain("hand.txt");
        await Look(One);
        Assert.NotNull(Plan(One).Conflict);
        // The merge is now clean, and git fails to make it.
        _repo.Write("hand.txt", "the plan's\n");
        _repo.CommitPath("hand.txt", "The same as the plan's");
        var tip = Source.ResolveBranch(Plan(One).Branch!);
        var failing = TestEngine.PlanScheduler(_repo.Root, new HeldAnswerTests.Watching(
            _repo.Source, (asked, given, call) => asked == "MergeCommits" && Equals(given[0], tip) ? null : call()), _checks, dataFolder: _data.Path);

        failing.Next(Noon);
        failing.Next(Noon);

        Assert.Empty(Holders());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_dropped_mend_does_not_hold_a_gate_back_once_the_repositorys_branch_has_moved(bool conflictsAgain)
    {
        await Reach(One, "src/a.txt");
        MoveMain("src/a.txt");
        Assert.Equal([One.ToString()], Mends());
        var cut = MendDriver(Failing.Files!);
        cut.Probe = (point, _, _) => point == DriverPoint.AfterStepStarted;
        await Assert.ThrowsAsync<DriverInterruptedException>(
            () => cut.StartAsync(Reviewed, new TaskOptions { TaskId = "m1", Mend = One.ToString() }));
        await MendDriver(Failing.Files!).GiveUpAsync("m1");
        Assert.True(Plan(One).Tasks.Single(task => task.Mend is not null).Dropped);

        if (conflictsAgain)
        {
            MoveMain("notes.txt");

            Assert.Equal([One.ToString()], Mends());
            return;
        }

        _repo.Write("src/a.txt", "the plan's\n");
        _repo.CommitPath("src/a.txt", "The same as the plan's");
        await Look(One);

        Assert.NotNull(Plan(One).Landing);
    }

    [Fact]
    public async Task A_conflict_that_is_back_after_its_mend_merged_holds_nobody_up()
    {
        await Show(Two, "src/b.txt");
        await Reach(One, "src/a.txt");
        MoveMain("src/a.txt");
        Assert.Equal([One.ToString()], Mends());
        var (branch, main) = (Plan(One).Branch!, _repo.CheckedOutBranch()!);
        var (tip, from) = (Source.ResolveBranch(branch), Source.ResolveBranch(main));
        await Mend(One, "m1", "src/a.txt");
        _scheduler.Next(Noon);
        Assert.Null(Plan(One).Conflict);
        // Both branches set back by hand, so that the commit that has had its mend conflicts again.
        Source.AdvanceBranch(branch, tip, Source.ResolveBranch(branch));
        Source.AdvanceBranch(main, from, Source.ResolveBranch(main));
        _repo.CheckOutBranch(main);
        _scheduler.Next(Noon);
        _scheduler.Next(Noon);
        Assert.Equal(from, Plan(One).Conflict?.From);

        Approve(Two);
        await Look(Two);

        Assert.Single(Plan(Two).Landed);
    }

    [Fact]
    public async Task A_shown_gate_whose_plans_branch_was_set_back_holds_nobody_up()
    {
        await Show(Two, "src/b.txt");
        await Reach(One, "src/a.txt");
        MoveMain("notes.txt");
        var branch = Plan(One).Branch!;
        var before = Source.ResolveBranch(branch);
        await Look(One);
        Assert.NotNull(Plan(One).Landing);
        // Back past the taking in that the gate was shown on.
        Source.AdvanceBranch(branch, before, Source.ResolveBranch(branch));
        _scheduler.Next(Noon);

        Approve(Two);
        await Look(Two);

        Assert.Single(Plan(Two).Landed);
    }

    [Fact]
    public async Task A_gate_a_proposed_change_alters_holds_nobody_up_until_the_change_is_decided()
    {
        await Show(Two, "src/b.txt");
        await Show(One, "src/a.txt");
        var log = new PlanLog(_repo.Root, One);
        log.Append(TimeProvider.System, _ => new ChangeProposed { Change = 1, Lines = "- [ ] [[e]] {after a} Four.", Touches = ["b"] });
        _scheduler.Next(Noon);

        Approve(Two);
        await Look(Two);
        Assert.Single(Plan(Two).Landed);

        Occupy();
        log.Append(TimeProvider.System, _ => new ChangeRejected { Change = 1 });
        _scheduler.Next(Noon);

        Assert.Equal(["other", One.ToString()], Holders());
    }

    [Fact]
    public async Task Checks_held_for_a_paused_task_hold_nobody_up_until_it_is_resumed()
    {
        await Show(Two, "src/b.txt");
        await Reach(One, "src/a.txt");
        var tip = Source.ResolveBranch(Plan(One).Branch!);
        new PlanLog(_repo.Root, One).Append(TimeProvider.System, _ => new ChecksHeld { Commit = tip, TaskId = "t1" });
        _pausedTasks.Add("t1");
        _scheduler.Next(Noon);

        Approve(Two);
        await Look(Two);
        Assert.Single(Plan(Two).Landed);

        Occupy();
        _pausedTasks.Remove("t1");
        _scheduler.Next(Noon);

        Assert.Equal(["other", One.ToString()], Holders());
    }

    /// <summary>Asks for the checks a plan is owed where none of them can be started.</summary>
    private async Task FailToStartChecks(Address plan)
    {
        _scheduler.Commands = new TableCommandRunner();
        // A reason, so that no check that merely failed passes for one that could not be started.
        Assert.NotNull(await _scheduler.CheckAsync(plan));
        _scheduler.Commands = _checks;
    }

    // The scheduler stamps a failure to run checks with the system's clock.
    private static DateTimeOffset Later() => DateTimeOffset.UtcNow + PlanScheduler.Patience;

    [Fact]
    public async Task A_head_whose_checks_cannot_start_holds_nobody_up_and_lands_once_they_can_with_no_second_gate()
    {
        await Show(One, "src/a.txt");
        await Show(Two, "src/b.txt");
        MoveMain("notes.txt");
        Approve(One);
        Assert.True(Approve(Two).Queued);
        _scheduler.Next(Noon);
        await FailToStartChecks(One);

        await Look(Two);
        Assert.Single(Plan(Two).Landed);
        Assert.NotNull(Plan(One).Approving);

        Occupy();
        var later = Later();
        _scheduler.Next(later);
        Assert.Equal(["other", One.ToString()], Holders());
        Free();
        for (var look = 0; look < 4; look++)
        {
            _scheduler.Next(later);
            await _scheduler.CheckAsync(One);
        }

        Assert.Single(Plan(One).Landed);
        Assert.Single(new PlanLog(_repo.Root, One).Read().OfType<LandingApproved>());
    }

    [Fact]
    public async Task A_reached_gate_whose_landing_checks_cannot_start_holds_nobody_up_until_they_are_tried_again()
    {
        await Show(Two, "src/b.txt");
        await Reach(One, "src/a.txt");
        // A commit by hand, so that the landing has checks of its own to run and none are owed for a taking in.
        var main = _repo.CheckedOutBranch()!;
        _repo.CheckOutBranch(Plan(One).Branch!);
        _repo.Write("src/hand.txt", "by hand\n");
        _repo.CommitPath("src/hand.txt", "By hand");
        _repo.CheckOutBranch(main);
        _scheduler.Next(Noon);
        Assert.Null(Plan(One).Owed);
        await FailToStartChecks(One);

        Approve(Two);
        await Look(Two);
        Assert.Single(Plan(Two).Landed);

        Occupy();
        _scheduler.Next(Later());

        Assert.Equal(["other", One.ToString()], Holders());
    }

    [Fact]
    public async Task A_mend_at_work_keeps_the_place_though_checks_cannot_start()
    {
        await Show(One, "src/a.txt");
        MoveMain("notes.txt");
        Approve(One);
        _scheduler.Next(Noon);
        MoveMain("src/a.txt");
        Assert.Equal([One.ToString()], Mends());
        var cut = MendDriver(Passing.Files!);
        cut.Probe = (point, _, _) => point == DriverPoint.AfterStepStarted;
        await Assert.ThrowsAsync<DriverInterruptedException>(
            () => cut.StartAsync(Direct, new TaskOptions { TaskId = "m1", Mend = One.ToString() }));
        await FailToStartChecks(One);

        _scheduler.Next(Noon);

        Assert.Equal([One.ToString()], Holders());
    }

    [Fact]
    public async Task An_old_failure_to_start_checks_does_not_keep_a_checked_landing_from_merging()
    {
        await Show(One, "src/a.txt");
        MoveMain("notes.txt");
        Approve(One);
        _scheduler.Next(Noon);
        await FailToStartChecks(One);
        // Another scheduler runs the checks, so this one still holds its failure.
        var other = Scheduler();
        for (var look = 0; look < 2; look++)
        {
            other.Next(Noon);
            Assert.Null(await other.CheckAsync(One));
        }

        Assert.Empty(Plan(One).Landed);
        _scheduler.Next(Noon);

        Assert.Single(Plan(One).Landed);
    }

    [Fact]
    public async Task A_mend_whose_merge_is_held_gives_up_the_head_and_keeps_the_approval()
    {
        await Show(One, "src/a.txt");
        await Show(Two, "src/b.txt");
        MoveMain("src/a.txt");
        Approve(One);
        Assert.Equal([One.ToString()], Mends());
        Approve(Two);
        _repo.CheckOutBranch(Plan(One).Branch!);

        var mend = await Mend(One, "m1", "src/a.txt");
        Assert.False(mend.Merge?.Done);
        await Look(Two);

        Assert.Single(Plan(Two).Landed);
        Assert.NotNull(Plan(One).Approving);
        Assert.DoesNotContain(One.ToString(), Holders());
    }

    [Fact]
    public async Task A_mend_stopped_at_its_budget_goes_directly_behind_the_head_when_it_goes_on()
    {
        await Show(One, "src/a.txt");
        await Show(Two, "src/b.txt");
        MoveMain("src/a.txt");
        Approve(One);
        Assert.Equal([One.ToString()], Mends());
        var both = new Dictionary<string, string> { ["src/a.txt"] = "both\n" };
        var stopped = await MendDriver(both, tokens: 2000).StartAsync(Reviewed, new TaskOptions { TaskId = "m1", Mend = One.ToString() });
        Assert.Equal(TaskOutcome.BudgetExceeded, stopped.Outcome);
        _scheduler.Next(Noon);
        Assert.Empty(Holders());

        // Another has the head, and an approved landing waits behind it.
        Occupy();
        Assert.True(Approve(Two).Queued);
        Assert.Equal(0, TestEngine.PlanCheck(_repo.Root, TextWriter.Null, _repo.Source)
            .Budget(One.ToString(), "100000", TestEngine.Counting(_repo.Root, _repo.Source)));
        var resumed = Task.Run(() => MendDriver(both).ResumeAsync("m1"));
        for (var wait = 0; wait < 3000 && Holders().Length < 3; wait++)
            await Task.Delay(10);

        _scheduler.Next(Noon);
        Assert.Equal(["other", One.ToString(), Two.ToString()], Holders());
        Free();
        Assert.Equal(TaskOutcome.Approved, (await resumed.WaitAsync(TimeSpan.FromMinutes(2))).Outcome);
    }

    [Fact]
    public async Task A_landing_whose_mend_has_merged_waits_as_any_approved_landing_does()
    {
        await Show(One, "src/a.txt");
        await Show(Two, "src/b.txt");
        MoveMain("src/a.txt");
        Approve(One);
        Assert.Equal([One.ToString()], Mends());
        await Mend(One, "m1", "src/a.txt");
        Queues.Leave(Source, _repo.CheckedOutBranch()!, One.ToString());
        Occupy();
        Approve(Two);

        _scheduler.Next(Noon);

        Assert.Equal(["other", Two.ToString(), One.ToString()], Holders());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_commit_by_hand_during_an_approved_mend_withdraws_the_approval(bool looked)
    {
        await Show(One, "src/a.txt");
        MoveMain("src/a.txt");
        Approve(One);
        Assert.Equal([One.ToString()], Mends());
        var both = new Dictionary<string, string> { ["src/a.txt"] = "both\n" };
        var cut = MendDriver(both);
        cut.Probe = (point, _, _) => point == DriverPoint.AfterStepStarted;
        await Assert.ThrowsAsync<DriverInterruptedException>(
            () => cut.StartAsync(Direct, new TaskOptions { TaskId = "m1", Mend = One.ToString() }));
        var main = _repo.CheckedOutBranch()!;
        _repo.CheckOutBranch(Plan(One).Branch!);
        _repo.Write("src/hand.txt", "by hand\n");
        _repo.CommitPath("src/hand.txt", "By hand");
        _repo.CheckOutBranch(main);

        // Seen by the server's look, or else as the mend is merged.
        if (looked)
            _scheduler.Next(Noon);
        else
            await MendDriver(both).ResumeAsync("m1");

        Assert.Null(Plan(One).Approving);
        Assert.Equal("The plan's branch was changed by hand after the approval.", Assert.Single(new PlanLog(_repo.Root, One).Read().OfType<LandingWithdrawn>()).Why);
    }

    [Fact]
    public async Task An_approved_landing_a_fork_holds_is_not_merged_when_its_turn_comes()
    {
        await Show(One, "src/a.txt");
        Occupy();
        Approve(One);
        Free();
        var restarted = Scheduler();
        restarted.Forks = () => new ForkLook(address => address == One.ToString() ? null : [], () => true);

        restarted.Next(Noon);
        restarted.Next(Noon);

        Assert.Empty(Plan(One).Landed);
        Assert.Empty(Holders());
    }

    [Fact]
    public async Task A_landing_whose_merge_the_checkout_refuses_for_no_file_gives_up_its_place()
    {
        await Show(One, "src/a.txt");
        _repo.MarkUnderWay("a merge");

        Assert.NotNull(Approve(One).Held);

        Assert.Empty(Holders());
    }

    [Fact]
    public async Task A_landing_refused_for_uncommitted_files_holds_nobody_up()
    {
        // Two first, so that One's gate is shown on what the repository's branch still holds.
        await Show(Two, "src/b.txt");
        await Show(One, "src/a.txt");
        _repo.Write("src/a.txt", "not committed\n");

        Assert.NotNull(Approve(One).Held);
        Approve(Two);
        await Look(Two);

        Assert.Single(Plan(Two).Landed);
    }

    [Fact]
    public async Task An_approved_landing_that_needs_nothing_more_merges_under_a_pause()
    {
        await Show(One, "src/a.txt");
        Occupy();
        Approve(One);
        _paused.Add(One);
        Free();

        _scheduler.Next(Noon);

        Assert.Single(Plan(One).Landed);
    }

    [Fact]
    public async Task A_paused_landing_that_needs_a_mend_gives_up_the_head_and_keeps_its_approval()
    {
        await Show(One, "src/a.txt");
        await Show(Two, "src/b.txt");
        MoveMain("src/a.txt");
        Approve(One);
        Assert.Equal([One.ToString()], Mends());
        _paused.Add(One);

        Approve(Two);
        _scheduler.Next(Noon);
        await Look(Two);

        Assert.Single(Plan(Two).Landed);
        Assert.NotNull(Plan(One).Approving);
        Assert.DoesNotContain(One.ToString(), Holders());
    }

    [Fact]
    public async Task A_place_whose_process_is_gone_holds_nobody_up()
    {
        await Show(One, "src/a.txt");
        var root = JsonSerializer.Serialize(Path.GetFullPath(Source.MainRootFolder));
        File.WriteAllText(
            Path.Combine(_data.Path, MergeQueueFile.FileName),
            $$"""{ "places": [ { "repository": {{root}}, "branch": "{{_repo.CheckedOutBranch()}}", "holder": "gone", "processId": {{int.MaxValue}} } ] }""");

        Approve(One);

        Assert.Single(Plan(One).Landed);
    }

    [Fact]
    public async Task A_commit_by_hand_under_the_head_is_taken_in_and_the_landing_still_merges_without_a_second_gate()
    {
        await Show(One, "src/a.txt");
        MoveMain("notes.txt");
        Approve(One);
        _scheduler.Next(Noon);
        MoveMain("more.txt");

        await Look(One);

        Assert.Single(Plan(One).Landed);
        Assert.Single(new PlanLog(_repo.Root, One).Read().OfType<LandingApproved>());
    }

    [Fact]
    public async Task A_head_whose_checks_another_run_is_still_making_keeps_its_place()
    {
        await Show(One, "src/a.txt");
        MoveMain("notes.txt");
        Approve(One);
        _scheduler.Next(Noon);
        var ran = _checks.Table.CommandLines.Count;
        var held = _checks.Table.Holds("echo ok");
        var running = _scheduler.CheckAsync(One);
        for (var wait = 0; wait < 3000 && _checks.Table.CommandLines.Count == ran; wait++)
            await Task.Delay(10);

        var other = Scheduler();
        other.Next(Noon);
        Assert.Null(await other.CheckAsync(One));

        Assert.Equal([One.ToString()], Holders());
        held.Release();
        await running;
    }

    [Fact]
    public async Task A_server_started_again_after_a_mend_merged_neither_mends_nor_lands_twice()
    {
        await Show(One, "src/a.txt");
        MoveMain("src/a.txt");
        Approve(One);
        Assert.Equal([One.ToString()], Mends());
        await Mend(One, "m1", "src/a.txt");

        var restarted = Scheduler();
        restarted.Claim(_ => false);
        for (var look = 0; look < 4; look++)
        {
            Assert.DoesNotContain(restarted.Next(Noon), step => step.Mend);
            await restarted.CheckAsync(One);
        }

        Assert.Single(new PlanLog(_repo.Root, One).Read().OfType<BranchConflicted>());
        Assert.Single(new PlanLog(_repo.Root, One).Read().OfType<LandingMerged>());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_landing_whose_taking_in_brought_only_paths_its_checks_ignore_runs_no_check_and_merges(bool paused)
    {
        // Only here: checks with ignores are all carried to the gate, which then takes no place.
        _repo.Write(SalonConfig.RelativePath, SalonJson.Serialize(DefaultConfig with
        {
            CheckIgnores = DefaultConfig.Checks.Keys.ToDictionary(check => check, _ => (IReadOnlyList<string>)["notes/**"]),
        }));
        _repo.CommitPath(SalonConfig.RelativePath, "Checks with ignores");
        await Show(One, "src/a.txt");
        MoveMain("notes/a.md");
        var ran = _checks.Table.CommandLines.Count;
        Approve(One);
        if (paused)
            _paused.Add(One);

        await Look(One);

        Assert.Single(Plan(One).Landed);
        Assert.Equal(ran, _checks.Table.CommandLines.Count);
    }

    [Fact]
    public void The_places_a_stopped_server_left_keep_their_order_once_claimed()
    {
        var root = JsonSerializer.Serialize(Path.GetFullPath(Source.MainRootFolder));
        var places = new[] { Two, One }.Select(plan =>
            $$"""{ "repository": {{root}}, "branch": "{{_repo.CheckedOutBranch()}}", "holder": "{{plan}}", "processId": {{int.MaxValue}} }""");
        File.WriteAllText(Path.Combine(_data.Path, MergeQueueFile.FileName), $$"""{ "places": [ {{string.Join(", ", places)}} ] }""");

        _scheduler.Claim(_ => false);
        Occupy();

        Assert.Equal([Two.ToString(), One.ToString(), "other"], Holders());
    }

    [Fact]
    public async Task A_look_that_read_a_plans_log_before_its_approval_places_it_among_the_approved()
    {
        Occupy();
        await Reach(Two, "src/b.txt");
        _scheduler.Next(Noon);
        await Reach(One, "src/a.txt");
        _scheduler.Next(Noon);
        Assert.Equal(["other", Two.ToString(), One.ToString()], Holders());

        // Stands for a gate shown and approved elsewhere between the look's reading of the log and its asking for the place.
        _scheduler.Paused = plan =>
        {
            if (plan == One)
                new PlanLog(_repo.Root, One).Append(TimeProvider.System, state => state.Approving is null
                    ? new LandingApproved { Gate = "b", Commit = Source.ResolveBranch(state.Branch!), By = "test" }
                    : null);
            return false;
        };
        _scheduler.Next(Noon);

        Assert.Equal(["other", One.ToString(), Two.ToString()], Holders());
    }

    [Fact]
    public async Task A_gate_approved_during_the_look_that_was_to_give_its_place_up_keeps_it()
    {
        await Reach(One, "src/a.txt");
        // Shown, and its place not yet given up: the next look does that.
        for (var look = 0; look < 3 && Plan(One).Landing is null; look++)
        {
            _scheduler.Next(Noon);
            await _scheduler.CheckAsync(One);
        }

        Assert.NotNull(Plan(One).Landing);
        Occupy();
        // So that the approval does not merge the landing at once.
        MoveMain("notes.txt");
        _scheduler.Paused = _ =>
        {
            if (Plan(One).Approving is null)
                Approve(One);
            return false;
        };

        _scheduler.Next(Noon);

        Assert.Equal([One.ToString(), "other"], Holders());
    }

    [Fact]
    public async Task After_a_restart_the_claimed_places_keep_approved_work_ahead_of_gates()
    {
        await Show(One, "src/a.txt");
        Occupy();
        await Reach(Two, "src/b.txt");
        _scheduler.Next(Noon);
        Approve(One);
        var file = Path.Combine(_data.Path, MergeQueueFile.FileName);
        File.WriteAllText(file, File.ReadAllText(file).Replace($"\"processId\": {Environment.ProcessId}", $"\"processId\": {int.MaxValue}", StringComparison.Ordinal));

        var restarted = Scheduler();
        restarted.Claim(task => task == "other");
        restarted.Next(Noon);
        restarted.Next(Noon);

        Assert.Equal(["other", One.ToString(), Two.ToString()], Holders());
    }

    [Fact]
    public void A_conflict_an_older_log_records_after_an_approval_still_withdraws_it()
    {
        var approved = new PlanState { Approving = new PlanLanding("b", "abc") };
        var conflict = new BranchConflicted { From = "def", Tip = "abc", Paths = ["src/a.txt"] };

        Assert.Null(approved.Apply(conflict).Approving);
        Assert.NotNull(approved.Apply(conflict with { ApprovalStands = true }).Approving);
    }
}
