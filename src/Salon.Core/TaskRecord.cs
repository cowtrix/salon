namespace Salon.Core;

/// <summary>
/// What is kept of an ended task in <c>record.json</c> beside its log, so that no reader has to fold the log again.
/// It is made from the whole log, and whatever appends to that log removes it first. A change to what it holds,
/// <see cref="TaskView"/> and its parts included, raises <see cref="CurrentVersion"/>.
/// </summary>
public sealed record TaskRecord
{
    public const int CurrentVersion = 3;

    public required int Version { get; init; }

    /// <summary>
    /// The task's view as lists hold it (<see cref="TaskView.WithoutLogs"/>), with no weighted figure and nothing a
    /// reader sets. <see cref="ViewWith"/> is what a reader takes.
    /// </summary>
    public required TaskView View { get; init; }

    /// <summary><see cref="TaskState.TokensByModel"/>: what counts against the budget, unweighted.</summary>
    public IReadOnlyDictionary<string, long> CountedByModel { get; init; } = new Dictionary<string, long>();

    public long LastSeq { get; init; }

    /// <summary><see cref="TaskStarted.Proposal"/>.</summary>
    public string? Proposal { get; init; }

    public string? Concept { get; init; }
    public string? Mend { get; init; }
    public IReadOnlyList<string> Reshapes { get; init; } = [];
    public string? WritesPlan { get; init; }
    public IReadOnlyList<RewrittenPlanStart> RewrittenPlans { get; init; } = [];

    /// <summary>The commits that brought the task's summaries to the repository's branch.</summary>
    public IReadOnlyList<string> MainCommits { get; init; } = [];

    /// <summary>The commits its squashes made, which carried the work at <see cref="TaskView.Head"/>.</summary>
    public IReadOnlyList<string> Squashes { get; init; } = [];

    public bool Finished => View.Finished;

    public MergeStanding? Merge => View.Merge;

    public bool IsMerged => Merge is { Done: true };

    /// <summary><see cref="TaskState.EndedUnmerged"/>.</summary>
    public bool EndedUnmerged => !IsMerged && (View.GivenUp || View.Outcome == TaskOutcome.Rejected || (Finished && View.Outcome != TaskOutcome.Approved));

    /// <summary>Given up, or finished with no merge waiting. Only such a task has a <c>record.json</c>.</summary>
    public bool HasEnded => View.GivenUp || (Finished && !View.MergeWaits);

    /// <summary>The view, with tokens weighted by <paramref name="weights"/>; unweighted where there are none.</summary>
    public TaskView ViewWith(SalonConfig? weights) => weights is null ? View : View.Weighed(CountedByModel, weights);

    /// <summary>The record of the task the events tell of, whether or not it has ended.</summary>
    /// <param name="events">The whole log.</param>
    /// <param name="config">The configuration whose check readers read what the tests said. Its weights are not used.</param>
    public static TaskRecord Of(string taskId, Workflow workflow, IReadOnlyList<TaskEvent> events, SalonConfig? config)
    {
        var state = TaskState.Fold(events);
        return new TaskRecord
        {
            Version = CurrentVersion,
            View = TaskView.Build(taskId, workflow, events, config, weights: null).WithoutLogs(),
            CountedByModel = state.TokensByModel,
            LastSeq = state.LastSeq,
            Proposal = events.OfType<TaskStarted>().FirstOrDefault()?.Proposal,
            Concept = state.Concept,
            Mend = state.Mend,
            Reshapes = state.Reshapes,
            WritesPlan = state.WritesPlan,
            RewrittenPlans = state.RewrittenPlans,
            MainCommits = [.. events.OfType<SummaryRecorded>().Select(s => s.MainCommit).OfType<string>()],
            Squashes = [.. events.OfType<SquashMade>().Select(made => made.Commit)
                .Concat(events.OfType<Merged>().Where(merged => merged.Squashed).Select(merged => merged.Commit))
                .Distinct()],
        };
    }
}
