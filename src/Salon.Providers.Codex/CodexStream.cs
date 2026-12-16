using System.Text.Json;

namespace Salon.Providers.Codex;

internal sealed class CodexStream(AgentStepKind kind)
{
    private string? _answer;
    private string _commentary = "";
    private string? _error;
    private bool _completed;
    private bool _failed;
    private bool _limit;
    private bool _reported;

    private static string? Text(JsonElement value, string key) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(key, out var field) && field.ValueKind == JsonValueKind.String
            ? field.GetString() : null;

    private static long Count(JsonElement usage, string key) =>
        usage.ValueKind == JsonValueKind.Object && usage.TryGetProperty(key, out var field)
        && field.ValueKind == JsonValueKind.Number && field.TryGetInt64(out var count) && count >= 0 ? count : 0;

    public AgentEvent? Read(string line)
    {
        try
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            switch (Text(root, "type"))
            {
                case "thread.started" or "turn.started" when !_reported && Text(root, "model") is { Length: > 0 } model:
                    _reported = true;
                    return new AgentModels([model]);
                case "item.completed" when root.TryGetProperty("item", out var item):
                    switch (Text(item, "type"))
                    {
                        case "agent_message" when Text(item, "text") is { } text:
                            if (Text(item, "phase") is null or "final_answer")
                            {
                                _answer = text;
                            }
                            else if (kind == AgentStepKind.Verify)
                            {
                                var written = (_commentary + "\n\n" + text).Trim();
                                _commentary = written.Length > 8000 ? written[^8000..] : written;
                            }

                            return new AgentText(text);
                        case "mcp_tool_call":
                            var name = Text(item, "tool") ?? "unknown";
                            var status = Text(item, "status") ?? "";
                            return new AgentToolCall(name, status);
                        case "error" when Text(item, "severity") != "warning":
                            _error = Text(item, "message");
                            break;
                    }

                    break;
                case "error":
                    _error = Text(root, "message");
                    break;
                case "turn.failed":
                    _failed = true;
                    if (root.TryGetProperty("error", out var error))
                    {
                        _error = Text(error, "message") ?? _error;
                        _limit = Text(error, "code") == "usage_limit_reached";
                    }

                    break;
                case "turn.completed" when !_completed:
                    _completed = true;
                    if (root.TryGetProperty("usage", out var usage))
                    {
                        // Cached and reasoning tokens are included in the input and output totals.
                        var input = Count(usage, "input_tokens");
                        return new AgentUsage(input, Count(usage, "output_tokens"), Math.Min(input, Count(usage, "cached_input_tokens")));
                    }

                    break;
            }
        }
        catch (JsonException)
        {
            _failed = true;
            _error = "Codex returned an unreadable event.";
        }

        return null;
    }

    public AgentFinished Finish(int exitCode, string error, bool timedOut)
    {
        if (timedOut)
        {
            return new("Codex ran out of time.", false, TimedOut: true, NoAnswer: true);
        }

        if (_failed || !_completed || exitCode != 0)
        {
            var message = _error ?? (error.Length > 0 ? error : $"Codex ended without completing the turn (exit code {exitCode}).");
            var limited = _limit || message.StartsWith("You've hit your usage limit", StringComparison.OrdinalIgnoreCase)
                || message.StartsWith("You’ve hit your usage limit", StringComparison.OrdinalIgnoreCase);
            return new(message, false, Limit: limited ? new ProviderLimit() : null, NoAnswer: true);
        }

        if (string.IsNullOrWhiteSpace(_answer))
        {
            return new("Codex gave no final answer.", false, NoAnswer: true);
        }

        if (kind == AgentStepKind.Author)
        {
            return new(_answer, true);
        }

        try
        {
            using var document = JsonDocument.Parse(_answer);
            var answer = document.RootElement;
            if (Text(answer, "verdict") is "pass" or "fail" && answer.EnumerateObject().Count() == 1)
            {
                var verdict = answer.GetProperty("verdict").GetString()!;
                return new(verdict == "fail" && _commentary.Length > 0 ? _commentary : verdict, verdict == "pass");
            }
        }
        catch (JsonException)
        {
            // An unreadable verdict says nothing about the work.
        }

        return new("Codex gave no readable verdict.", false, NoAnswer: true);
    }
}
