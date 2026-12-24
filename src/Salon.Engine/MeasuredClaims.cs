using Salon.Core;

namespace Salon.Engine;

/// <summary>What a command claims of the machine, and the recording of what it took, for the queue's estimates.</summary>
internal static class MeasuredClaims
{
    private static readonly IReadOnlyDictionary<string, int> Nothing = new Dictionary<string, int>();

    /// <summary>
    /// The claim for a kind of command in a repository: <paramref name="declared"/> where it is given, else the
    /// estimate from its recent runs. Nothing where there is no queue to claim from.
    /// </summary>
    public static IReadOnlyDictionary<string, int> For(IResourceQueue? queue, string repositoryRoot, string kind, IReadOnlyDictionary<string, int>? declared)
    {
        if (queue is null)
        {
            return declared ?? Nothing;
        }

        IReadOnlyList<MeasuredRun> runs = [];
        if (declared is null && queue.Runs is { } kept)
        {
            try
            {
                runs = kept.Of(repositoryRoot, kind);
            }
            catch (ResourceQueueException)
            {
                // Runs that cannot be read are as none measured: the command claims a third of the budget.
            }
        }

        return ClaimEstimate.Of(queue.Budget, runs, declared);
    }

    /// <summary>Whether any run of a kind of command in a repository is kept.</summary>
    public static bool HasRuns(IResourceQueue? queue, string repositoryRoot, string kind) =>
        Kept(queue, repositoryRoot, kind).Count > 0;

    /// <summary>How long a kind of command in a repository is expected to run, from its recent runs; null where none is kept.</summary>
    public static TimeSpan? Takes(IResourceQueue? queue, string repositoryRoot, string kind) =>
        QueueForecast.Takes(Kept(queue, repositoryRoot, kind));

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
            return [];
        }
    }

    /// <summary>Records what a command that ran to its end took, where it was measured and there is somewhere to keep it.</summary>
    public static void Record(IResourceQueue? queue, string repositoryRoot, string kind, ToolProcessResult result)
    {
        if (queue?.Runs is not { } runs || result is not { End: ToolProcessEnd.Completed, Usage: { } usage })
        {
            return;
        }

        try
        {
            runs.Record(repositoryRoot, kind, new MeasuredRun(usage.PeakMemoryMb, usage.ProcessorMs, (long)result.Duration.TotalMilliseconds));
        }
        catch (ResourceQueueException)
        {
            // The estimate goes on from the runs kept; the command's own result stands.
        }
    }
}
