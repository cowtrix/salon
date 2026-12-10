using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class RunningTasksRuleTests
{
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static RunningStanding Others(int running, params (DateTimeOffset, string)[] waiting) => new(running, waiting);

    [Fact]
    public void A_task_runs_while_fewer_than_the_limit_are_running_and_nothing_waits()
    {
        Assert.True(RunningTasks.MayRun(Others(2), "t", null, 3));
        Assert.False(RunningTasks.MayRun(Others(3), "t", null, 3));
        Assert.False(RunningTasks.MayRun(Others(4), "t", null, 3));
    }

    [Fact]
    public void A_task_that_has_only_now_asked_goes_behind_any_that_waits()
    {
        Assert.False(RunningTasks.MayRun(Others(0, (Noon, "other")), "t", null, 3));
    }

    [Fact]
    public void Of_those_that_wait_the_one_that_has_waited_longest_goes_first_and_the_id_settles_a_tie()
    {
        Assert.True(RunningTasks.MayRun(Others(0, (Noon.AddSeconds(1), "other")), "t", Noon, 3));
        Assert.False(RunningTasks.MayRun(Others(0, (Noon.AddSeconds(-1), "other")), "t", Noon, 3));
        Assert.True(RunningTasks.MayRun(Others(0, (Noon, "u")), "t", Noon, 3));
        Assert.False(RunningTasks.MayRun(Others(0, (Noon, "s")), "t", Noon, 3));
    }
}

public class RunningTasksDriverTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    private static Driver Driver(SimulatedTestRepo repo)
    {
        var driver = repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing)));
        driver.RunningPoll = TimeSpan.FromMilliseconds(20);
        return driver;
    }

    /// <summary>The task's events, read without holding its log from its driver.</summary>
    private static IReadOnlyList<TaskEvent> Seen(SimulatedTestRepo repo, string taskId) =>
        new EventStore(Path.Combine(repo.TasksDirectory, taskId, "events.jsonl")).ReadFrom(0).Events;

    private static async Task Until(Func<bool> holds)
    {
        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (!holds())
        {
            Assert.True(waited.Elapsed < TimeSpan.FromSeconds(120), "The wait ran out.");
            await Task.Delay(10);
        }
    }

    [Fact]
    public async Task A_task_over_the_limit_waits_and_starts_when_one_before_it_no_longer_runs()
    {
        using var repo = new SimulatedTestRepo(SimulatedTestRepo.DefaultConfig with { Running = 1 });
        using var release = new ManualResetEventSlim();
        using var reached = new ManualResetEventSlim();
        var first = Driver(repo);
        first.Probe = (point, _, _) =>
        {
            if (point == DriverPoint.AfterStepStarted && !reached.IsSet)
            {
                reached.Set();
                release.Wait(TimeSpan.FromSeconds(300));
            }

            return false;
        };

        var running = Task.Run(() => first.StartAsync(Direct, new TaskOptions { TaskId = "first" }));
        await Until(() => reached.IsSet);
        var waiting = Task.Run(() => Driver(repo).StartAsync(Direct, new TaskOptions { TaskId = "second" }));
        await Until(() => Seen(repo, "second").OfType<StartQueued>().Any());

        var queued = Seen(repo, "second").OfType<StartQueued>().Single();
        Assert.Equal((1, 1), (queued.Running, queued.Limit));
        Assert.NotNull(TaskState.Fold(Seen(repo, "second")).QueuedSince);
        Assert.DoesNotContain(Seen(repo, "second"), e => e is StepStarted);

        release.Set();
        await running;
        var second = await waiting;

        var events = repo.Events("second").ToList();
        Assert.Single(events.OfType<StartQueued>());
        Assert.True(events.FindIndex(e => e is StartAdmitted) < events.FindIndex(e => e is StepStarted));
        Assert.Null(TaskState.Fold(events).QueuedSince);
        Assert.Equal(TaskOutcome.AwaitingGate, second.Outcome);
        Assert.DoesNotContain(repo.Events("first"), e => e is StartQueued or StartAdmitted);
    }

    [Fact]
    public async Task A_task_within_the_limit_records_no_wait()
    {
        using var repo = new SimulatedTestRepo();

        var first = await Driver(repo).StartAsync(Direct, new TaskOptions { TaskId = "first" });
        var second = await Driver(repo).StartAsync(Direct, new TaskOptions { TaskId = "second" });

        Assert.Equal(TaskOutcome.AwaitingGate, first.Outcome);
        Assert.Equal(TaskOutcome.AwaitingGate, second.Outcome);
        Assert.DoesNotContain(repo.Events("second"), e => e is StartQueued or StartAdmitted);
    }

    [Fact]
    public async Task A_task_that_waits_on_a_person_or_that_nothing_drives_holds_no_place()
    {
        using var repo = new SimulatedTestRepo(SimulatedTestRepo.DefaultConfig with { Running = 1 });
        await Driver(repo).StartAsync(Direct, new TaskOptions { TaskId = "at-its-gate" });
        var crashed = Driver(repo);
        crashed.Probe = (point, _, _) => point == DriverPoint.AfterStepStarted;
        await Assert.ThrowsAsync<DriverInterruptedException>(() => crashed.StartAsync(Direct, new TaskOptions { TaskId = "crashed" }));

        var standing = new RunningTasks(repo.Root, repo.Source).Others("third");
        var third = await Driver(repo).StartAsync(Direct, new TaskOptions { TaskId = "third" });

        Assert.Equal(0, standing.Running);
        Assert.Empty(standing.Waiting);
        Assert.DoesNotContain(repo.Events("third"), e => e is StartQueued);
        Assert.Equal(TaskOutcome.AwaitingGate, third.Outcome);
    }
}
