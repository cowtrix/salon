using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Salon.Providers.Fake;

public sealed record FakeAttempt
{
    /// <summary>Relative path to content, written into the working directory.</summary>
    public Dictionary<string, string> Files { get; init; } = [];

    /// <summary>Relative path to content, written into the scratch directory.</summary>
    public Dictionary<string, string> ScratchFiles { get; init; } = [];

    /// <summary>Calls made to salon's tools after the files are written, in order.</summary>
    public List<FakeToolCall> ToolCalls { get; init; } = [];

    /// <summary>How many times the session reports being compressed.</summary>
    public int Compressions { get; init; }

    public long InputTokens { get; init; }
    public long OutputTokens { get; init; }
    public string Result { get; init; } = "done";
    public bool Succeeded { get; init; } = true;

    /// <summary>When set, the provider throws this message after writing its files.</summary>
    public string? Throw { get; init; }
}

public sealed record FakeToolCall
{
    public string Tool { get; init; } = "";
    public List<string> Select { get; init; } = [];
}

public sealed record FakeScript
{
    /// <summary>Per step id, one entry per attempt. Attempts past the end reuse the last entry.</summary>
    public Dictionary<string, List<FakeAttempt>> Steps { get; init; } = [];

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
public sealed class FakeProvider(FakeScript script) : IAgentProvider
{
    private readonly List<StepRequest> _requests = [];

    public string Name => "fake";

    public ProviderCapabilities Capabilities => ProviderCapabilities.CallsTools;

    public IReadOnlyList<StepRequest> Requests => _requests;

    public async IAsyncEnumerable<AgentEvent> RunStepAsync(
        StepRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        _requests.Add(request);

        if (!script.Steps.TryGetValue(request.StepId, out var attempts) || attempts.Count == 0)
        {
            yield return new AgentFinished("no script for this step", Succeeded: true);
            yield break;
        }

        var attempt = attempts[Math.Min(request.Attempt, attempts.Count) - 1];
        yield return new AgentText($"fake: {request.StepId} attempt {request.Attempt}");

        foreach (var (relative, content) in attempt.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var full = Path.Combine(request.WorkingDirectory, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            await File.WriteAllTextAsync(full, content, cancellationToken);
            yield return new AgentFileChanged(relative);
        }

        foreach (var (relative, content) in attempt.ScratchFiles)
        {
            var full = Path.Combine(request.ScratchDirectory, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            await File.WriteAllTextAsync(full, content, cancellationToken);
        }

        foreach (var call in attempt.ToolCalls)
        {
            var called = request.Tools is null
                ? "no tools were offered"
                : (await request.Tools.CallAsync(call.Tool, call.Select, cancellationToken)).Text;
            yield return new AgentText($"fake: {call.Tool} said: {called}");
        }

        for (var i = 0; i < attempt.Compressions; i++)
        {
            yield return new AgentSessionCompressed(CompressionTrigger.Auto, TokensBefore: 150_000);
        }

        if (attempt.InputTokens > 0 || attempt.OutputTokens > 0)
        {
            yield return new AgentUsage(attempt.InputTokens, attempt.OutputTokens);
        }

        if (attempt.Throw is not null)
        {
            throw new InvalidOperationException(attempt.Throw);
        }

        yield return new AgentFinished(attempt.Result, attempt.Succeeded);
    }
}
