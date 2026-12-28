using System.Collections.Concurrent;
using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// Whether a commit's work is in a tip: the commit is behind the tip, or a squash behind the tip carried it. No
/// ancestry shows what a squash carried, so it is read from the records of ended tasks and the logs of the other
/// tasks and of plans.
/// </summary>
public sealed class LandedWork
{
    /// <param name="Commit">The squash on the repository's branch.</param>
    /// <param name="Carried">What is behind this is in the squash.</param>
    /// <param name="Join">The commit on the plan's branch that the squash is in, though not behind <paramref name="Carried"/>.</param>
    private sealed record Squash(string Commit, string Carried, string? Join);

    private static readonly ConcurrentDictionary<string, int> Stamped = new(TaskListing.PathComparer);

    /// <summary>What each log recorded, kept until the log changes: the page and the scheduler ask over and over.</summary>
    private readonly ConcurrentDictionary<string, ((long, DateTime) Stamp, IReadOnlyList<Squash> Squashes)> _kept = new();

    /// <summary>How often a log of a checkout has been asked whether it changed, in a look or outside one.</summary>
    internal static int Stamps(string checkout) => Stamped.GetValueOrDefault(Path.GetFullPath(checkout));

    /// <summary>
    /// The lookup for one use, of a commit and a tip. The logs are read when a commit is first not behind its tip, and
    /// once, so what they record later is not seen. In a look (<see cref="TaskListing"/>) that reading is the look's.
    /// A commit that is not there is in nothing unless a log names it.
    /// </summary>
    public Func<string, string, bool> In(IRepository repository) => In(repository, out _);

    /// <summary><see cref="In(IRepository)"/>.</summary>
    /// <param name="unread">Asked after a no: a log could not be opened, so what it landed may be in the tip after all.</param>
    public Func<string, string, bool> In(IRepository repository, out Func<bool> unread)
    {
        var read = new Lazy<IReadOnlyList<Squash?>>(() => Read(repository));
        unread = () => read.Value.Contains(null);
        bool Carries(Squash squash, string commit) => commit == squash.Join || repository.IsAncestor(commit, squash.Carried);
        return (commit, tip) => repository.IsAncestor(commit, tip)
            || read.Value.OfType<Squash>().Any(squash => Carries(squash, commit)
                && (repository.IsAncestor(squash.Commit, tip)
                    // A task of no plan squashed onto a plan's branch is then carried by the plan's own squash.
                    || read.Value.OfType<Squash>().Any(later => later.Join is not null && Carries(later, squash.Commit) && repository.IsAncestor(later.Commit, tip))));
    }

    /// <summary>
    /// For each of the commits, what <see cref="In"/> says of it and the tip, from whole histories: the repository is asked
    /// the same few questions however many commits, tasks and plans there are. Null is not known: the commit is not there,
    /// or a question that failed was still to settle it.
    /// </summary>
    public IReadOnlyDictionary<string, bool?> Judge(IRepository repository, IReadOnlyCollection<string> commits, string tip)
    {
        var judged = commits.Distinct().ToDictionary(commit => commit, _ => (bool?)null);
        void Settle(Func<string, bool> which, bool answer)
        {
            foreach (var commit in judged.Keys.Where(commit => judged[commit] is null && which(commit)).ToList())
            {
                judged[commit] = answer;
            }
        }

        try
        {
            var behind = repository.Behind([tip]);
            Settle(behind.Contains, true);
            if (judged.Values.All(found => found is true))
            {
                return judged;
            }

            var squashes = Read(repository).OfType<Squash>().ToList();
            var present = repository.Present([.. judged.Keys.Concat(squashes.Select(squash => squash.Carried)).Distinct()]);
            HashSet<string> CarriedBy(IEnumerable<Squash> among)
            {
                var these = among.ToList();
                string[] carried = [.. these.Select(squash => squash.Carried).Where(present.Contains).Distinct()];
                var found = new HashSet<string>(carried.Length == 0 ? [] : repository.Behind(carried), StringComparer.Ordinal);
                found.UnionWith(these.Select(squash => squash.Join).OfType<string>());
                return found;
            }

            // Only a squash with a join carries another squash, and only one deep, as in In.
            var within = CarriedBy(squashes.Where(squash => squash.Join is not null && behind.Contains(squash.Commit)));
            Settle(commit => present.Contains(commit) && within.Contains(commit), true);

            var all = CarriedBy(squashes.Where(squash => behind.Contains(squash.Commit) || within.Contains(squash.Commit)));
            Settle(commit => present.Contains(commit) && all.Contains(commit), true);
            Settle(present.Contains, false);
        }
        catch (SourceControlException)
        {
            // What was settled before the failure stands.
        }

        return judged;
    }

    /// <summary>The squashes, with a null for each log that could not be opened.</summary>
    private IReadOnlyList<Squash?> Read(IRepository repository) =>
        TaskListing.Squashes(repository.MainRootFolder, () => ReadLogs(repository));

    private IReadOnlyList<Squash?> ReadLogs(IRepository repository)
    {
        var found = new List<Squash?>();
        var checkout = Path.GetFullPath(repository.MainRootFolder);
        var archive = TaskArchive.OfMain(repository);
        foreach (var id in archive.TaskIds())
        {
            var log = archive.Events(id);
            found.AddRange(Recorded(checkout, log.Path, () => OfTask(log)));
        }

        var runs = Path.Combine(repository.MainRootFolder, PlanRuns.Folder.Replace('/', Path.DirectorySeparatorChar));
        foreach (var name in Directory.Exists(runs) ? Directory.GetDirectories(runs).Select(Path.GetFileName) : [])
        {
            if (Addresses.Parse(name!) is { Kind: Addresses.Plan } plan)
            {
                var log = new PlanLog(repository.MainRootFolder, plan);
                found.AddRange(Recorded(checkout, log.File, () => (OfPlan(log), null)));
            }
        }

        return found;
    }

    /// <summary>A log that cannot be read carries nothing: what it landed is then in a tip only by ancestry.</summary>
    /// <param name="read">The squashes, and the stamp they are kept by where it is older than the one taken here.</param>
    private IReadOnlyList<Squash?> Recorded(string checkout, string file, Func<(IReadOnlyList<Squash> Squashes, (long, DateTime)? Before)> read)
    {
        try
        {
            Stamped.AddOrUpdate(checkout, 1, (_, count) => count + 1);
            var info = new FileInfo(file);
            if (!info.Exists)
            {
                return [];
            }

            var stamp = (info.Length, info.LastWriteTimeUtc);
            if (_kept.TryGetValue(file, out var kept) && kept.Stamp == stamp)
            {
                return kept.Squashes;
            }

            var (squashes, before) = read();
            _kept[file] = (before ?? stamp, squashes);
            return squashes;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return [null];
        }
        // Json gives NotSupportedException for a line that names no kind of event.
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            return [];
        }
    }

    /// <summary>An ended task's from its record, its log not opened.</summary>
    private static (IReadOnlyList<Squash> Squashes, (long, DateTime)? Before) OfTask(EventStore log)
    {
        if (TaskRecords.KeptIn(Path.GetDirectoryName(log.Path)!, out var before) is { } record)
        {
            return (record.View.Head is { } carried ? [.. record.Squashes.Select(commit => new Squash(commit, carried, null))] : [], before);
        }

        if (log.ReadFrom(0) is not { Problem: null, Events: var events } || TaskState.Fold(events).Head is not { } head)
        {
            return ([], null);
        }

        // SquashMade is all there is of a squash cut off before Merged; a squash never moved to is behind no tip.
        return ([.. events.OfType<SquashMade>().Select(made => made.Commit)
            .Concat(events.OfType<Merged>().Where(merged => merged.Squashed).Select(merged => merged.Commit))
            .Distinct()
            .Select(commit => new Squash(commit, head, null))], null);
    }

    private static IReadOnlyList<Squash> OfPlan(PlanLog log)
    {
        // LandingSquashed is all there is of a squash cut off before LandingMerged.
        var events = log.Read();
        return [.. events.OfType<LandingSquashed>().Select(made => new Squash(made.Commit, made.Stretch, made.Join))
            .Concat(events.OfType<LandingMerged>()
                .Where(landed => landed.Stretch is not null)
                .Select(landed => new Squash(landed.Commit, landed.Stretch!, landed.Join)))
            .Distinct()];
    }
}
