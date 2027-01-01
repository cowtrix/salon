namespace Salon.Core;

/// <summary>What a task's folder holds, as values.</summary>
/// <param name="Info">Null where the folder has no <c>task.json</c>, so what it would say is unknown.</param>
/// <param name="Events">The log in its order.</param>
public sealed record SavedTask(string TaskId, Workflow Workflow, TaskInfo? Info, IReadOnlyList<TaskEvent> Events);

/// <summary>One step of a saved workflow, and what the log holds of it.</summary>
public sealed record StepSelection(Step Step, StepRecord Record)
{
    /// <summary>
    /// The step and, for a step that is no gate, the attempt asked for: the one last started where no number is
    /// given. Null where the task cannot answer, which <paramref name="refusal"/> then says.
    /// </summary>
    public static StepSelection? Select(SavedTask task, string stepId, int? attempt, out string? refusal)
    {
        refusal = null;
        if (task.Workflow.FindStep(stepId) is not { } step)
        {
            refusal = $"Task '{task.TaskId}' has no step '{stepId}'.";
            return null;
        }

        if (step.Kind == StepKind.HumanGate)
        {
            if (attempt is not null)
            {
                refusal = $"Step '{stepId}' of task '{task.TaskId}' is a gate, which has no numbered attempts.";
                return null;
            }

            TaskEvent[] moves = [.. task.Events.Where(e => e is GateOpened opened && opened.StepId == stepId
                || e is GateDecided decided && decided.StepId == stepId
                || e is GateSentBack back && back.StepId == stepId)];
            return new(step, moves.Length == 0 ? new NotRun() : new GateRecord(moves));
        }

        if (attempt is < 1)
        {
            refusal = $"Step '{stepId}' of task '{task.TaskId}': an attempt is numbered from 1, not {attempt}.";
            return null;
        }

        var starts = task.Events.OfType<StepStarted>().Where(s => s.StepId == stepId).ToList();
        var number = attempt ?? starts.LastOrDefault()?.Attempt;
        if (number is null)
        {
            return new(step, new NotRun());
        }

        if (starts.All(s => s.Attempt != number))
        {
            refusal = $"Step '{stepId}' of task '{task.TaskId}' has no attempt {number}.";
            return null;
        }

        var records = new List<StartRecord>();
        for (var i = 0; i < starts.Count; i++)
        {
            if (starts[i].Attempt != number)
            {
                continue;
            }

            // By place in the log, up to the step's next start whatever its number.
            var next = i + 1 < starts.Count ? starts[i + 1] : null;
            TaskEvent[] window =
            [
                .. task.Events
                    .SkipWhile(e => !ReferenceEquals(e, starts[i]))
                    .Skip(1)
                    .TakeWhile(e => !ReferenceEquals(e, next)),
            ];

            // A naming says no step: only the first agent's first attempt is offered it, and while that attempt runs.
            var names = number.Value == 1 && task.Workflow.Steps.FirstOrDefault(s => s.RunsOnProvider)?.Id == stepId;
            var end = window.FirstOrDefault(e => e is StepFinished or StepHeld && AttemptOf(e) == (stepId, number.Value));
            TaskEvent[] events =
            [
                .. window.Where(e => AttemptOf(e) == (stepId, number.Value)
                    || names && e is TaskNamed && (end is null || e.Seq < end.Seq)),
            ];
            records.Add(StartRecord.Of(step, starts[i], events));
        }

        return new(step, new AttemptRecord(number.Value, records));
    }

    private static (string StepId, int Attempt)? AttemptOf(TaskEvent e) => e switch
    {
        RightsGranted x => (x.StepId, x.Attempt),
        StepSessionLost x => (x.StepId, x.Attempt),
        AgentOutput x => (x.StepId, x.Attempt),
        FileChanged x => (x.StepId, x.Attempt),
        ModelsReported x => (x.StepId, x.Attempt),
        ProviderVersionReported x => (x.StepId, x.Attempt),
        UsageReported x => (x.StepId, x.Attempt),
        SessionCompressed x => (x.StepId, x.Attempt),
        SessionCompressionFailed x => (x.StepId, x.Attempt),
        ToolCallStarted x => (x.StepId, x.Attempt),
        ToolCallFinished x => (x.StepId, x.Attempt),
        ToolCallRefused x => (x.StepId, x.Attempt),
        ResourceQueued x => (x.StepId, x.Attempt),
        ResourceGranted x => (x.StepId, x.Attempt),
        ScopeViolation x => (x.StepId, x.Attempt),
        FilesPutBack x => (x.StepId, x.Attempt),
        CheckResult x => (x.StepId, x.Attempt),
        CheckSkipped x => (x.StepId, x.Attempt),
        ProviderLimitReached x => (x.StepId, x.Attempt),
        ConceptAddressed x => (x.StepId, x.Attempt),
        ChangeDescribed x => (x.StepId, x.Attempt),
        FollowUpLeft x => (x.StepId, x.Attempt),
        ReportSent x => (x.StepId, x.Attempt),
        FrictionReported x => (x.StepId, x.Attempt),
        QuestionPut x => (x.StepId, x.Attempt),
        StepFinished x => (x.StepId, x.Attempt),
        StepHeld x => (x.StepId, x.Attempt),
        _ => null,
    };
}

public abstract record StepRecord;

/// <summary>The log holds no start of the step, or for a gate no opening, decision or sending back.</summary>
public sealed record NotRun : StepRecord;

/// <param name="Moves">Each <see cref="GateOpened"/>, <see cref="GateDecided"/> and <see cref="GateSentBack"/> of the gate, in the log's order.</param>
public sealed record GateRecord(IReadOnlyList<TaskEvent> Moves) : StepRecord;

/// <param name="Starts">Every start under the number, in the log's order: an interrupted attempt starts again under its own.</param>
public sealed record AttemptRecord(int Attempt, IReadOnlyList<StartRecord> Starts) : StepRecord;

/// <summary>Whether the log shows that a start's request reached a provider. Silence does not show that it did not.</summary>
public enum Delivery
{
    Unknown,
    Shown,
}

/// <summary>A call of a tool and how it ended; <see cref="Outcome"/> is null where the log tells of no end.</summary>
public sealed record ToolCall(ToolCallStarted Started, ToolCallFinished? Outcome);

/// <summary>One start of an attempt and what the log holds of it. A null is what the log does not say.</summary>
public sealed record StartRecord
{
    public required long Seq { get; init; }
    public required DateTimeOffset At { get; init; }
    public required string BaseCommit { get; init; }
    public required string? Model { get; init; }

    /// <summary>The effort the start asked for; null where it asked for none, and in older logs.</summary>
    public string? Effort { get; init; }

    /// <summary>Named only for a step assigned a provider of its own.</summary>
    public required string? Provider { get; init; }

    public required string? RoleMark { get; init; }
    public required string? TextsMark { get; init; }
    public required string? BuildVersion { get; init; }

    /// <summary>
    /// The rights the start was granted beyond the baseline: empty where the step holds none; null where it holds some
    /// and the log records no grant.
    /// </summary>
    public required IReadOnlyList<StepRight>? Granted { get; init; }

    /// <summary>Null for a start that did not finish.</summary>
    public required StepFinished? Finished { get; init; }

    public required Delivery Delivery { get; init; }

    public required IReadOnlyList<ToolCall> Calls { get; init; }

    /// <summary>All the log holds of this start after its <see cref="StepStarted"/>, refused calls among them.</summary>
    public required IReadOnlyList<TaskEvent> Events { get; init; }

    internal static StartRecord Of(Step step, StepStarted started, IReadOnlyList<TaskEvent> events)
    {
        var finished = events.OfType<StepFinished>().LastOrDefault();
        // A compression is a run before the step's own, so what it reports says nothing about the start's request.
        var reached = events.Any(e => e is AgentOutput or FileChanged or ModelsReported or ProviderVersionReported
                or UsageReported { Compression: false } or SessionCompressed { Trigger: not "requested" }
                or ProviderLimitReached or StepHeld or ToolCallStarted or ToolCallRefused or ConceptAddressed or ChangeDescribed or FollowUpLeft
                or ReportSent or FrictionReported or QuestionPut or TaskNamed)
            || (step.RunsOnProvider && finished is { Succeeded: true });
        return new StartRecord
        {
            Seq = started.Seq,
            At = started.At,
            BaseCommit = started.BaseCommit,
            Model = started.Model,
            Effort = started.Effort,
            Provider = started.Provider,
            RoleMark = Said(started.RoleMark),
            TextsMark = Said(started.TextsMark),
            BuildVersion = Said(started.BuildVersion),
            // The driver records a grant only for a step that holds a right, so silence means none only for one that holds none.
            Granted = events.OfType<RightsGranted>().LastOrDefault()?.Rights ?? (Rights.HeldBy(step).Count == 0 ? [] : null),
            Finished = finished,
            Delivery = reached ? Delivery.Shown : Delivery.Unknown,
            Calls =
            [
                .. events.OfType<ToolCallStarted>()
                    .Select(call => new ToolCall(call, events.OfType<ToolCallFinished>().LastOrDefault(f => f.Call == call.Seq))),
            ],
            Events = events,
        };

        static string? Said(string value) => value.Length == 0 ? null : value;
    }
}
