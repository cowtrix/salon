namespace Salon.Providers;

[Flags]
public enum ProviderCapabilities
{
    None = 0,
    RestrictsTools = 1,
    StructuredOutput = 2,
    Resume = 4,
    Sandbox = 8,
    CompressesSessions = 16,
}

public enum AgentStepKind
{
    Author,
    Verify,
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
    public AgentStepKind Kind { get; init; }
    public required string WorkingDirectory { get; init; }

    /// <summary>An existing directory outside the repository that the step may write in freely. Nothing in it is kept.</summary>
    public string ScratchDirectory { get; init; } = "";
    public IReadOnlyList<string> WriteScope { get; init; } = [];

    /// <summary>Session size in tokens at which the provider should compress. Null leaves it to the provider.</summary>
    public long? CompressAt { get; init; }

    /// <summary>The provider stops the agent, and fails the step, after this long.</summary>
    public TimeSpan Timeout { get; init; } = System.Threading.Timeout.InfiniteTimeSpan;

    /// <summary>Results of earlier steps, keyed by step id.</summary>
    public IReadOnlyDictionary<string, string> Inputs { get; init; } = new Dictionary<string, string>();
}

public abstract record AgentEvent;

public sealed record AgentText(string Text) : AgentEvent;

public sealed record AgentToolCall(string Name, string Input) : AgentEvent;

public sealed record AgentFileChanged(string Path) : AgentEvent;

/// <summary><paramref name="CachedInputTokens"/> is the part of <paramref name="InputTokens"/> the provider read from its cache.</summary>
public sealed record AgentUsage(long InputTokens, long OutputTokens, long CachedInputTokens = 0) : AgentEvent;

public enum CompressionTrigger
{
    Auto,
    Requested,
}

/// <summary>The session was compressed: earlier turns were replaced by a summary of them.</summary>
public sealed record AgentSessionCompressed(CompressionTrigger Trigger, long TokensBefore) : AgentEvent;

/// <summary>The last event of a step. For a Verify step, <see cref="Succeeded"/> is the verdict.</summary>
public sealed record AgentFinished(string Result, bool Succeeded) : AgentEvent;

public interface IAgentProvider
{
    string Name { get; }

    ProviderCapabilities Capabilities { get; }

    IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken);
}

/// <summary>Implemented by a provider that can compress a session it still holds, when asked.</summary>
public interface ISessionCompressor
{
    Task CompressAsync(string sessionId, CancellationToken cancellationToken);
}
