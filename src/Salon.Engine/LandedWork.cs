using System.Collections.Concurrent;
using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// Whether a commit's work is in a tip: the commit is behind the tip, or a squash behind the tip carried it. No
/// ancestry shows what a squash carried, so it is read from the logs of tasks and plans.
/// </summary>
public sealed class LandedWork
{
    /// <param name="Commit">The squash on the repository's branch.</param>
    /// <param name="Carried">What is behind this is in the squash.</param>
    /// <param name="Join">The commit on the plan's branch that the squash is in, though not behind <paramref name="Carried"/>.</param>
    private sealed record Squash(string Commit, string Carried, string? Join);

    /// <summary>What each log recorded, kept until the log changes: the page and the scheduler ask over and over.</summary>
    private readonly ConcurrentDictionary<string, ((long, DateTime) Stamp, IReadOnlyList<Squash> Squashes)> _kept = new();

    /// <summary>
    /// The lookup for one use, of a commit and a tip. The logs are read when a commit is first not behind its tip, and
    /// once, so what they record later is not seen. A commit that is not there is in nothing unless a log names it.
    /// </summary>
    public Func<string, string, bool> In(IRepository repository)
    {
        var squashes = new Lazy<IReadOnlyList<Squash>>(() => Read(repository));
        bool Carries(Squash squash, string commit) => commit == squash.Join || repository.IsAncestor(commit, squash.Carried);
        return (commit, tip) => repository.IsAncestor(commit, tip)
            || squashes.Value.Any(squash => Carries(squash, commit)
                && (repository.IsAncestor(squash.Commit, tip)
                    // A task of no plan squashed onto a plan's branch is then carried by the plan's own squash.
                    || squashes.Value.Any(later => later.Join is not null && Carries(later, squash.Commit) && repository.IsAncestor(later.Commit, tip))));
    }

    private IReadOnlyList<Squash> Read(IRepository repository)
    {
        var found = new List<Squash>();
        var archive = TaskArchive.OfMain(repository);
        foreach (var id in archive.TaskIds())
        {
            var log = archive.Events(id);
            found.AddRange(Recorded(log.Path, () => OfTask(log)));
        }

        var runs = Path.Combine(repository.MainRootFolder, PlanRuns.Folder.Replace('/', Path.DirectorySeparatorChar));
        foreach (var name in Directory.Exists(runs) ? Directory.GetDirectories(runs).Select(Path.GetFileName) : [])
        {
            if (Addresses.Parse(name!) is { Kind: Addresses.Plan } plan)
            {
                var log = new PlanLog(repository.MainRootFolder, plan);
                found.AddRange(Recorded(log.File, () => OfPlan(log)));
            }
        }

        return found;
    }

    /// <summary>A log that cannot be read carries nothing: what it landed is then in a tip only by ancestry.</summary>
    private IReadOnlyList<Squash> Recorded(string file, Func<IReadOnlyList<Squash>> read)
    {
        try
        {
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

            var squashes = read();
            _kept[file] = (stamp, squashes);
            return squashes;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    private static IReadOnlyList<Squash> OfTask(EventStore log)
    {
        if (log.ReadFrom(0) is not { Problem: null, Events: var events } || TaskState.Fold(events).Head is not { } head)
        {
            return [];
        }

        // SquashMade is all there is of a squash cut off before Merged; a squash never moved to is behind no tip.
        return [.. events.OfType<SquashMade>().Select(made => made.Commit)
            .Concat(events.OfType<Merged>().Where(merged => merged.Squashed).Select(merged => merged.Commit))
            .Distinct()
            .Select(commit => new Squash(commit, head, null))];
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
