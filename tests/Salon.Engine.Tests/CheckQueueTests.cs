using System.Diagnostics;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

[Trait("Tier", "process")]
public class CheckQueueTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    // Long enough for a whole task and its git commands on a loaded machine: it only ends a test that would hang.
    private static readonly TimeSpan Hung = TimeSpan.FromMinutes(5);
    private static readonly string Slow = OperatingSystem.IsWindows() ? "ping -n 61 127.0.0.1 > nul" : "sleep 60";
    private static readonly Dictionary<string, int> Small = new() { [ResourceNames.Memory] = 100, [ResourceNames.Processors] = 1 };

    private static readonly Dictionary<string, int> Nothing = [];

    private static readonly string Lines = OperatingSystem.IsWindows()
        ? "for /L %i in (1,1,1000) do @echo 0123456789012345678901234567890123456789"
        : "for i in $(seq 1000); do echo 0123456789012345678901234567890123456789; done";

    private static SalonConfig WithBuild(string command, Dictionary<string, int>? claim) =>
        DefaultConfig with
        {
            Checks = new Dictionary<string, string> { ["build"] = command, ["test"] = PassingTest },
            CheckClaims = claim is null
                ? new Dictionary<string, IReadOnlyDictionary<string, int>> { ["test"] = Nothing }
                : new Dictionary<string, IReadOnlyDictionary<string, int>> { ["build"] = claim, ["test"] = Nothing },
        };

    private sealed class FakeClaim(FakeQueue queue) : IResourceClaim
    {
        public string Id { get; } = Guid.NewGuid().ToString("N");

        public int Disposed;
        public bool ThrowOnAttach;
        public Process? Attached;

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
        public bool Throws;
        public bool Hold;
        public readonly List<ResourceRequest> Requests = [];
        public readonly List<FakeClaim> Claims = [];
        public readonly SemaphoreSlim Released = new(0);
        public readonly SemaphoreSlim Granted = new(0);
        public readonly SemaphoreSlim Free = new(0);

        public readonly SemaphoreSlim Waiting = new(0);

        public async Task<IResourceClaim> ClaimAsync(ResourceRequest request, CancellationToken cancel = default, Action<QueuePlace>? queued = null)
        {
            lock (Requests)
            {
                Requests.Add(request);
            }

            if (Hold)
            {
                queued?.Invoke(new QueuePlace(1, 2));
                Waiting.Release();
                await Free.WaitAsync(cancel);
            }

            var claim = new FakeClaim(this) { ThrowOnAttach = Throws };
            lock (Claims)
            {
                Claims.Add(claim);
            }

            Granted.Release();
            return claim;
        }
    }

    private static async Task<(TaskResult Result, IReadOnlyList<TaskEvent> Events)> Run(TestRepo repo, IResourceQueue? queue, TimeSpan? checkTimeout = null)
    {
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        driver.Resources = queue;
        driver.CheckTimeout = checkTimeout;
        var result = await driver.StartAsync(Direct, new TaskOptions());
        return (result, repo.Events(result.TaskId));
    }

    [Fact]
    public async Task A_check_claims_attaches_and_releases_after_it_exits()
    {
        using var repo = new TestRepo(WithBuild("git --version", Small));
        var queue = new FakeQueue();

        var (_, events) = await Run(repo, queue);

        var request = Assert.Single(queue.Requests);
        Assert.Equal("check", request.Step);
        Assert.Equal(Small, request.Claim);
        Assert.Equal("git --version", request.Command);
        var claim = Assert.Single(queue.Claims);
        Assert.Equal(1, claim.Disposed);
        Assert.NotNull(claim.Attached);
        Assert.All(events.OfType<CheckResult>(), c => Assert.Equal(0, c.ExitCode));
    }

    [Fact]
    public async Task A_check_declared_to_claim_nothing_does_not_touch_the_queue()
    {
        using var repo = new TestRepo(WithBuild("git --version", Nothing));
        var queue = new FakeQueue();

        var (_, events) = await Run(repo, queue);

        Assert.Empty(queue.Requests);
        Assert.Equal(2, events.OfType<CheckResult>().Count());
    }

    [Fact]
    public async Task A_check_with_no_claim_declared_and_no_run_kept_claims_a_third_of_the_budget()
    {
        using var repo = new TestRepo(WithBuild("git --version", null));
        var queue = new FakeQueue();

        await Run(repo, queue);

        Assert.Equal(ClaimEstimate.Of(queue.Budget, []), Assert.Single(queue.Requests).Claim);
    }

    [Fact]
    public async Task A_check_with_no_claim_declared_claims_the_estimate_from_its_runs_and_records_what_it_took()
    {
        using var repo = new TestRepo(WithBuild("git --version", null));
        var data = Directory.CreateTempSubdirectory("salon-runs-").FullName;
        try
        {
            var runs = new CommandRuns(data);
            runs.Record(repo.Root, CommandKinds.Check("build"), new MeasuredRun(200, 1_000, 1_000));
            var queue = new FakeQueue { Runs = runs };

            await Run(repo, queue);

            Assert.Equal(ClaimEstimate.Of(queue.Budget, [new MeasuredRun(200, 1_000, 1_000)]), Assert.Single(queue.Requests).Claim);
            Assert.Equal(OperatingSystem.IsWindows() ? 2 : 1, runs.Of(repo.Root, CommandKinds.Check("build")).Count);
        }
        finally
        {
            Directory.Delete(data, recursive: true);
        }
    }

    [Fact]
    public async Task A_driver_with_no_queue_runs_a_claiming_check_at_once()
    {
        using var repo = new TestRepo(WithBuild("git --version", Small));

        var (_, events) = await Run(repo, null);

        Assert.All(events.OfType<CheckResult>(), c => Assert.Equal(0, c.ExitCode));
        Assert.Equal(2, events.OfType<CheckResult>().Count());
    }

    [Fact]
    public async Task The_claim_is_released_when_telling_the_queue_of_the_command_throws()
    {
        using var repo = new TestRepo(WithBuild("git --version", Small));
        var queue = new FakeQueue { Throws = true };

        var (_, events) = await Run(repo, queue);

        Assert.Equal(0, events.OfType<CheckResult>().First().ExitCode);
        Assert.Equal(1, Assert.Single(queue.Claims).Disposed);
    }

    [Fact]
    public async Task A_check_past_its_timeout_is_run_once_more_recorded_as_minus_one_with_the_reason_and_releases_each_claim()
    {
        using var repo = new TestRepo(WithBuild(Slow, Small));
        var queue = new FakeQueue();

        var (result, events) = await Run(repo, queue, TimeSpan.FromMilliseconds(700));

        var check = Assert.Single(events.OfType<CheckResult>());
        Assert.Equal(-1, check.ExitCode);
        Assert.Contains("stopped after", check.Output);
        Assert.NotNull(check.Rerun?.Fault);
        Assert.NotNull(check.Rerun.FaultAgain);
        var finished = events.OfType<StepFinished>().Single(f => f.StepId == "check");
        Assert.False(finished.Succeeded);
        Assert.True(finished.Faulted);
        Assert.Equal(2, queue.Requests.Count);
        Assert.Equal([1, 1], queue.Claims.Select(c => c.Disposed));
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
    }

    [Fact]
    public async Task Stopping_the_task_ends_a_running_check_as_interrupted_and_releases()
    {
        using var repo = new TestRepo(WithBuild(Slow, Small));
        var queue = new FakeQueue();
        using var stop = new CancellationTokenSource();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        driver.Resources = queue;

        var running = driver.StartAsync(Direct, new TaskOptions(), stop.Token);
        await queue.Granted.WaitAsync(Hung);
        await Task.Delay(500);
        await stop.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running.WaitAsync(Hung));
        var events = repo.Events(TaskIdOf(repo));
        Assert.Empty(events.OfType<CheckResult>());
        Assert.DoesNotContain(events.OfType<StepFinished>(), f => f.StepId == "check");
        Assert.Equal(1, Assert.Single(queue.Claims).Disposed);
    }

    [Fact]
    public async Task Stopping_the_task_ends_a_queued_check_without_starting_it()
    {
        using var repo = new TestRepo(WithBuild("git --version", Small));
        var queue = new FakeQueue { Hold = true };
        using var stop = new CancellationTokenSource();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        driver.Resources = queue;

        var running = driver.StartAsync(Direct, new TaskOptions(), stop.Token);
        while (true)
        {
            lock (queue.Requests)
            {
                if (queue.Requests.Count > 0)
                {
                    break;
                }
            }

            await Task.Delay(50);
        }

        await stop.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running.WaitAsync(Hung));
        Assert.Empty(queue.Claims);
        Assert.Empty(repo.Events(TaskIdOf(repo)).OfType<CheckResult>());
    }

    [Fact]
    public async Task A_second_check_waits_for_the_first_to_release()
    {
        using var repo = new TestRepo(WithBuild("git --version", Small));
        var queue = new FakeQueue { Hold = true };

        var running = Run(repo, queue);
        Assert.True(await queue.Waiting.WaitAsync(Hung));
        await Task.Delay(2500);

        Assert.False(running.IsCompleted);
        Assert.Empty(queue.Claims);

        queue.Free.Release(10);
        var (_, events) = await running.WaitAsync(Hung);
        Assert.Equal(0, events.OfType<CheckResult>().First().ExitCode);
    }

    [Fact]
    public async Task A_claim_larger_than_the_budget_fails_the_check_at_once_with_both_numbers()
    {
        var big = new Dictionary<string, int> { [ResourceNames.Memory] = 5000 };
        using var repo = new TestRepo(WithBuild("git --version", big));
        var queue = new FakeQueue(ResourceBudget.Of(1000, 4));

        var (result, events) = await Run(repo, queue);

        var check = Assert.Single(events.OfType<CheckResult>());
        Assert.Equal(-1, check.ExitCode);
        Assert.Contains("5000", check.Output);
        Assert.Contains("1000", check.Output);
        Assert.Empty(queue.Requests);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
    }

    [Fact]
    public async Task A_check_keeps_all_its_output_and_a_tool_call_clips_it()
    {
        using var repo = new TestRepo(WithBuild(Lines, null));

        var (_, events) = await Run(repo, null);

        var output = events.OfType<CheckResult>().First(c => c.Name == "build").Output;
        Assert.True(output.Length > 30_000, $"{output.Length} characters");
        Assert.DoesNotContain("characters removed", output);

        var clipped = await ToolProcess.RunShellAsync(Lines, repo.Root, TimeSpan.FromMinutes(1), CancellationToken.None);
        Assert.Contains("characters removed", clipped.Output);
        Assert.True(clipped.Output.Length < 21_000);
    }

    [Fact]
    public async Task Two_drivers_sharing_the_queue_file_run_whole_budget_checks_one_after_the_other()
    {
        // Two drivers in this process over one queue file, not two processes: the queue is the file's.
        var folder = Path.Combine(Path.GetTempPath(), "salon-cq-" + Guid.NewGuid().ToString("N"));
        var log = Path.Combine(folder, "marks.txt");
        Directory.CreateDirectory(folder);
        var whole = new Dictionary<string, int> { [ResourceNames.Memory] = 1000, [ResourceNames.Processors] = 4 };
        var command = OperatingSystem.IsWindows()
            ? $"echo start>>\"{log}\" & ping -n 3 127.0.0.1 > nul & echo end>>\"{log}\""
            : $"echo start>>'{log}'; sleep 2; echo end>>'{log}'";
        using var first = new TestRepo(WithBuild(command, whole));
        using var second = new TestRepo(WithBuild(command, whole));
        try
        {
            var budget = ResourceBudget.Of(1000, 4);
            var one = Run(first, new ResourceQueue(Path.Combine(folder, "q"), budget));
            var two = Run(second, new ResourceQueue(Path.Combine(folder, "q"), budget));
            await Task.WhenAll(one, two).WaitAsync(TimeSpan.FromMinutes(3));

            Assert.Equal(["start", "end", "start", "end"], File.ReadAllLines(log).Select(l => l.Trim()));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public async Task A_check_that_waits_records_its_place_and_then_the_grant_with_the_wait()
    {
        using var repo = new TestRepo(WithBuild("git --version", Small));
        var queue = new FakeQueue { Hold = true };

        var running = Run(repo, queue);
        await queue.Waiting.WaitAsync(Hung);
        await Task.Delay(300);
        queue.Free.Release(10);
        var (_, events) = await running.WaitAsync(Hung);

        var queued = Assert.Single(events.OfType<ResourceQueued>());
        Assert.Equal(("check", "build", null), (queued.StepId, queued.Check, queued.Call));
        Assert.Equal((1, 2), (queued.Place, queued.Total));
        Assert.Equal(Small, queued.Claim);
        var granted = Assert.Single(events.OfType<ResourceGranted>());
        Assert.Equal("build", granted.Check);
        Assert.True(granted.WaitedMs >= 200, $"{granted.WaitedMs} ms");
        Assert.True(queued.Seq < granted.Seq);
        Assert.True(granted.Seq < events.OfType<CheckResult>().First(c => c.Name == "build").Seq);
    }

    [Fact]
    public async Task A_check_that_does_not_wait_records_neither_event()
    {
        using var repo = new TestRepo(WithBuild("git --version", Small));

        var (_, events) = await Run(repo, new FakeQueue());

        Assert.Empty(events.OfType<ResourceQueued>());
        Assert.Empty(events.OfType<ResourceGranted>());
    }

    [Fact]
    public async Task A_cancelled_waiting_check_records_no_grant()
    {
        using var repo = new TestRepo(WithBuild("git --version", Small));
        var queue = new FakeQueue { Hold = true };
        using var stop = new CancellationTokenSource();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        driver.Resources = queue;

        var running = driver.StartAsync(Direct, new TaskOptions(), stop.Token);
        await queue.Waiting.WaitAsync(Hung);
        await stop.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running.WaitAsync(Hung));
        var events = repo.Events(TaskIdOf(repo));
        Assert.Single(events.OfType<ResourceQueued>());
        Assert.Empty(events.OfType<ResourceGranted>());
    }

    private static string TaskIdOf(TestRepo repo) =>
        new DirectoryInfo(repo.TasksDirectory).GetDirectories().Single().Name;
}
