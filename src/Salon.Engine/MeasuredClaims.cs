using Salon.Core;

namespace Salon.Engine;

/// <summary>What a command claims of the machine, and the recording of what it took, for the queue's estimates.</summary>
internal static class MeasuredClaims
{
    private static readonly IReadOnlyDictionary<string, int> Nothing = new Dictionary<string, int>();

    /// <summary>
    /// The claim for a kind of command in a repository: <paramref name="declared"/> where it is given, else the
    /// estimate from its recent runs. A <paramref name="selection"/> of tests is estimated from its own runs, and
    /// with none from what the runs of its kind lead one to expect. Nothing where there is no queue to claim from.
    /// </summary>
    public static IReadOnlyDictionary<string, int> For(IResourceQueue? queue, string repositoryRoot, string kind, string? selection, IReadOnlyDictionary<string, int>? declared)
    {
        if (queue is null || declared is not null)
        {
            return declared ?? Nothing;
        }

        var own = Kept(queue, repositoryRoot, selection ?? kind);
        return selection is not null && own.Count == 0
            ? ClaimEstimate.OfNew(queue.Budget, Kept(queue, repositoryRoot, kind))
            : ClaimEstimate.Of(queue.Budget, own);
    }

    /// <summary>Whether any run of a kind of command in a repository is kept.</summary>
    public static bool HasRuns(IResourceQueue? queue, string repositoryRoot, string kind) =>
        Kept(queue, repositoryRoot, kind).Count > 0;

    /// <summary>
    /// How long a kind of command in a repository, or a <paramref name="selection"/> of it, is expected to run, from the
    /// runs its claim is estimated from; null where none is kept.
    /// </summary>
    public static TimeSpan? Takes(IResourceQueue? queue, string repositoryRoot, string kind, string? selection)
    {
        var own = Kept(queue, repositoryRoot, selection ?? kind);
        return selection is not null && own.Count == 0
            ? QueueForecast.TakesNew(Kept(queue, repositoryRoot, kind))
            : QueueForecast.Takes(own);
    }

    /// <summary>How long each recent completed run of a kind of command in a repository took, oldest first.</summary>
    public static IReadOnlyList<TimeSpan> Recent(IResourceQueue? queue, string repositoryRoot, string kind) =>
        [.. Kept(queue, repositoryRoot, kind).Select(run => TimeSpan.FromMilliseconds(run.DurationMs))];

    private static IReadOnlyList<MeasuredRun> Kept(IResourceQueue? queue, string repositoryRoot, string kind)
    {
        try
        {
            return queue?.Runs?.Of(repositoryRoot, kind) ?? [];
        }
        catch (ResourceQueueException)
        {
            // Runs that cannot be read are as none measured.
            return [];
        }
    }

    /// <summary>Records what a command that ran to its end took, where it was measured and there is somewhere to keep it.</summary>
    public static void Record(IResourceQueue? queue, string repositoryRoot, string kind, string? selection, ToolProcessResult result)
    {
        if (queue?.Runs is not { } runs || result is not { End: ToolProcessEnd.Completed, Usage: { } usage })
        {
            return;
        }

        try
        {
            var run = new MeasuredRun(usage.PeakMemoryMb, usage.ProcessorMs, (long)result.Duration.TotalMilliseconds);
            runs.Record(repositoryRoot, kind, run);
            // A failed run may have stopped early, as at a build that failed, and be far lighter than its selection is.
            // It is not the selection's first measure unless it took as much memory as any recent selected run.
            if (selection is not null
                && (result.ExitCode == 0
                    || runs.Of(repositoryRoot, selection).Count > 0
                    || run.PeakMemoryMb >= runs.Of(repositoryRoot, kind).Max(r => r.PeakMemoryMb)))
            {
                runs.Record(repositoryRoot, selection, run);
            }
        }
        catch (ResourceQueueException)
        {
            // The estimate goes on from the runs kept; the command's own result stands.
        }
    }
}
