using System.Globalization;

namespace Salon.Core;

/// <summary>A saved task and the text of its brief.</summary>
/// <param name="Brief">The task's description. For a plan step's task it holds the step's line as the user approved it.</param>
public sealed record MeasuredTask(SavedTask Task, string Brief)
{
    /// <summary>The brief of a task: the description its log keeps.</summary>
    public static MeasuredTask Of(SavedTask task) =>
        new(task, task.Events.OfType<TaskStarted>().FirstOrDefault()?.Description ?? "");
}

public enum BuildState
{
    /// <summary>Every start of the attempt records the same, identifiable build.</summary>
    Known,

    /// <summary>No start records a build.</summary>
    Missing,

    /// <summary>The recorded build holds whitespace or a control character, so it names no build.</summary>
    Unidentifiable,

    /// <summary>The starts record different builds, or only some record one.</summary>
    Mixed,
}

/// <summary>By the number of files an attempt changed.</summary>
public enum SizeBand
{
    None,
    OneOrTwo,
    ThreeToFive,
    SixOrMore,
}

/// <summary>One first implement attempt and what its log holds of reading and changing files.</summary>
public sealed record MeasuredAttempt
{
    public required string TaskId { get; init; }

    /// <summary>The build all starts record; null unless <see cref="BuildState"/> is <see cref="Salon.Core.BuildState.Known"/>.</summary>
    public required string? Build { get; init; }

    public required BuildState BuildState { get; init; }

    /// <summary>When the attempt's first start was logged.</summary>
    public required DateTimeOffset Started { get; init; }

    /// <summary>The log holds a finish of the attempt, whether it succeeded or not.</summary>
    public required bool Finished { get; init; }

    public required bool Compressed { get; init; }

    /// <summary>Distinct paths of successful textual reads.</summary>
    public required IReadOnlySet<string> ReadFiles { get; init; }

    public required IReadOnlySet<string> ChangedFiles { get; init; }

    /// <summary>Successful textual reads, each call once.</summary>
    public required int Reads { get; init; }

    public required int WholeReads { get; init; }

    /// <summary>Reads whose result has no size in the log: counted in reads, left out of every figure in characters.</summary>
    public required int UnsizedReads { get; init; }

    public required long WholeChars { get; init; }

    /// <summary>The characters of the sized reads.</summary>
    public required long TextChars { get; init; }

    /// <summary>Reads after the first compression.</summary>
    public required int AfterReads { get; init; }

    /// <summary>Of <see cref="AfterReads"/>, those of a path read before the compression.</summary>
    public required int RereadReads { get; init; }

    public required int UnsizedAfterReads { get; init; }
    public required int UnsizedRereadReads { get; init; }
    public required long AfterChars { get; init; }
    public required long RereadChars { get; init; }

    public required int NamedReadFiles { get; init; }
    public required int NamedChangedFiles { get; init; }

    /// <summary>
    /// Read paths as long as the log keeps a name, which matched no brief and no changed file: the log likely cut
    /// them, so what they were is not known.
    /// </summary>
    public required IReadOnlySet<string> CutReadPaths { get; init; }

    public SizeBand Band => ChangedFiles.Count switch
    {
        0 => SizeBand.None,
        <= 2 => SizeBand.OneOrTwo,
        <= 5 => SizeBand.ThreeToFive,
        _ => SizeBand.SixOrMore,
    };

    /// <summary>The attempt gives every read's size.</summary>
    public bool Complete => UnsizedReads == 0;
}

/// <summary>What a set of attempts shows. A share is null where its divisor is nothing.</summary>
public sealed record CompressionFigures
{
    /// <summary>Fewer attempts than this are weak evidence.</summary>
    public const int Enough = 20;

    public required int Attempts { get; init; }
    public required int Compressed { get; init; }

    /// <summary>The attempts that give every read's size; the characters of the others are only partly counted.</summary>
    public required int CompleteAttempts { get; init; }

    public required int Reads { get; init; }
    public required int WholeReads { get; init; }
    public required int UnsizedReads { get; init; }

    /// <summary>Distinct paths summed over attempts.</summary>
    public required int ReadFiles { get; init; }

    public required int ChangedFiles { get; init; }
    public required int NamedReadFiles { get; init; }
    public required int NamedChangedFiles { get; init; }
    public required long WholeChars { get; init; }
    public required long TextChars { get; init; }

    /// <summary>The characters read after the first compression, by compressed attempts only.</summary>
    public required long AfterChars { get; init; }

    public required long RereadChars { get; init; }
    public required int AfterReads { get; init; }
    public required int RereadReads { get; init; }
    public required int UnsizedAfterReads { get; init; }
    public required int UnsizedRereadReads { get; init; }

    public bool Weak => Attempts < Enough;

    /// <summary>Whole-file characters over all textual characters, each summed over the attempts first.</summary>
    public double? WholeShare => Share(WholeChars, TextChars);

    /// <summary>Characters of the attempts that give every size, over those attempts. Null where none does.</summary>
    public double? CharsPerAttempt { get; init; }

    /// <summary>Characters reread after compression over characters read after it. Null where no attempt was compressed.</summary>
    public double? RereadShare => Share(RereadChars, AfterChars);

    public double? NamedReadShare => Share(NamedReadFiles, ReadFiles);
    public double? NamedChangedShare => Share(NamedChangedFiles, ChangedFiles);

    private static double? Share(long part, long all) => all == 0 ? null : (double)part / all;

    internal static CompressionFigures Of(IReadOnlyList<MeasuredAttempt> attempts)
    {
        var complete = attempts.Where(a => a.Complete).ToList();
        var compressed = attempts.Where(a => a.Compressed).ToList();
        return new()
        {
            Attempts = attempts.Count,
            Compressed = compressed.Count,
            CompleteAttempts = complete.Count,
            Reads = attempts.Sum(a => a.Reads),
            WholeReads = attempts.Sum(a => a.WholeReads),
            UnsizedReads = attempts.Sum(a => a.UnsizedReads),
            ReadFiles = attempts.Sum(a => a.ReadFiles.Count),
            ChangedFiles = attempts.Sum(a => a.ChangedFiles.Count),
            NamedReadFiles = attempts.Sum(a => a.NamedReadFiles),
            NamedChangedFiles = attempts.Sum(a => a.NamedChangedFiles),
            WholeChars = attempts.Sum(a => a.WholeChars),
            TextChars = attempts.Sum(a => a.TextChars),
            CharsPerAttempt = complete.Count == 0 ? null : (double)complete.Sum(a => a.TextChars) / complete.Count,
            AfterChars = compressed.Sum(a => a.AfterChars),
            RereadChars = compressed.Sum(a => a.RereadChars),
            AfterReads = compressed.Sum(a => a.AfterReads),
            RereadReads = compressed.Sum(a => a.RereadReads),
            UnsizedAfterReads = compressed.Sum(a => a.UnsizedAfterReads),
            UnsizedRereadReads = compressed.Sum(a => a.UnsizedRereadReads),
        };
    }
}

/// <summary>A set of attempts split by compression and by size band.</summary>
public sealed record CompressionSplit(
    CompressionFigures All,
    CompressionFigures Compressed,
    CompressionFigures NotCompressed,
    IReadOnlyDictionary<SizeBand, CompressionFigures> Bands);

/// <summary>
/// The first implement attempts of a repository's <c>reviewed</c> tasks, measured. Pure: it reads events and brief
/// text it is given and takes no provider.
/// </summary>
public sealed record CompressionReport(IReadOnlyList<MeasuredAttempt> Attempts)
{
    /// <summary>Attempts that never finished, apart from every comparison.</summary>
    public IReadOnlyList<MeasuredAttempt> Unfinished => [.. Attempts.Where(a => !a.Finished)];

    /// <summary>Finished attempts of no single known build, left out of comparisons.</summary>
    public IReadOnlyList<MeasuredAttempt> Excluded => [.. Attempts.Where(a => a.Finished && a.BuildState != BuildState.Known)];

    /// <summary>Finished attempts of one known build.</summary>
    public IReadOnlyList<MeasuredAttempt> Comparable => [.. Attempts.Where(a => a.Finished && a.BuildState == BuildState.Known)];

    /// <summary>Attempts, finished or not, with a read of no recorded size: missing evidence, by attempt.</summary>
    public IReadOnlyList<MeasuredAttempt> Incomplete => [.. Attempts.Where(a => !a.Complete)];

    /// <summary>Each build's comparable attempts, by build id.</summary>
    public IReadOnlyDictionary<string, CompressionSplit> ByBuild =>
        Comparable.GroupBy(a => a.Build!).OrderBy(g => g.Key, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => CompressionMeasure.Split(g), StringComparer.Ordinal);

    /// <summary>The comparable attempts of the builds named, together.</summary>
    public CompressionSplit Combined(IReadOnlyCollection<string> builds) =>
        CompressionMeasure.Split(Comparable.Where(a => builds.Contains(a.Build!)));
}

public static class CompressionMeasure
{
    /// <summary>Overviews have not landed, so their consumption is not recorded.</summary>
    public const string OverviewConsumption = "unrecorded";

    private const string Implement = "implement";

    /// <summary>
    /// The first implement attempt of each <c>reviewed</c> task, once for each task. A task of another workflow, or
    /// with no first attempt, is not in the sample.
    /// </summary>
    public static CompressionReport Of(IEnumerable<MeasuredTask> tasks) => new(
    [
        .. tasks
            .GroupBy(t => t.Task.TaskId, StringComparer.Ordinal)
            .Select(g => g.First())
            .Where(t => t.Task.Workflow.Id == "reviewed")
            .Select(t => StepSelection.Select(t.Task, Implement, 1, out _)?.Record is AttemptRecord attempt ? Measure(t.Task.TaskId, attempt, t.Brief) : null)
            .OfType<MeasuredAttempt>(),
    ]);

    public static CompressionSplit Split(IEnumerable<MeasuredAttempt> attempts)
    {
        var all = attempts.ToList();
        return new(
            CompressionFigures.Of(all),
            CompressionFigures.Of([.. all.Where(a => a.Compressed)]),
            CompressionFigures.Of([.. all.Where(a => !a.Compressed)]),
            Enum.GetValues<SizeBand>().ToDictionary(band => band, band => CompressionFigures.Of([.. all.Where(a => a.Band == band)])));
    }

    private sealed record Read(string Path, PassageKind Kind, long? Chars, long Seq);

    private static MeasuredAttempt Measure(string taskId, AttemptRecord attempt, string brief)
    {
        var starts = attempt.Starts;
        var events = starts.SelectMany(s => s.Events).ToList();
        var reads = new List<Read>();
        foreach (var (call, passage) in TextReads(starts.SelectMany(s => s.Calls).OrderBy(c => c.Started.Seq)))
        {
            reads.Add(new(passage.Path, passage.Kind, Sized(call.Outcome?.Output), call.Started.Seq));
        }

        var squeezed = events.OfType<SessionCompressed>().Select(e => (long?)e.Seq).Min();
        var before = reads.Where(r => r.Seq < (squeezed ?? 0)).Select(r => r.Path).ToHashSet(StringComparer.Ordinal);
        var after = squeezed is { } from ? reads.Where(r => r.Seq > from).ToList() : new List<Read>();
        var again = after.Where(r => before.Contains(r.Path)).ToList();
        var changed = events.OfType<FileChanged>().Select(f => ReadPassage.Normal(f.Path)).ToHashSet(StringComparer.Ordinal);
        var files = reads.Select(r => r.Path).ToHashSet(StringComparer.Ordinal);

        return new MeasuredAttempt
        {
            TaskId = taskId,
            Started = starts[0].At,
            Build = BuildOf(starts, out var state),
            BuildState = state,
            Finished = starts.Any(s => s.Finished is not null),
            Compressed = squeezed is not null,
            ReadFiles = files,
            ChangedFiles = changed,
            Reads = reads.Count,
            WholeReads = reads.Count(r => r.Kind == PassageKind.Whole),
            UnsizedReads = reads.Count(r => r.Chars is null),
            WholeChars = reads.Where(r => r.Kind == PassageKind.Whole).Sum(r => r.Chars ?? 0),
            TextChars = reads.Sum(r => r.Chars ?? 0),
            AfterReads = after.Count,
            RereadReads = again.Count,
            UnsizedAfterReads = after.Count(r => r.Chars is null),
            UnsizedRereadReads = again.Count(r => r.Chars is null),
            AfterChars = after.Sum(r => r.Chars ?? 0),
            RereadChars = again.Sum(r => r.Chars ?? 0),
            NamedReadFiles = files.Count(f => Named(brief, f)),
            NamedChangedFiles = changed.Count(f => Named(brief, f)),
            CutReadPaths = files.Where(f => f.Length >= ToolCommands.LongestName && !Named(brief, f) && !changed.Contains(f)).ToHashSet(StringComparer.Ordinal),
        };
    }

    /// <summary>The calls that read a file as text, each with what it asked for, in the order given.</summary>
    internal static IEnumerable<(ToolCall Call, ReadPassage Passage)> TextReads(IEnumerable<ToolCall> calls)
    {
        foreach (var call in calls)
        {
            if (call.Started.Tool == ToolCommands.ReadFile && ReadPassage.Of(call.Started.Select) is { } passage
                && call.Outcome?.Output != "Gave a picture.")
            {
                yield return (call, passage);
            }
        }
    }

    /// <summary>A path from the repository's root appears in the brief. A bare file name does not.</summary>
    private static bool Named(string brief, string path)
    {
        if (path.Length == 0)
            return false;
        for (var at = brief.IndexOf(path, StringComparison.Ordinal); at >= 0; at = brief.IndexOf(path, at + 1, StringComparison.Ordinal))
        {
            var end = at + path.Length;
            if ((at == 0 || !PathChar(brief[at - 1])) && (end == brief.Length || !PathChar(brief[end])))
                return true;
        }
        return false;
    }

    private static bool PathChar(char c) => char.IsLetterOrDigit(c) || c is '/' or '_' or '-';

    /// <summary>The size of "Gave N characters."; null for any other summary or none.</summary>
    private static long? Sized(string? summary) =>
        summary is not null && summary.StartsWith("Gave ", StringComparison.Ordinal) && summary.EndsWith(" characters.", StringComparison.Ordinal)
        && long.TryParse(summary["Gave ".Length..^" characters.".Length], NumberStyles.None, CultureInfo.InvariantCulture, out var size)
            ? size
            : null;

    internal static string? BuildOf(IReadOnlyList<StartRecord> starts, out BuildState state)
    {
        var builds = starts.Select(s => s.BuildVersion).Distinct(StringComparer.Ordinal).ToList();
        switch (builds)
        {
            case [null]:
                state = BuildState.Missing;
                return null;
            case [{ } only] when only.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)):
                state = BuildState.Unidentifiable;
                return null;
            case [{ } only]:
                state = BuildState.Known;
                return only;
            default:
                state = BuildState.Mixed;
                return null;
        }
    }
}
