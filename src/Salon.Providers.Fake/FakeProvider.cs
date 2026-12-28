using System.Runtime.CompilerServices;
using System.Text.Json;
using Salon.Core;

namespace Salon.Providers.Fake;

public sealed record FakeAttempt
{
    /// <summary>Relative path to content, written into the working directory.</summary>
    public Dictionary<string, string> Files { get; init; } = [];

    /// <summary>Relative path to content, written into the working directory without any file-tool event, as a shell command would.</summary>
    public Dictionary<string, string> UnannouncedFiles { get; init; } = [];

    /// <summary>Relative path to content, written into the scratch directory.</summary>
    public Dictionary<string, string> ScratchFiles { get; init; } = [];

    /// <summary>Calls made to salon's tools after the files are written, in order.</summary>
    public List<FakeToolCall> ToolCalls { get; init; } = [];

    /// <summary>How many times the session reports being compressed.</summary>
    public int Compressions { get; init; }

    /// <summary>The models the session reports running; empty reports none.</summary>
    public List<string> Models { get; init; } = [];

    /// <summary>The program version the session reports; null reports none.</summary>
    public string? ProviderVersion { get; init; }

    public long InputTokens { get; init; }
    public long OutputTokens { get; init; }

    /// <summary>The tokens the attempt says its session holds; zero says none.</summary>
    public long SessionTokens { get; init; }

    /// <summary>How long the attempt says what it wrote is kept; null says nothing.</summary>
    public TimeSpan? KeptFor { get; init; }

    /// <summary>The fresh tokens the attempt says its first model call took; null says nothing.</summary>
    public long? FirstCallFresh { get; init; }

    /// <summary>The tokens the attempt says it wrote to be kept five minutes; null says nothing.</summary>
    public long? FiveMinuteWriteTokens { get; init; }

    /// <summary>The tokens the attempt says it wrote to be kept an hour; null says nothing.</summary>
    public long? HourWriteTokens { get; init; }

    /// <summary>What the attempt says its session has used in all; null says nothing.</summary>
    public AgentSessionTotals? Totals { get; init; }

    public string Result { get; init; } = "done";
    public bool Succeeded { get; init; } = true;

    /// <summary>The attempt ends with its agent having given no answer, and so as failed.</summary>
    public bool NoAnswer { get; init; }

    /// <summary>The attempt ends as one stopped at its time does, its files written.</summary>
    public bool TimedOut { get; init; }

    /// <summary>When set, the provider throws this message after writing its files.</summary>
    public string? Throw { get; init; }

    /// <summary>When set, the attempt ends at the provider's usage limit, its files written and its tools called.</summary>
    public FakeLimit? Limit { get; init; }
}

/// <summary>What the fake does when asked to compress a session. As it stands, the compression works.</summary>
public sealed record FakeCompression
{
    /// <summary>The run ends well and compresses nothing, as a refused <c>/compact</c> does.</summary>
    public bool Refused { get; init; }

    /// <summary>When set, the run throws this message, after it has said the session was compressed where it was.</summary>
    public string? Throw { get; init; }

    public long TokensBefore { get; init; } = 150_000;
    public long? TokensAfter { get; init; }

    /// <summary>What the run says its session has used in all; null says nothing.</summary>
    public AgentSessionTotals? Totals { get; init; }
}

/// <summary>The usage limit the fake ends at.</summary>
public sealed record FakeLimit
{
    public DateTimeOffset? ResetsAt { get; init; }
}

public sealed record FakeToolCall
{
    public string Tool { get; init; } = "";
    public List<string> Select { get; init; } = [];
}

/// <summary>What the fake says in a conversation when the message it is given holds <see cref="When"/>.</summary>
public sealed record FakeReply
{
    public string When { get; init; } = "";
    public string Say { get; init; } = "";
    public List<FakeToolCall> ToolCalls { get; init; } = [];

    /// <summary>The models the turn reports running; empty reports none.</summary>
    public List<string> Models { get; init; } = [];
    public long InputTokens { get; init; }
    public long OutputTokens { get; init; }

    /// <summary>The tokens the turn says its session holds; zero says none.</summary>
    public long SessionTokens { get; init; }

    /// <summary>How long the turn says what it wrote is kept; null says nothing.</summary>
    public TimeSpan? KeptFor { get; init; }

    /// <summary>The fresh tokens the turn says its first model call took; null says nothing.</summary>
    public long? FirstCallFresh { get; init; }

    public bool Succeeded { get; init; } = true;

    /// <summary>The turn ends with its agent having given no answer, and so as failed.</summary>
    public bool NoAnswer { get; init; }

    /// <summary>When set, the turn ends at the provider's usage limit.</summary>
    public FakeLimit? Limit { get; init; }
}

public sealed record FakeScript
{
    /// <summary>Per step id, one entry per attempt. Attempts past the end reuse the last entry.</summary>
    public Dictionary<string, List<FakeAttempt>> Steps { get; init; } = [];

    /// <summary>
    /// The folder the fake keeps its sessions in, one file each, so that a conversation or a step's session is
    /// continued by another process and a session whose file has gone is lost. Without it every session is held
    /// until it is removed, and each turn or run is taken as its session's first.
    /// </summary>
    public string? Sessions { get; init; }

    /// <summary>The first whose <see cref="FakeReply.When"/> the message holds is said. With none, the fake says what it heard.</summary>
    public List<FakeReply> Replies { get; init; } = [];

    /// <summary>One entry per compression asked for. Those past the end reuse the last entry.</summary>
    public List<FakeCompression> Compressions { get; init; } = [];

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public static FakeScript Parse(string json) => JsonSerializer.Deserialize<FakeScript>(json, Options) ?? new FakeScript();

    public static FakeScript Load(string path) => Parse(File.ReadAllText(path));

    public string ToJson() => JsonSerializer.Serialize(this, Options);
}

/// <summary>A provider that replays a script. No model is involved.</summary>
public sealed class FakeProvider(FakeScript script) : IAgentProvider, IConversationProvider, ISessionRemover, ISessionCompressor
{
    private readonly List<(StepRequest Request, string Words)> _compressions = [];
    private readonly List<StepRequest> _requests = [];
    private readonly List<TurnRequest> _turns = [];

    // Sessions removed and not begun since, for a script with no folder to keep them in.
    private readonly HashSet<string> _removed = new(StringComparer.Ordinal);

    public string Name => "fake";

    public ProviderCapabilities Capabilities => ProviderCapabilities.CallsTools | ProviderCapabilities.Resume | ProviderCapabilities.CompressesSessions;

    public IReadOnlyList<(StepRequest Request, string Words)> Compressions => _compressions;

    public async IAsyncEnumerable<AgentEvent> CompressAsync(
        StepRequest request,
        string words,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        _compressions.Add((request, words));
        var scripted = script.Compressions.Count == 0 ? new FakeCompression() : script.Compressions[Math.Min(_compressions.Count, script.Compressions.Count) - 1];
        var (_, refused) = await KeepAsync(request.Session!.SessionId, first: false, "/compact " + words, cancellationToken);
        if (refused.Count > 0)
        {
            foreach (var e in refused)
            {
                yield return e;
            }

            yield break;
        }

        if (!scripted.Refused)
        {
            yield return new AgentSessionCompressed(CompressionTrigger.Requested, scripted.TokensBefore, scripted.TokensAfter);
        }

        if (scripted.Throw is not null)
        {
            throw new InvalidOperationException(scripted.Throw);
        }

        if (scripted.Totals is not null)
        {
            yield return new AgentUsage(0, 0, Totals: scripted.Totals);
        }

        yield return new AgentFinished(scripted.Refused ? "/compact isn't available in this environment." : "", Succeeded: true);
    }

    public IReadOnlyList<StepRequest> Requests => _requests;

    public IReadOnlyList<TurnRequest> Turns => _turns;

    /// <summary>
    /// Says the scripted reply for the message, after the number of the turn within its session, which it knows
    /// only from the session it kept: "fake turn 2: ...".
    /// </summary>
    public async IAsyncEnumerable<AgentEvent> RunTurnAsync(
        TurnRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        _turns.Add(request);
        var (turn, refused) = await KeepAsync(request.SessionId, request.First, request.Message, cancellationToken);
        if (refused.Count > 0)
        {
            foreach (var e in refused)
            {
                yield return e;
            }

            yield break;
        }

        var reply = script.Replies.FirstOrDefault(r => request.Message.Contains(r.When, StringComparison.Ordinal));
        foreach (var call in reply?.ToolCalls ?? [])
        {
            var called = request.Tools is null
                ? "no tools were offered"
                : (await request.Tools.CallAsync(call.Tool, call.Select, cancellationToken)).Text;
            yield return new AgentText($"fake: {call.Tool} said: {called}");
        }

        yield return new AgentText($"fake turn {turn}: {reply?.Say ?? "heard " + request.Message}");
        if (reply is { Models.Count: > 0 })
        {
            yield return new AgentModels(reply.Models);
        }

        if (reply is { InputTokens: > 0 } or { OutputTokens: > 0 } or { SessionTokens: > 0 } or { KeptFor: not null } or { FirstCallFresh: not null })
        {
            yield return new AgentUsage(reply.InputTokens, reply.OutputTokens, SessionTokens: reply.SessionTokens, KeptFor: reply.KeptFor, FirstCallFresh: reply.FirstCallFresh);
        }

        yield return reply?.Limit is { } limit
            ? new AgentFinished("fake: at the limit", Succeeded: false, Limit: new ProviderLimit(limit.ResetsAt), NoAnswer: true)
            : new AgentFinished("", reply is null or { Succeeded: true, NoAnswer: false }, NoAnswer: reply?.NoAnswer ?? false);
    }

    public Task RemoveSessionAsync(string sessionId, CancellationToken cancellationToken)
    {
        _removed.Add(sessionId);
        if (script.Sessions is { } folder && Directory.Exists(folder))
        {
            File.Delete(Kept(folder, sessionId));
        }

        return Task.CompletedTask;
    }

    private static string Kept(string folder, string sessionId) => Path.Combine(folder, sessionId + ".txt");

    /// <summary>Keeps one turn or run of a session.</summary>
    /// <returns>Its number within the session, or the events that end it where the session is not as asked for.</returns>
    private async Task<(int Number, IReadOnlyList<AgentEvent> Refused)> KeepAsync(
        string sessionId, bool first, string said, CancellationToken cancellationToken)
    {
        AgentEvent[] lost = [new AgentSessionLost(), new AgentFinished("the fake does not hold this session", Succeeded: false, NoAnswer: true)];
        if (script.Sessions is not { } folder)
        {
            if (first)
            {
                _removed.Remove(sessionId);
            }

            return _removed.Contains(sessionId) ? (0, lost) : (1, []);
        }

        var kept = Kept(folder, sessionId);
        if (!first && !File.Exists(kept))
        {
            return (0, lost);
        }

        if (first && File.Exists(kept))
        {
            return (0, [new AgentFinished("the fake already holds a session of this id", Succeeded: false, NoAnswer: true)]);
        }

        Directory.CreateDirectory(folder);
        var number = first ? 1 : File.ReadAllLines(kept).Length + 1;
        await File.AppendAllLinesAsync(kept, [said.ReplaceLineEndings(" ")], cancellationToken);
        return (number, []);
    }

    /// <summary>
    /// Plays the scripted attempt. With a session, its first text gives the run's number within it: "fake run 2:
    /// ...".
    /// </summary>
    public async IAsyncEnumerable<AgentEvent> RunStepAsync(
        StepRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        _requests.Add(request);

        var said = "fake";
        if (request.Session is { } session)
        {
            var (run, refused) = await KeepAsync(session.SessionId, session.First, request.Prompt, cancellationToken);
            if (refused.Count > 0)
            {
                foreach (var e in refused)
                {
                    yield return e;
                }

                yield break;
            }

            said = $"fake run {run}";
        }

        if (!script.Steps.TryGetValue(request.StepId, out var attempts) || attempts.Count == 0)
        {
            yield return new AgentFinished("no script for this step", Succeeded: true);
            yield break;
        }

        var attempt = attempts[Math.Min(request.Attempt, attempts.Count) - 1];
        yield return new AgentText($"{said}: {request.StepId} attempt {request.Attempt}");

        foreach (var (relative, content) in attempt.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var full = Path.Combine(request.WorkingDirectory, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            await File.WriteAllTextAsync(full, content, cancellationToken);
            yield return new AgentFileChanged(relative);
        }

        foreach (var (relative, content) in attempt.UnannouncedFiles)
        {
            var full = Path.Combine(request.WorkingDirectory, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            await File.WriteAllTextAsync(full, content, cancellationToken);
        }

        foreach (var (relative, content) in attempt.ScratchFiles)
        {
            var full = Path.Combine(request.ScratchDirectory, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            await File.WriteAllTextAsync(full, content, cancellationToken);
        }

        // Only calls to tools take the fake any time, so the step's time is held to around them.
        var stopped = false;
        await using (var deadline = new StepDeadline(request.Timeout, request.Waits, cancellationToken))
        {
            foreach (var call in attempt.ToolCalls)
            {
                var called = request.Tools is null
                    ? "no tools were offered"
                    : (await request.Tools.CallAsync(call.Tool, call.Select, deadline.Token)).Text;
                yield return new AgentText($"fake: {call.Tool} said: {called}");

                stopped = deadline.Token.IsCancellationRequested && !cancellationToken.IsCancellationRequested;
                if (stopped)
                {
                    break;
                }
            }
        }

        for (var i = 0; i < attempt.Compressions; i++)
        {
            yield return new AgentSessionCompressed(CompressionTrigger.Auto, TokensBefore: 150_000);
        }

        if (attempt.ProviderVersion is { } version)
        {
            yield return new AgentProviderVersion(version);
        }

        if (attempt.Models.Count > 0)
        {
            yield return new AgentModels(attempt.Models);
        }

        if (attempt is { InputTokens: > 0 } or { OutputTokens: > 0 } or { SessionTokens: > 0 } or { KeptFor: not null } or { FirstCallFresh: not null } or { FiveMinuteWriteTokens: not null } or { HourWriteTokens: not null } or { Totals: not null })
        {
            yield return new AgentUsage(attempt.InputTokens, attempt.OutputTokens, SessionTokens: attempt.SessionTokens, KeptFor: attempt.KeptFor, FirstCallFresh: attempt.FirstCallFresh,
                FiveMinuteWriteTokens: attempt.FiveMinuteWriteTokens, HourWriteTokens: attempt.HourWriteTokens, Totals: attempt.Totals);
        }

        if (attempt.Throw is not null)
        {
            throw new InvalidOperationException(attempt.Throw);
        }

        var timedOut = attempt.TimedOut || stopped;
        var unanswered = attempt.NoAnswer || timedOut;
        yield return attempt.Limit is { } reached
            ? new AgentFinished("fake: at the limit", Succeeded: false, Limit: new ProviderLimit(reached.ResetsAt), NoAnswer: true)
            : new AgentFinished(attempt.Result, attempt.Succeeded && !unanswered, timedOut, NoAnswer: unanswered);
    }
}
