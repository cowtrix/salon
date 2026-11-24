namespace Salon.Providers;

[Flags]
public enum ProviderCapabilities
{
    None = 0,
    RestrictsTools = 1,
    StructuredOutput = 2,
    Resume = 4,
    Sandbox = 8,
}

public sealed record StepRequest
{
    public required string RunId { get; init; }
    public required string StepId { get; init; }

    /// <summary>Starts at 1. An attempt re-run after an interruption keeps its number.</summary>
    public required int Attempt { get; init; }

    public required string Role { get; init; }
    public required string Prompt { get; init; }
    public required string Model { get; init; }
    public required string WorkingDirectory { get; init; }
    public IReadOnlyList<string> WriteScope { get; init; } = [];

    /// <summary>Results of earlier steps, keyed by step id.</summary>
    public IReadOnlyDictionary<string, string> Inputs { get; init; } = new Dictionary<string, string>();
}

public abstract record AgentEvent;

public sealed record AgentText(string Text) : AgentEvent;

public sealed record AgentToolCall(string Name, string Input) : AgentEvent;

public sealed record AgentFileChanged(string Path) : AgentEvent;

public sealed record AgentUsage(long InputTokens, long OutputTokens) : AgentEvent;

/// <summary>The last event of a step. For a Verify step, <see cref="Succeeded"/> is the verdict.</summary>
public sealed record AgentFinished(string Result, bool Succeeded) : AgentEvent;

public interface IAgentProvider
{
    string Name { get; }

    ProviderCapabilities Capabilities { get; }

    IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken);
}
