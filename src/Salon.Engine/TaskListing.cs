using System.Collections.Concurrent;
using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// A look: a plan round, or a refresh of a feed. While one is open, every <see cref="TaskArchive"/> that asks what
/// tasks a tasks folder holds shares one listing of it, and every <see cref="LandedWork"/> one reading of a
/// checkout's squashes. Nothing of a look outlives it: a closed one answers nothing.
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
    private readonly Lock _gate = new();
    private readonly TaskListing? _outer;
    private int _drops;
    private bool _closed;

    private TaskListing(TaskListing? outer) => _outer = outer;

    public static TaskListing Open() => Current.Value = new TaskListing(Current.Value);

    public void Dispose()
    {
        lock (_gate)
        {
            _closed = true;
            _listed.Clear();
            _squashes.Clear();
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
                look._listed.Clear();
                look._squashes.Clear();
            }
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
        var (whole, rest) = Take(tasks);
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

    private static (IReadOnlyList<string> Whole, IReadOnlyList<string> Short) Take(string tasks)
    {
        Taken.AddOrUpdate(tasks, 1, (_, count) => count + 1);
        var whole = new List<string>();
        var rest = new List<string>();
        foreach (var folder in new DirectoryInfo(tasks).EnumerateDirectories())
        {
            if (Validator.IsValidTaskId(folder.Name))
            {
                (HoldsBoth(folder) ? whole : rest).Add(folder.Name);
            }
        }

        whole.Sort(StringComparer.Ordinal);
        return (whole.AsReadOnly(), rest);
    }

    private static bool HoldsBoth(DirectoryInfo folder) =>
        !TaskArchive.IsLink(folder)
        && TaskArchive.IsPlainFile(new FileInfo(Path.Combine(folder.FullName, "workflow.json")))
        && TaskArchive.IsPlainFile(new FileInfo(Path.Combine(folder.FullName, "events.jsonl")));

    private sealed record Listed(DateTime Written, IReadOnlyList<string> Whole, IReadOnlyList<string> Short);
}
