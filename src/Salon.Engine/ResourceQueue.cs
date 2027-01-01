using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Salon.Core;

namespace Salon.Engine;

/// <summary>What a command asks for, and who is asking.</summary>
/// <param name="Owner">A name for the caller, as shown to a person.</param>
/// <param name="Head">
/// Whether the asker works for the head of a merge queue now. It is asked again at each look for as long as the claim
/// is waited for, outside the queue's lock, and says false where that cannot be told.
/// </param>
/// <param name="Takes">How long the command is expected to run once granted; null where that is not known.</param>
/// <param name="Command">The command line to be run under the claim; null where it is not said.</param>
public sealed record ResourceRequest(string Owner, string Task, string Step, IReadOnlyDictionary<string, int> Claim, Func<bool> Head, TimeSpan? Takes = null, string? Command = null);

/// <summary>A claim held or waiting for, as written in the queue's file.</summary>
public sealed record QueueEntry(
    string Id,
    string Owner,
    string Task,
    string Step,
    int ProcessId,
    DateTimeOffset? StartedAt,
    int? CommandProcessId,
    DateTimeOffset? CommandStartedAt,
    Dictionary<string, int> Claim,
    DateTimeOffset At,
    long? TakesMs = null,
    string? Command = null,
    // Of a waiter alone, and written by the waiter itself: an older salon drops it from every entry it rewrites.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool Head = false);

/// <summary>What the queue's file holds: the claims now held, and the waiters, written in the order they asked; <see cref="QueueOrder"/> gives the order they start in.</summary>
public sealed record ResourceQueueState(IReadOnlyList<QueueEntry> Claims, IReadOnlyList<QueueEntry> Waiters);

/// <summary>
/// The machine's memory and processors, lent to commands one claim at a time, across every process on the
/// machine. State is one small file in salon's data folder, beside <c>archived.json</c>, changed under a short lock
/// of its own. Waiters are taken in the order of <see cref="QueueOrder"/>, heads of merge queues first and then short
/// commands first, and the first in that order that does not fit holds the rest. A claim or a waiter whose process has gone is dropped by whoever next
/// reads the file.
/// </summary>
public sealed class ResourceQueue : IResourceQueue
{
    public const string FileName = "resource-queue.json";
    public const string LockFileName = "resource-queue.lock";

    /// <summary>How long a change to the file waits for another process's change to end. A change takes a moment.</summary>
    public static readonly TimeSpan LockWait = TimeSpan.FromSeconds(8);

    /// <summary>How long between tries at the lock.</summary>
    public static readonly TimeSpan LockRetry = TimeSpan.FromMilliseconds(25);

    /// <summary>How often a waiter looks again at whether it is first and fits.</summary>
    public static readonly TimeSpan DefaultPoll = TimeSpan.FromMilliseconds(100);

    /// <summary>How long one tool call waits in the line before it is answered that it still waits, its place kept.</summary>
    public static readonly TimeSpan CallWait = TimeSpan.FromMinutes(5);

    /// <summary>How long a place granted while no call waits on it is held for the next call.</summary>
    public static readonly TimeSpan KeptGrace = TimeSpan.FromMinutes(2);

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private readonly string _dataFolder;
    private readonly TimeProvider _time;
    private readonly TimeSpan _poll;
    private readonly IMachineReadings? _readings;
    private readonly TimeSpan _lockWait;

    /// <param name="readings">What is read of the machine to admit memory against what is free; without it only the budget decides.</param>
    /// <param name="lockWait">How long one try at the lock lasts; <see cref="LockWait"/> where null.</param>
    public ResourceQueue(string dataFolder, ResourceBudget budget, TimeProvider time, TimeSpan? poll = null, IMachineReadings? readings = null, TimeSpan? lockWait = null)
    {
        _dataFolder = dataFolder;
        _lockWait = lockWait ?? LockWait;
        Budget = budget;
        _readings = readings;
        _time = time;
        _poll = poll ?? DefaultPoll;
        FilePath = Path.Combine(dataFolder, FileName);
        Runs = new CommandRuns(dataFolder);
    }

    public string FilePath { get; }

    public ResourceBudget Budget { get; }

    /// <summary>The runs kept beside the queue, from which a claim not declared is estimated.</summary>
    public CommandRuns Runs { get; }

    /// <summary>
    /// The claims and the waiters now, without those whose processes have gone, the waiters in the order they will
    /// start. Empty when there is no file yet.
    /// </summary>
    public ResourceQueueState Read()
    {
        var state = Clean(ReadState());
        return state with { Waiters = Ordered(state.Waiters) };
    }

    /// <summary>
    /// How big the file is and when it was last written, or null when there is none: a cheap look, without opening it,
    /// for something that only wants to know whether it changed. Writes nothing and takes no lock.
    /// </summary>
    public static (long Length, DateTime Written)? Stamp(string dataFolder)
    {
        var file = new FileInfo(Path.Combine(dataFolder, FileName));
        return file.Exists ? (file.Length, file.LastWriteTimeUtc) : null;
    }

    /// <summary>
    /// Waits for the claim to fit and be first in line, and returns it held; disposing it lets it go.
    /// A claim larger than the whole budget is refused at once and never waits. Cancelling leaves the line.
    /// <paramref name="queued"/> is called when the caller is first found waiting, and again each time its place changes.
    /// A busy lock is tried again at the next poll; only a file that cannot be read or written ends the wait.
    /// </summary>
    public async Task<ResourceClaim> ClaimAsync(ResourceRequest request, CancellationToken cancel = default, Action<QueuePlace>? queued = null)
    {
        if (Budget.Refusal(request.Claim) is { } refusal)
        {
            throw new ResourceQueueException(refusal);
        }

        cancel.ThrowIfCancellationRequested();

        using var self = Process.GetCurrentProcess();
        var id = Guid.NewGuid().ToString("N");
        var entry = new QueueEntry(id, request.Owner, request.Task, request.Step, self.Id, ProcessIdentity.StartOf(self),
            null, null, new Dictionary<string, int>(request.Claim), _time.GetUtcNow(), (long?)request.Takes?.TotalMilliseconds, request.Command);

        var told = default(QueuePlace);
        var joined = false;
        var shares = new long[3];
        var lastPoll = _time.GetUtcNow();
        Lack? lacked = null;
        try
        {
            while (true)
            {
                var seen = default(QueuePlace);
                var granted = false;
                var polled = false;
                Lack? lacks = null;
                var looked = Look();
                // Asked before the lock is taken: the answer reads another file and looks at processes.
                var head = request.Head();
                try
                {
                    granted = Change(state =>
                    {
                        var mine = state.Waiters.FindIndex(w => w.Id == id);
                        if (mine < 0)
                        {
                            // Not in the line yet, or dropped as though its process had gone: it asks from the back.
                            state.Waiters.Add(entry with { Head = head });
                            joined = true;
                        }
                        else
                        {
                            // Held against what the file has, so what an older salon's rewrite dropped is written back.
                            state.Waiters[mine] = state.Waiters[mine] with { Head = head };
                        }

                        // The file keeps the order asked; the order they start in is worked out here.
                        var ordered = Ordered(state.Waiters);
                        var place = ordered.FindIndex(w => w.Id == id);
                        var held = state.Claims.Select(c => new HeldClaim(c.Claim, looked.Holds.GetValueOrDefault(c.Id))).ToList();
                        var admission = Budget.Admit(held, ordered.Select(w => (IReadOnlyDictionary<string, int>)w.Claim).ToList(), looked.Memory);
                        var admitted = admission.Admitted;
                        polled = true;
                        lacks = admission.Lacks;
                        if (!admitted.Contains(place))
                        {
                            seen = new QueuePlace(place + 1, ordered.Count, Until(state.Claims, ordered, place, admitted), admission.Lacks);
                            return false;
                        }

                        state.Waiters.RemoveAll(w => w.Id == id);
                        state.Claims.Add(entry with { At = _time.GetUtcNow() });
                        return true;
                    }, looked.Wanted);
                }
                catch (ResourceQueueBusyException)
                {
                    // The place is kept, or not yet taken: the next poll tries again.
                }

                if (polled)
                {
                    // The time since the last poll went by with the line held as that poll found it.
                    var now = _time.GetUtcNow();
                    if (lacked is { } was)
                    {
                        shares[(int)was] += (long)(now - lastPoll).TotalMilliseconds;
                    }

                    (lastPoll, lacked) = (now, granted ? null : lacks);
                }

                if (granted)
                {
                    return new ResourceClaim(this, id, request.Claim, request.Command, new WaitShares(shares[(int)Lack.BudgetMemory], shares[(int)Lack.MachineMemory], shares[(int)Lack.Processors]));
                }

                if (queued is not null && seen.Place > 0 && seen != told)
                {
                    told = seen;
                    queued(seen);
                }

                await Task.Delay(_poll, _time, cancel).ConfigureAwait(false);
            }
        }
        catch
        {
            // Cancelled, or the file went wrong: either way this caller is not waiting any more.
            try
            {
                // A waiter left behind by a process that lives on would hold the line for ever.
                if (joined)
                {
                    QueueFiles.Patiently(() => Change(state => state.Waiters.RemoveAll(w => w.Id == id) > 0));
                }
            }
            catch (ResourceQueueException)
            {
                // Its process ending drops it.
            }

            throw;
        }
    }

    /// <summary>About how long until the waiter at <paramref name="place"/> is granted, to the second above; null where that cannot be told.</summary>
    /// <param name="admitted">The places the queue would grant now.</param>
    /// <param name="ordered">The waiters in the order they start, as <see cref="Ordered"/> gives them.</param>
    private TimeSpan? Until(IReadOnlyList<QueueEntry> claims, IReadOnlyList<QueueEntry> ordered, int place, IReadOnlyList<int> admitted)
    {
        // The forecast knows the budget alone. Where the machine's free memory keeps back what the budget would admit,
        // when that memory will be free is not known.
        var byBudget = Budget.Admitted(claims.Select(c => c.Claim), ordered.Select(w => (IReadOnlyDictionary<string, int>)w.Claim).ToList());
        if (byBudget.Any(i => i <= place && !admitted.Contains(i)))
        {
            return null;
        }

        var now = _time.GetUtcNow();
        var held = claims
            .Select(c => new RunningClaim(c.Claim, c.TakesMs is { } ms && c.At + TimeSpan.FromMilliseconds(ms) > now ? c.At + TimeSpan.FromMilliseconds(ms) - now : null))
            .ToList();
        var waiters = ordered.Select(w => new WaitingClaim(w.Claim, w.TakesMs is { } ms ? TimeSpan.FromMilliseconds(ms) : null)).ToList();
        return QueueForecast.Until(Budget, held, waiters, place) is { } until ? TimeSpan.FromSeconds(Math.Ceiling(until.TotalSeconds)) : null;
    }

    private static List<QueueEntry> Ordered(IEnumerable<QueueEntry> waiters) =>
        QueueOrder.Sort(waiters, w => w.Head, w => w.At, w => w.TakesMs is { } ms ? TimeSpan.FromMilliseconds(ms) : null);

    async Task<IResourceClaim> IResourceQueue.ClaimAsync(ResourceRequest request, CancellationToken cancel, Action<QueuePlace>? queued) =>
        await ClaimAsync(request, cancel, queued).ConfigureAwait(false);

    internal void Release(string id) =>
        QueueFiles.Patiently(() => Change(state => state.Claims.RemoveAll(c => c.Id == id) + state.Waiters.RemoveAll(w => w.Id == id) > 0));

    internal void Attach(string id, int processId, DateTimeOffset? startedAt) =>
        QueueFiles.Patiently(() => Change(state =>
        {
            var at = state.Claims.FindIndex(c => c.Id == id);
            if (at < 0)
            {
                return false;
            }

            state.Claims[at] = state.Claims[at] with { CommandProcessId = processId, CommandStartedAt = startedAt };
            return true;
        }));

    internal void Rename(string id, string command) =>
        Change(state =>
        {
            var at = state.Claims.FindIndex(c => c.Id == id);
            if (at < 0)
            {
                return false;
            }

            state.Claims[at] = state.Claims[at] with { Command = command };
            return true;
        });

    /// <summary>Whether an entry is still wanted: a waiter while its owner lives, a claim while its owner or its command does.</summary>
    private static bool Wanted(QueueEntry entry, bool held)
    {
        if (ProcessIdentity.IsAlive(entry.ProcessId, entry.StartedAt))
        {
            return true;
        }

        // Only on Windows does a killed driver take its command with it; elsewhere the command goes on using what it claimed.
        return held && entry.CommandProcessId is { } command && ProcessIdentity.IsAlive(command, entry.CommandStartedAt);
    }

    /// <param name="looked">What was already found of entries, keyed by id and command; the rest are asked about here.</param>
    private static ResourceQueueState Clean(ResourceQueueState state, IReadOnlyDictionary<(string, int?), bool>? looked = null)
    {
        bool Kept(QueueEntry entry, bool held) =>
            looked is not null && looked.TryGetValue((entry.Id, entry.CommandProcessId), out var wanted) ? wanted : Wanted(entry, held);

        return new(state.Claims.Where(c => Kept(c, held: true)).ToList(), state.Waiters.Where(w => Kept(w, held: false)).ToList());
    }

    private sealed record Looked(IReadOnlyDictionary<(string, int?), bool> Wanted, IReadOnlyDictionary<string, long?> Holds, MemoryReading? Memory);

    /// <summary>
    /// Reads without the lock what a poll needs of processes and the machine, so that one poller does not keep the
    /// others out while it asks. A process found gone stays gone, and one that goes afterwards is dropped at the next
    /// poll; a claim granted afterwards has no reading, so the whole of it is kept back.
    /// </summary>
    private Looked Look()
    {
        ResourceQueueState state;
        try
        {
            state = ReadState();
        }
        catch (ResourceQueueException)
        {
            // The read under the lock decides whether the file is at fault.
            state = new([], []);
        }

        var wanted = new Dictionary<(string, int?), bool>();
        var holds = new Dictionary<string, long?>();
        foreach (var claim in state.Claims)
        {
            if (wanted[(claim.Id, claim.CommandProcessId)] = Wanted(claim, held: true))
            {
                holds[claim.Id] = _readings?.HoldsMb(claim.Id);
            }
        }

        foreach (var waiter in state.Waiters)
        {
            wanted[(waiter.Id, waiter.CommandProcessId)] = Wanted(waiter, held: false);
        }

        // Read after what the claims hold: a command that grows in between is then counted against the machine twice, not never.
        return new(wanted, holds, _readings?.Memory());
    }

    private sealed class Working
    {
        public required List<QueueEntry> Claims { get; init; }

        public required List<QueueEntry> Waiters { get; init; }
    }

    /// <summary>Under the lock: reads the file, drops what has gone, lets <paramref name="change"/> alter it, and writes it if it differs.</summary>
    private T Change<T>(Func<Working, T> change, IReadOnlyDictionary<(string, int?), bool>? looked = null)
    {
        try
        {
            Directory.CreateDirectory(_dataFolder);
            using var held = QueueFiles.Hold(_dataFolder, $"Another salon is changing the resource queue at {FilePath}. Try again.", _lockWait);
            var before = ReadState();
            var cleaned = Clean(before, looked);
            var working = new Working { Claims = [.. cleaned.Claims], Waiters = [.. cleaned.Waiters] };
            var result = change(working);

            var after = new ResourceQueueState(working.Claims, working.Waiters);
            var text = Serialize(after);
            if (text != Serialize(before))
            {
                QueueFiles.Replace(FilePath, text);
            }

            return result;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new ResourceQueueException($"The resource queue at {FilePath} could not be changed: {e.Message}");
        }
    }

    private static string Serialize(ResourceQueueState state) =>
        JsonSerializer.Serialize(new Document(state.Claims.ToList(), state.Waiters.ToList()), Json) + "\n";

    private ResourceQueueState ReadState()
    {
        string? text;
        try
        {
            text = QueueFiles.Read(FilePath);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new ResourceQueueException($"The resource queue at {FilePath} could not be read: {e.Message}");
        }

        if (text is null)
        {
            return new([], []);
        }

        try
        {
            var document = JsonSerializer.Deserialize<Document>(text, Json);
            if (document?.Claims is not { } claims || document.Waiters is not { } waiters
                || claims.Concat(waiters).Any(e => e is not { Id.Length: > 0, Claim: not null, ProcessId: > 0 }))
            {
                throw new ResourceQueueException($"The resource queue at {FilePath} cannot be understood. Mend it or delete it.");
            }

            return new(claims, waiters);
        }
        catch (JsonException e)
        {
            throw new ResourceQueueException($"The resource queue at {FilePath} cannot be understood: {e.Message} Mend it or delete it.");
        }
    }

    private sealed record Document(List<QueueEntry>? Claims, List<QueueEntry>? Waiters);
}

/// <summary>What a driver needs of the queue, so that a test may stand in for it.</summary>
public interface IResourceQueue
{
    ResourceBudget Budget { get; }

    /// <summary>Where the runs of commands are kept; null where none are, and a claim not declared is a third of the budget.</summary>
    CommandRuns? Runs => null;

    /// <summary>
    /// Waits for the claim and returns it held. Cancelling leaves the line. <paramref name="queued"/>, when given, is
    /// called when the caller is first found waiting and again each time its place changes; a claim granted at the
    /// first try never calls it.
    /// </summary>
    Task<IResourceClaim> ClaimAsync(ResourceRequest request, CancellationToken cancel = default, Action<QueuePlace>? queued = null);
}

/// <summary>
/// A waiter's place in the line: 1 for first, how many wait in all, about how long until it is granted where that can be
/// told, and what holds the line at its head.
/// </summary>
public readonly record struct QueuePlace(int Place, int Total, TimeSpan? Until = null, Lack? Lacks = null);

/// <summary>A claim held. Disposing lets it go.</summary>
public interface IResourceClaim : IDisposable
{
    /// <summary>The claim's id in the queue, from which its command's job is named.</summary>
    string Id { get; }

    /// <summary>Records the command that holds what was claimed.</summary>
    void Attach(Process command);

    /// <summary>Records the command line about to be run under the claim, which may not be the one it was asked for with.</summary>
    void Runs(string commandLine)
    {
    }

    /// <summary>How much of the wait for this claim went by with the line held by each resource; null where the queue does not tell.</summary>
    WaitShares? Waited => null;
}

/// <summary>A claim held. Disposing lets it go, and is safe to do twice.</summary>
public sealed class ResourceClaim : IResourceClaim
{
    private readonly ResourceQueue _queue;
    private int _released;
    private string? _command;

    internal ResourceClaim(ResourceQueue queue, string id, IReadOnlyDictionary<string, int> claim, string? command, WaitShares waited)
    {
        _queue = queue;
        _command = command;
        Id = id;
        Claim = claim;
        Waited = waited;
    }

    public string Id { get; }

    public WaitShares Waited { get; }

    public IReadOnlyDictionary<string, int> Claim { get; }

    /// <summary>Records the command that now holds what was claimed, so the claim outlives a killed owner for as long as the command runs.</summary>
    public void Attach(Process command) => Attach(command.Id, ProcessIdentity.StartOf(command));

    public void Attach(int processId, DateTimeOffset? startedAt)
    {
        if (Volatile.Read(ref _released) == 0)
        {
            _queue.Attach(Id, processId, startedAt);
        }
    }

    public void Runs(string commandLine)
    {
        if (commandLine == _command || Volatile.Read(ref _released) != 0)
        {
            return;
        }

        try
        {
            _queue.Rename(Id, commandLine);
            _command = commandLine;
        }
        catch (ResourceQueueException)
        {
            // Only what is shown of the claim is wrong; the command runs all the same.
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _released, 1) != 0)
        {
            return;
        }

        try
        {
            _queue.Release(Id);
        }
        catch (ResourceQueueException)
        {
            // The file would not let go of it; the owner's process ending drops it.
        }
    }
}
