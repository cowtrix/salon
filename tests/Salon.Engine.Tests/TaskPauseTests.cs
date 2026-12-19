using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public sealed class TaskPauseTests : IDisposable
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly PauseNode Own = PauseNode.Task("t");

    private readonly SimulatedTestRepo _repo = new();
    private readonly InMemoryPauses _pauses = new();
    private readonly FakeProvider _provider = new(SimulatedTestRepo.Script(SimulatedTestRepo.Passing));

    public void Dispose() => _repo.Dispose();

    private SourceControl.IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private Driver Driver(FakeProvider? provider = null)
    {
        var driver = _repo.DriverWithChecks(provider ?? _provider);
        driver.Pauses = _pauses;
        driver.RunningPoll = TimeSpan.FromMilliseconds(20);
        return driver;
    }

    /// <summary>A driver that has the node paused while the named step is under way.</summary>
    private Driver PausingDuring(string during, PauseNode node)
    {
        var driver = Driver();
        driver.Probe = (point, step, _) =>
        {
            if (point == DriverPoint.AfterStepStarted && step == during)
            {
                _pauses.Pause(Repository, node);
            }

            return false;
        };
        return driver;
    }

    private Task<TaskResult> Start(Driver driver) => driver.StartAsync(Direct, new TaskOptions { TaskId = "t" });

    private TaskState State => TaskState.Fold(_repo.Events("t"));

    private IEnumerable<string> Started => _repo.Events("t").OfType<StepStarted>().Select(s => s.StepId);

    [Theory]
    [InlineData("implement", new[] { "implement" })]
    [InlineData("check", new[] { "implement", "check" })]
    public async Task A_step_under_way_ends_and_the_next_waits_until_the_task_is_resumed_by_name(string during, string[] ran)
    {
        var result = await Start(PausingDuring(during, Own));

        Assert.Equal(TaskOutcome.Paused, result.Outcome);
        Assert.Equal(ran, Started);
        Assert.False(State.Finished);
        Assert.Contains(_repo.Branch("t"), _repo.SalonBranches());
        await Assert.ThrowsAsync<SalonSetupException>(() => Driver().ResumeAsync("t"));

        var resumed = await Driver().ResumeAsync("t", liftPause: true);

        Assert.Equal(TaskOutcome.AwaitingGate, resumed.Outcome);
        Assert.False(_pauses.Look(Repository, PauseSubject.Task("t", null, null)).Held);
    }

    [Fact]
    public async Task A_task_waiting_to_start_is_paused_where_it_waits()
    {
        _repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { Running = 1 });
        var first = Driver();
        first.Probe = (point, step, _) =>
        {
            if (point == DriverPoint.AfterStepStarted && step == "implement")
            {
                var second = Task.Run(() => Driver().StartAsync(Direct, new TaskOptions { TaskId = "second" }));
                Assert.True(SpinWait.SpinUntil(() => second.IsCompleted || Queued("second"), TimeSpan.FromSeconds(30)), "The second start neither queued nor ended.");
                if (second.IsCompleted)
                {
                    Assert.Fail($"The second start ended without queuing: {second.Exception?.ToString() ?? second.Result.Outcome.ToString()}");
                }

                _pauses.Pause(Repository, PauseNode.Task("second"));
                Assert.Equal(TaskOutcome.Paused, second.WaitAsync(TimeSpan.FromSeconds(30)).GetAwaiter().GetResult().Outcome);
            }

            return false;
        };

        await Start(first);

        Assert.DoesNotContain(_repo.Events("second"), e => e is StepStarted);
    }

    // Read as the page reads a log being written: a plain read would refuse the driver's next append.
    private bool Queued(string taskId) =>
        new EventStore(Path.Combine(_repo.TasksDirectory, taskId, "events.jsonl")).ReadFrom(0).Events.OfType<StartQueued>().Any();

    [Fact]
    public async Task A_check_waiting_for_the_machine_is_paused_where_it_waits_and_runs_after_the_resume()
    {
        var queue = new CheckQueueTests.FakeQueue { Hold = true };
        var driver = Driver();
        driver.Resources = queue;
        var run = Start(driver);
        Assert.True(await queue.Waiting.WaitAsync(TimeSpan.FromSeconds(30)));

        _pauses.Pause(Repository, Own);

        Assert.Equal(TaskOutcome.Paused, (await run.WaitAsync(TimeSpan.FromSeconds(30))).Outcome);
        Assert.Empty(_repo.Events("t").OfType<CheckResult>());

        var resumed = await Driver().ResumeAsync("t", liftPause: true);

        Assert.Equal(TaskOutcome.AwaitingGate, resumed.Outcome);
        // The attempt that waited is the one run again, so it counts against no loop.
        Assert.Equal([1, 1], _repo.Events("t").OfType<StepStarted>().Where(s => s.StepId == "check").Select(s => s.Attempt));
    }

    [Fact]
    public async Task A_task_the_repository_holds_is_not_resumed_alone()
    {
        await Start(PausingDuring("implement", PauseNode.Repository));
        var events = _repo.Events("t").Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Driver().ResumeAsync("t", liftPause: true));

        Assert.Contains("held by the repository", refused.Message, StringComparison.Ordinal);
        Assert.Equal(events, _repo.Events("t").Count);
    }

    [Fact]
    public async Task No_task_starts_under_a_paused_repository()
    {
        _pauses.Pause(Repository, PauseNode.Repository);

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Start(Driver()));

        Assert.Contains("the repository", refused.Message, StringComparison.Ordinal);
        Assert.Empty(_repo.SalonBranches());
    }

    [Fact]
    public async Task A_gate_is_approved_and_merged_while_the_task_is_paused()
    {
        await Start(Driver());
        _pauses.Pause(Repository, Own);

        var result = await Driver().DecideAsync("t", approve: true);

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.True(State.Merge is { Done: true });
    }

    [Fact]
    public async Task A_retry_recorded_while_paused_runs_after_the_resume()
    {
        var provider = new FakeProvider(SimulatedTestRepo.Script(new FakeAttempt { Result = "nothing written" }, SimulatedTestRepo.Passing));
        Assert.Equal(TaskOutcome.Escalated, (await Start(Driver(provider))).Outcome);
        _pauses.Pause(Repository, Own);
        var asked = provider.Requests.Count;

        var retried = await Driver(provider).RetryAsync("t", "Write the file.");

        Assert.Equal(TaskOutcome.Paused, retried.Outcome);
        Assert.Equal(asked, provider.Requests.Count);
        Assert.Equal(TaskOutcome.AwaitingGate, (await Driver(provider).ResumeAsync("t", liftPause: true)).Outcome);
    }

    [Fact]
    public async Task A_paused_task_can_be_declined()
    {
        await Start(PausingDuring("implement", Own));

        await Driver().GiveUpAsync("t");

        Assert.True(State is { Finished: true, GivenUp: true });
    }

    [Fact]
    public async Task A_pauses_file_that_cannot_be_read_stops_the_task_with_its_reason()
    {
        using var data = new TempFolder();
        var path = Path.Combine(data.Path, PauseFile.FileName);
        var driver = _repo.DriverWithChecks(_provider);
        driver.Pauses = new PauseFile(data.Path);
        driver.Probe = (point, step, _) =>
        {
            if (point == DriverPoint.AfterStepStarted && step == "implement")
            {
                File.WriteAllText(path, "not json");
            }

            return false;
        };

        var stopped = await Assert.ThrowsAsync<SalonSetupException>(() => Start(driver));

        Assert.Contains(path, stopped.Message, StringComparison.Ordinal);
        Assert.Equal(["implement"], Started);
    }
}
