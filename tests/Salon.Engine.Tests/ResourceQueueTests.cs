using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

/// <summary>
/// A data folder, and the processes the tests start in it. Every process is ended and every file deleted when the
/// test ends, whether it passed or not; the processes also end by themselves, as the probe's source says.
/// </summary>
internal sealed class QueueProbes : IDisposable
{
    public const int BudgetMb = 1000;
    public const int BudgetCpus = 4;

    private readonly string _root = Path.Combine(Path.GetTempPath(), "salon-tests", "queue-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly List<Process> _started = [];

    public QueueProbes()
    {
        Directory.CreateDirectory(Signals);
    }

    public string Data => Path.Combine(_root, "data");

    public string Signals => Path.Combine(_root, "signals");

    public ResourceQueue Queue => new(Data, ResourceBudget.Of(BudgetMb, BudgetCpus), TimeProvider.System, poll: TimeSpan.FromMilliseconds(20));

    public static IReadOnlyDictionary<string, int> Claim(int memoryMb, int cpus = 1) =>
        new Dictionary<string, int> { [ResourceNames.Memory] = memoryMb, [ResourceNames.Processors] = cpus };

    public static string ProbePath()
    {
        var output = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        var tests = output.Parent!.Parent!.Parent!.Parent!.FullName;
        return Path.Combine(tests, "QueueProbe", "bin", output.Parent.Name, output.Name, "queue-probe.dll");
    }

    public string Signal(string name) => Path.Combine(Signals, name);

    /// <summary>Starts the probe with the arguments after its mode, using this folder's data and budget.</summary>
    public Process Start(string mode, string signal, int claimMb, int holdOrJob, string? job = null)
    {
        var info = new ProcessStartInfo("dotnet") { UseShellExecute = false };
        info.ArgumentList.Add(ProbePath());
        info.ArgumentList.Add(mode);
        info.ArgumentList.Add(Data);
        info.ArgumentList.Add(BudgetMb.ToString());
        info.ArgumentList.Add(BudgetCpus.ToString());
        info.ArgumentList.Add(claimMb.ToString());
        info.ArgumentList.Add("1");
        info.ArgumentList.Add(Signal(signal));
        info.ArgumentList.Add(job ?? holdOrJob.ToString());
        return Track(Process.Start(info)!);
    }

    /// <summary>A process that does nothing but wait, which a test may give an id to.</summary>
    public Process Sleeper(string signal)
    {
        var info = new ProcessStartInfo("dotnet") { UseShellExecute = false };
        info.ArgumentList.Add(ProbePath());
        info.ArgumentList.Add("sleep");
        info.ArgumentList.Add(Signal(signal));
        return Track(Process.Start(info)!);
    }

    /// <summary>A process that records runs of a kind once <paramref name="go"/> is let go.</summary>
    public Process Recorder(string repository, string kind, int count, string go)
    {
        var info = new ProcessStartInfo("dotnet") { UseShellExecute = false };
        info.ArgumentList.Add(ProbePath());
        info.ArgumentList.Add("record");
        info.ArgumentList.Add(Data);
        info.ArgumentList.Add(repository);
        info.ArgumentList.Add(kind);
        info.ArgumentList.Add(count.ToString());
        info.ArgumentList.Add(Signal(go) + ".release");
        return Track(Process.Start(info)!);
    }

    public void LetGo(string signal) => File.WriteAllText(Signal(signal) + ".release", "");

    public long Ticks(string signal, string what) => long.Parse(File.ReadAllText(Signal(signal) + "." + what));

    public static void Kill(Process process)
    {
        process.Kill(entireProcessTree: false);
        process.WaitForExit();
    }

    public static void WaitFor(Func<bool> condition, string what, int seconds = 30)
    {
        var watch = Stopwatch.StartNew();
        while (!condition())
        {
            if (watch.Elapsed > TimeSpan.FromSeconds(seconds))
            {
                throw new TimeoutException($"Waited {seconds} seconds for {what}.");
            }

            Thread.Sleep(20);
        }
    }

    public void WaitForFile(string signal, string what) =>
        WaitFor(() => File.Exists(Signal(signal) + "." + what), $"{signal}.{what}");

    /// <summary>Has a process a test started itself ended with the rest.</summary>
    public Process Track(Process process)
    {
        _started.Add(process);
        return process;
    }

    public void Dispose()
    {
        foreach (var process in _started)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }

                process.WaitForExit();
            }
            catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
            }

            process.Dispose();
        }

        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}

/// <summary>What a waiter is told of its turn, on a clock the test moves, and what it does while the lock is busy. No process is started.</summary>
public sealed class QueueEstimateTests : IDisposable
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = new(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "estimate-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly Clock _clock = new();
    private readonly ResourceQueueTests.Readings _readings = new();

    private ResourceQueue Queue => new(_data, ResourceBudget.Of(1000, 4), _clock, readings: _readings);

    public void Dispose() => Directory.Delete(_data, recursive: true);

    [Fact]
    public async Task A_claim_that_has_outrun_its_expected_time_leaves_no_estimate()
    {
        var queue = Queue;
        using var holder = await queue.ClaimAsync(Request(600, TimeSpan.FromMinutes(3)));

        _clock.Now += TimeSpan.FromSeconds(150);
        Assert.Equal(TimeSpan.FromSeconds(30), (await Told(queue, 600)).Until);

        _clock.Now += TimeSpan.FromSeconds(90);
        Assert.Null((await Told(queue, 600)).Until);
    }

    [Fact]
    public async Task A_waiter_the_budget_would_admit_and_free_memory_keeps_back_has_no_estimate()
    {
        var queue = Queue;
        using var holder = await queue.ClaimAsync(Request(300, TimeSpan.FromMinutes(3)));
        _readings.Now = new MemoryReading(FreeMb: 500, TotalMb: 2000);

        Assert.Null((await Told(queue, 600)).Until);
    }

    [Fact]
    public async Task A_waiter_behind_one_that_free_memory_keeps_back_has_no_estimate()
    {
        var queue = Queue;
        using var holder = await queue.ClaimAsync(Request(300, TimeSpan.FromMinutes(3)));
        _readings.Now = new MemoryReading(FreeMb: 500, TotalMb: 2000);
        using var cancel = new CancellationTokenSource();
        var ahead = queue.ClaimAsync(Request(600, TimeSpan.FromSeconds(30)), cancel.Token);

        var told = await Told(queue, 600);
        cancel.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ahead);

        Assert.Equal((2, (TimeSpan?)null), (told.Place, told.Until));
    }

    [Fact]
    public async Task A_waiter_that_finds_the_lock_busy_keeps_its_place_and_is_granted_when_the_claim_frees()
    {
        var queue = Impatient;
        var holder = await queue.ClaimAsync(Request(600));
        var waiting = queue.ClaimAsync(Request(600));

        using (QueueFiles.Hold(_data, "busy"))
        {
            await Task.Delay(600);
            Assert.False(waiting.IsCompleted);
        }

        Assert.Single(queue.Read().Waiters);
        holder.Dispose();
        using var granted = await waiting.WaitAsync(Soon);
    }

    [Fact]
    public async Task A_claim_asked_for_and_one_let_go_while_the_lock_is_busy_both_go_through_once_it_is_free()
    {
        var queue = Impatient;
        var holder = await queue.ClaimAsync(Request(600));
        Task<ResourceClaim> asking;
        Task lettingGo;

        using (QueueFiles.Hold(_data, "busy"))
        {
            asking = Task.Run(() => queue.ClaimAsync(Request(600)));
            lettingGo = Task.Run(holder.Dispose);
            await Task.Delay(600);
            Assert.False(asking.IsCompleted);
            Assert.False(lettingGo.IsCompleted);
        }

        await lettingGo.WaitAsync(Soon);
        using var granted = await asking.WaitAsync(Soon);
        Assert.Equal([granted.Id], queue.Read().Claims.Select(c => c.Id));
    }

    [Fact]
    public async Task A_short_claim_that_asked_later_is_granted_before_a_long_one_and_places_and_list_say_so()
    {
        var queue = Queue;
        var holder = await queue.ClaimAsync(Request(600));
        var places = new Dictionary<string, QueuePlace>();
        var @long = queue.ClaimAsync(Request(600, TimeSpan.FromMinutes(10), "long"), queued: p => places["long"] = p);
        await WaitFor(() => queue.Read().Waiters.Count == 1);
        _clock.Now += TimeSpan.FromMinutes(1);
        var @short = queue.ClaimAsync(Request(600, TimeSpan.FromSeconds(10), "short"), queued: p => places["short"] = p);
        await WaitFor(() => queue.Read().Waiters.Count == 2 && places.ContainsKey("short"));

        Assert.Equal(["short", "long"], queue.Read().Waiters.Select(w => w.Task));
        await WaitFor(() => places["long"].Place == 2);
        Assert.Equal(1, places["short"].Place);

        holder.Dispose();
        using var one = await @short.WaitAsync(Soon);
        Assert.False(@long.IsCompleted);
        one.Dispose();
        using var two = await @long.WaitAsync(Soon);
    }

    [Fact]
    public async Task A_head_that_asked_later_is_granted_first_and_places_forecasts_and_list_say_so()
    {
        var queue = Queue;
        var holder = await queue.ClaimAsync(Request(600, TimeSpan.FromMinutes(3)));
        var places = new Dictionary<string, QueuePlace>();
        var early = queue.ClaimAsync(Request(600, TimeSpan.FromSeconds(10), "early"), queued: p => places["early"] = p);
        await WaitFor(() => queue.Read().Waiters.Count == 1);
        _clock.Now += TimeSpan.FromMinutes(1);
        var head = queue.ClaimAsync(Request(600, TimeSpan.FromMinutes(10), "head", head: () => true), queued: p => places["head"] = p);
        await WaitFor(() => queue.Read().Waiters.Count == 2 && places.ContainsKey("head"));

        Assert.Equal(["head", "early"], queue.Read().Waiters.Select(w => w.Task));
        await WaitFor(() => places["early"].Place == 2);
        Assert.Equal(1, places["head"].Place);
        Assert.True(places["early"].Until > places["head"].Until);

        holder.Dispose();
        using var one = await head.WaitAsync(Soon);
        Assert.False(early.IsCompleted);
        one.Dispose();
        using var two = await early.WaitAsync(Soon);
    }

    [Fact]
    public async Task A_waiter_moves_ahead_while_it_works_for_a_head_and_back_after_also_past_a_rewrite_that_drops_the_mark()
    {
        var queue = Queue;
        var holder = await queue.ClaimAsync(Request(600));
        var isHead = false;
        var first = queue.ClaimAsync(Request(600, task: "first"));
        await WaitFor(() => queue.Read().Waiters.Count == 1);
        var second = queue.ClaimAsync(Request(600, task: "second", head: () => isHead));
        await WaitFor(() => queue.Read().Waiters.Count == 2);
        IEnumerable<string> Waiting() => queue.Read().Waiters.Select(w => w.Task);

        isHead = true;
        await WaitFor(() => Waiting().SequenceEqual(["second", "first"]));
        Assert.Equal([holder.Id], queue.Read().Claims.Select(c => c.Id));

        // An older salon writes every entry without the member it does not know.
        using (QueueFiles.Hold(_data, "busy"))
        {
            var file = JsonNode.Parse(File.ReadAllText(queue.FilePath))!;
            var marked = file["waiters"]!.AsArray().Where(w => w!.AsObject().Remove("head")).Select(w => w!["task"]!.GetValue<string>()).ToList();
            Assert.Equal(["second"], marked);
            File.WriteAllText(queue.FilePath, file.ToJsonString());
            Assert.Equal(["first", "second"], Waiting());
        }

        await WaitFor(() => Waiting().SequenceEqual(["second", "first"]));

        isHead = false;
        await WaitFor(() => Waiting().SequenceEqual(["first", "second"]));
        using (QueueFiles.Hold(_data, "busy"))
        {
            // Left out where false, so that a queue with no head is written as it always was.
            Assert.DoesNotContain("\"head\"", File.ReadAllText(queue.FilePath));
        }

        holder.Dispose();
        using var one = await first.WaitAsync(Soon);
        Assert.False(second.IsCompleted);
        one.Dispose();
        using var two = await second.WaitAsync(Soon);
    }

    [Fact]
    public async Task A_large_claim_first_in_order_that_does_not_fit_keeps_a_smaller_later_one_waiting()
    {
        var queue = Queue;
        var holder = await queue.ClaimAsync(Request(600));
        var large = queue.ClaimAsync(Request(600, TimeSpan.FromSeconds(10), "large"));
        await WaitFor(() => queue.Read().Waiters.Count == 1);
        var small = queue.ClaimAsync(Request(300, TimeSpan.FromMinutes(1), "small"));
        await WaitFor(() => queue.Read().Waiters.Count == 2);

        await Task.Delay(300);
        Assert.Equal(["large", "small"], queue.Read().Waiters.Select(w => w.Task));
        Assert.False(small.IsCompleted);

        holder.Dispose();
        using var one = await large.WaitAsync(Soon);
        using var two = await small.WaitAsync(Soon);
    }

    [Fact]
    public async Task A_waiter_is_told_whether_the_budgets_memory_the_machines_free_memory_or_processors_keep_it()
    {
        var queue = Queue;
        using var holder = await queue.ClaimAsync(Request(600));
        Assert.Equal(Lack.BudgetMemory, (await Told(queue, 600)).Lacks);

        _readings.Now = new MemoryReading(FreeMb: 500, TotalMb: 2000);
        Assert.Equal(Lack.MachineMemory, (await Told(queue, 300)).Lacks);

        _readings.Now = new MemoryReading(FreeMb: 100_000, TotalMb: 100_000);
        using var all = await queue.ClaimAsync(Request(100, cpus: 3));
        Assert.Equal(Lack.Processors, (await Told(queue, 100, cpus: 1)).Lacks);
    }

    [Fact]
    public async Task A_wait_held_by_the_machines_free_memory_is_told_apart_at_the_grant_from_one_held_by_processors()
    {
        var queue = Queue;
        using var holder = await queue.ClaimAsync(Request(300));
        _readings.Now = new MemoryReading(FreeMb: 500, TotalMb: 2000);
        var placed = new TaskCompletionSource();
        var memory = queue.ClaimAsync(Request(600), queued: _ => placed.TrySetResult());
        await placed.Task.WaitAsync(Soon);

        // The clock moves only here, so the wait is the time the line was held by what the first waiter lacked at the last poll.
        _clock.Now += TimeSpan.FromSeconds(2);
        await Task.Delay(300);
        _readings.Now = new MemoryReading(FreeMb: 100_000, TotalMb: 100_000);
        using var granted = await memory.WaitAsync(Soon);

        Assert.Equal(new WaitShares(0, 2000, 0), granted.Waited);
    }

    [Fact]
    public async Task A_wait_held_by_processors_is_told_apart_at_the_grant_from_one_held_by_the_machines_free_memory()
    {
        var queue = Queue;
        var holder = await queue.ClaimAsync(Request(100, cpus: 4));
        var placed = new TaskCompletionSource();
        var processors = queue.ClaimAsync(Request(100), queued: _ => placed.TrySetResult());
        await placed.Task.WaitAsync(Soon);

        _clock.Now += TimeSpan.FromSeconds(3);
        await Task.Delay(300);
        holder.Dispose();
        using var granted = await processors.WaitAsync(Soon);

        Assert.Equal(new WaitShares(0, 0, 3000), granted.Waited);
    }

    private async Task WaitFor(Func<bool> condition)
    {
        var until = DateTime.UtcNow + Soon;
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < until, "Waited for the queue.");
            await Task.Delay(10);
        }
    }

    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(30);

    private ResourceQueue Impatient => new(_data, ResourceBudget.Of(1000, 4), _clock, poll: TimeSpan.FromMilliseconds(10), lockWait: TimeSpan.FromMilliseconds(30));

    /// <summary>What a claim that has to wait is first told, after which it leaves the line.</summary>
    private static async Task<QueuePlace> Told(ResourceQueue queue, int memoryMb, int cpus = 1)
    {
        using var cancel = new CancellationTokenSource();
        var told = default(QueuePlace);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => queue.ClaimAsync(Request(memoryMb, cpus: cpus), cancel.Token, place =>
        {
            told = place;
            cancel.Cancel();
        }));
        return told;
    }

    private static ResourceRequest Request(int memoryMb, TimeSpan? takes = null, string task = "t1", int cpus = 1, Func<bool>? head = null) =>
        new("a", task, "build", new Dictionary<string, int> { [ResourceNames.Memory] = memoryMb, [ResourceNames.Processors] = cpus }, head ?? (() => false), takes);
}

[Trait("Tier", "process")]
public class ResourceQueueTests
{
    /// <summary>A machine whose free memory a test sets, and whose commands hold what it says.</summary>
    internal sealed class Readings : IMachineReadings
    {
        public volatile MemoryReading? Now = new(FreeMb: 100_000, TotalMb: 100_000);

        public Dictionary<string, long> Holding { get; } = [];

        public List<string> Asked { get; } = [];

        public MemoryReading? Memory() => Now;

        public CpuReading? Cpu() => null;

        public long? CpuMs(string claimId) => null;

        public long? HoldsMb(string claimId)
        {
            lock (Asked)
            {
                Asked.Add(claimId);
                return Holding.TryGetValue(claimId, out var holds) ? holds : null;
            }
        }
    }

    [Fact]
    public async Task A_claim_that_fits_the_budget_waits_while_the_machine_has_too_little_free_and_starts_when_it_has()
    {
        using var probes = new QueueProbes();
        var readings = new Readings();
        var queue = new ResourceQueue(probes.Data, ResourceBudget.Of(QueueProbes.BudgetMb, QueueProbes.BudgetCpus), TimeProvider.System, poll: TimeSpan.FromMilliseconds(20), readings: readings);
        using var first = await queue.ClaimAsync(new ResourceRequest("a", "t1", "build", QueueProbes.Claim(300), () => false));
        readings.Holding[first.Id] = 100;

        // 1000 free, less a tenth of 2000, less 200 the first has yet to take: 600 left, where the budget leaves 700.
        readings.Now = new MemoryReading(FreeMb: 1000, TotalMb: 2000);
        var second = queue.ClaimAsync(new ResourceRequest("b", "t2", "build", QueueProbes.Claim(601), () => false));
        await Task.Delay(300);
        Assert.False(second.IsCompleted);
        Assert.Contains(first.Id, readings.Asked);

        readings.Now = new MemoryReading(FreeMb: 1001, TotalMb: 2000);
        using var granted = await second.WaitAsync(TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void The_machine_reads_its_free_memory_as_some_of_its_whole_on_windows_and_linux()
    {
        var memory = MachineReadings.Live.Memory();
        if (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux())
        {
            Assert.Null(memory);
            return;
        }

        Assert.NotNull(memory);
        Assert.InRange(memory.FreeMb, 1, memory.TotalMb);
        Assert.Null(MachineReadings.Live.HoldsMb(Guid.NewGuid().ToString("N")));
    }

    [Fact]
    public void The_machine_reads_its_processor_time_as_busy_for_some_of_it_on_windows_and_linux()
    {
        var cpu = MachineReadings.Live.Cpu();
        if (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux())
        {
            Assert.Null(cpu);
            return;
        }

        Assert.NotNull(cpu);
        Assert.InRange(cpu.BusyMs, 1, cpu.AllMs);
        Assert.Equal(Environment.ProcessorCount, cpu.Cpus);
        Assert.Null(MachineReadings.Live.CpuMs(Guid.NewGuid().ToString("N")));
    }

    [Fact]
    public async Task A_queue_given_no_readings_admits_by_the_budget_alone()
    {
        using var probes = new QueueProbes();
        using var first = await probes.Queue.ClaimAsync(new ResourceRequest("a", "t1", "build", QueueProbes.Claim(400), () => false));

        using var second = await probes.Queue.ClaimAsync(new ResourceRequest("b", "t2", "build", QueueProbes.Claim(600), () => false)).WaitAsync(TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task A_claim_that_fits_is_held_at_once_and_let_go_by_dispose_which_may_be_called_twice()
    {
        using var probes = new QueueProbes();
        var queue = probes.Queue;

        var claim = await queue.ClaimAsync(new ResourceRequest("driver", "SAL-TK-1", "test", QueueProbes.Claim(600, 2), () => false));
        var held = queue.Read().Claims.Single();

        Assert.Equal("SAL-TK-1", held.Task);
        Assert.Equal("test", held.Step);
        Assert.Equal(Environment.ProcessId, held.ProcessId);
        Assert.NotNull(held.StartedAt);
        Assert.Equal(600, held.Claim[ResourceNames.Memory]);

        claim.Dispose();
        claim.Dispose();

        Assert.Empty(queue.Read().Claims);
        Assert.Empty(queue.Read().Waiters);
    }

    [Fact]
    public async Task A_claim_that_does_not_fit_waits_until_the_one_in_the_way_is_let_go()
    {
        using var probes = new QueueProbes();
        var queue = probes.Queue;
        var first = await queue.ClaimAsync(new ResourceRequest("a", "t1", "build", QueueProbes.Claim(600), () => false));

        var second = queue.ClaimAsync(new ResourceRequest("b", "t2", "build", QueueProbes.Claim(600), () => false));
        await Task.Delay(300);
        Assert.False(second.IsCompleted);
        Assert.Equal(["t2"], queue.Read().Waiters.Select(w => w.Task));

        first.Dispose();
        using var granted = await second.WaitAsync(TimeSpan.FromMinutes(1));

        Assert.Equal(["t2"], queue.Read().Claims.Select(c => c.Task));
        Assert.Empty(queue.Read().Waiters);
    }

    [Fact]
    public async Task A_small_claim_waits_behind_a_large_one_that_is_waiting()
    {
        using var probes = new QueueProbes();
        var queue = probes.Queue;
        using var first = await queue.ClaimAsync(new ResourceRequest("a", "t1", "build", QueueProbes.Claim(600), () => false));
        var large = queue.ClaimAsync(new ResourceRequest("b", "t2", "build", QueueProbes.Claim(600), () => false));
        QueueProbes.WaitFor(() => queue.Read().Waiters.Count == 1, "the large claim to queue");

        var small = queue.ClaimAsync(new ResourceRequest("c", "t3", "build", QueueProbes.Claim(100), () => false));
        await Task.Delay(300);

        Assert.False(small.IsCompleted);
        Assert.False(large.IsCompleted);

        first.Dispose();
        using var one = await large.WaitAsync(TimeSpan.FromMinutes(1));
        using var two = await small.WaitAsync(TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task A_claim_larger_than_the_whole_budget_is_refused_and_never_joins_the_line()
    {
        using var probes = new QueueProbes();
        var queue = probes.Queue;

        var refused = await Assert.ThrowsAsync<ResourceQueueException>(
            () => queue.ClaimAsync(new ResourceRequest("a", "t1", "build", QueueProbes.Claim(6144), () => false)));

        Assert.Contains("6144", refused.Message);
        Assert.Contains("1000", refused.Message);
        Assert.Empty(queue.Read().Waiters);
        Assert.Empty(queue.Read().Claims);
    }

    [Fact]
    public async Task A_file_that_cannot_be_understood_is_refused_with_a_message_naming_it()
    {
        using var probes = new QueueProbes();
        var queue = probes.Queue;
        Directory.CreateDirectory(probes.Data);
        File.WriteAllText(queue.FilePath, "{ not json");

        var read = Assert.Throws<ResourceQueueException>(() => queue.Read());
        var claim = await Assert.ThrowsAsync<ResourceQueueException>(
            () => queue.ClaimAsync(new ResourceRequest("a", "t1", "build", QueueProbes.Claim(1), () => false)));

        Assert.Contains(queue.FilePath, read.Message);
        Assert.Contains(queue.FilePath, claim.Message);

        File.WriteAllText(queue.FilePath, "{}");
        Assert.Contains(queue.FilePath, Assert.Throws<ResourceQueueException>(() => queue.Read()).Message);
    }

    [Fact]
    public async Task A_claim_writes_its_command_to_the_queues_file()
    {
        using var probes = new QueueProbes();
        var queue = probes.Queue;

        using var claim = await queue.ClaimAsync(new ResourceRequest("a", "t1", "build", QueueProbes.Claim(1), () => false, Command: "dotnet build -m:6"));

        Assert.Contains("\"command\": \"dotnet build -m:6\"", File.ReadAllText(queue.FilePath));
        Assert.Equal("dotnet build -m:6", Assert.Single(queue.Read().Claims).Command);
    }

    [Fact]
    public void A_queue_file_whose_entries_have_no_command_still_reads()
    {
        using var probes = new QueueProbes();
        var queue = probes.Queue;
        using var self = Process.GetCurrentProcess();
        Directory.CreateDirectory(probes.Data);
        File.WriteAllText(queue.FilePath, $$"""
            { "claims": [ { "id": "a", "owner": "o", "task": "t", "step": "s", "processId": {{self.Id}}, "claim": { "memoryMb": 1 }, "at": "2026-11-29T10:00:00+00:00" } ], "waiters": [] }
            """);

        Assert.Null(Assert.Single(queue.Read().Claims).Command);
    }

    [Fact]
    public void There_is_no_queue_until_something_is_claimed()
    {
        using var probes = new QueueProbes();

        var state = probes.Queue.Read();

        Assert.Empty(state.Claims);
        Assert.Empty(state.Waiters);
        Assert.False(File.Exists(probes.Queue.FilePath));
    }

    [Fact]
    public async Task A_waiter_cancelled_by_its_token_leaves_the_line()
    {
        using var probes = new QueueProbes();
        var queue = probes.Queue;
        using var holder = await queue.ClaimAsync(new ResourceRequest("a", "t1", "build", QueueProbes.Claim(600), () => false));
        using var cancel = new CancellationTokenSource();

        var waiting = queue.ClaimAsync(new ResourceRequest("b", "t2", "build", QueueProbes.Claim(600), () => false), cancel.Token);
        QueueProbes.WaitFor(() => queue.Read().Waiters.Count == 1, "the waiter to queue");
        cancel.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
        Assert.Empty(queue.Read().Waiters);
        Assert.Single(queue.Read().Claims);
    }

    [Fact]
    public async Task A_waiter_is_told_its_place_when_first_found_waiting_and_again_when_it_moves_up()
    {
        using var probes = new QueueProbes();
        var queue = probes.Queue;
        using var holder = await queue.ClaimAsync(new ResourceRequest("a", "t1", "build", QueueProbes.Claim(600), () => false));
        using var cancelAhead = new CancellationTokenSource();
        using var cancelLast = new CancellationTokenSource();
        var told = new List<QueuePlace>();

        var ahead = queue.ClaimAsync(new ResourceRequest("b", "t2", "build", QueueProbes.Claim(600), () => false), cancelAhead.Token);
        QueueProbes.WaitFor(() => queue.Read().Waiters.Count == 1, "the first waiter to queue");
        var last = queue.ClaimAsync(new ResourceRequest("c", "t3", "build", QueueProbes.Claim(600), () => false), cancelLast.Token, place =>
        {
            lock (told)
            {
                told.Add(place);
            }
        });
        QueueProbes.WaitFor(() => { lock (told) { return told.Count == 1; } }, "the second waiter to be told its place");
        cancelAhead.Cancel();
        QueueProbes.WaitFor(() => { lock (told) { return told.Count == 2; } }, "the second waiter to be told it moved up");
        cancelLast.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ahead);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => last);
        Assert.Equal([new QueuePlace(2, 2) { Lacks = Lack.BudgetMemory }, new QueuePlace(1, 1) { Lacks = Lack.BudgetMemory }], told);
    }

    [Fact]
    public async Task A_waiter_is_told_about_when_its_turn_comes_from_how_long_the_commands_ahead_are_expected_to_take()
    {
        using var probes = new QueueProbes();
        var queue = probes.Queue;
        using var holder = await queue.ClaimAsync(new ResourceRequest("a", "t1", "build", QueueProbes.Claim(600), () => false, TimeSpan.FromMinutes(3)));
        using var cancel = new CancellationTokenSource();
        var told = new List<QueuePlace>();

        var waiting = queue.ClaimAsync(new ResourceRequest("b", "t2", "build", QueueProbes.Claim(600), () => false), cancel.Token, place =>
        {
            lock (told)
            {
                told.Add(place);
            }
        });
        QueueProbes.WaitFor(() => { lock (told) { return told.Count > 0; } }, "the waiter to be told its place");
        cancel.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);

        var first = told[0];
        Assert.Equal((1, 1), (first.Place, first.Total));
        Assert.InRange(first.Until!.Value, TimeSpan.FromMinutes(2.5), TimeSpan.FromMinutes(3));
    }

    // Crash cleanup, with real processes.

    [Fact]
    public async Task A_claimer_that_is_killed_hands_its_place_to_the_next_in_line()
    {
        using var probes = new QueueProbes();
        var queue = probes.Queue;
        var claimer = probes.Start("hold", "claimer", 600, -1);
        probes.WaitForFile("claimer", "granted");

        var next = queue.ClaimAsync(new ResourceRequest("b", "t2", "build", QueueProbes.Claim(600), () => false));
        QueueProbes.WaitFor(() => queue.Read().Waiters.Count == 1, "the next claimer to queue");
        Assert.False(next.IsCompleted);

        QueueProbes.Kill(claimer);

        using var granted = await next.WaitAsync(TimeSpan.FromMinutes(1));
        Assert.Equal(["t2"], queue.Read().Claims.Select(c => c.Task));
    }

    [Fact]
    public async Task A_waiter_that_is_killed_leaves_the_line()
    {
        using var probes = new QueueProbes();
        var queue = probes.Queue;
        using var holder = await queue.ClaimAsync(new ResourceRequest("a", "t1", "build", QueueProbes.Claim(600), () => false));
        var waiter = probes.Start("hold", "waiter", 600, -1);
        QueueProbes.WaitFor(() => queue.Read().Waiters.Count == 1, "the waiter to queue");
        Assert.Equal(waiter.Id, queue.Read().Waiters.Single().ProcessId);

        QueueProbes.Kill(waiter);

        Assert.Empty(queue.Read().Waiters);
        // And it is no longer in the way of one that asks later.
        holder.Dispose();
        using var later = await queue.ClaimAsync(new ResourceRequest("c", "t3", "build", QueueProbes.Claim(600), () => false)).WaitAsync(TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task A_claim_whose_process_id_is_now_another_process_is_dropped()
    {
        using var probes = new QueueProbes();
        var queue = probes.Queue;
        var sleeper = probes.Sleeper("other");
        QueueProbes.WaitFor(() => ProcessIdentity.StartOf(sleeper.Id) is not null, "the process to be seen");
        var started = ProcessIdentity.StartOf(sleeper.Id)!.Value;

        Entry(probes, "same", sleeper.Id, started, held: true);
        Assert.Equal(["same"], queue.Read().Claims.Select(c => c.Id));

        // The same id with the start time of some earlier process that had it.
        WriteState(queue, claims: [Entry("old-claim", sleeper.Id, started.AddHours(-1))], waiters: [Entry("old-waiter", sleeper.Id, started.AddHours(-1))]);
        Assert.Empty(queue.Read().Claims);
        Assert.Empty(queue.Read().Waiters);

        // And the claim is no longer in anyone's way.
        WriteState(queue, claims: [Entry("old-claim", sleeper.Id, started.AddHours(-1), mb: 1000)], waiters: []);
        using var granted = await queue.ClaimAsync(new ResourceRequest("a", "t1", "build", QueueProbes.Claim(1000), () => false)).WaitAsync(TimeSpan.FromMinutes(1));
    }

    /// <summary>A command that outlives its driver. Only on Windows does salon tie the two, with a job object.</summary>
    [Fact]
    public void A_held_claim_outlives_a_killed_owner_while_its_command_runs_and_is_dropped_when_the_command_ends()
    {
        using var probes = new QueueProbes();
        var queue = probes.Queue;
        var driver = probes.Start("driver", "orphan", 600, 0, job: "nojob");
        probes.WaitForFile("orphan", "granted");
        var command = int.Parse(File.ReadAllText(probes.Signal("orphan") + ".granted"));
        var held = queue.Read().Claims.Single();
        Assert.Equal(driver.Id, held.ProcessId);
        Assert.Equal(command, held.CommandProcessId);
        Assert.NotNull(held.CommandStartedAt);

        QueueProbes.Kill(driver);

        // The driver was not in a job here, so on every platform the command is left running and keeps the claim.
        Assert.True(ProcessIdentity.IsAlive(command, held.CommandStartedAt));
        Assert.Equal([probes.Signal("orphan")], queue.Read().Claims.Select(c => c.Task));

        probes.LetGo("orphan");
        QueueProbes.WaitFor(() => !ProcessIdentity.IsAlive(command, held.CommandStartedAt), "the command to end");

        Assert.Empty(queue.Read().Claims);
    }

    [Fact]
    public void A_driver_in_a_job_object_takes_its_command_with_it_on_windows_and_not_elsewhere()
    {
        using var probes = new QueueProbes();
        var queue = probes.Queue;
        var driver = probes.Start("driver", "jobbed", 600, 0, job: "job");
        probes.WaitForFile("jobbed", "granted");
        var command = int.Parse(File.ReadAllText(probes.Signal("jobbed") + ".granted"));
        var started = queue.Read().Claims.Single().CommandStartedAt;

        QueueProbes.Kill(driver);

        if (OperatingSystem.IsWindows())
        {
            // The job ends the command with the driver, so both are gone and the claim is dropped.
            QueueProbes.WaitFor(() => !ProcessIdentity.IsAlive(command, started), "the job to end the command");
            Assert.Empty(queue.Read().Claims);
        }
        else
        {
            // There is no job: the command runs on, and the claim stays until it ends.
            Assert.True(ProcessIdentity.IsAlive(command, started));
            Assert.Single(queue.Read().Claims);
            probes.LetGo("jobbed");
            QueueProbes.WaitFor(() => queue.Read().Claims.Count == 0, "the claim to be dropped");
        }
    }

    [Fact]
    public void A_claim_with_no_command_recorded_is_dropped_when_its_owner_is_gone()
    {
        using var probes = new QueueProbes();
        var queue = probes.Queue;
        var claimer = probes.Start("hold", "plain", 600, -1);
        probes.WaitForFile("plain", "granted");
        Assert.Single(queue.Read().Claims);

        QueueProbes.Kill(claimer);

        Assert.Empty(queue.Read().Claims);
    }

    [Fact]
    public async Task Attach_is_ignored_once_the_claim_is_let_go()
    {
        using var probes = new QueueProbes();
        var queue = probes.Queue;
        var claim = await queue.ClaimAsync(new ResourceRequest("a", "t1", "build", QueueProbes.Claim(600), () => false));
        using var self = Process.GetCurrentProcess();

        claim.Attach(self);
        Assert.Equal(self.Id, queue.Read().Claims.Single().CommandProcessId);

        claim.Dispose();
        claim.Attach(self);

        Assert.Empty(queue.Read().Claims);
    }

    // Contention.

    [Fact]
    public void Two_processes_that_each_claim_more_than_half_hold_in_turn_and_the_first_to_ask_holds_first()
    {
        using var probes = new QueueProbes();
        var queue = probes.Queue;

        var first = probes.Start("hold", "first", 600, 400);
        QueueProbes.WaitFor(() => queue.Read().Claims.Count + queue.Read().Waiters.Count == 1, "the first to ask");
        var second = probes.Start("hold", "second", 600, 400);

        Assert.True(first.WaitForExit(30_000), "the first process did not end");
        Assert.True(second.WaitForExit(30_000), "the second process did not end");

        Assert.Equal(0, first.ExitCode);
        Assert.Equal(0, second.ExitCode);
        var firstGranted = probes.Ticks("first", "granted");
        var firstReleased = probes.Ticks("first", "released");
        var secondGranted = probes.Ticks("second", "granted");
        var secondReleased = probes.Ticks("second", "released");
        Assert.True(firstGranted < firstReleased);
        Assert.True(firstReleased <= secondGranted, "the second held while the first still did");
        Assert.True(secondGranted < secondReleased);
        Assert.Empty(queue.Read().Claims);
    }

    // The queue's file, as a test writes it.

    private static QueueEntry Entry(string id, int processId, DateTimeOffset startedAt, int mb = 600) =>
        new(id, "test", "t", "s", processId, startedAt, null, null, new Dictionary<string, int> { [ResourceNames.Memory] = mb, [ResourceNames.Processors] = 1 }, DateTimeOffset.UtcNow);

    private static void Entry(QueueProbes probes, string id, int processId, DateTimeOffset startedAt, bool held)
    {
        var queue = probes.Queue;
        WriteState(queue, claims: held ? [Entry(id, processId, startedAt)] : [], waiters: held ? [] : [Entry(id, processId, startedAt)]);
    }

    private static void WriteState(ResourceQueue queue, QueueEntry[] claims, QueueEntry[] waiters)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(queue.FilePath)!);
        var json = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        File.WriteAllText(queue.FilePath, JsonSerializer.Serialize(new { claims, waiters }, json));
    }
}

public class ProcessIdentityTests
{
    [Fact]
    [Trait("Tier", "process")]
    public void A_process_that_has_exited_is_not_alive()
    {
        using var probes = new QueueProbes();
        var sleeper = probes.Sleeper("gone");
        QueueProbes.WaitFor(() => ProcessIdentity.StartOf(sleeper.Id) is not null, "the process to be seen");
        var started = ProcessIdentity.StartOf(sleeper.Id);
        probes.LetGo("gone");
        sleeper.WaitForExit();

        Assert.False(ProcessIdentity.IsAlive(sleeper.Id, started));
        Assert.False(ProcessIdentity.IsAlive(sleeper.Id, null));
    }

    [Fact]
    public void A_live_process_is_alive_with_its_own_start_time_or_none_written()
    {
        using var self = Process.GetCurrentProcess();
        var started = ProcessIdentity.StartOf(self);

        Assert.NotNull(started);
        Assert.True(ProcessIdentity.IsAlive(self.Id, started));
        Assert.True(ProcessIdentity.IsAlive(self.Id, started!.Value.AddMilliseconds(500)));
        Assert.True(ProcessIdentity.IsAlive(self.Id, null));
    }

    [Fact]
    public void A_process_id_with_a_different_start_time_is_another_process()
    {
        using var self = Process.GetCurrentProcess();
        var started = ProcessIdentity.StartOf(self)!.Value;

        Assert.False(ProcessIdentity.IsAlive(self.Id, started.AddHours(-1)));
        Assert.False(ProcessIdentity.IsAlive(self.Id, started.AddSeconds(2)));
    }

    [Fact]
    public void An_id_that_no_process_has_is_not_alive()
    {
        Assert.False(ProcessIdentity.IsAlive(int.MaxValue, null));
        Assert.Null(ProcessIdentity.StartOf(int.MaxValue));
    }
}

public class MachineBudgetTests : IDisposable
{
    private const long Gb = 1024L * 1024 * 1024;

    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "budget-" + Guid.NewGuid().ToString("N")[..12]);

    public MachineBudgetTests() => Directory.CreateDirectory(_data);

    public void Dispose() => Directory.Delete(_data, recursive: true);

    private string File_ => Path.Combine(_data, MachineBudget.FileName);

    [Fact]
    public void With_no_file_the_budget_is_three_quarters_of_what_the_machine_reports()
    {
        var budget = MachineBudget.Read(_data, memoryBytes: 8 * Gb, processors: 8);

        Assert.Equal(6144, budget.Of(ResourceNames.Memory));
        Assert.Equal(6, budget.Of(ResourceNames.Processors));
    }

    [Fact]
    public void With_no_file_and_no_figures_given_the_machine_is_asked_and_the_budget_is_at_least_one_of_each()
    {
        var budget = MachineBudget.Read(_data);

        Assert.True(budget.Of(ResourceNames.Memory) >= 1);
        Assert.True(budget.Of(ResourceNames.Processors) >= 1);
        Assert.True(budget.Of(ResourceNames.Processors) <= Environment.ProcessorCount);
    }

    [Fact]
    public void A_machine_with_one_processor_is_given_that_one()
    {
        Assert.Equal(1, MachineBudget.Read(_data, memoryBytes: Gb, processors: 1).Of(ResourceNames.Processors));
    }

    [Fact]
    public void A_file_overrides_the_memory_and_leaves_the_processors_to_the_machine()
    {
        File.WriteAllText(File_, """{ "memoryMb": 2048 }""");

        var budget = MachineBudget.Read(_data, memoryBytes: 8 * Gb, processors: 8);

        Assert.Equal(2048, budget.Of(ResourceNames.Memory));
        Assert.Equal(6, budget.Of(ResourceNames.Processors));
    }

    [Fact]
    public void A_file_overrides_the_processors_and_leaves_the_memory_to_the_machine()
    {
        File.WriteAllText(File_, """{ "cpus": 2 }""");

        var budget = MachineBudget.Read(_data, memoryBytes: 8 * Gb, processors: 8);

        Assert.Equal(6144, budget.Of(ResourceNames.Memory));
        Assert.Equal(2, budget.Of(ResourceNames.Processors));
    }

    [Fact]
    public void A_file_may_give_more_than_the_machine_reports()
    {
        File.WriteAllText(File_, """{ "memoryMb": 65536, "cpus": 32 }""");

        var budget = MachineBudget.Read(_data, memoryBytes: 8 * Gb, processors: 8);

        Assert.Equal(65536, budget.Of(ResourceNames.Memory));
        Assert.Equal(32, budget.Of(ResourceNames.Processors));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("[1, 2]")]
    [InlineData("""{ "memoryMb": "lots" }""")]
    [InlineData("""{ "memoryMb": 1.5 }""")]
    [InlineData("""{ "cpus": 0 }""")]
    [InlineData("""{ "gpus": 1 }""")]
    public void A_file_that_is_malformed_is_refused_with_a_message_naming_it(string text)
    {
        File.WriteAllText(File_, text);

        var refused = Assert.Throws<ResourceQueueException>(() => MachineBudget.Read(_data, memoryBytes: 8 * Gb, processors: 8));

        Assert.Contains(File_, refused.Message);
    }
}
