using System.Text.Json;

namespace Salon.Providers.ClaudeCode;

/// <summary>How the process ended, as far as the stream cannot say.</summary>
public sealed record ProcessEnd(int? ExitCode, string ErrorOutput = "", TimeSpan? TimedOutAfter = null);

/// <summary>
/// Turns the lines of a stream-json session into provider events. Reads no files and starts nothing,
/// so the same lines always give the same events.
/// </summary>
/// <param name="workingDirectory">Where the agent works: a file it changes is named relative to this.</param>
/// <param name="verdict">Whether the session is to end in a verdict, as a Verify step's does.</param>
public sealed class ClaudeStream(string workingDirectory, bool verdict = false)
{
    private const int ErrorTail = 2_000;

    /// <summary>What the harness says of a session it was asked to continue and does not have.</summary>
    private const string NoSuchSession = "No conversation found with session ID";

    public ClaudeStream(StepRequest request)
        : this(request.WorkingDirectory, request.Kind == AgentStepKind.Verify)
    {
    }

    private static readonly string[] FileTools = ["Edit", "Write", "MultiEdit", "NotebookEdit"];

    private JsonElement? _result;
    private long _sessionTokens;

    /// <summary>Events for one line. A line that is not a JSON object, or is of a kind not known here, gives none.</summary>
    public IReadOnlyList<AgentEvent> Read(string line)
    {
        JsonElement root;
        try
        {
            using var document = JsonDocument.Parse(line);
            root = document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return [];
        }

        if (root.ValueKind != JsonValueKind.Object)
        {
            return [];
        }

        switch (Text(root, "type"))
        {
            case "assistant":
                return Assistant(root);
            case "system" when Text(root, "subtype") == "compact_boundary":
                var metadata = root.TryGetProperty("compact_metadata", out var m) && m.ValueKind == JsonValueKind.Object ? m : default;
                var trigger = Text(metadata, "trigger") == "manual" ? CompressionTrigger.Requested : CompressionTrigger.Auto;
                _sessionTokens = 0;
                return [new AgentSessionCompressed(trigger, Number(metadata, "pre_tokens"))];
            case "result":
                _result = root;
                return [];
            default:
                return [];
        }
    }

    /// <summary>The closing events: usage when the session reported it, then the step's outcome.</summary>
    public IReadOnlyList<AgentEvent> Finish(ProcessEnd end)
    {
        var events = new List<AgentEvent>();
        if (_result is { } result && result.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object)
        {
            var cached = Number(usage, "cache_read_input_tokens");
            events.Add(new AgentUsage(
                Number(usage, "input_tokens") + Number(usage, "cache_creation_input_tokens") + cached,
                Number(usage, "output_tokens"),
                cached,
                _sessionTokens));
        }

        if (_result is { } ended && ended.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array
            && errors.EnumerateArray().Any(e => e.ValueKind == JsonValueKind.String && e.GetString()!.Contains(NoSuchSession, StringComparison.Ordinal)))
        {
            events.Add(new AgentSessionLost());
        }

        events.Add(Outcome(end));
        return events;
    }

    private AgentFinished Outcome(ProcessEnd end)
    {
        if (end.TimedOutAfter is { } limit)
        {
            return Failed($"claude was stopped after {limit.TotalMinutes:0.##} minutes without finishing.", end);
        }

        if (_result is not { } result)
        {
            return Failed($"claude ended without a result (exit code {end.ExitCode}).", end);
        }

        if (end.ExitCode != 0)
        {
            return Failed($"claude exited with code {end.ExitCode}. {Text(result, "result")}".Trim(), end);
        }

        if (!result.TryGetProperty("is_error", out var isError) || isError.ValueKind != JsonValueKind.False)
        {
            return Failed($"claude reported an error ({Text(result, "subtype")}). {Text(result, "result")}".Trim(), end);
        }

        return verdict ? Verdict(result) : new AgentFinished(Text(result, "result"), Succeeded: true);
    }

    private static AgentFinished Verdict(JsonElement result)
    {
        if (!result.TryGetProperty("structured_output", out var output) || output.ValueKind != JsonValueKind.Object
            || Text(output, "verdict") is not ("pass" or "fail")
            || !output.TryGetProperty("findings", out var list) || list.ValueKind != JsonValueKind.Array
            || list.EnumerateArray().Any(f => f.ValueKind != JsonValueKind.String))
        {
            return new AgentFinished("The verdict was missing or malformed, which counts as a fail.", Succeeded: false);
        }

        var passed = Text(output, "verdict") == "pass";
        var findings = list.EnumerateArray().Select(f => $"- {f.GetString()}").ToList();
        return new AgentFinished(findings.Count > 0 ? string.Join('\n', findings) : passed ? "pass" : "fail, with no findings given", passed);
    }

    private static AgentFinished Failed(string reason, ProcessEnd end)
    {
        var error = end.ErrorOutput.Trim();
        if (error.Length > ErrorTail)
        {
            error = error[^ErrorTail..];
        }

        return new AgentFinished(error.Length == 0 ? reason : $"{reason}\n{error}", Succeeded: false, TimedOut: end.TimedOutAfter is not null);
    }

    private IReadOnlyList<AgentEvent> Assistant(JsonElement root)
    {
        if (!root.TryGetProperty("message", out var message) || message.ValueKind != JsonValueKind.Object
            || !message.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        // A model call made for a subagent holds the subagent's session, not this one.
        if (message.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object
            && (!root.TryGetProperty("parent_tool_use_id", out var parent) || parent.ValueKind == JsonValueKind.Null))
        {
            _sessionTokens = Number(usage, "input_tokens") + Number(usage, "cache_creation_input_tokens") + Number(usage, "cache_read_input_tokens");
        }

        var events = new List<AgentEvent>();
        foreach (var block in content.EnumerateArray().Where(b => b.ValueKind == JsonValueKind.Object))
        {
            switch (Text(block, "type"))
            {
                case "text" when Text(block, "text").Length > 0:
                    events.Add(new AgentText(Text(block, "text")));
                    break;
                // Salon carries its own tools out and records each call itself.
                case "tool_use" when Text(block, "name").StartsWith(ClaudeCommand.SalonToolPrefix, StringComparison.Ordinal):
                    break;
                case "tool_use":
                    var name = Text(block, "name");
                    var input = block.TryGetProperty("input", out var i) ? i : default;
                    events.Add(new AgentToolCall(name, input.ValueKind == JsonValueKind.Undefined ? "" : input.GetRawText()));
                    if (FileTools.Contains(name) && Relative(Text(input, "file_path")) is { } path)
                    {
                        events.Add(new AgentFileChanged(path));
                    }

                    break;
            }
        }

        return events;
    }

    /// <summary>
    /// The path relative to the working directory, with forward slashes, or null when it is outside it.
    /// A file elsewhere, such as in the scratch directory, is not a change to the repository.
    /// </summary>
    private string? Relative(string path)
    {
        var root = workingDirectory.Replace('\\', '/').TrimEnd('/') + "/";
        var normalized = path.Replace('\\', '/');
        if (normalized.Length == 0)
        {
            return null;
        }

        string relative;
        if (normalized.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            relative = normalized[root.Length..];
        }
        else if (normalized.StartsWith('/') || (normalized.Length >= 2 && normalized[1] == ':'))
        {
            return null;
        }
        else
        {
            relative = normalized;
        }

        var kept = new List<string>();
        foreach (var segment in relative.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (segment == ".")
            {
                continue;
            }

            if (segment == "..")
            {
                if (kept.Count == 0)
                {
                    return null;
                }

                kept.RemoveAt(kept.Count - 1);
                continue;
            }

            kept.Add(segment);
        }

        return kept.Count == 0 ? null : string.Join('/', kept);
    }

    private static string Text(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()!
            : "";

    private static long Number(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number)
            ? number
            : 0;
}
