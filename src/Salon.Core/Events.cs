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
[JsonDerivedType(typeof(ScopeViolation), "scopeViolation")]
[JsonDerivedType(typeof(CheckResult), "checkResult")]
[JsonDerivedType(typeof(StepFinished), "stepFinished")]
[JsonDerivedType(typeof(LoopIteration), "loopIteration")]
[JsonDerivedType(typeof(Escalated), "escalated")]
[JsonDerivedType(typeof(GateOpened), "gateOpened")]
[JsonDerivedType(typeof(GateDecided), "gateDecided")]
[JsonDerivedType(typeof(BudgetExceeded), "budgetExceeded")]
[JsonDerivedType(typeof(RunFinished), "runFinished")]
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
