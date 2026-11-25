using System.Text.Json.Serialization;

namespace Salon.Core;

public enum RunOutcome
{
    Running,
    AwaitingGate,
    Approved,
    Rejected,
    Escalated,
    BudgetExceeded,
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(RunStarted), "runStarted")]
[JsonDerivedType(typeof(StepStarted), "stepStarted")]
[JsonDerivedType(typeof(AgentOutput), "agentOutput")]
[JsonDerivedType(typeof(FileChanged), "fileChanged")]
[JsonDerivedType(typeof(UsageReported), "usageReported")]
[JsonDerivedType(typeof(SessionCompressed), "sessionCompressed")]
[JsonDerivedType(typeof(ScopeViolation), "scopeViolation")]
[JsonDerivedType(typeof(CheckResult), "checkResult")]
[JsonDerivedType(typeof(ToolCallStarted), "toolCallStarted")]
[JsonDerivedType(typeof(ToolCallFinished), "toolCallFinished")]
[JsonDerivedType(typeof(ToolCallRefused), "toolCallRefused")]
[JsonDerivedType(typeof(StepFinished), "stepFinished")]
[JsonDerivedType(typeof(LoopIteration), "loopIteration")]
[JsonDerivedType(typeof(Escalated), "escalated")]
[JsonDerivedType(typeof(GateOpened), "gateOpened")]
[JsonDerivedType(typeof(GateDecided), "gateDecided")]
[JsonDerivedType(typeof(BudgetExceeded), "budgetExceeded")]
[JsonDerivedType(typeof(RunFinished), "runFinished")]
[JsonDerivedType(typeof(SummaryRecorded), "summaryRecorded")]
[JsonDerivedType(typeof(OutcomeRecorded), "outcomeRecorded")]
public abstract record RunEvent
{
    public long Seq { get; init; }
    public DateTimeOffset At { get; init; }
}

public sealed record RunStarted : RunEvent
{
    public required string RunId { get; init; }
    public required string WorkflowId { get; init; }
    public required string BaseCommit { get; init; }
    public required string RunBranch { get; init; }
    public string Task { get; init; } = "";
    public IReadOnlyDictionary<string, string> Models { get; init; } = new Dictionary<string, string>();
    public long Budget { get; init; }
}

public sealed record StepStarted : RunEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }

    /// <summary>The run branch head when the attempt began. A resumed attempt rewinds to it.</summary>
    public required string BaseCommit { get; init; }

    public string? Model { get; init; }
}

public sealed record AgentOutput : RunEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required string Kind { get; init; }
    public required string Text { get; init; }
}

public sealed record FileChanged : RunEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required string Path { get; init; }
}

public sealed record UsageReported : RunEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public long InputTokens { get; init; }
    public long OutputTokens { get; init; }

    /// <summary>The part of <see cref="InputTokens"/> read from the provider's cache.</summary>
    public long CachedInputTokens { get; init; }
}

/// <summary>An agent called one of salon's tools. The event's sequence number names the call.</summary>
public sealed record ToolCallStarted : RunEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required string Tool { get; init; }
    public IReadOnlyList<string> Select { get; init; } = [];
}

public sealed record ToolCallFinished : RunEvent
{
    public const string Completed = "completed";
    public const string TimedOut = "timedOut";
    public const string Stopped = "stopped";

    /// <summary>Salon could not carry the call out. <see cref="Output"/> says why.</summary>
    public const string Failed = "failed";

    public required string StepId { get; init; }
    public required int Attempt { get; init; }

    /// <summary>The sequence number of the call's <see cref="ToolCallStarted"/>.</summary>
    public required long Call { get; init; }
    public required int ExitCode { get; init; }
    public string Output { get; init; } = "";
    public string End { get; init; } = Completed;
    public long DurationMs { get; init; }

    /// <summary>Paths the call left changed that were clean before it.</summary>
    public IReadOnlyList<string> ChangedPaths { get; init; } = [];
}

/// <summary>A call salon would not carry out.</summary>
public sealed record ToolCallRefused : RunEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required string Tool { get; init; }
    public IReadOnlyList<string> Select { get; init; } = [];
    public required string Reason { get; init; }
}

public sealed record ScopeViolation : RunEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public IReadOnlyList<string> Paths { get; init; } = [];
}

public sealed record CheckResult : RunEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required string Name { get; init; }
    public required int ExitCode { get; init; }
    public string Output { get; init; } = "";
}

public sealed record StepFinished : RunEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required bool Succeeded { get; init; }

    /// <summary>Set when the step's changes were committed to the run branch.</summary>
    public string? Commit { get; init; }

    public string Result { get; init; } = "";
}

public sealed record LoopIteration : RunEvent
{
    public required string From { get; init; }
    public required string BackTo { get; init; }
    public required int Count { get; init; }
}

public sealed record Escalated : RunEvent
{
    public required string StepId { get; init; }
    public required string Reason { get; init; }
}

public sealed record GateOpened : RunEvent
{
    public required string StepId { get; init; }
}

public sealed record GateDecided : RunEvent
{
    public required string StepId { get; init; }
    public required bool Approved { get; init; }
    public string By { get; init; } = "";
    public string Reason { get; init; } = "";
}

public sealed record BudgetExceeded : RunEvent
{
    public required long Used { get; init; }
    public required long Budget { get; init; }
}

public sealed record RunFinished : RunEvent
{
    public required RunOutcome Outcome { get; init; }
}

/// <summary>The summary was written. Events from this one on are not part of it.</summary>
public sealed record SummaryRecorded : RunEvent
{
    /// <summary>Set when the summary was committed to the run branch; null when it was left in the run folder.</summary>
    public string? Commit { get; init; }
}

public sealed record OutcomeRecorded : RunEvent
{
    /// <summary>Set when the outcome was committed to the run branch; null when it was left in the run folder.</summary>
    public string? Commit { get; init; }
}

public sealed record SessionCompressed : RunEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }

    /// <summary>"auto" when the provider chose to, "requested" when it was asked.</summary>
    public required string Trigger { get; init; }

    public long TokensBefore { get; init; }
}
