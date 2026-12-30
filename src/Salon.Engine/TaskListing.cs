using System.Collections.Concurrent;
using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// A look: a plan round, or a refresh of a feed. While one is open, every <see cref="TaskArchive"/> that asks what
/// tasks a tasks folder holds shares one listing of it, and every <see cref="LandedWork"/> one reading of a
/// checkout's squashes. A look that shares records also shares each task's record, and what it found of links, so
/// that only a look in which no task's log is written to may share them. Nothing of a look outlives it but what it
/// is given a <see cref="WholeFolders"/> to keep: a closed one answers nothing.
/// </summary>
internal sealed class TaskListing : IDisposable
{
    /// <summary>
    /// A file system's clock moves in steps, of two seconds on the coarsest, so a second change within a step leaves
    /// the same time. What was read this soon after a change is not trusted to that time, and so is not kept.
    /// </summary>
    internal static readonly TimeSpan Settled = TimeSpan.FromSeconds(2);

    private static readonly AsyncLocal<TaskListing?> Current = new();
    internal static readonly StringComparer PathComparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    private static readonly ConcurrentDictionary<string, int> Taken = new(PathComparer);

    // By the tasks folder: one look covers several repositories, and archives stand on different checkouts.
    private readonly Dictionary<string, Listed> _listed = new(PathComparer);
    // By the main checkout's folder.
    private readonly Dictionary<string, object> _squashes = new(PathComparer);
    // By the task's folder.
    private readonly Dictionary<string, (TaskRecord? Record, (long Length, DateTime Written)? Before)> _records = new(PathComparer);
    // By the folder asked about.
    private readonly Dictionary<string, bool> _linked = new(PathComparer);
    private readonly Lock _gate = new();
    private readonly TaskListing? _outer;
    private readonly bool _sharesRecords;
    private readonly WholeFolders? _known;
    private int _drops;
    private bool _closed;

    private TaskListing(TaskListing? outer, bool sharesRecords, WholeFolders? known) => (_outer, _sharesRecords, _known) = (outer, sharesRecords, known);

    /// <param name="known">The folders taken to hold their files still without being asked, where they are still listed.</param>
    public static TaskListing Open(bool sharingRecords = false, WholeFolders? known = null) => Current.Value = new TaskListing(Current.Value, sharingRecords, known);

    public void Dispose()
    {
        lock (_gate)
        {
            _closed = true;
            Clear();
        }

        Current.Value = _outer;
    }

    /// <summary>Begins work that must answer nothing from the look: what may outlive it, or an act that changes tasks.</summary>
    public static T Apart<T>(Func<T> begin)
    {
        var look = Current.Value;
        Current.Value = null;
        try
        {
            return begin();
        }
        finally
        {
            Current.Value = look;
        }
    }

    /// <summary>
    /// Drops what is shared, so that the next call reads again. A lock that decides an act calls it once the lock is
    /// held, so that nothing is judged from what was read before the lock.
    /// </summary>
    public static void Drop()
    {
        for (var look = Current.Value; look is not null; look = look._outer)
        {
            lock (look._gate)
            {
                look._drops++;
                look.Clear();
            }
        }
    }

    private void Clear()
    {
        _listed.Clear();
        _squashes.Clear();
        _records.Clear();
        _linked.Clear();
    }

    /// <summary>
    /// The record of the task in a folder: in a look that shares records, what <paramref name="open"/> first gave it,
    /// that there was none included; else what it gives now.
    /// </summary>
    /// <param name="before">
    /// The size and last write of the task's log as they were before the shared record was read: whoever keeps what it
    /// made of the record keeps it by these, so that a line written since is seen at the next look. Null where there
    /// is no record or none is shared, and the reader's own stamp then holds.
    /// </param>
    internal static TaskRecord? Record(string folder, Func<TaskRecord?> open, out (long Length, DateTime Written)? before)
    {
        before = null;
        if (Current.Value is not { _sharesRecords: true } look)
        {
            return open();
        }

        folder = Path.GetFullPath(folder);
        int drops;
        lock (look._gate)
        {
            if (look._records.TryGetValue(folder, out var kept))
            {
                before = kept.Before;
                return kept.Record;
            }

            drops = look._drops;
        }

        // Taken before the record is read.
        var log = new FileInfo(Path.Combine(folder, "events.jsonl"));
        (long, DateTime)? stamp = log.Exists ? (log.Length, log.LastWriteTimeUtc) : null;
        var record = open();
        before = record is null ? null : stamp;
        lock (look._gate)
        {
            if (!look._closed && look._drops == drops)
            {
                look._records[folder] = (record, before);
            }
        }

        return record;
    }

    /// <summary>
    /// The size and last write of the log in a folder as they were before the record the look shares of it was read;
    /// null where it shares none.
    /// </summary>
    internal static (long Length, DateTime Written)? SharedBefore(string folder)
    {
        if (Current.Value is not { _sharesRecords: true } look)
        {
            return null;
        }

        lock (look._gate)
        {
            return look._records.TryGetValue(Path.GetFullPath(folder), out var kept) ? kept.Before : null;
        }
    }

    /// <summary>A record has been written in this folder, so that none found there before is served.</summary>
    internal static void Forget(string folder)
    {
        folder = Path.GetFullPath(folder);
        for (var look = Current.Value; look is not null; look = look._outer)
        {
            lock (look._gate)
            {
                look._records.Remove(folder);
            }
        }
    }

    /// <summary>
    /// Whether a folder is, or stands under, a link: in a look that shares records, what <paramref name="check"/>
    /// first found of it; else what it finds now.
    /// </summary>
    internal static bool Linked(string folder, Func<bool> check)
    {
        if (Current.Value is not { _sharesRecords: true } look)
        {
            return check();
        }

        lock (look._gate)
        {
            if (look._linked.TryGetValue(folder, out var found))
            {
                return found;
            }

            found = check();
            if (!look._closed)
            {
                look._linked[folder] = found;
            }

            return found;
        }
    }

    /// <summary>
    /// The squashes a checkout's logs record: in a look, what <paramref name="read"/> first gave it; else what it
    /// gives now. A reading during which the look drops what it shares may lack what was then written, and is not kept.
    /// </summary>
    internal static IReadOnlyList<T> Squashes<T>(string checkout, Func<IReadOnlyList<T>> read)
    {
        if (Current.Value is not { } look)
        {
            return read();
        }

        checkout = Path.GetFullPath(checkout);
        int drops;
        lock (look._gate)
        {
            // Closing empties it, so a closed look finds nothing here.
            if (look._squashes.TryGetValue(checkout, out var kept))
            {
                return (IReadOnlyList<T>)kept;
            }

            drops = look._drops;
        }

        // Read with the gate free, so that no drop waits on the logs.
        var made = read();
        lock (look._gate)
        {
            if (!look._closed && look._drops == drops)
            {
                look._squashes[checkout] = made;
            }
        }

        return made;
    }

    /// <summary>How often a tasks folder has been listed, in a look or outside one.</summary>
    internal static int Listings(string tasks) => Taken.GetValueOrDefault(Path.GetFullPath(tasks));

    /// <summary>
    /// The ids of the folders under a tasks folder that hold a plain workflow and event log, in order. The caller has
    /// found the folder there, and no link.
    /// </summary>
    internal static IReadOnlyList<string> Of(string tasks)
    {
        tasks = Path.GetFullPath(tasks);
        if (Current.Value is { } look)
        {
            lock (look._gate)
            {
                if (!look._closed)
                {
                    return look.Shared(tasks);
                }
            }
        }

        return Take(tasks).Whole;
    }

    private IReadOnlyList<string> Shared(string tasks)
    {
        // Asked before listing, so that a folder made meanwhile leaves a time other than the one kept.
        var written = Directory.GetLastWriteTimeUtc(tasks);
        if (_listed.TryGetValue(tasks, out var kept) && kept.Written == written)
        {
            // A file made inside a folder does not move the tasks folder's time, so those left out are asked again.
            var since = kept.Short.Where(id => HoldsBoth(new DirectoryInfo(Path.Combine(tasks, id)))).ToList();
            return since.Count == 0 ? kept.Whole : [.. kept.Whole.Concat(since).Order(StringComparer.Ordinal)];
        }

        var settled = DateTime.UtcNow - written > Settled;
        var (whole, rest) = Take(tasks, _known);
        if (settled)
        {
            _listed[tasks] = new Listed(written, whole, rest);
        }
        else
        {
            _listed.Remove(tasks);
        }

        return whole;
    }

    private static (IReadOnlyList<string> Whole, IReadOnlyList<string> Short) Take(string tasks, WholeFolders? known = null)
    {
        Taken.AddOrUpdate(tasks, 1, (_, count) => count + 1);
        var before = known?.Of(tasks);
        var whole = new List<string>();
        var rest = new List<string>();
        foreach (var folder in new DirectoryInfo(tasks).EnumerateDirectories())
        {
            if (Validator.IsValidTaskId(folder.Name))
            {
                (before?.Contains(folder.Name) == true && !TaskArchive.IsLink(folder) || HoldsBoth(folder) ? whole : rest).Add(folder.Name);
            }
        }

        whole.Sort(StringComparer.Ordinal);
        known?.Keep(tasks, whole);
        return (whole.AsReadOnly(), rest);
    }

    private static bool HoldsBoth(DirectoryInfo folder) =>
        !TaskArchive.IsLink(folder)
        && TaskArchive.IsPlainFile(new FileInfo(Path.Combine(folder.FullName, "workflow.json")))
        && TaskArchive.IsPlainFile(new FileInfo(Path.Combine(folder.FullName, "events.jsonl")));

    /// <summary>The task folders found to hold a workflow and a log, kept from one look to the next until forgotten.</summary>
    internal sealed class WholeFolders
    {
        private readonly Dictionary<string, HashSet<string>> _whole = new(PathComparer);

        public void Forget() => _whole.Clear();

        internal HashSet<string>? Of(string tasks) => _whole.GetValueOrDefault(tasks);

        internal void Keep(string tasks, IEnumerable<string> ids) => _whole[tasks] = [.. ids];
    }

    private sealed record Listed(DateTime Written, IReadOnlyList<string> Whole, IReadOnlyList<string> Short);
}
