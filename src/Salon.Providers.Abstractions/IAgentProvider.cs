using Salon.Core;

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

    /// <summary>The provider needs salon to supply file tools to its agents.</summary>
    NeedsFileTools = 128,
}

/// <param name="Text">What the agent is shown.</param>
/// <param name="ExitCode">Null when the call was refused or did not run to its end.</param>
public sealed record ToolCallResult(string Text, int? ExitCode, bool Refused = false)
{
    public byte[]? Picture { get; init; }

    public string PictureType { get; init; } = "image/png";
}

/// <summary>The tools salon carries out for one attempt of a step.</summary>
public interface IStepTools
{
    IReadOnlyList<string> Names { get; }

    /// <param name="select">For a test tool, the names of the tests to run, and the mark that leaves the project's filter out; empty runs them all.For the tool that names the task, the name and then the icon.</param>
    Task<ToolCallResult> CallAsync(string tool, IReadOnlyList<string> select, CancellationToken cancellationToken);
}

/// <summary>Where an agent's harness reaches the tools of its step, over MCP.</summary>
public sealed record ToolEndpoint(Uri Address, string Token);

public enum AgentStepKind
{
    Author,
    Verify,
}

/// <summary>The session of a step's run, which outlives the process that runs it.</summary>
/// <param name="SessionId">The step's session, a UUID that salon minted. The provider keeps the session under it between runs.</param>
/// <param name="First">True begins the session. False continues the one begun earlier under <see cref="SessionId"/>.</param>
public sealed record StepSession(string SessionId, bool First);

public sealed record StepRequest
{
    public required string TaskId { get; init; }
    public required string StepId { get; init; }

    /// <summary>Starts at 1. An attempt re-run after an interruption keeps its number.</summary>
    public required int Attempt { get; init; }

    public required string Role { get; init; }
    public required string Prompt { get; init; }
    public required string Model { get; init; }

    /// <summary>One of the neutral efforts, or null for the provider's default.</summary>
    public string? Effort { get; init; }
    public AgentStepKind Kind { get; init; }
    public required string WorkingDirectory { get; init; }

    /// <summary>
    /// The session this run begins or goes on in. Null for a run whose session is not kept. Only a provider with
    /// <see cref="ProviderCapabilities.Resume"/> is given one.
    /// </summary>
    public StepSession? Session { get; init; }

    /// <summary>An existing directory outside the repository that the step may write in freely. Nothing in it is kept.</summary>
    public string ScratchDirectory { get; init; } = "";
    public IReadOnlyList<string> WriteScope { get; init; } = [];

    /// <summary>Session size in tokens at which the provider should compress. Null leaves it to the provider.</summary>
    public long? CompressAt { get; init; }

    /// <summary>The provider stops the agent, and fails the step, after this long, not counting <see cref="Waits"/>.</summary>
    public TimeSpan Timeout { get; init; } = System.Threading.Timeout.InfiniteTimeSpan;

    /// <summary>
    /// The step's waits in the machine's queue. They grow while the step runs, so they are asked again when
    /// <see cref="Timeout"/> seems to have passed. Null for a step that never waits.
    /// </summary>
    public StepWaits? Waits { get; init; }

    /// <summary>The tools salon offers this step. Null when it offers none.</summary>
    public IStepTools? Tools { get; init; }

    /// <summary>Set when <see cref="Tools"/> is also being served to a harness that cannot be handed an object.</summary>
    public ToolEndpoint? ToolEndpoint { get; init; }

    /// <summary>The longest salon lets one tool call run. A harness with a limit of its own should wait longer than this.</summary>
    public TimeSpan ToolTimeout { get; init; } = TimeSpan.FromMinutes(10);

    /// <summary>Results of earlier steps, keyed by step id.</summary>
    public IReadOnlyDictionary<string, string> Inputs { get; init; } = new Dictionary<string, string>();
}

/// <summary>
/// One turn of a conversation that outlives the process that runs it: one message in, and the agent's answer
/// out as events. The agent may read in its working directory and call salon's tools, and writes no file.
/// </summary>
public sealed record TurnRequest
{
    /// <summary>The conversation's session, a UUID that salon minted. The provider keeps the session under it between turns.</summary>
    public required string SessionId { get; init; }

    /// <summary>True begins the session. False continues the one begun earlier under <see cref="SessionId"/>.</summary>
    public required bool First { get; init; }

    public required string Message { get; init; }
    public required string Model { get; init; }

    /// <summary>One of the neutral efforts, or null for the provider's default.</summary>
    public string? Effort { get; init; }

    /// <summary>Where the agent may read.</summary>
    public required string WorkingDirectory { get; init; }

    /// <summary>
    /// A directory that is the conversation's alone. A harness that keeps its sessions by the directory it is
    /// run in is run here, so that the conversation is not among the person's own sessions in
    /// <see cref="WorkingDirectory"/>, where they could continue it without salon knowing.
    /// </summary>
    public required string HomeDirectory { get; init; }

    /// <summary>Session size in tokens at which the provider should compress. Null leaves it to the provider.</summary>
    public long? CompressAt { get; init; }

    /// <summary>The provider stops the agent, and fails the turn, after this long.</summary>
    public TimeSpan Timeout { get; init; } = System.Threading.Timeout.InfiniteTimeSpan;

    /// <summary>The tools salon offers the conversation. Null when it offers none.</summary>
    public IStepTools? Tools { get; init; }

    /// <summary>Set when <see cref="Tools"/> is also being served to a harness that cannot be handed an object.</summary>
    public ToolEndpoint? ToolEndpoint { get; init; }

    public TimeSpan ToolTimeout { get; init; } = TimeSpan.FromMinutes(10);
}

public abstract record AgentEvent;

/// <summary>
/// The provider no longer holds the session a turn or a step's run asked it to continue, so nothing was said to
/// the agent. The turn or run then ends as failed, and the caller may begin a new session.
/// </summary>
public sealed record AgentSessionLost : AgentEvent;

public sealed record AgentText(string Text) : AgentEvent;

public sealed record AgentToolCall(string Name, string Input) : AgentEvent;

public sealed record AgentFileChanged(string Path) : AgentEvent;

/// <summary><paramref name="CachedInputTokens"/> is the part of <paramref name="InputTokens"/> the provider read from its cache.</summary>
/// <param name="SessionTokens">The tokens the session held at its last model call. Zero where the provider cannot say.</param>
/// <param name="AtLeast">The figures are a lower bound: the session used these tokens and may have used more.</param>
/// <param name="KeptFor">
/// How long the provider keeps what the turn wrote, so that a later turn of the session does not pay for it in full; the
/// shortest where it wrote for several. Null where the provider cannot say.
/// </param>
/// <param name="FirstCallFresh">The input tokens of the turn's first model call that were not read from the cache. Null where the provider cannot say.</param>
/// <param name="FiveMinuteWriteTokens">
/// The part of <paramref name="InputTokens"/> written to the provider's cache to be kept five minutes, over the same calls as
/// it. Null where the provider cannot say, and zero where it said none.
/// </param>
/// <param name="HourWriteTokens">As <paramref name="FiveMinuteWriteTokens"/>, of what is kept an hour.</param>
/// <param name="Totals">What the session has used since it began, this run with it. Null where the provider cannot say.</param>
public sealed record AgentUsage(long InputTokens, long OutputTokens, long CachedInputTokens = 0, long SessionTokens = 0, bool AtLeast = false, TimeSpan? KeptFor = null, long? FirstCallFresh = null, long? FiveMinuteWriteTokens = null, long? HourWriteTokens = null, AgentSessionTotals? Totals = null) : AgentEvent;

/// <summary>The tokens a session has used since it began, over every model, each count apart.</summary>
public sealed record AgentSessionTotals(long Input, long CacheWritten, long CacheRead, long Output);

/// <summary>
/// The models the provider itself reports running, which need not be the one asked for. A provider that reports
/// none sends no such event.
/// </summary>
public sealed record AgentModels(IReadOnlyList<string> Models) : AgentEvent;

/// <summary>
/// The version of the program that ran the session, as the session itself reported it. One call sends at most
/// one; a resumed step is a new call. A provider that reports none sends no such event.
/// </summary>
public sealed record AgentProviderVersion(string Version) : AgentEvent;

public enum CompressionTrigger
{
    Auto,
    Requested,
}

/// <summary>The session was compressed: earlier turns were replaced by a summary of them.</summary>
/// <param name="TokensAfter">The tokens it held after. Null where the provider cannot say.</param>
public sealed record AgentSessionCompressed(CompressionTrigger Trigger, long TokensBefore, long? TokensAfter = null) : AgentEvent;

/// <summary>The last event of a step. For a Verify step, <see cref="Succeeded"/> is the verdict.</summary>
/// <param name="TimedOut">The agent was stopped at the step's time, what it wrote standing as it was.</param>
/// <param name="Limit">The provider ended it because its usage limit was reached: nothing was judged. <see cref="Succeeded"/> is then false.</param>
/// <param name="NoAnswer">
/// The agent gave no answer, so its failure says nothing of its work: it broke, was stopped, ended without a result,
/// met the provider's limit, or gave no readable verdict where one was asked. A verdict of fail that was given is an
/// answer. <see cref="Succeeded"/> is false wherever this is set.
/// </param>
public sealed record AgentFinished(string Result, bool Succeeded, bool TimedOut = false, ProviderLimit? Limit = null, bool NoAnswer = false) : AgentEvent;

/// <summary>The provider's usage limit, which ended a step or a turn.</summary>
/// <param name="ResetsAt">When the provider says it may be used again; null where that could not be read.</param>
public sealed record ProviderLimit(DateTimeOffset? ResetsAt = null);

public interface IAgentProvider
{
    string Name { get; }

    ProviderCapabilities Capabilities { get; }

    IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken);
}

/// <summary>Implemented by a provider with <see cref="ProviderCapabilities.Resume"/>: one that keeps a session between turns.</summary>
public interface IConversationProvider
{
    /// <summary>The events of one turn, ending in <see cref="AgentFinished"/> whose result is of no use beyond whether it succeeded.</summary>
    IAsyncEnumerable<AgentEvent> RunTurnAsync(TurnRequest request, CancellationToken cancellationToken);
}

/// <summary>Implemented by a provider with <see cref="ProviderCapabilities.Resume"/>, to remove a session it keeps.</summary>
public interface ISessionRemover
{
    /// <summary>
    /// Removes what is kept of the session. It is no error where nothing is left; a removal that fails is thrown to
    /// the caller.
    /// </summary>
    Task RemoveSessionAsync(string sessionId, CancellationToken cancellationToken);
}

/// <summary>Implemented by a provider that can compress a session it still holds, when asked.</summary>
public interface ISessionCompressor
{
    /// <summary>
    /// Compresses the session of <paramref name="request"/>, asking for <paramref name="words"/> to be followed, and gives the
    /// run's events: an <see cref="AgentSessionCompressed"/> of <see cref="CompressionTrigger.Requested"/> only where it was done,
    /// the run's <see cref="AgentUsage"/>, and an <see cref="AgentFinished"/> that ends the run and not the step.
    /// </summary>
    /// <param name="request">The step's run as it is about to be made, whose <see cref="StepRequest.Prompt"/> is not sent.</param>
    IAsyncEnumerable<AgentEvent> CompressAsync(StepRequest request, string words, CancellationToken cancellationToken);
}
