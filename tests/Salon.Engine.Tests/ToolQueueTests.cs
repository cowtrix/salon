using System.Diagnostics;
using Salon.Core;
using Salon.Engine;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

[Trait("Tier", "process")]
public class ToolQueueTests
{
    private static readonly string Slow = OperatingSystem.IsWindows() ? "ping -n 61 127.0.0.1 > nul" : "sleep 60";

    private static readonly Dictionary<string, int> Small = new() { [ResourceNames.Memory] = 100, [ResourceNames.Processors] = 1 };

    private static SalonConfig WithTest(string command, Dictionary<string, int>? claims) =>
        DefaultConfig with { Tools = new ToolsConfig { Test = new ToolCommand { Command = command, Claims = claims } } };

    private sealed class FakeClaim(FakeQueue queue) : IResourceClaim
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

    private sealed class FakeQueue(ResourceBudget? budget = null) : IResourceQueue
    {
        public ResourceBudget Budget { get; } = budget ?? ResourceBudget.Of(1000, 4);
        public CommandRuns? Runs { get; init; }
        public TimeSpan Delay;
        public bool Throws;
        public Action? OnClaim;
        public bool HoldUntilReleased;
        public readonly List<ResourceRequest> Requests = [];
        public readonly List<FakeClaim> Claims = [];
        public readonly SemaphoreSlim Released = new(0);
        public readonly SemaphoreSlim Free = new(1, 1);

        public readonly SemaphoreSlim Waiting = new(0);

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
                    queued?.Invoke(new QueuePlace(2, 3));
                    Waiting.Release();
                }

                await Free.WaitAsync(cancel);
            }

            OnClaim?.Invoke();
            var claim = new FakeClaim(this) { ThrowOnAttach = Throws };
            lock (Claims)
            {
                Claims.Add(claim);
            }

            return claim;
        }
    }

    private static (StepTools Tools, List<TaskEvent> Log) Tools(TestRepo repo, SalonConfig config, IResourceQueue? queue, TimeSpan? timeout = null)
    {
        var log = new List<TaskEvent>();
        var step = new Step { Id = "implement", Kind = StepKind.Author, WriteScope = ["src/**"] };
        var tools = new StepTools(
            config, step, 1, new Salon.SourceControl.WorkingCopy(repo.Root, Path.Combine(repo.Root, ".git")),
            new Salon.SourceControl.GitSourceControl().Open(repo.Root, new Salon.SourceControl.Signature(Git.AuthorName, Git.AuthorEmail)), timeout ?? TimeSpan.FromMinutes(1),
            paths => Driver.OutsideScope(step, Policy.ProtectedPaths(config), paths),
            e =>
            {
                lock (log)
                {
                    var stamped = e with { Seq = log.Count + 1 };
                    log.Add(stamped);
                    return stamped;
                }
            },
            null,
            false,
            true,
            queue,
            "task-1");
        return (tools, log);
    }

    [Fact]
    public async Task A_call_declared_to_claim_nothing_does_not_touch_the_queue()
    {
        using var repo = new TestRepo();
        var queue = new FakeQueue();
        var (tools, _) = Tools(repo, WithTest("git --version", []), queue);

        var result = await tools.CallAsync("test", [], CancellationToken.None);
        await tools.DisposeAsync();

        Assert.Equal(0, result.ExitCode);
        Assert.Empty(queue.Requests);
    }

    [Fact]
    public async Task A_call_with_no_claim_declared_claims_the_estimate_of_its_kind_and_records_what_it_took()
    {
        using var repo = new TestRepo();
        var data = Directory.CreateTempSubdirectory("salon-runs-").FullName;
        try
        {
            var runs = new CommandRuns(data);
            var whole = CommandKinds.Tool(ToolCommands.Test);
            runs.Record(repo.Root, whole, new MeasuredRun(200, 1_000, 1_000));
            var queue = new FakeQueue { Runs = runs };
            var (tools, _) = Tools(repo, WithTest("git --version", null), queue);

            await tools.CallAsync("test", [], CancellationToken.None);
            await tools.DisposeAsync();

            Assert.Equal(ClaimEstimate.Of(queue.Budget, runs.Of(repo.Root, whole).Take(1).ToList()), Assert.Single(queue.Requests).Claim);
            Assert.Equal(OperatingSystem.IsWindows() ? 2 : 1, runs.Of(repo.Root, whole).Count);
            Assert.Empty(runs.Of(repo.Root, CommandKinds.Tool(ToolCommands.Test, selected: true)));
        }
        finally
        {
            Directory.Delete(data, recursive: true);
        }
    }

    [Fact]
    public async Task A_claim_is_taken_for_the_command_attached_and_released_after_a_normal_exit()
    {
        using var repo = new TestRepo();
        var queue = new FakeQueue();
        var (tools, log) = Tools(repo, WithTest("git --version", Small), queue);

        var result = await tools.CallAsync("test", [], CancellationToken.None);
        await tools.DisposeAsync();

        Assert.Equal(0, result.ExitCode);
        var request = Assert.Single(queue.Requests);
        Assert.Equal(("task-1", "implement"), (request.Task, request.Step));
        Assert.Equal(Small, request.Claim);
        var claim = Assert.Single(queue.Claims);
        Assert.Equal(1, claim.Disposed);
        Assert.NotNull(claim.Attached);
        Assert.Equal([ToolCallFinished.Completed], log.OfType<ToolCallFinished>().Select(f => f.End));
    }

    [Fact]
    public async Task The_claim_is_released_after_a_timeout()
    {
        using var repo = new TestRepo();
        var queue = new FakeQueue();
        var (tools, _) = Tools(repo, WithTest(Slow, Small), queue, TimeSpan.FromMilliseconds(700));

        var result = await tools.CallAsync("test", [], CancellationToken.None);
        await tools.DisposeAsync();

        Assert.Contains("was stopped after", result.Text);
        Assert.Equal(1, Assert.Single(queue.Claims).Disposed);
    }

    [Fact]
    public async Task The_claim_is_released_after_a_stop()
    {
        using var repo = new TestRepo();
        var queue = new FakeQueue();
        var (tools, _) = Tools(repo, WithTest(Slow, Small), queue);

        var running = tools.CallAsync("test", [], CancellationToken.None);
        await Task.Delay(1000);
        await tools.DisposeAsync();
        var result = await running;

        Assert.Contains("stopped before it finished", result.Text);
        Assert.Equal(1, Assert.Single(queue.Claims).Disposed);
    }

    [Fact]
    public async Task The_claim_is_released_when_telling_the_queue_of_the_command_throws()
    {
        using var repo = new TestRepo();
        var queue = new FakeQueue { Throws = true };
        var (tools, _) = Tools(repo, WithTest("git --version", Small), queue);

        var result = await tools.CallAsync("test", [], CancellationToken.None);
        await tools.DisposeAsync();

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(1, Assert.Single(queue.Claims).Disposed);
    }

    [Fact]
    public async Task The_claim_is_released_when_starting_the_command_throws()
    {
        using var repo = new TestRepo();
        var moved = repo.Root + "-moved";
        var queue = new FakeQueue { OnClaim = () => Directory.Move(repo.Root, moved) };
        var (tools, log) = Tools(repo, WithTest("git --version", Small), queue);

        var running = tools.CallAsync("test", [], CancellationToken.None);
        try
        {
            await running.WaitAsync(TimeSpan.FromSeconds(30));
        }
        finally
        {
            if (Directory.Exists(moved))
            {
                Directory.Move(moved, repo.Root);
            }
        }

        var result = await running;
        await tools.DisposeAsync();

        Assert.Contains("could not be carried out", result.Text);
        Assert.Equal([ToolCallFinished.Failed], log.OfType<ToolCallFinished>().Select(f => f.End));
        Assert.Equal(1, Assert.Single(queue.Claims).Disposed);
    }

    [Fact]
    public async Task A_second_call_waits_while_the_first_holds_and_starts_when_it_is_released()
    {
        using var repo = new TestRepo();
        using var other = new TestRepo();
        var queue = new FakeQueue { HoldUntilReleased = true };
        var config = WithTest("git --version", Small);
        var (first, _) = Tools(repo, config, queue);
        var (second, secondLog) = Tools(other, config, queue);

        await queue.Free.WaitAsync();
        var waiting = second.CallAsync("test", [], CancellationToken.None);
        await Task.Delay(500);

        Assert.False(waiting.IsCompleted);
        Assert.Single(secondLog.OfType<ToolCallStarted>());
        Assert.Empty(secondLog.OfType<ToolCallFinished>());

        queue.Free.Release();
        var result = await waiting.WaitAsync(TimeSpan.FromSeconds(30));
        await first.DisposeAsync();
        await second.DisposeAsync();

        Assert.Equal(0, result.ExitCode);
    }

    [Fact]
    public async Task Stopping_a_step_while_a_call_is_queued_ends_the_wait_and_dispose_completes()
    {
        using var repo = new TestRepo();
        var queue = new FakeQueue { HoldUntilReleased = true };
        await queue.Free.WaitAsync();
        var (tools, log) = Tools(repo, WithTest("git --version", Small), queue);

        var waiting = tools.CallAsync("test", [], CancellationToken.None);
        await Task.Delay(300);
        await tools.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(30));
        var result = await waiting.WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Contains("stopped before it started", result.Text);
        Assert.Empty(queue.Claims);
        Assert.Equal([ToolCallFinished.Stopped], log.OfType<ToolCallFinished>().Select(f => f.End));
    }

    [Fact]
    public async Task A_call_that_waits_records_its_place_and_then_the_grant_with_the_wait()
    {
        using var repo = new TestRepo();
        var queue = new FakeQueue { HoldUntilReleased = true };
        await queue.Free.WaitAsync();
        var (tools, log) = Tools(repo, WithTest("git --version", Small), queue);

        var waiting = tools.CallAsync("test", [], CancellationToken.None);
        await queue.Waiting.WaitAsync(TimeSpan.FromSeconds(30));
        await Task.Delay(300);
        queue.Free.Release();
        await waiting.WaitAsync(TimeSpan.FromSeconds(30));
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
    public async Task A_call_that_does_not_wait_records_neither_event()
    {
        using var repo = new TestRepo();
        var (tools, log) = Tools(repo, WithTest("git --version", Small), new FakeQueue());

        await tools.CallAsync("test", [], CancellationToken.None);
        await tools.DisposeAsync();

        Assert.Empty(log.OfType<ResourceQueued>());
        Assert.Empty(log.OfType<ResourceGranted>());
    }

    [Fact]
    public async Task A_cancelled_waiting_call_records_no_grant()
    {
        using var repo = new TestRepo();
        var queue = new FakeQueue { HoldUntilReleased = true };
        await queue.Free.WaitAsync();
        var (tools, log) = Tools(repo, WithTest("git --version", Small), queue);

        var waiting = tools.CallAsync("test", [], CancellationToken.None);
        await queue.Waiting.WaitAsync(TimeSpan.FromSeconds(30));
        await tools.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(30));
        await waiting.WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Single(log.OfType<ResourceQueued>());
        Assert.Empty(log.OfType<ResourceGranted>());
    }

    [Fact]
    public async Task The_real_queue_tells_the_first_time_a_caller_is_found_waiting_and_never_when_granted_at_once()
    {
        var folder = Path.Combine(Path.GetTempPath(), "salon-tq-" + Guid.NewGuid().ToString("N"));
        try
        {
            var queue = new ResourceQueue(folder, ResourceBudget.Of(1000, 4), poll: TimeSpan.FromMilliseconds(20));
            var whole = new Dictionary<string, int> { [ResourceNames.Memory] = 1000 };
            var told = new List<QueuePlace>();

            var first = await queue.ClaimAsync(new ResourceRequest("a", "t1", "s", whole), default, told.Add);
            Assert.Empty(told);

            var second = queue.ClaimAsync(new ResourceRequest("b", "t2", "s", whole), default, told.Add);
            await Task.Delay(300);
            Assert.False(second.IsCompleted);
            Assert.Equal([new QueuePlace(1, 1)], told);

            first.Dispose();
            (await second.WaitAsync(TimeSpan.FromSeconds(30))).Dispose();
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
        using var repo = new TestRepo();
        var queue = new FakeQueue(ResourceBudget.Of(1000, 4));
        var big = new Dictionary<string, int> { [ResourceNames.Memory] = 5000 };
        var (tools, log) = Tools(repo, WithTest("git --version", big), queue);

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
    public async Task The_tool_timeout_does_not_run_while_the_call_waits()
    {
        using var repo = new TestRepo();
        var queue = new FakeQueue { Delay = TimeSpan.FromMilliseconds(1500) };
        var (tools, log) = Tools(repo, WithTest("git --version", Small), queue, TimeSpan.FromMilliseconds(1000));

        var result = await tools.CallAsync("test", [], CancellationToken.None);
        await tools.DisposeAsync();

        Assert.Equal(0, result.ExitCode);
        Assert.Equal([ToolCallFinished.Completed], log.OfType<ToolCallFinished>().Select(f => f.End));
    }

    [Fact]
    public async Task The_real_queue_grants_and_lets_go()
    {
        using var repo = new TestRepo();
        var folder = Path.Combine(Path.GetTempPath(), "salon-tq-" + Guid.NewGuid().ToString("N"));
        try
        {
            var queue = new ResourceQueue(folder, ResourceBudget.Of(1000, 4));
            var (tools, _) = Tools(repo, WithTest("git --version", Small), queue);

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
        using var repo = new TestRepo();
        var (tools, _) = Tools(repo, WithTest("git --version", Small), null);

        var result = await tools.CallAsync("test", [], CancellationToken.None);
        await tools.DisposeAsync();

        Assert.Equal(0, result.ExitCode);
        Assert.Null(new Driver(repo.Root, new Salon.Providers.Fake.FakeProvider(Script(Passing))).Resources);
    }
}
