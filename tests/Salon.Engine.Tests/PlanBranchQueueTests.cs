using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>
/// A task of a plan merges only as the head of the queue of its plan's branch, and nothing is taken into that branch
/// under the head.
/// </summary>
public sealed class PlanBranchQueueTests : IDisposable
{
    private static Workflow Reviewed => Templates.Load("reviewed");
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] Two.\n- [ ] [[c]] Three.\n- [ ] [[d]] {after a, b, c; gate} Land.\n";

    /// <summary>A place held by this live process, which stands for a task ahead.</summary>
    private const string Other = "other";

    private readonly TempFolder _data = new();
    private readonly SimulatedTestRepo _repo = new(DefaultConfig with { Running = 4 });
    private readonly PlanScheduler _scheduler;

    public PlanBranchQueueTests()
    {
        _repo.ConfigureUserName("test");
        _repo.Write(".gitignore", "docs/salon/tasks/*/events.jsonl\ndocs/salon/tasks/*/task.json\ndocs/salon/tasks/*/task.lock\ndocs/salon/tasks/*/replies.lock\ndocs/salon/tasks/*/workflow.json\ndocs/salon/boards/\n");
        _repo.Commit("ignore run state");
        _repo.Write("src/ok.txt", "pass\n");
        _repo.CommitPath("src/ok.txt", "What the test looks for");
        _scheduler = TestEngine.PlanScheduler(_repo.Root, _repo.Source, new SimulatedChecks(), dataFolder: _data.Path);
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    [Fact]
    public async Task Tasks_of_one_plan_that_conflict_each_mend_once_and_only_at_the_head()
    {
        var branch = Approve();
        Occupy(branch);
        using var release = new ManualResetEventSlim();
        using var mending = new ManualResetEventSlim();
        var first = Start(Driver(Writes("src/ok.txt", "pass, the first way\n")), "t1", "a");
        await Until(() => Waits("t1"));
        var held = Driver(Writes("src/ok.txt", "pass, the second way\n"), Writes("src/ok.txt", "pass, both ways\n"));
        HoldAtMend(held, "t2", mending, release);
        var second = Start(held, "t2", "b");
        await Until(() => Waits("t2"));
        Assert.DoesNotContain(Seen("t2"), e => e is ConflictBegun);
        Free(branch);
        Assert.True(mending.Wait(TimeSpan.FromMinutes(2)));

        // A third comes while the second mends.
        var third = Start(Driver(Writes("src/ok.txt", "pass, the third way\n"), Writes("src/ok.txt", "pass, all ways\n")), "t3", "c");
        await Until(() => Waits("t3"));
        Assert.DoesNotContain(Seen("t3"), e => e is ConflictBegun or Merged);
        release.Set();

        foreach (var task in (Task<TaskResult>[])[first, second, third])
        {
            Assert.True((await task).Merge is { Done: true });
        }

        Assert.Equal("pass, all ways", _repo.Show(branch, "src/ok.txt"));
        Assert.Empty(Seen("t1").OfType<ConflictBegun>());
        Assert.Single(Seen("t2").OfType<ConflictBegun>());
        Assert.Single(Seen("t3").OfType<ConflictBegun>());
        Assert.Empty(Holders(branch));
    }

    [Fact]
    public async Task A_task_merges_while_the_plan_branchs_checks_of_the_one_before_it_still_run()
    {
        Approve();
        var checks = new HeldBranchChecks(new SimulatedChecks());
        var driver = Driver(Writes("src/a.txt", "a\n"));
        driver.Commands = checks;
        var first = Start(driver, "t1", "a");
        await checks.Running.WaitAsync(TimeSpan.FromMinutes(2));

        var second = await Start(Driver(Writes("src/b.txt", "b\n")), "t2", "b").WaitAsync(TimeSpan.FromMinutes(2));

        Assert.True(second.Merge is { Done: true });
        Assert.False(first.IsCompleted);
        checks.Release();
        await first;
    }

    [Fact]
    public async Task A_task_that_escalates_at_the_head_does_not_keep_the_next_from_merging()
    {
        var branch = Approve();
        Occupy(branch);
        await CutOffAsItWaits(Driver(Writes("src/ok.txt", "pass, the task's\n")), "t1", "a");
        CommitOnPlanBranch(branch, "src/ok.txt", "pass, by hand\n");
        var first = Task.Run(() => Driver(Failing, Failing, Failing, Failing, Failing).ResumeAsync("t1"));
        await Until(() => Holders(branch).Contains("t1"));
        var second = Start(Driver(Writes("src/b.txt", "b\n")), "t2", "b");
        await Until(() => Waits("t2"));

        Free(branch);

        Assert.Equal(TaskOutcome.Escalated, (await first).Outcome);
        Assert.True((await second).Merge is { Done: true });
        Assert.Empty(Holders(branch));
    }

    [Fact]
    public async Task A_task_whose_merge_is_held_for_a_checked_out_branch_takes_no_place()
    {
        var branch = Approve();
        Occupy(branch);
        _repo.CheckOutBranch(branch);

        var result = await Start(Driver(Writes("src/a.txt", "a\n")), "t1", "a").WaitAsync(TimeSpan.FromMinutes(2));

        Assert.False(result.Merge is { Done: true });
        Assert.DoesNotContain(Seen("t1"), e => e is MergeQueued);
    }

    [Fact]
    public async Task Nothing_is_taken_in_under_a_mending_task_and_only_steps_that_need_no_taking_in_start()
    {
        var branch = Approve();
        Occupy(branch);
        await CutOffAsItWaits(Driver(Writes("src/ok.txt", "pass, the task's\n")), "t1", "a");
        CommitOnPlanBranch(branch, "src/ok.txt", "pass, by hand\n");
        MoveMain("notes.txt");
        Free(branch);
        using var release = new ManualResetEventSlim();
        using var mending = new ManualResetEventSlim();
        var driver = Driver(Writes("src/ok.txt", "pass, both\n"));
        HoldAtMend(driver, "t1", mending, release);
        var task = Task.Run(() => driver.ResumeAsync("t1"));
        Assert.True(mending.Wait(TimeSpan.FromMinutes(2)));
        var tip = Source.ResolveBranch(branch);

        // Long after the branch last took in, every ready step would start only after a taking in.
        Assert.Empty(_scheduler.Next(LongAfter));
        Assert.Equal(tip, Source.ResolveBranch(branch));
        // Soon after, they start on the branch as it stands.
        Assert.Equal([$"{One}b", $"{One}c"], _scheduler.Next(DateTimeOffset.UtcNow).Select(step => step.Step));

        release.Set();
        Assert.True((await task).Merge is { Done: true });
        Assert.Single(Seen("t1").OfType<ConflictBegun>());
        _scheduler.Next(LongAfter);
        Assert.True(TookInNotes(branch));
    }

    [Fact]
    public void A_taking_in_put_off_is_made_at_a_later_look_though_nothing_has_moved()
    {
        var branch = Approve();
        MoveMain("notes.txt");
        Occupy(branch);
        Assert.Empty(_scheduler.Next(LongAfter));
        Assert.Empty(_scheduler.Next(LongAfter));
        Assert.False(TookInNotes(branch));

        Free(branch);
        _scheduler.Next(LongAfter);

        Assert.True(TookInNotes(branch));
    }

    [Fact]
    public void A_head_whose_process_is_dead_puts_no_taking_in_off()
    {
        var branch = Approve();
        MoveMain("notes.txt");
        Occupy(branch);
        // No process has this id.
        Queues().Name(Source, place => place.Holder == Other, int.MaxValue, null);

        _scheduler.Next(LongAfter);

        Assert.True(TookInNotes(branch));
    }

    [Fact]
    public void A_taking_in_is_put_off_while_the_queue_cannot_be_read()
    {
        var branch = Approve();
        MoveMain("notes.txt");
        Occupy(branch);
        Free(branch);

        using (new FileStream(Path.Combine(_data.Path, MergeQueueFile.FileName), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            _scheduler.Next(LongAfter);
            Assert.False(TookInNotes(branch));
        }

        _scheduler.Next(LongAfter);
        Assert.True(TookInNotes(branch));
    }

    [Fact]
    public async Task A_landing_at_its_head_keeps_its_place_and_approval_while_its_mend_waits_to_merge()
    {
        var branch = Approve();
        foreach (var step in (string[])["a", "b", "c"])
        {
            await _repo.DriverWithChecks(new FakeProvider(Script(Writes($"src/{step}.txt", "the plan's\n"))))
                .StartAsync(Direct, new TaskOptions { TaskId = $"t{step}", Steps = [$"{One}{step}"] });
        }

        await Look();
        Assert.NotNull(Plan.Landing);
        MoveMain("src/a.txt");
        PlanLandings.Approve(Source, One, TimeProvider.System, _repo.Source, dataFolder: _data.Path);
        Assert.Single(_scheduler.Next(DateTimeOffset.UtcNow), step => step.Mend);

        Occupy(branch);
        var mend = Task.Run(() => Driver(Writes("src/a.txt", "both\n")).StartAsync(Direct, new TaskOptions { TaskId = "m1", Mend = One.ToString() }));
        await Until(() => Waits("m1"));
        Assert.DoesNotContain(_scheduler.Next(DateTimeOffset.UtcNow), step => step.Mend);

        Assert.NotNull(Plan.Approving);
        Assert.Equal([One.ToString()], Holders(_repo.CheckedOutBranch()!));
        Assert.Equal([Other, "m1"], Holders(branch));
        Free(branch);
        Assert.True((await mend).Merge is { Done: true });
        await Look();
        Assert.Single(Plan.Landed);
    }

    // Past the interval in which a step starts on the plan's branch as it stands.
    private static DateTimeOffset LongAfter => DateTimeOffset.UtcNow.AddDays(2);

    private IRepository Source => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private PlanState Plan => new PlanLog(_repo.Root, One).State();

    /// <summary>Approves the plan, and gives its branch.</summary>
    private string Approve()
    {
        var document = $"docs/salon/plans/{One}-a-plan.md";
        _repo.Write(document, Text);
        _repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        return Plan.Branch!;
    }

    private async Task Look()
    {
        for (var look = 0; look < 4; look++)
        {
            _scheduler.Next(DateTimeOffset.UtcNow);
            await _scheduler.CheckAsync(One);
        }
    }

    private MergeQueueFile Queues() => new(_data.Path, TimeSpan.FromMilliseconds(200));

    private void Occupy(string branch) => Assert.True(Queues().Join(Source, branch, Other, gate: null).Head);

    private void Free(string branch) => Queues().Leave(Source, branch, Other);

    private string[] Holders(string branch) =>
        [.. Queues().Read(Source).Where(queue => queue.Branch == branch).SelectMany(queue => queue.Places).Select(place => place.Holder)];

    private Driver Driver(params FakeAttempt[] authors)
    {
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(authors)));
        driver.MergeQueues = Queues();
        driver.RunningPoll = TimeSpan.FromMilliseconds(20);
        return driver;
    }

    private static Task<TaskResult> Start(Driver driver, string taskId, string step) =>
        Task.Run(() => driver.StartAsync(Reviewed, new TaskOptions { TaskId = taskId, Steps = [$"{One}{step}"] }));

    /// <summary>
    /// Leaves a task that is done with its steps and not merged, its drive cut off as it waited: the simulation checks
    /// no branch out while a drive holds a task.
    /// </summary>
    private async Task CutOffAsItWaits(Driver driver, string taskId, string step)
    {
        using var cut = new CancellationTokenSource();
        var options = new TaskOptions { TaskId = taskId, Steps = [$"{One}{step}"] };
        var drive = Task.Run(() => driver.StartAsync(Reviewed, options, cancellationToken: cut.Token));
        await Until(() => Waits(taskId));
        await cut.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => drive);
    }

    /// <summary>Holds the drive at the first step it starts for its mend.</summary>
    private void HoldAtMend(Driver driver, string taskId, ManualResetEventSlim mending, ManualResetEventSlim release) =>
        driver.Probe = (point, _, _) =>
        {
            if (point == DriverPoint.AfterStepStarted && Seen(taskId).OfType<ConflictBegun>().Any())
            {
                mending.Set();
                release.Wait(TimeSpan.FromMinutes(2));
            }

            return false;
        };

    private void CommitOnPlanBranch(string branch, string path, string content)
    {
        var main = _repo.CheckedOutBranch()!;
        _repo.CheckOutBranch(branch);
        _repo.Write(path, content);
        _repo.CommitPath(path, "By hand");
        _repo.CheckOutBranch(main);
    }

    private void MoveMain(string path)
    {
        _repo.Write(path, "the repository's\n");
        _repo.CommitPath(path, $"Change {path}");
    }

    private bool TookInNotes(string branch) => Source.FileExistsAt(Source.ResolveBranch(branch), "notes.txt");

    /// <summary>The task's events, read without holding its log from its driver.</summary>
    private IReadOnlyList<TaskEvent> Seen(string taskId) =>
        new EventStore(Path.Combine(_repo.TasksDirectory, taskId, "events.jsonl")).ReadFrom(0).Events;

    private bool Waits(string taskId) => Seen(taskId).OfType<MergeQueued>().Any();

    private static async Task Until(Func<bool> condition)
    {
        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (!condition())
        {
            Assert.True(waited.Elapsed < TimeSpan.FromMinutes(2), "What was waited for did not come.");
            await Task.Delay(20);
        }
    }

    /// <summary>Answers the checks, and holds those of a plan's branch until they are let go.</summary>
    private sealed class HeldBranchChecks(ICommandRunner checks) : ICommandRunner
    {
        private readonly TaskCompletionSource _running = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Running => _running.Task;

        public void Release() => _release.TrySetResult();

        public async Task<ToolProcessResult> RunAsync(CommandRequest request, CancellationToken cancellationToken)
        {
            // The copy salon makes of a plan's branch to check it.
            if (Path.GetFileName(request.WorkingDirectory).StartsWith("plan-", StringComparison.Ordinal))
            {
                _running.TrySetResult();
                await _release.Task.WaitAsync(cancellationToken);
            }

            return await checks.RunAsync(request, cancellationToken);
        }
    }
}
