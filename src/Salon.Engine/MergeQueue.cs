using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// The merge queues of this machine, one for each repository, known by its main checkout, and branch. The first
/// place is the head and stays it until it leaves or its process has gone. Behind it stand the approved landings with
/// a mend begun and not merged, then the other approved landings and the tasks, then the plans whose gate is not
/// approved, first come, first served within each.
/// </summary>
/// <remarks>
/// A call throws <see cref="MergeQueueUnavailableException"/> where the queues cannot be had just now: that is never
/// taken to mean that a queue is empty. Queues that can be read and not understood are empty.
/// </remarks>
public interface IMergeQueues
{
    /// <summary>
    /// Takes a place at the end of its group for a holder that has none. One that has a place keeps it, and the place
    /// then names this process and <paramref name="gate"/>; where that changes its group and it is not the head, it
    /// goes to the end of the new one. Puts this branch's queue in order, however it was written, and removes the
    /// other holders' places for it whose process has gone.
    /// </summary>
    /// <param name="holder"><see cref="MergePlace.Holder"/>.</param>
    /// <param name="gate">For a plan; null for a task.</param>
    MergeTurn Join(IRepository repository, string branch, string holder, MergeGate? gate);

    /// <summary>
    /// Gives up a holder's place, if it has one, whether the holder leaves or its caller knows that it has ended. It
    /// waits for as long as the lock is busy.
    /// </summary>
    void Leave(IRepository repository, string branch, string holder);

    /// <summary>The repository's queues that hold a place, as written: it changes nothing.</summary>
    IReadOnlyList<MergeQueue> Read(IRepository repository);

    /// <summary>
    /// Has the places that <paramref name="which"/> picks name a process, each where it stands. Unlike
    /// <see cref="Join"/> it removes none, so places whose process has gone keep their order.
    /// </summary>
    void Name(IRepository repository, Func<MergePlace, bool> which, int processId, DateTimeOffset? startedAt);
}

public static class MergeQueueReading
{
    /// <summary>
    /// The repository's queues as they are waited in: without the places whose process has gone, which stay in the file
    /// until the next holder joins.
    /// </summary>
    public static IReadOnlyList<MergeQueue> ReadWaited(this IMergeQueues queues, IRepository repository) =>
    [
        .. queues.Read(repository).Select(queue => queue with
        {
            Places = [.. queue.Places.Where(place => ProcessIdentity.IsAlive(place.ProcessId, place.ProcessStartedAt))],
        }),
    ];

    /// <summary>
    /// Whether a holder has the first waited place of any of the repository's queues. False for no holder, where there
    /// are no queues, and while they cannot be read.
    /// </summary>
    /// <param name="holder"><see cref="MergePlace.Holder"/>.</param>
    public static bool HeadsAQueue(this IMergeQueues? queues, IRepository repository, string? holder)
    {
        try
        {
            return queues is not null && holder is not null && queues.ReadWaited(repository)
                .Any(queue => queue.Places is [var first, ..] && string.Equals(first.Holder, holder, StringComparison.OrdinalIgnoreCase));
        }
        catch (MergeQueueUnavailableException)
        {
            return false;
        }
    }
}

/// <summary>A plan's place in the queue of the repository's branch. Where there are no queues every plan is at the head.</summary>
internal static class PlanPlace
{
    /// <summary>Takes or keeps the plan's place and says whether it is the head: never while the queue cannot be had.</summary>
    public static bool AtHead(this IMergeQueues? queues, IRepository repository, string into, Address plan, MergeGate gate)
    {
        try
        {
            return queues is null || queues.Join(repository, into, plan.ToString(), gate).Head;
        }
        catch (MergeQueueUnavailableException)
        {
            return false;
        }
    }

    /// <summary>What a plan's place says of its gate where its log stands at <paramref name="state"/>.</summary>
    /// <param name="gate">The gate the place is for where no landing is approved.</param>
    public static MergeGate GateAsLogged(PlanState state, string gate) =>
        state.Approving is { } approved
            ? new MergeGate(approved.Gate, true) { Mending = state.Mending is { Merged: null } }
            : new MergeGate(gate, false);

    /// <summary>
    /// <see cref="AtHead"/> for a caller that does not hold the plan log's lock: the place says of its approval and
    /// its mend what the log says at the join, whatever the caller read before. Never the head while the log is busy.
    /// </summary>
    /// <param name="gate">The gate the place is for where no landing is approved.</param>
    public static bool AtHeadAsLogged(this IMergeQueues? queues, IRepository repository, string into, PlanLog log, string gate)
    {
        if (queues is null)
        {
            return true;
        }

        try
        {
            // The plan log's lock is always taken before the queue's.
            return log.Between(() => queues.AtHead(repository, into, log.Plan, GateAsLogged(log.State(), gate)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Gives the plan's place up, unless its landing was approved after the event <paramref name="seq"/>: the caller,
    /// which judged by the log up to there, has not seen that approval. A place whose log is busy stays too.
    /// </summary>
    public static void GiveUpUnlessApprovedSince(this IMergeQueues? queues, IRepository repository, string into, PlanLog log, long seq)
    {
        try
        {
            log.Between(() =>
            {
                if (!log.Read().Any(e => e is LandingApproved && e.Seq > seq))
                {
                    queues.GiveUp(repository, into, log.Plan);
                }

                return true;
            });
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Gives the plan's place up. One that cannot be given up now stays, for a later look.</summary>
    public static void GiveUp(this IMergeQueues? queues, IRepository repository, string into, Address plan)
    {
        try
        {
            queues?.Leave(repository, into, plan.ToString());
        }
        catch (MergeQueueUnavailableException)
        {
        }
    }
}

/// <summary>The merge queues kept in a data folder.</summary>
public delegate IMergeQueues MergeQueuesMaker(string dataFolder);

/// <summary>The merge queues could not be read or changed just now. The same call can be made again.</summary>
public sealed class MergeQueueUnavailableException(string message) : Exception(message);

/// <summary>The merge queues, kept in one file in salon's data folder under a lock of its own.</summary>
/// <param name="lockWait">How long a call but <see cref="Leave"/> tries for the lock; ten seconds where null.</param>
public sealed class MergeQueueFile(string dataFolder, TimeSpan? lockWait = null) : IMergeQueues
{
    public const string FileName = "merge-queues.json";
    public const string LockFileName = "merge-queues.lock";

    private static readonly TimeSpan LockRetry = TimeSpan.FromMilliseconds(25);
    private static readonly StringComparison PathComparison =
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true,
    };

    private readonly string _path = Path.Combine(dataFolder, FileName);
    private readonly TimeSpan _lockWait = lockWait ?? TimeSpan.FromSeconds(10);

    public MergeTurn Join(IRepository repository, string branch, string holder, MergeGate? gate)
    {
        var root = Root(repository);
        using var self = Process.GetCurrentProcess();
        var place = new Kept(root, branch, holder, gate, self.Id, ProcessIdentity.StartOf(self));
        return Change(patient: false, places =>
        {
            // In order before the gone are removed: where the head has gone, approved work comes next, also in a
            // file that was not in order.
            var queue = InOrder(places.Where(p => Of(p, root, branch)));
            queue.RemoveAll(p => !Held(p, holder) && !ProcessIdentity.IsAlive(p.ProcessId, p.ProcessStartedAt));
            var at = queue.FindIndex(p => Held(p, holder));
            if (at == 0 || at > 0 && Rank(queue[at]) == Rank(place))
            {
                queue[at] = place;
            }
            else
            {
                if (at > 0)
                {
                    queue.RemoveAt(at);
                }

                queue.Add(place);
                queue = InOrder(queue);
            }

            var first = places.FindIndex(p => Of(p, root, branch));
            places.RemoveAll(p => Of(p, root, branch));
            places.InsertRange(first < 0 ? places.Count : first, queue);
            return new MergeTurn(queue.FindIndex(p => Held(p, holder)) + 1);
        });
    }

    public void Leave(IRepository repository, string branch, string holder)
    {
        var root = Root(repository);
        Change(patient: true, places => places.RemoveAll(p => Of(p, root, branch) && Held(p, holder)));
    }

    public IReadOnlyList<MergeQueue> Read(IRepository repository)
    {
        var root = Root(repository);
        try
        {
            return
            [
                .. Understood(QueueFiles.Read(_path))
                    .Where(p => string.Equals(p.Repository, root, PathComparison))
                    .GroupBy(p => p.Branch, StringComparer.Ordinal)
                    .Select(queue => new MergeQueue(
                        queue.Key, [.. queue.Select(p => new MergePlace(p.Holder, p.Gate, p.ProcessId, p.ProcessStartedAt))])),
            ];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new MergeQueueUnavailableException($"The merge queues at {_path} could not be read: {e.Message}");
        }
    }

    public void Name(IRepository repository, Func<MergePlace, bool> which, int processId, DateTimeOffset? startedAt)
    {
        var root = Root(repository);
        Change(patient: false, places =>
        {
            for (var at = 0; at < places.Count; at++)
            {
                var place = places[at];
                if (string.Equals(place.Repository, root, PathComparison)
                    && which(new MergePlace(place.Holder, place.Gate, place.ProcessId, place.ProcessStartedAt)))
                {
                    places[at] = place with { ProcessId = processId, ProcessStartedAt = startedAt };
                }
            }

            return 0;
        });
    }

    private static string Root(IRepository repository) => Path.GetFullPath(repository.MainRootFolder);

    private static bool Of(Kept place, string root, string branch) =>
        string.Equals(place.Repository, root, PathComparison) && string.Equals(place.Branch, branch, StringComparison.Ordinal);

    private static bool Held(Kept place, string holder) => string.Equals(place.Holder, holder, StringComparison.OrdinalIgnoreCase);

    // Lower is served sooner. A task's place has no gate and counts as approved work.
    private static int Rank(Kept place) => place.Gate switch
    {
        { Approved: false } => 2,
        { Mending: true } => 0,
        _ => 1,
    };

    /// <summary>
    /// One branch's places in the order they are served: the first stays, and behind it a stable sort puts the begun
    /// mends before the other approved work, and that before the plans not approved.
    /// </summary>
    private static List<Kept> InOrder(IEnumerable<Kept> queue)
    {
        var places = queue.ToList();
        return [.. places.Take(1), .. places.Skip(1).OrderBy(Rank)];
    }

    /// <summary>Under the lock: reads the places, lets <paramref name="change"/> alter them, and writes them if they differ.</summary>
    private T Change<T>(bool patient, Func<List<Kept>, T> change)
    {
        try
        {
            Directory.CreateDirectory(dataFolder);
            using var held = Hold(patient);
            var before = QueueFiles.Read(_path);
            var places = Understood(before);
            var unchanged = Text(places);
            var result = change(places);
            var after = Text(places);
            if (after != unchanged)
            {
                QueueFiles.Replace(_path, after);
            }

            return result;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new MergeQueueUnavailableException($"The merge queues at {_path} could not be changed: {e.Message}");
        }
    }

    private static string Text(List<Kept> places) => JsonSerializer.Serialize(new Document(places), Json) + "\n";

    // The places of a file as they stand in it; none where there is no file, or where its content is damaged.
    private static List<Kept> Understood(string? text)
    {
        if (text is null)
        {
            return [];
        }

        try
        {
            if (JsonSerializer.Deserialize<Document>(text, Json)?.Places is { } places
                && places.All(p => p is { Repository.Length: > 0, Branch.Length: > 0, Holder.Length: > 0, ProcessId: > 0 }
                    && p.Gate is null or { Gate.Length: > 0 }))
            {
                return places;
            }
        }
        catch (JsonException)
        {
        }

        return [];
    }

    private FileStream Hold(bool patient)
    {
        var path = Path.Combine(dataFolder, LockFileName);
        for (var waited = TimeSpan.Zero; ; waited += LockRetry)
        {
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            // A holder's lock goes with its process, so a patient wait ends.
            catch (IOException) when (patient || waited < _lockWait)
            {
                Thread.Sleep(LockRetry);
            }
            catch (UnauthorizedAccessException) when (waited < _lockWait)
            {
                // On Windows a file being deleted or replaced refuses for a moment.
                Thread.Sleep(LockRetry);
            }
        }
    }

    private sealed record Kept(string Repository, string Branch, string Holder, MergeGate? Gate, int ProcessId, DateTimeOffset? ProcessStartedAt);

    private sealed record Document(List<Kept>? Places);
}
