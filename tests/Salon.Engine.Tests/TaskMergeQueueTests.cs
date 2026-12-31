using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A task of no plan merges only as the head of the queue of the branch its merge goes to; a plan's task asks for no place in it.</summary>
public sealed class TaskMergeQueueTests : IDisposable
{
    private static Workflow Reviewed => Templates.Load("reviewed");

    /// <summary>A place held by this live process, which stands for a task ahead.</summary>
    private const string Other = "other";

    private readonly SimulatedTestRepo _repo = new(DefaultConfig with { Running = 1 });
    private readonly TempFolder _data = new();
    private readonly InMemoryPauses _pauses = new();

    public TaskMergeQueueTests()
    {
        _repo.ConfigureUserName("test");
        _repo.Write(".gitignore", "docs/salon/tasks/*/events.jsonl\ndocs/salon/tasks/*/task.json\ndocs/salon/tasks/*/task.lock\ndocs/salon/tasks/*/replies.lock\ndocs/salon/tasks/*/workflow.json\ndocs/salon/boards/\n");
        _repo.Commit("ignore run state");
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    [Theory]
    [InlineData(SalonConfig.Squash)]
    [InlineData(SalonConfig.Merge)]
    public async Task The_second_task_looks_for_its_conflict_once_the_first_has_mended_and_merged(string landAs)
    {
        _repo.WriteConfig(DefaultConfig with { LandAs = landAs });
        _repo.Commit($"land by {landAs}");
        await AtGate("first", "pass, the first way\n");
        await AtGate("second", "pass, the second way\n");
        CommitOnMain("pass, their way\n");
        using var release = new ManualResetEventSlim();
        using var mending = new ManualResetEventSlim();
        var head = Driver(Writes("src/ok.txt", "pass, the first way and theirs\n"));
        head.Probe = (point, _, _) =>
        {
            if (point == DriverPoint.AfterStepStarted)
            {
                mending.Set();
                release.Wait(TimeSpan.FromMinutes(2));
            }

            return false;
        };
        var first = Task.Run(() => head.DecideAsync("first", approve: true));
        Assert.True(mending.Wait(TimeSpan.FromMinutes(2)));

        var second = Task.Run(() => Driver(Writes("src/ok.txt", "pass, all three ways\n")).DecideAsync("second", approve: true));
        await Until(() => Seen("second").OfType<MergeQueued>().Any());
        Assert.DoesNotContain(Seen("second"), e => e is ConflictBegun);

        release.Set();
        Assert.True((await first).Merge is { Done: true });
        Assert.True((await second).Merge is { Done: true });

        Assert.Equal("pass, all three ways", _repo.Show("main", "src/ok.txt"));
        // Nothing is recorded of the queue where nothing contends.
        Assert.DoesNotContain(Seen("first"), e => e is MergeQueued or MergeTurnCame);
        // Each was mended once, and neither was approved again.
        foreach (var task in (string[])["first", "second"])
        {
            Assert.Single(Seen(task).OfType<ConflictBegun>());
            Assert.Single(Seen(task).OfType<GateOpened>());
        }

        Assert.Empty(Holders());
    }

    [Fact]
    public async Task A_commit_by_hand_under_the_heads_mend_is_mended_again_and_the_task_still_merges()
    {
        await AtGate("t", "pass\n");
        CommitOnMain("pass, their way\n");
        var cut = Driver(Writes("src/ok.txt", "pass, both ways\n"));
        cut.Probe = (point, _, _) => point == DriverPoint.AfterStepStarted;
        await Assert.ThrowsAsync<DriverInterruptedException>(() => cut.DecideAsync("t", approve: true));
        // The simulation cannot commit while a drive holds the task, so the commit lands between two drives of one mend.
        CommitOnMain("pass, one more way\n");

        var result = await Driver(Writes("src/ok.txt", "pass, both ways\n"), Writes("src/ok.txt", "pass, all ways\n")).ResumeAsync("t");

        Assert.True(result.Merge is { Done: true });
        Assert.Equal(2, Seen("t").OfType<ConflictBegun>().Count());
        Assert.Single(Seen("t").OfType<GateOpened>());
        Assert.Empty(Holders());
    }

    [Fact]
    public async Task A_mend_cut_off_goes_on_only_at_the_head_and_then_waits_for_no_running_limit()
    {
        await AtGate("t", "pass\n");
        CommitOnMain("pass, their way\n");
        var cut = Driver(Writes("src/ok.txt", "pass, both ways\n"));
        cut.Probe = (point, _, _) => point == DriverPoint.AfterStepStarted;
        await Assert.ThrowsAsync<DriverInterruptedException>(() => cut.DecideAsync("t", approve: true));
        // A drive that ends by an exception gives its place up too.
        Assert.Empty(Holders());
        var steps = Seen("t").OfType<StepStarted>().Count();

        Occupy();
        var resumed = Task.Run(() => Driver(Writes("src/ok.txt", "pass, both ways\n")).ResumeAsync("t"));
        await Until(() => Seen("t").OfType<MergeQueued>().Any());
        Assert.Equal(steps, Seen("t").OfType<StepStarted>().Count());

        // The one task that may run is another: the waiting one counted for nothing, and the head's mend asks for no turn.
        using var release = new ManualResetEventSlim();
        using var running = new ManualResetEventSlim();
        var busy = Driver(Passing);
        busy.Probe = (point, _, _) =>
        {
            if (point == DriverPoint.AfterStepStarted)
            {
                running.Set();
                release.Wait(TimeSpan.FromMinutes(2));
            }

            return false;
        };
        var other = Task.Run(() => busy.StartAsync(Reviewed, new TaskOptions { TaskId = "busy" }));
        Assert.True(running.Wait(TimeSpan.FromMinutes(2)));
        Free();

        Assert.True((await resumed).Merge is { Done: true });
        Assert.DoesNotContain(Seen("t"), e => e is StartQueued);
        release.Set();
        await other;
    }

    [Fact]
    public async Task A_task_cut_off_after_it_finished_merges_only_at_the_head()
    {
        await AtGate("t", "pass\n");
        using var cut = new CancellationTokenSource();
        var driver = Driver();
        driver.MergeQueues = new CancellingAtJoin(Queues(), cut);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => driver.DecideAsync("t", approve: true, cancellationToken: cut.Token));
        Assert.Contains(Seen("t"), e => e is TaskFinished);
        Assert.DoesNotContain(Seen("t"), e => e is OutcomeRecorded);

        Occupy();
        var resumed = Task.Run(() => Driver().ResumeAsync("t"));
        await Until(() => Seen("t").OfType<MergeQueued>().Any());
        Assert.DoesNotContain(Seen("t"), e => e is Merged);
        Free();

        Assert.True((await resumed).Merge is { Done: true });
        Assert.Empty(Holders());
    }

    [Fact]
    public async Task A_task_cut_off_while_it_waits_waits_again_when_resumed()
    {
        await AtGate("t", "pass\n");
        Occupy();
        using var cut = new CancellationTokenSource();
        var cutOff = Task.Run(() => Driver().DecideAsync("t", approve: true, cancellationToken: cut.Token));
        await Until(() => Seen("t").OfType<MergeQueued>().Any());
        await cut.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cutOff);
        Assert.Equal([Other], Holders());

        var resumed = Task.Run(() => Driver().ResumeAsync("t"));
        await Until(() => Holders().Contains("t"));
        Assert.DoesNotContain(Seen("t"), e => e is TaskFinished or Merged);
        Free();

        Assert.True((await resumed).Merge is { Done: true });
    }

    [Fact]
    public async Task A_pause_does_not_end_the_wait_and_resume_lifts_it_while_the_task_waits_on()
    {
        await AtGate("t", "pass\n");
        Occupy();
        var waiting = Task.Run(() => Driver().DecideAsync("t", approve: true));
        await Until(() => Seen("t").OfType<MergeQueued>().Any());
        _pauses.Pause(Repository, PauseNode.Task("t"));

        var resumed = await Driver().ResumeAsync("t", liftPause: true);

        Assert.NotNull(resumed.KeptFor);
        Assert.False(_pauses.Look(Repository, PauseSubject.Task("t", null, null)).Held);
        await Assert.ThrowsAsync<SalonSetupException>(() => Driver().ResumeAsync("t", liftPause: true));

        _pauses.Pause(Repository, PauseNode.Task("t"));
        Free();
        Assert.True((await waiting).Merge is { Done: true });
    }

    [Fact]
    public async Task A_paused_task_that_conflicts_at_the_head_records_the_conflict_stops_and_gives_up_its_place()
    {
        await AtGate("t", "pass\n");
        CommitOnMain("pass, their way\n");
        Occupy();
        var waiting = Task.Run(() => Driver().DecideAsync("t", approve: true));
        await Until(() => Seen("t").OfType<MergeQueued>().Any());
        var steps = Seen("t").OfType<StepStarted>().Count();
        _pauses.Pause(Repository, PauseNode.Task("t"));
        Free();

        Assert.Equal(TaskOutcome.Paused, (await waiting).Outcome);
        Assert.Contains(Seen("t"), e => e is ConflictBegun);
        Assert.Equal(steps, Seen("t").OfType<StepStarted>().Count());
        Assert.Empty(Holders());
    }

    [Fact]
    public async Task A_queue_that_cannot_be_read_merges_nothing_until_it_can()
    {
        await AtGate("t", "pass\n");
        Task<TaskResult> waiting;
        using (new FileStream(Path.Combine(_data.Path, MergeQueueFile.LockFileName), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
        {
            waiting = Task.Run(() => Driver().DecideAsync("t", approve: true));
            await Until(() => Seen("t").OfType<MergeQueued>().Any());
            Assert.DoesNotContain(Seen("t"), e => e is TaskFinished or Merged);
        }

        Assert.True((await waiting).Merge is { Done: true });
    }

    [Fact]
    public async Task A_merge_that_is_held_gives_up_its_place_and_salon_merge_takes_one_again()
    {
        await AtGate("t", "pass\n");
        _repo.Write("src/ok.txt", "my work in progress\n");
        var held = await Driver().DecideAsync("t", approve: true);
        Assert.False(held.Merge is { Done: true });
        Assert.Empty(Holders());

        File.Delete(Path.Combine(_repo.Root, "src", "ok.txt"));
        Occupy();
        var merging = Task.Run(() => Driver().MergeAsync("t"));
        await Until(() => Seen("t").OfType<MergeQueued>().Any());
        Assert.DoesNotContain(Seen("t"), e => e is Merged);
        Free();

        Assert.True((await merging).Merge is { Done: true });
        Assert.Empty(Holders());
    }

    [Fact]
    public async Task A_mend_that_escalates_gives_up_its_place()
    {
        await AtGate("t", "pass\n");
        CommitOnMain("pass, their way\n");

        var result = await Driver(Failing, Failing, Failing, Failing, Failing).DecideAsync("t", approve: true);

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Empty(Holders());
    }

    [Theory]
    [InlineData("question")]
    [InlineData("budget")]
    [InlineData("provider limit")]
    [InlineData("gate")]
    [InlineData("declined")]
    public async Task A_mend_that_stops_gives_up_its_place_and_goes_on_only_at_the_head(string stop)
    {
        // A gate before the last one is asked again in a mend.
        var gated = stop is "gate" or "declined";
        Step[] early = gated ? [Reviewed.Steps[^1] with { Id = "early" }] : [];
        // Only the author of this workflow may ask a question.
        var workflow = Reviewed with { Id = stop == "question" ? Plans.Workflow : Reviewed.Id, Steps = [Reviewed.Steps[0], .. early, .. Reviewed.Steps.Skip(1)] };
        await Driver(Writes("src/ok.txt", "pass\n")).StartAsync(workflow, new TaskOptions { TaskId = "t", Budget = 100_000 });
        if (gated)
        {
            await Driver().DecideAsync("t", approve: true);
        }

        CommitOnMain("pass, their way\n");
        var mend = Writes("src/ok.txt", "pass, both ways\n");

        var stopped = await Driver(stop switch
        {
            "question" => mend with { ToolCalls = [new FakeToolCall { Tool = Questions.Ask, Select = ["Who reads it?", "", "Step b"] }] },
            "budget" => mend with { InputTokens = 1_000_000 },
            "provider limit" => mend with { Limit = new FakeLimit() },
            _ => mend,
        }).DecideAsync("t", approve: true);
        if (stop == "declined")
        {
            stopped = await Driver().GiveUpAsync("t");
        }

        Assert.Single(Seen("t").OfType<ConflictBegun>());
        Assert.DoesNotContain(Seen("t"), e => e is Merged);
        Assert.Empty(Holders());
        switch (stop)
        {
            case "declined":
                Assert.Contains(Seen("t"), e => e is GivenUp);
                return;
            case "gate":
                // The person is asked anew, so the task takes its place again only as it finishes.
                Assert.Equal(TaskOutcome.AwaitingGate, stopped.Outcome);
                return;
            case "question":
                Assert.True(TaskState.Fold(Seen("t")).WaitsOnAnswers);
                break;
            default:
                Assert.Equal(stop == "budget" ? TaskOutcome.BudgetExceeded : TaskOutcome.ProviderLimit, stopped.Outcome);
                break;
        }

        var steps = Seen("t").OfType<StepStarted>().Count();

        Occupy();
        var goingOn = Task.Run(() => stop switch
        {
            "question" => Driver(mend).AnswerAsync("t", Seen("t").OfType<QuestionAsked>().Single().Seq, "The team."),
            "budget" => Driver(mend).RaiseBudgetAsync("t", 100_000_000),
            _ => Driver(mend).ResumeAsync("t"),
        });
        await Until(() => Seen("t").OfType<MergeQueued>().Any());
        Assert.Equal(steps, Seen("t").OfType<StepStarted>().Count());
        Free();

        Assert.True((await goingOn).Merge is { Done: true });
        Assert.Empty(Holders());
    }

    [Fact]
    public async Task A_waiting_task_is_not_let_through_while_the_repository_has_a_merge_under_way()
    {
        await AtGate("t", "pass\n");
        Occupy();
        var waiting = Task.Run(() => Driver().DecideAsync("t", approve: true));
        await Until(() => Seen("t").OfType<MergeQueued>().Any());

        // As the head's own merge leaves the repository for a moment.
        _repo.MarkUnderWay("a merge");
        await Task.Delay(200);
        Assert.DoesNotContain(Seen("t"), e => e is TaskFinished);
        _repo.MarkUnderWay(null!);
        Free();

        Assert.True((await waiting).Merge is { Done: true });
    }

    [Fact]
    public async Task A_task_that_first_looks_while_the_heads_merge_is_under_way_queues()
    {
        await AtGate("t", "pass\n");
        Occupy();
        _repo.MarkUnderWay("a merge");

        var waiting = Task.Run(() => Driver().DecideAsync("t", approve: true));
        await Until(() => Seen("t").OfType<MergeQueued>().Any());
        Assert.DoesNotContain(Seen("t"), e => e is TaskFinished);
        _repo.MarkUnderWay(null!);
        Free();

        Assert.True((await waiting).Merge is { Done: true });
    }

    [Fact]
    public async Task A_resume_that_stops_before_the_merge_gives_up_the_place_claimed_for_it()
    {
        await AtGate("t", "pass\n");
        // As a server leaves it that claims its repository's places before it resumes them.
        Queues().Join(Repository, "main", "t", gate: null);
        _pauses.Pause(Repository, PauseNode.Task("t"));

        await Assert.ThrowsAsync<SalonSetupException>(() => Driver().ResumeAsync("t"));

        Assert.Empty(Holders());
    }

    [Fact]
    public async Task A_task_of_a_plan_does_not_wait_for_the_repositorys_queue()
    {
        var plan = new Address("TST", "PL", 1);
        var document = $"docs/salon/plans/{plan}-a-plan.md";
        _repo.Write(document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, plan, 1000, ["src/**", "tests/**"], TimeProvider.System);
        Occupy();
        // A plan's task asks no one at its own gate, and merges as its review passes.
        var result = await Driver(Writes("src/ok.txt", "pass\n"))
            .StartAsync(Reviewed, new TaskOptions { TaskId = "t", Steps = [$"{plan}a"] }).WaitAsync(TimeSpan.FromMinutes(2));

        Assert.True(result.Merge is { Done: true });
        Assert.Equal(new PlanLog(_repo.Root, plan).State().Branch, result.Merge!.Into);
        Assert.DoesNotContain(Seen("t"), e => e is MergeQueued);
        Assert.Equal([Other], Holders());
    }

    private IRepository Repository => SourceRepositories.OpenOrThrow(_repo.Source, _repo.Root);

    private MergeQueueFile Queues() => new(_data.Path, TimeSpan.FromMilliseconds(200));

    private void Occupy() => Assert.True(Queues().Join(Repository, "main", Other, gate: null).Head);

    private void Free() => Queues().Leave(Repository, "main", Other);

    private IReadOnlyList<string> Holders() => [.. Queues().Read(Repository).SelectMany(queue => queue.Places).Select(place => place.Holder)];

    private Driver Driver(params FakeAttempt[] authors)
    {
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(authors)));
        driver.MergeQueues = Queues();
        driver.Pauses = _pauses;
        driver.RunningPoll = TimeSpan.FromMilliseconds(20);
        return driver;
    }

    private async Task AtGate(string taskId, string content)
    {
        var result = await Driver(Writes("src/ok.txt", content)).StartAsync(Reviewed, new TaskOptions { TaskId = taskId });
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    private void CommitOnMain(string content)
    {
        _repo.Write("src/ok.txt", content);
        _repo.CommitPath("src/ok.txt", "the other ok.txt");
    }

    /// <summary>The task's events, read without holding its log from its driver.</summary>
    private IReadOnlyList<TaskEvent> Seen(string taskId) =>
        new EventStore(Path.Combine(_repo.TasksDirectory, taskId, "events.jsonl")).ReadFrom(0).Events;

    private static async Task Until(Func<bool> condition)
    {
        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (!condition())
        {
            Assert.True(waited.Elapsed < TimeSpan.FromMinutes(2), "What was waited for did not come.");
            await Task.Delay(20);
        }
    }

    /// <summary>Stops a drive right after it asks for its place: at the head, that is between the task's end and its merge.</summary>
    private sealed class CancellingAtJoin(IMergeQueues queues, CancellationTokenSource cut) : IMergeQueues
    {
        public MergeTurn Join(IRepository repository, string branch, string holder, MergeGate? gate)
        {
            cut.Cancel();
            return queues.Join(repository, branch, holder, gate);
        }

        public void Leave(IRepository repository, string branch, string holder) => queues.Leave(repository, branch, holder);

        public IReadOnlyList<MergeQueue> Read(IRepository repository) => queues.Read(repository);

        public void Name(IRepository repository, Func<MergePlace, bool> which, int processId, DateTimeOffset? startedAt) =>
            queues.Name(repository, which, processId, startedAt);
    }
}
