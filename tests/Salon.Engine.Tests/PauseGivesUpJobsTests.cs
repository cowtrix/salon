using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;

using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class PauseGivesUpJobsTests : IDisposable
{
    private static readonly PauseNode Own = PauseNode.Task("t");
    private static readonly TimeSpan Hung = TimeSpan.FromMinutes(1);

    private static readonly SalonConfig Config = DefaultConfig with
    {
        Tools = new ToolsConfig { Test = new ToolCommand { Command = "tool-test", Claims = ToolQueueTests.Small } },
    };

    private readonly SimulatedTestRepo _repo = new(Config);
    private readonly InMemoryPauses _pauses = new();
    private readonly TableCommandRunner _table = new();
    private readonly ToolQueueTests.FakeQueue _queue = new() { HoldUntilReleased = true };

    public void Dispose() => _repo.Dispose();

    private SourceControl.IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private static FakeProvider Asking(string tool = "test") =>
        new(Script(Passing with { ToolCalls = [new FakeToolCall { Tool = tool }] }));

    private Driver Driver(FakeProvider provider, bool queued = true)
    {
        var driver = _repo.DriverWithChecks(provider, new SimulatedChecks(_table));
        driver.Pauses = _pauses;
        driver.RunningPoll = TimeSpan.FromMilliseconds(20);
        driver.Resources = queued ? _queue : null;
        return driver;
    }

    private Task<TaskResult> Start(Driver driver) => driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t" });

    private IReadOnlyList<TaskEvent> Events => _repo.Events("t");

    [Fact]
    public async Task A_waiting_job_is_given_up_and_the_resumed_author_goes_on_from_what_was_committed()
    {
        _table.Answers("tool-test");
        await _queue.Free.WaitAsync();
        var run = Start(Driver(Asking()));
        Assert.True(await _queue.Waiting.WaitAsync(Hung));

        _pauses.Pause(Repository, Own);

        Assert.Equal(TaskOutcome.Paused, (await run.WaitAsync(Hung)).Outcome);
        Assert.True(await _queue.Left.WaitAsync(Hung));
        Assert.DoesNotContain("tool-test", _table.CommandLines);
        Assert.Equal(ToolCallFinished.Stopped, Assert.Single(Events.OfType<ToolCallFinished>()).End);
        var held = Assert.Single(Events.OfType<StepHeld>());
        Assert.Empty(Events.OfType<StepFinished>());
        Assert.Equal("pass", Repository.ReadFileAt(held.Commit!, "src/ok.txt")!.Trim());
        var state = TaskState.Fold(Events);
        Assert.Equal((StepPhase.Ready, held.Commit), (state.Phase, state.Head));

        var resumed = Asking();
        var result = await Driver(resumed, queued: false).ResumeAsync("t", liftPause: true).WaitAsync(Hung);

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Contains("A pause stopped your last attempt", resumed.Requests[0].Prompt, StringComparison.Ordinal);
        var starts = Events.OfType<StepStarted>().Where(s => s.StepId == "implement").ToList();
        Assert.Equal([1, 1], starts.Select(s => s.Attempt));
        Assert.Equal(held.Commit, starts[1].BaseCommit);
        Assert.Equal("pass", Repository.ReadFileAt(Repository.ResolveBranch(_repo.Branch("t")), "src/ok.txt")!.Trim());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_running_command_finishes_and_the_step_ends_as_usual_where_nothing_waits(bool waitedForItsPlace)
    {
        var running = _table.Holds("tool-test", output: "it ran");
        if (waitedForItsPlace)
        {
            await _queue.Free.WaitAsync();
        }

        var run = Start(Driver(Asking(), queued: waitedForItsPlace));
        if (waitedForItsPlace)
        {
            Assert.True(await _queue.Waiting.WaitAsync(Hung));
            _queue.Free.Release();
        }

        await _table.ArrivedAsync(Hung);

        _pauses.Pause(Repository, Own);
        // Long enough for many looks at the pause.
        await Task.Delay(TimeSpan.FromMilliseconds(300));
        Assert.False(run.IsCompleted);
        running.Release();

        Assert.Equal(TaskOutcome.Paused, (await run.WaitAsync(Hung)).Outcome);
        Assert.Equal(ToolCallFinished.Completed, Assert.Single(Events.OfType<ToolCallFinished>()).End);
        Assert.True(Assert.Single(Events.OfType<StepFinished>()).Succeeded);
        Assert.Empty(Events.OfType<StepHeld>());
    }

    [Fact]
    public async Task A_pause_of_one_repository_leaves_the_places_of_another_in_a_shared_queue()
    {
        using var other = new SimulatedTestRepo(Config, beside: _repo);
        _table.Answers("tool-test");
        await _queue.Free.WaitAsync();
        var paused = Start(Driver(Asking()));
        Assert.True(await _queue.Waiting.WaitAsync(Hung));
        var driver = other.DriverWithChecks(Asking(), new SimulatedChecks(_table));
        driver.Pauses = _pauses;
        driver.RunningPoll = TimeSpan.FromMilliseconds(20);
        driver.Resources = _queue;
        var going = Start(driver);
        Assert.True(await _queue.Waiting.WaitAsync(Hung));

        _pauses.Pause(Repository, PauseNode.Repository);

        Assert.Equal(TaskOutcome.Paused, (await paused.WaitAsync(Hung)).Outcome);
        Assert.True(await _queue.Left.WaitAsync(Hung));
        // Long enough for many looks at the pause.
        await Task.Delay(TimeSpan.FromMilliseconds(300));
        Assert.False(going.IsCompleted);
        Assert.Equal(0, _queue.Left.CurrentCount);
        Assert.Empty(other.Events("t").OfType<ToolCallFinished>());

        // The checks ask for places too, and are given them at once.
        _queue.HoldUntilReleased = false;
        _queue.Free.Release();
        Assert.Equal(TaskOutcome.AwaitingGate, (await going.WaitAsync(Hung)).Outcome);
    }

    [Fact]
    public async Task An_abort_that_comes_during_a_pause_is_an_abort_and_not_a_step_held()
    {
        await _queue.Free.WaitAsync();
        using var data = new TempFolder();
        using var abort = new CancellationTokenSource();
        using var ended = new ManualResetEventSlim();
        var driver = Driver(Asking());
        driver.Pauses = new PauseFile(data.Path);
        // Held where the pause has ended the agent's run and the step's end is not yet recorded.
        driver.Probe = (point, _, _) =>
        {
            if (point == DriverPoint.AfterProvider)
            {
                ended.Set();
                abort.Token.WaitHandle.WaitOne(Hung);
            }

            return false;
        };
        var run = driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t" }, abort.Token);
        Assert.True(await _queue.Waiting.WaitAsync(Hung));
        var ender = new PauseAbortTests.FakeEnder
        {
            Ending = () =>
            {
                Assert.True(ended.Wait(Hung));
                abort.Cancel();
                Assert.True(((IAsyncResult)run).AsyncWaitHandle.WaitOne(Hung));
            },
        };

        var move = TestEngine.SimulatedPauseMoves(data.Path, _repo.Root, _repo.Source, ender).Abort(Own);

        Assert.False(move.Failed, string.Join('\n', move.Lines));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        Assert.True(Assert.IsType<TaskPaused>(Events[^1]).Aborted);
        Assert.Empty(Events.OfType<StepHeld>());
        Assert.Empty(Events.OfType<StepFinished>());
    }

    [Fact]
    public async Task A_waiting_job_is_given_up_where_the_pauses_cannot_be_read()
    {
        using var data = new TempFolder();
        var driver = Driver(Asking());
        driver.Pauses = new PauseFile(data.Path);
        await _queue.Free.WaitAsync();
        var run = Start(driver);
        Assert.True(await _queue.Waiting.WaitAsync(Hung));

        File.WriteAllText(Path.Combine(data.Path, PauseFile.FileName), "{");

        var stopped = await Assert.ThrowsAsync<SalonSetupException>(() => run.WaitAsync(Hung));
        Assert.Contains(PauseFile.FileName, stopped.Message, StringComparison.Ordinal);
        Assert.True(await _queue.Left.WaitAsync(Hung));
        Assert.Empty(_table.CommandLines);
        // What the author wrote is kept, as under a pause.
        Assert.NotNull(Assert.Single(Events.OfType<StepHeld>()).Commit);
    }

    [Fact]
    public async Task A_reviewer_stopped_by_a_pause_leaves_no_commit_and_is_run_again()
    {
        _table.Answers("tool-test");
        var script = Script(Passing);
        script.Steps["review"] = [new FakeAttempt { ToolCalls = [new FakeToolCall { Tool = "test" }] }];
        var driver = Driver(new FakeProvider(script));
        _queue.HoldUntilReleased = false;
        driver.Probe = (point, step, _) =>
        {
            if (point == DriverPoint.AfterStepStarted && step == "review")
            {
                _queue.HoldUntilReleased = true;
                _queue.Free.Wait(0);
            }

            return false;
        };
        var run = driver.StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "t" });
        Assert.True(await _queue.Waiting.WaitAsync(Hung));

        _pauses.Pause(Repository, Own);

        Assert.Equal(TaskOutcome.Paused, (await run.WaitAsync(Hung)).Outcome);
        Assert.Null(Assert.Single(Events.OfType<StepHeld>()).Commit);
        var head = Events.OfType<StepStarted>().Single(s => s.StepId == "review").BaseCommit;
        Assert.Equal(head, Repository.ResolveBranch(_repo.Branch("t")));

        await Driver(new FakeProvider(script), queued: false).ResumeAsync("t", liftPause: true).WaitAsync(Hung);

        var reviews = Events.OfType<StepStarted>().Where(s => s.StepId == "review").ToList();
        Assert.Equal([1, 1], reviews.Select(s => s.Attempt));
        Assert.All(reviews, s => Assert.Equal(head, s.BaseCommit));
    }

    [Fact]
    public async Task A_wait_for_a_checks_turn_is_given_up_and_leaves_the_line()
    {
        const string web = "echo web";
        var config = Config with
        {
            Checks = new Dictionary<string, string>(Config.Checks) { ["web"] = web },
            Alone = new HashSet<string> { "web" },
        };
        using var data = new TempFolder();
        using var other = new CheckTurn(data.Path);
        await other.TakeAsync(_repo.Root, "web", () => false, CancellationToken.None);
        var started = new TaskCompletionSource();
        var table = new TableCommandRunner().Answers(web);
        await using var tools = RunCheckToolTests.Tools(_repo, config, table, data: data.Path, callWait: Hung, appended: e =>
        {
            if (e is ToolCallStarted)
            {
                started.TrySetResult();
            }
        });
        var paused = false;
        tools.WatchPause(() => Volatile.Read(ref paused), TimeSpan.FromMilliseconds(20));
        var call = tools.CallAsync(ToolCommands.RunCheck, ["web"], CancellationToken.None);
        await started.Task.WaitAsync(Hung);

        Volatile.Write(ref paused, true);

        Assert.Contains("a pause holds the task", (await call.WaitAsync(Hung)).Text, StringComparison.Ordinal);
        await Ended(tools);
        Assert.Empty(table.CommandLines);
        // The one behind is not kept waiting by the place the given-up call had.
        other.Dispose();
        using var next = new CheckTurn(data.Path);
        await next.TakeAsync(_repo.Root, "web", () => false, CancellationToken.None).WaitAsync(Hung);
    }

    private (StepTools Tools, List<TaskEvent> Log, Action Pause) Watched(
        SalonConfig config, TimeSpan? callWait = null, ICommandRunner? runner = null)
    {
        var (repository, copy) = _repo.AddCopy();
        var (tools, log) = ToolQueueTests.Tools(repository, copy, config, _queue, runner ?? _table.Answers("tool-test"), callWait: callWait);
        var paused = false;
        tools.WatchPause(() => Volatile.Read(ref paused), TimeSpan.FromMilliseconds(20));
        return (tools, log, () => Volatile.Write(ref paused, true));
    }

    private static Task Ended(StepTools tools)
    {
        var ended = new TaskCompletionSource();
        tools.EndedByPause.Register(() => ended.TrySetResult());
        return ended.Task.WaitAsync(Hung);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_place_kept_after_a_waiting_answer_is_given_up_whether_or_not_it_was_granted(bool granted)
    {
        await _queue.Free.WaitAsync();
        var (tools, _, pause) = Watched(Config, callWait: TimeSpan.FromMilliseconds(30));
        await using var _ = tools;
        await tools.CallAsync("test", [], CancellationToken.None);
        if (granted)
        {
            _queue.Free.Release();
        }

        pause();

        await Ended(tools);
        // Granted and let go, or out of the line ungranted: either way nothing is held and nothing ran.
        Assert.True(await (granted ? _queue.Released : _queue.Left).WaitAsync(Hung));
        Assert.Empty(_table.CommandLines);
    }

    [Fact]
    public async Task A_call_that_asks_for_a_place_under_a_pause_is_not_queued()
    {
        var (tools, log, pause) = Watched(Config);
        await using var _ = tools;
        pause();

        var answer = await tools.CallAsync("test", [], CancellationToken.None);

        Assert.True(answer.Refused);
        Assert.Empty(_queue.Requests);
        Assert.Single(log.OfType<ToolCallRefused>());
        await Ended(tools);
    }
}
