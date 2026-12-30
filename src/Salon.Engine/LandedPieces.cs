using System.Collections.Concurrent;
using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>One landing of salon's: a task of no plan merged, or a plan's landing at a gate.</summary>
/// <param name="At">When the merge was recorded.</param>
/// <param name="Commit">The merge commit: where the branch landed in stood with the work in it.</param>
/// <param name="From">The landing's change lies between this and <paramref name="To"/>.</param>
/// <param name="Paths">What changed, without salon's records of tasks and plans; never empty.</param>
/// <param name="Summaries">The summaries of the work's tasks that are committed in <paramref name="Commit"/>.</param>
public sealed record LandedPiece(
    DateTimeOffset At, string Commit, string From, string To, IReadOnlyList<string> Paths, string Address, string Title, IReadOnlyList<string> Summaries)
{
    /// <summary>The Specialist that delegated the task of no plan that landed; null for a plan's landing.</summary>
    public string? Specialist { get; init; }
}

/// <summary>What salon landed, one piece for each landing, as the logs of tasks and plans record it.</summary>
public sealed class LandedPieces
{
    private static readonly string[] Records = ["docs/salon/tasks/", $"{PlanRuns.Folder}/"];

    /// <param name="Seq">The event that records the landing, in its log.</param>
    private abstract record Landing(long Seq, DateTimeOffset At, string Commit, string Address, IReadOnlyList<string> Tasks);

    private sealed record TaskLanding(
        long Seq, DateTimeOffset At, string Commit, string Address, string TaskId, string Title, string Base, string Head, bool Squashed,
        string? Specialist)
        : Landing(Seq, At, Commit, Address, [TaskId]);

    private sealed record GateLanding(
        long Seq, DateTimeOffset At, string Commit, string Address, IReadOnlyList<string> Tasks, string From, string? Document)
        : Landing(Seq, At, Commit, Address, Tasks);

    /// <summary>What each log recorded, kept until the log changes: the listing is asked often.</summary>
    private readonly ConcurrentDictionary<string, ((long, DateTime) Stamp, IReadOnlyList<Landing> Landings)> _kept = new();

    /// <summary>
    /// What the repository said of each landing, which no later commit changes; null where it is no piece. A question
    /// that failed is not kept.
    /// </summary>
    private readonly ConcurrentDictionary<(string Log, long Seq, string Commit), LandedPiece?> _pieces = new();

    /// <summary>
    /// The pieces landed after <paramref name="after"/> that <paramref name="tip"/>, a commit's full id, holds, oldest
    /// first. A log that cannot be read and a landing whose commits are gone give none. Throws
    /// <see cref="SourceControlException"/> where the repository cannot say what the tip holds.
    /// </summary>
    public IReadOnlyList<LandedPiece> Since(IRepository repository, DateTimeOffset after, string tip)
    {
        var later = Read(repository).Where(read => read.Landing.At > after).ToList();
        if (later.Count == 0)
        {
            return [];
        }

        var held = repository.Behind([tip]);
        var found = new List<LandedPiece>();
        foreach (var (log, landing) in later.Where(read => held.Contains(read.Landing.Commit)))
        {
            try
            {
                if (Kept(repository, log, landing) is { } piece)
                {
                    found.Add(piece);
                }
            }
            catch (SourceControlException)
            {
            }
        }

        return [.. found.OrderBy(piece => piece.At)];
    }

    /// <summary>
    /// The pieces whose merge commit is <paramref name="commit"/>, a full id, oldest first, on any branch. There are
    /// several where a later task's work was found merged there already. Throws <see cref="SourceControlException"/>
    /// where a landing's commits cannot be read.
    /// </summary>
    public IReadOnlyList<LandedPiece> At(IRepository repository, string commit) =>
    [
        .. Read(repository).Where(read => read.Landing.Commit == commit)
            .Select(read => Kept(repository, read.Log, read.Landing))
            .OfType<LandedPiece>()
            .OrderBy(piece => piece.At),
    ];

    private LandedPiece? Kept(IRepository repository, string log, Landing landing)
    {
        var key = (log, landing.Seq, landing.Commit);
        return _pieces.TryGetValue(key, out var piece) ? piece : _pieces[key] = Piece(repository, landing);
    }

    private static LandedPiece? Piece(IRepository repository, Landing landing)
    {
        string from, to, title;
        if (landing is GateLanding plan)
        {
            // A merge found made already: its From holds the landing, and whatever came after it.
            if (repository.IsAncestor(plan.Commit, plan.From))
            {
                return null;
            }

            (from, to) = (plan.From, plan.Commit);
            title = plan.Document is { } document ? PlanView.TitleOf(repository.ReadFileAt(plan.Commit, document) ?? "") : "";
        }
        else
        {
            var task = (TaskLanding)landing;
            var parents = repository.Describe(task.Commit).Parents;
            (from, to) = task.Squashed || (parents is [_, var second] && second == task.Head)
                ? (parents[0], task.Commit)
                // Moved up with no merge commit, or found there already: the merge commit does not bound the work.
                : (task.Base, task.Head);
            title = task.Title;
        }

        string[] paths = [.. repository.PathsChanged(from, to).Where(path => !Records.Any(folder => path.StartsWith(folder, StringComparison.Ordinal)))];
        return paths.Length == 0 ? null : new LandedPiece(
            landing.At, landing.Commit, from, to, paths, landing.Address, title,
            [.. landing.Tasks.Select(id => Driver.RecordPath(id, "summary.md")).Where(path => repository.FileExistsAt(landing.Commit, path))])
        {
            Specialist = (landing as TaskLanding)?.Specialist,
        };
    }

    private IEnumerable<(string Log, Landing Landing)> Read(IRepository repository)
    {
        var found = new List<(string, Landing)>();
        var archive = TaskArchive.OfMain(repository);
        foreach (var id in archive.TaskIds())
        {
            var log = archive.Events(id);
            found.AddRange(Recorded(log.Path, () => OfTask(id, log)).Select(landing => (log.Path, landing)));
        }

        var runs = Path.Combine(repository.MainRootFolder, PlanRuns.Folder.Replace('/', Path.DirectorySeparatorChar));
        foreach (var name in Directory.Exists(runs) ? Directory.GetDirectories(runs).Select(Path.GetFileName) : [])
        {
            if (Addresses.Parse(name!) is { Kind: Addresses.Plan } plan)
            {
                var log = new PlanLog(repository.MainRootFolder, plan);
                found.AddRange(Recorded(log.File, () => OfPlan(plan, log)).Select(landing => (log.File, landing)));
            }
        }

        return found;
    }

    /// <param name="read">The landings; null where the log could not be read whole, which is then read again.</param>
    private IReadOnlyList<Landing> Recorded(string file, Func<IReadOnlyList<Landing>?> read)
    {
        try
        {
            var info = new FileInfo(file);
            if (!info.Exists)
            {
                return [];
            }

            // Taken before the read, so that a write made during it is read by the next call.
            var stamp = (info.Length, info.LastWriteTimeUtc);
            if (_kept.TryGetValue(file, out var kept) && kept.Stamp == stamp)
            {
                return kept.Landings;
            }

            if (read() is not { } landings)
            {
                return [];
            }

            _kept[file] = (stamp, landings);
            return landings;
        }
        // Json gives NotSupportedException for a line that names no kind of event.
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return [];
        }
    }

    private static IReadOnlyList<Landing>? OfTask(string id, EventStore log)
    {
        if (log.ReadFrom(0) is not { Problem: null, Events: var events })
        {
            return null;
        }

        var state = TaskState.Fold(events);
        if (state is not { Plan: null, BaseCommit: { } began, Head: { } head } || events.OfType<Merged>().LastOrDefault() is not { } merged
            // Recorded as squashed with no commit made: the squash would have changed nothing.
            || (merged.Squashed && !events.OfType<SquashMade>().Any(made => made.Commit == merged.Commit)))
        {
            return [];
        }

        return [new TaskLanding(
            merged.Seq, merged.At, merged.Commit, state.Address ?? id, id, state.Name ?? state.Description, began, head, merged.Squashed,
            state.Specialist)];
    }

    private static IReadOnlyList<Landing> OfPlan(Address plan, PlanLog log)
    {
        var events = log.Read();
        var document = PlanState.Fold(events).Document;
        var found = new List<Landing>();
        var tasks = new List<string>();
        foreach (var recorded in events)
        {
            if (recorded is TaskMerged task)
            {
                tasks.Add(task.TaskId);
            }
            else if (recorded is LandingMerged landed)
            {
                found.Add(new GateLanding(landed.Seq, landed.At, landed.Commit, plan.ToString(), [.. tasks], landed.From, document));
                tasks.Clear();
            }
        }

        return found;
    }
}
