using System.Diagnostics;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class ToolQueueTests
{
    internal static readonly Dictionary<string, int> Small = new() { [ResourceNames.Memory] = 100, [ResourceNames.Processors] = 1 };

    // Only ends a hung test: under the whole tier, work that takes seconds alone has taken minutes.
    private static readonly TimeSpan Hung = TimeSpan.FromMinutes(5);

    private static SalonConfig WithTest(string command, Dictionary<string, int>? claims) =>
        DefaultConfig with { Tools = new ToolsConfig { Test = new ToolCommand { Command = command, Claims = claims } } };

    internal sealed class FakeClaim(FakeQueue queue) : IResourceClaim
    {
        public string Id { get; } = Guid.NewGuid().ToString("N");

        public int Disposed;
        public Process? Attached;
        public bool ThrowOnAttach;

        public void Attach(Process command)
        {
            Attached = command;
            if (ThrowOnAttach)
            {
                throw new InvalidOperationException("no");
            }
        }

        public void Dispose()
        {
            Interlocked.Increment(ref Disposed);
            queue.Released.Release();
        }
    }

    internal sealed class FakeQueue(ResourceBudget? budget = null) : IResourceQueue
    {
        public ResourceBudget Budget { get; } = budget ?? ResourceBudget.Of(1000, 4);
        public CommandRuns? Runs { get; init; }
        public TimeSpan Delay;
        public bool Throws;
        public bool HoldUntilReleased;
        public QueuePlace Told = new(2, 3);
        public readonly List<ResourceRequest> Requests = [];
        public readonly List<FakeClaim> Claims = [];
        public readonly SemaphoreSlim Released = new(0);
        public readonly SemaphoreSlim Free = new(1, 1);

        public readonly SemaphoreSlim Waiting = new(0);

        /// <summary>Released once for each claim that has left the line ungranted, and can no longer take <see cref="Free"/>.</summary>
        public readonly SemaphoreSlim Left = new(0);

        public async Task<IResourceClaim> ClaimAsync(ResourceRequest request, CancellationToken cancel = default, Action<QueuePlace>? queued = null)
        {
            lock (Requests)
            {
                Requests.Add(request);
            }

            if (Delay > TimeSpan.Zero)
            {
                await Task.Delay(Delay, cancel);
            }

            if (HoldUntilReleased)
            {
                if (Free.CurrentCount == 0)
                {
                    queued?.Invoke(Told);
                    Waiting.Release();
                }

                try
                {
                    await Free.WaitAsync(cancel);
                }
                catch (OperationCanceledException)
                {
                    Left.Release();
                    throw;
                }
            }

            var claim = new FakeClaim(this) { ThrowOnAttach = Throws };
            lock (Claims)
            {
                Claims.Add(claim);
            }

            return claim;
        }
    }

    private static (StepTools Tools, List<TaskEvent> Log) Tools(SimulatedTestRepo repo, SalonConfig config, IResourceQueue? queue, TimeSpan? timeout = null, TimeSpan? callWait = null, TimeSpan? keptGrace = null, ICommandRunner? runner = null, TimeProvider? time = null)
    {
        var (repository, copy) = repo.AddCopy();
        return Tools(repository, copy, config, queue, runner ?? new TableCommandRunner().Answers("tool-test"), timeout, callWait, keptGrace, time);
    }

    internal static (StepTools Tools, List<TaskEvent> Log) Tools(
        Salon.SourceControl.IRepository repository, Salon.SourceControl.WorkingCopy copy, SalonConfig config, IResourceQueue? queue,
        ICommandRunner? runner, TimeSpan? timeout = null, TimeSpan? callWait = null, TimeSpan? keptGrace = null, TimeProvider? time = null)
    {
        var log = new List<TaskEvent>();
        var step = new Step { Id = "implement", Kind = StepKind.Author, WriteScope = ["src/**"] };
        var tools = new StepTools(
            config, step, 1, copy, repository, timeout ?? TimeSpan.FromMinutes(1),
            paths => WriteDecision.OutsideScope(step, Policy.ProtectedPaths(config), paths),
            e =>
            {
                lock (log)
                {
                    var stamped = e with { Seq = log.Count + 1 };
                    log.Add(stamped);
                    return stamped;
                }
            },
            new Salon.SourceControl.Simulated.SimulatedSourceControl(),
            runner ?? new ShellCommandRunner(new Salon.SourceControl.Simulated.SimulatedSourceControl()),
            time ?? TimeProvider.System,
            queue,
            () => false,
            afterStarted: null,
            naming: false,
            commands: true,
            taskId: "task-1",
            callWait: callWait,
            keptGrace: keptGrace);
        return (tools, log);
    }

    [Fact]
    public async Task A_call_declared_to_claim_nothing_does_not_touch_the_queue()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue();
        var (tools, _) = Tools(repo, WithTest("tool-test", []), queue);

        var result = await tools.CallAsync("test", [], CancellationToken.None);
        await tools.DisposeAsync();

        Assert.Equal(0, result.ExitCode);
        Assert.Empty(queue.Requests);
    }

    [Fact]
    public async Task A_call_with_no_claim_declared_claims_the_estimate_of_its_kind_and_records_what_it_took()
    {
        using var repo = new SimulatedTestRepo();
        var data = TempFolder.Make();
        try
        {
            var runs = new CommandRuns(data);
            var whole = CommandKinds.Tool(ToolCommands.Test);
            runs.Record(repo.Root, whole, new MeasuredRun(200, 1_000, 1_000));
            var queue = new FakeQueue { Runs = runs };
            var table = new TableCommandRunner().Answers("tool-test", usage: new CommandUsage(50, 500));
            var (tools, _) = Tools(repo, WithTest("tool-test", null), queue, runner: table);

            await tools.CallAsync("test", [], CancellationToken.None);
            await tools.DisposeAsync();

            Assert.Equal(ClaimEstimate.Of(queue.Budget, runs.Of(repo.Root, whole).Take(1).ToList()), Assert.Single(queue.Requests).Claim);
            Assert.Equal(2, runs.Of(repo.Root, whole).Count);
            Assert.Empty(runs.Of(repo.Root, CommandKinds.Tool(ToolCommands.Test, selected: true)));
        }
        finally
        {
            TempFolder.Remove(data);
        }
    }

    [Fact]
    public async Task The_claim_is_released_after_a_timeout()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue();
        var (tools, _) = Tools(repo, WithTest("tool-test", Small), queue, runner: new TableCommandRunner().TimesOut("tool-test"));

        var result = await tools.CallAsync("test", [], CancellationToken.None);
        await tools.DisposeAsync();

        Assert.Contains("was stopped after", result.Text);
        Assert.Equal(1, Assert.Single(queue.Claims).Disposed);
    }

    [Fact]
    public async Task The_claim_is_released_after_a_stop()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue();
        var table = new TableCommandRunner().HoldsUntilStopped("tool-test");
        var (tools, _) = Tools(repo, WithTest("tool-test", Small), queue, runner: table);

        var running = tools.CallAsync("test", [], CancellationToken.None);
        await table.ArrivedAsync(Hung);
        await tools.DisposeAsync();
        var result = await running;

        Assert.Contains("stopped before it finished", result.Text);
        Assert.Equal(1, Assert.Single(queue.Claims).Disposed);
    }

    [Fact]
    public async Task The_claim_is_released_when_starting_the_command_throws()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue();
        // A table with no answer throws, as a runner that cannot start the command does.
        var (tools, log) = Tools(repo, WithTest("tool-test", Small), queue, runner: new TableCommandRunner());

        var result = await tools.CallAsync("test", [], CancellationToken.None);
        await tools.DisposeAsync();

        Assert.Contains("could not be carried out", result.Text);
        Assert.Equal([ToolCallFinished.Failed], log.OfType<ToolCallFinished>().Select(f => f.End));
        Assert.Equal(1, Assert.Single(queue.Claims).Disposed);
    }

    [Fact]
    public async Task A_second_call_waits_while_the_first_holds_and_starts_when_it_is_released()
    {
        using var repo = new SimulatedTestRepo();
        using var other = new SimulatedTestRepo();
        var queue = new FakeQueue { HoldUntilReleased = true };
        var config = WithTest("tool-test", Small);
        var (first, _) = Tools(repo, config, queue);
        var (second, secondLog) = Tools(other, config, queue);

        await queue.Free.WaitAsync();
        var waiting = second.CallAsync("test", [], CancellationToken.None);
        await Task.Delay(500);

        Assert.False(waiting.IsCompleted);
        Assert.Single(secondLog.OfType<ToolCallStarted>());
        Assert.Empty(secondLog.OfType<ToolCallFinished>());

        queue.Free.Release();
        var result = await waiting.WaitAsync(TimeSpan.FromMinutes(2));
        await first.DisposeAsync();
        await second.DisposeAsync();

        Assert.Equal(0, result.ExitCode);
    }

    [Fact]
    public async Task Stopping_a_step_while_a_call_is_queued_ends_the_wait_and_dispose_completes()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue { HoldUntilReleased = true };
        await queue.Free.WaitAsync();
        var (tools, log) = Tools(repo, WithTest("tool-test", Small), queue);

        var waiting = tools.CallAsync("test", [], CancellationToken.None);
        await Task.Delay(300);
        await tools.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromMinutes(2));
        var result = await waiting.WaitAsync(TimeSpan.FromMinutes(2));

        Assert.Contains("stopped before it started", result.Text);
        Assert.Empty(queue.Claims);
        Assert.Equal([ToolCallFinished.Stopped], log.OfType<ToolCallFinished>().Select(f => f.End));
    }

    [Fact]
    public async Task A_call_that_waits_records_its_place_and_then_the_grant_with_the_wait()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue { HoldUntilReleased = true };
        await queue.Free.WaitAsync();
        var (tools, log) = Tools(repo, WithTest("tool-test", Small), queue);

        var waiting = tools.CallAsync("test", [], CancellationToken.None);
        await queue.Waiting.WaitAsync(TimeSpan.FromMinutes(2));
        await Task.Delay(300);
        queue.Free.Release();
        await waiting.WaitAsync(Hung);
        await tools.DisposeAsync();

        var started = Assert.Single(log.OfType<ToolCallStarted>());
        var queued = Assert.Single(log.OfType<ResourceQueued>());
        Assert.Equal((started.Seq, (string?)null, 2, 3), (queued.Call, queued.Check, queued.Place, queued.Total));
        Assert.Equal(Small, queued.Claim);
        var granted = Assert.Single(log.OfType<ResourceGranted>());
        Assert.Equal(started.Seq, granted.Call);
        Assert.True(granted.WaitedMs >= 200, $"{granted.WaitedMs} ms");
        Assert.True(queued.Seq < granted.Seq && granted.Seq < Assert.Single(log.OfType<ToolCallFinished>()).Seq);
    }

    [Fact]
    public async Task A_call_that_waits_its_while_is_answered_with_its_place_and_the_next_call_of_its_kind_waits_on_in_it()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue { HoldUntilReleased = true };
        await queue.Free.WaitAsync();
        var time = new HandTime();
        var (tools, log) = Tools(repo, WithTest("tool-test", Small), queue, callWait: CallWaits, keptGrace: TimeSpan.FromMinutes(1), time: time);

        var answered = await AnsweredStillWaiting(tools, time, []);
        var again = tools.CallAsync("test", [], CancellationToken.None);
        await time.ArmedAsync(CallWaits, orEnded: again);
        queue.Free.Release();
        var ran = await again.WaitAsync(TimeSpan.FromMinutes(2));
        await tools.DisposeAsync();

        Assert.Null(answered.ExitCode);
        Assert.Contains("test has not started: it waits for the machine's memory and processors, 2 of 3 in line,", answered.Text);
        // The computed time it was held, in the answer the agent reads.
        Assert.Contains("held for 1 minute", answered.Text);
        Assert.Equal(0, ran.ExitCode);
        Assert.Single(queue.Requests);
        Assert.Equal(1, Assert.Single(queue.Claims).Disposed);

        var calls = log.OfType<ToolCallStarted>().Select(c => c.Seq).ToList();
        Assert.Equal(2, calls.Count);
        Assert.Equal([ToolCallFinished.Waiting, ToolCallFinished.Completed], log.OfType<ToolCallFinished>().Select(f => f.End));
        Assert.Equal(calls.Cast<long?>(), log.OfType<ResourceQueued>().Select(q => q.Call));
        Assert.Equal(calls[1], Assert.Single(log.OfType<ResourceGranted>()).Call);
    }

    [Theory]
    [InlineData(240, "Its turn is likely in about 4 minutes.")]
    [InlineData(30, "Its turn is likely in under a minute.")]
    public async Task A_call_answered_that_it_still_waits_is_told_when_its_turn_is_likely(int seconds, string told)
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue { HoldUntilReleased = true, Told = new QueuePlace(1, 2, TimeSpan.FromSeconds(seconds)) };
        await queue.Free.WaitAsync();
        var (tools, _) = Tools(repo, WithTest("tool-test", Small), queue, callWait: TimeSpan.FromMilliseconds(200));

        var answered = await tools.CallAsync("test", [], CancellationToken.None).WaitAsync(TimeSpan.FromMinutes(2));
        await tools.DisposeAsync();

        Assert.Contains($", 1 of 2 in line, and has waited ", answered.Text);
        Assert.Contains(told, answered.Text);
    }

    [Fact]
    public async Task A_call_that_takes_a_place_already_granted_is_not_shown_waiting()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue { HoldUntilReleased = true };
        await queue.Free.WaitAsync();
        var (tools, log) = Tools(repo, WithTest("tool-test", Small), queue, callWait: TimeSpan.FromMilliseconds(200), keptGrace: TimeSpan.FromMinutes(1));

        await tools.CallAsync("test", [], CancellationToken.None).WaitAsync(TimeSpan.FromMinutes(2));
        queue.Free.Release();
        await WaitUntil(() => queue.Claims.Count == 1);
        var ran = await tools.CallAsync("test", [], CancellationToken.None).WaitAsync(TimeSpan.FromMinutes(2));
        await tools.DisposeAsync();

        var calls = log.OfType<ToolCallStarted>().Select(c => c.Seq).ToList();
        Assert.Equal(0, ran.ExitCode);
        Assert.Equal([calls[0]], log.OfType<ResourceQueued>().Select(q => q.Call!.Value));
        Assert.Equal(calls[1], Assert.Single(log.OfType<ResourceGranted>()).Call);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_queue_shows_the_command_that_runs_in_a_place_an_earlier_call_asked_for(bool grantedBetween)
    {
        using var repo = new SimulatedTestRepo();
        var folder = Path.Combine(Path.GetTempPath(), "salon-tq-" + Guid.NewGuid().ToString("N"));
        try
        {
            var queue = new ResourceQueue(folder, ResourceBudget.Of(1000, 4), TimeProvider.System,poll: TimeSpan.FromMilliseconds(20));
            var config = DefaultConfig with
            {
                Tools = new ToolsConfig { Test = new ToolCommand { Command = "table-test", Selected = "table-test {selection}", Claims = Small } },
            };
            var earlier = ToolCommands.Plan(config, "test", ["Earlier"], OperatingSystem.IsWindows()).CommandLine!;
            var later = ToolCommands.Plan(config, "test", ["Later"], OperatingSystem.IsWindows()).CommandLine!;
            var table = new TableCommandRunner();
            var running = table.Holds(later);
            var time = new HandTime();
            var (tools, _) = Tools(repo, config, queue, callWait: CallWaits, keptGrace: TimeSpan.FromMinutes(1), runner: table, time: time);
            var blocker = await queue.ClaimAsync(new ResourceRequest("a", "t0", "s", new Dictionary<string, int> { [ResourceNames.Memory] = 1000 }, () => false));

            await AnsweredStillWaiting(tools, time, ["Earlier"]);
            Assert.Equal(earlier, Assert.Single(queue.Read().Waiters).Command);
            if (grantedBetween)
            {
                blocker.Dispose();
                await WaitUntil(() => queue.Read().Claims.Any(c => c.Task == "task-1"));
            }

            var call = tools.CallAsync("test", ["Later"], CancellationToken.None);
            blocker.Dispose();
            await table.ArrivedAsync(Hung);

            Assert.Equal(later, Assert.Single(queue.Read().Claims).Command);
            running.Release();
            await call.WaitAsync(Hung);
            await tools.DisposeAsync();
            Assert.Equal([later], table.CommandLines);
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }
    }

    [Fact]
    public async Task A_call_of_another_kind_takes_a_place_of_its_own()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue { HoldUntilReleased = true };
        await queue.Free.WaitAsync();
        var config = DefaultConfig with
        {
            Tools = new ToolsConfig
            {
                Build = new ToolCommand { Command = "tool-test", Claims = Small },
                Test = new ToolCommand { Command = "tool-test", Claims = Small },
            },
        };
        var (tools, _) = Tools(repo, config, queue, callWait: TimeSpan.FromMilliseconds(200));

        await tools.CallAsync("test", [], CancellationToken.None).WaitAsync(TimeSpan.FromMinutes(2));
        await tools.CallAsync("build", [], CancellationToken.None).WaitAsync(TimeSpan.FromMinutes(2));
        await tools.DisposeAsync();

        Assert.Equal(2, queue.Requests.Count);
        Assert.Empty(queue.Claims);
    }

    [Fact]
    public async Task A_place_granted_while_no_call_takes_it_is_let_go_after_the_grace()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue { HoldUntilReleased = true };
        await queue.Free.WaitAsync();
        var (tools, _) = Tools(repo, WithTest("tool-test", Small), queue, callWait: TimeSpan.FromMilliseconds(200), keptGrace: TimeSpan.FromMilliseconds(300));

        await tools.CallAsync("test", [], CancellationToken.None).WaitAsync(TimeSpan.FromMinutes(2));
        queue.Free.Release();
        Assert.True(await queue.Released.WaitAsync(TimeSpan.FromMinutes(1)), "The granted place was not let go.");
        var claim = Assert.Single(queue.Claims);

        queue.Free.Release();
        var ran = await tools.CallAsync("test", [], CancellationToken.None).WaitAsync(TimeSpan.FromMinutes(2));
        await tools.DisposeAsync();

        Assert.Equal(0, ran.ExitCode);
        Assert.Equal(1, claim.Disposed);
        Assert.Equal(2, queue.Requests.Count);
    }

    [Fact]
    public async Task The_end_of_the_attempt_lets_go_a_place_kept_and_granted()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue { HoldUntilReleased = true };
        await queue.Free.WaitAsync();
        var (tools, _) = Tools(repo, WithTest("tool-test", Small), queue, callWait: TimeSpan.FromMilliseconds(200), keptGrace: TimeSpan.FromMinutes(5));

        await tools.CallAsync("test", [], CancellationToken.None).WaitAsync(TimeSpan.FromMinutes(2));
        queue.Free.Release();
        await WaitUntil(() => queue.Claims.Count == 1);
        await tools.DisposeAsync();

        Assert.True(await queue.Released.WaitAsync(TimeSpan.FromMinutes(1)), "The kept place was not let go.");
        Assert.Equal(1, Assert.Single(queue.Claims).Disposed);
    }

    [Fact]
    public async Task The_end_of_the_attempt_takes_a_kept_place_out_of_the_line()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue { HoldUntilReleased = true };
        await queue.Free.WaitAsync();
        var (tools, _) = Tools(repo, WithTest("tool-test", Small), queue, callWait: TimeSpan.FromMilliseconds(200));

        await tools.CallAsync("test", [], CancellationToken.None).WaitAsync(TimeSpan.FromMinutes(2));
        await tools.DisposeAsync();
        queue.Free.Release();
        await Task.Delay(300);

        // On a busy machine the claim may be granted as the attempt ends; it is then let go at once.
        Assert.All(queue.Claims, claim => Assert.Equal(1, claim.Disposed));
        Assert.Equal(queue.Claims.Count == 0 ? 1 : 0, queue.Free.CurrentCount);
    }

    private static readonly TimeSpan StepTime = TimeSpan.FromMinutes(10);

    // Longer than a step's time, so that only a wait the step is not charged for outlasts it.
    private static readonly TimeSpan CallWaits = TimeSpan.FromHours(2);

    private static async Task<AgentFinished> RunStepAsync(StepTools tools, HandTime time)
    {
        var call = new FakeToolCall { Tool = ToolCommands.Test };
        var provider = new FakeProvider(new FakeScript { Steps = { ["implement"] = [new FakeAttempt { ToolCalls = [call] }] } });
        var request = new StepRequest
        {
            TaskId = "task-1",
            StepId = "implement",
            Attempt = 1,
            Role = "implementer",
            Prompt = "",
            Model = "",
            WorkingDirectory = Path.GetTempPath(),
            Tools = tools,
            Timeout = StepTime,
            Waits = new StepWaits(time, () => tools.Waited),
        };

        var events = new List<AgentEvent>();
        await foreach (var e in provider.RunStepAsync(request, CancellationToken.None))
        {
            events.Add(e);
        }

        return Assert.IsType<AgentFinished>(events[^1]);
    }

    [Fact]
    public async Task A_step_is_not_stopped_for_time_its_call_waited_in_the_line()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue { HoldUntilReleased = true };
        await queue.Free.WaitAsync();
        var time = new HandTime();
        var (tools, log) = Tools(repo, WithTest("tool-test", Small), queue, callWait: CallWaits, time: time);

        var running = RunStepAsync(tools, time);
        await time.ArmedAsync(CallWaits);
        time.Advance(TimeSpan.FromHours(1));
        // The step's time has seemed to run out; it goes on once it has been asked for again.
        await time.ArmedAsync(StepTime, orEnded: running);
        queue.Free.Release();
        var finished = await running.WaitAsync(Hung);
        await tools.DisposeAsync();

        Assert.False(finished.TimedOut);
        Assert.Equal([ToolCallFinished.Completed], log.OfType<ToolCallFinished>().Select(f => f.End));
    }

    [Fact]
    public async Task A_step_whose_call_did_not_wait_is_stopped_at_its_own_time()
    {
        using var repo = new SimulatedTestRepo();
        var table = new TableCommandRunner().HoldsUntilStopped("tool-test");
        var time = new HandTime();
        var (tools, _) = Tools(repo, WithTest("tool-test", Small), new FakeQueue(), runner: table, time: time);

        var running = RunStepAsync(tools, time);
        await table.ArrivedAsync(Hung);
        time.Advance(StepTime);
        var finished = await running.WaitAsync(Hung);
        await tools.DisposeAsync();

        Assert.True(finished.TimedOut);
        Assert.Equal(TimeSpan.Zero, tools.Waited);
    }

    [Fact]
    public async Task Calls_that_wait_over_the_same_time_count_it_once()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue { HoldUntilReleased = true };
        await queue.Free.WaitAsync();
        var time = new HandTime();
        var (tools, _) = Tools(repo, WithTest("tool-test", Small), queue, callWait: CallWaits, time: time);

        var first = tools.CallAsync("test", [], CancellationToken.None);
        var second = tools.CallAsync("test", [], CancellationToken.None);
        await time.ArmedAsync(CallWaits);
        time.Advance(TimeSpan.FromMinutes(1));
        var underWay = tools.Waited;
        queue.Free.Release();
        await first.WaitAsync(Hung);
        queue.Free.Release();
        await second.WaitAsync(Hung);
        await tools.DisposeAsync();

        Assert.Equal(TimeSpan.FromMinutes(1), underWay);
        Assert.Equal(underWay, tools.Waited);
    }

    [Fact]
    public async Task The_time_after_an_answer_that_a_call_still_waits_is_not_counted_though_the_place_is_kept()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue { HoldUntilReleased = true };
        await queue.Free.WaitAsync();
        var time = new HandTime();
        var (tools, _) = Tools(repo, WithTest("tool-test", Small), queue, callWait: CallWaits, time: time);

        var call = tools.CallAsync("test", [], CancellationToken.None);
        await time.ArmedAsync(CallWaits);
        time.Advance(CallWaits);
        await call.WaitAsync(Hung);
        time.Advance(TimeSpan.FromHours(1));
        var later = tools.Waited;
        await tools.DisposeAsync();

        Assert.Equal(CallWaits, later);
    }

    /// <summary>A call answered that it still waits, its wait ended by hand: the next call's wait then ends for no load.</summary>
    private static async Task<ToolCallResult> AnsweredStillWaiting(StepTools tools, HandTime time, IReadOnlyList<string> select)
    {
        var call = tools.CallAsync("test", select, CancellationToken.None);
        await time.ArmedAsync(CallWaits, orEnded: call);
        time.Advance(CallWaits);
        return await call.WaitAsync(Hung);
    }

    private static async Task WaitUntil(Func<bool> holds)
    {
        var watch = Stopwatch.StartNew();
        while (!holds())
        {
            Assert.True(watch.Elapsed < TimeSpan.FromMinutes(1), "It did not come about in a minute.");
            await Task.Delay(20);
        }
    }

    [Fact]
    public async Task A_call_that_does_not_wait_records_neither_event()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, log) = Tools(repo, WithTest("tool-test", Small), new FakeQueue());

        await tools.CallAsync("test", [], CancellationToken.None);
        await tools.DisposeAsync();

        Assert.Empty(log.OfType<ResourceQueued>());
        Assert.Empty(log.OfType<ResourceGranted>());
    }

    [Fact]
    public async Task A_cancelled_waiting_call_records_no_grant()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue { HoldUntilReleased = true };
        await queue.Free.WaitAsync();
        var (tools, log) = Tools(repo, WithTest("tool-test", Small), queue);

        var waiting = tools.CallAsync("test", [], CancellationToken.None);
        await queue.Waiting.WaitAsync(TimeSpan.FromMinutes(2));
        await tools.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromMinutes(2));
        await waiting.WaitAsync(TimeSpan.FromMinutes(2));

        Assert.Single(log.OfType<ResourceQueued>());
        Assert.Empty(log.OfType<ResourceGranted>());
    }

    [Fact]
    public async Task The_real_queue_tells_the_first_time_a_caller_is_found_waiting_and_never_when_granted_at_once()
    {
        var folder = Path.Combine(Path.GetTempPath(), "salon-tq-" + Guid.NewGuid().ToString("N"));
        try
        {
            var queue = new ResourceQueue(folder, ResourceBudget.Of(1000, 4), TimeProvider.System,poll: TimeSpan.FromMilliseconds(20));
            var whole = new Dictionary<string, int> { [ResourceNames.Memory] = 1000 };
            var told = new List<QueuePlace>();

            var first = await queue.ClaimAsync(new ResourceRequest("a", "t1", "s", whole, () => false), default, told.Add);
            Assert.Empty(told);

            var second = queue.ClaimAsync(new ResourceRequest("b", "t2", "s", whole, () => false), default, told.Add);
            await Task.Delay(300);
            Assert.False(second.IsCompleted);
            Assert.Equal([new QueuePlace(1, 1) { Lacks = Lack.BudgetMemory }], told);

            first.Dispose();
            (await second.WaitAsync(TimeSpan.FromMinutes(2))).Dispose();
            Assert.Single(told);
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }
    }

    [Fact]
    public async Task A_claim_larger_than_the_budget_is_refused_with_both_numbers_and_not_queued()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue(ResourceBudget.Of(1000, 4));
        var big = new Dictionary<string, int> { [ResourceNames.Memory] = 5000 };
        var (tools, log) = Tools(repo, WithTest("tool-test", big), queue);

        var result = await tools.CallAsync("test", [], CancellationToken.None);
        await tools.DisposeAsync();

        Assert.True(result.Refused);
        Assert.Contains("5000", result.Text);
        Assert.Contains("1000", result.Text);
        Assert.Empty(queue.Requests);
        Assert.Single(log.OfType<ToolCallRefused>());
        Assert.Empty(log.OfType<ToolCallStarted>());
    }

    [Fact]
    public async Task The_real_queue_grants_and_lets_go()
    {
        using var repo = new SimulatedTestRepo();
        var folder = Path.Combine(Path.GetTempPath(), "salon-tq-" + Guid.NewGuid().ToString("N"));
        try
        {
            var queue = new ResourceQueue(folder, ResourceBudget.Of(1000, 4), TimeProvider.System);
            var (tools, _) = Tools(repo, WithTest("tool-test", Small), queue);

            var result = await tools.CallAsync("test", [], CancellationToken.None);
            await tools.DisposeAsync();

            Assert.Equal(0, result.ExitCode);
            Assert.Empty(queue.Read().Claims);
            Assert.Empty(queue.Read().Waiters);
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }
    }

    [Fact]
    public async Task A_driver_with_no_queue_runs_a_claiming_call_at_once()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _) = Tools(repo, WithTest("tool-test", Small), null);

        var result = await tools.CallAsync("test", [], CancellationToken.None);
        await tools.DisposeAsync();

        Assert.Equal(0, result.ExitCode);
        Assert.Null(repo.Driver(new Salon.Providers.Fake.FakeProvider(Script(Passing))).Resources);
    }
}
