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

    /// <summary>The provider can point its agent at <see cref="StepRequest.ToolEndpoint"/>.</summary>
    AcceptsToolServer = 32,

    /// <summary>The provider calls <see cref="StepRequest.Tools"/> itself.</summary>
    CallsTools = 64,
}

/// <param name="Text">What the agent is shown.</param>
/// <param name="ExitCode">Null when the call was refused or did not run to its end.</param>
public sealed record ToolCallResult(string Text, int? ExitCode, bool Refused = false);

/// <summary>The tools salon carries out for one attempt of a step.</summary>
public interface IStepTools
{
    IReadOnlyList<string> Names { get; }

    /// <param name="select">For a test tool, the names of the tests to run; empty runs them all. For the tool that names the task, the name and then the icon.</param>
    Task<ToolCallResult> CallAsync(string tool, IReadOnlyList<string> select, CancellationToken cancellationToken);
}

/// <summary>Where an agent's harness reaches the tools of its step, over MCP.</summary>
public sealed record ToolEndpoint(Uri Address, string Token);

public enum AgentStepKind
{
    Author,
    Verify,
}

public sealed record StepRequest
{
    public required string TaskId { get; init; }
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

    /// <summary>The tools salon offers this step. Null when it offers none.</summary>
    public IStepTools? Tools { get; init; }

    /// <summary>Set when <see cref="Tools"/> is also being served to a harness that cannot be handed an object.</summary>
    public ToolEndpoint? ToolEndpoint { get; init; }

    /// <summary>The longest salon lets one tool call run. A harness with a limit of its own should wait longer than this.</summary>
    public TimeSpan ToolTimeout { get; init; } = TimeSpan.FromMinutes(10);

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
