using System.Globalization;
using System.Text.Json;
using Salon.Core;

namespace Salon.Providers.ClaudeCode;

/// <summary>The command line for one step attempt. The prompt is not on it; it goes in on standard input.</summary>
public static class ClaudeCommand
{
    /// <summary>Claude Code refuses to compress below this session size.</summary>
    public const long CompressFloor = 100_000;

    /// <summary>Set to 1 to have Claude Code use the API key in the environment, where salon would otherwise have it use its own sign-in.</summary>
    public const string UseApiKey = "SALON_CLAUDE_USE_API_KEY";

    /// <summary>
    /// The variables salon keeps from Claude Code. With a key or token in its environment a headless run is
    /// charged to the API account and not to the sign-in Claude Code has. The search key is salon's alone, so
    /// <see cref="UseApiKey"/> does not keep it.
    /// </summary>
    public static IReadOnlyList<string> Dropped(IDictionary<string, string?> environment)
    {
        string[] dropped = environment.TryGetValue(UseApiKey, out var keep) && keep == "1"
            ? [Rights.SearchKeyVariable]
            : ["ANTHROPIC_API_KEY", "ANTHROPIC_AUTH_TOKEN", Rights.SearchKeyVariable];
        return [.. dropped.Where(environment.ContainsKey)];
    }

    /// <summary>Desk and owner conversations read the repository without a task worktree.</summary>
    public const string ConversationTools = "Read,Glob,Grep";

    public const string VerdictSchema =
        """{"type":"object","properties":{"verdict":{"type":"string","enum":["pass","fail"]}},"required":["verdict"],"additionalProperties":false}""";

    /// <summary>The name the harness gives one of salon's tools.</summary>
    public const string SalonToolPrefix = "mcp__salon__";

    /// <summary>How much longer than salon's own limit the harness waits for a tool call, so that salon's limit is the one that ends it.</summary>
    public static readonly TimeSpan ToolTimeoutMargin = TimeSpan.FromMinutes(1);

    /// <summary>The MCP configuration that points the harness at the step's tools.</summary>
    /// <param name="wait">How long the harness waits on a call that has sent nothing. Its own limit is 300 seconds, whatever <c>MCP_TOOL_TIMEOUT</c> says.</param>
    public static string McpConfig(ToolEndpoint endpoint, TimeSpan wait) => JsonSerializer.Serialize(new
    {
        mcpServers = new
        {
            salon = new
            {
                type = "http",
                url = endpoint.Address.ToString(),
                headers = new { Authorization = $"Bearer {endpoint.Token}" },
                timeout = (long)wait.TotalMilliseconds,
            },
        },
    });

    /// <summary>
    /// The command line for one turn of a conversation. It starts as clean as a step does, and differs in that
    /// the harness keeps the session: begun under salon's id on the first turn, and continued by it after.
    /// The process is run in the conversation's own directory and given the working directory to read.
    /// </summary>
    /// <param name="mcpConfigPath">A file holding <see cref="McpConfig"/>, when the conversation has tools to reach.</param>
    public static IReadOnlyList<string> TurnArguments(TurnRequest request, string? mcpConfigPath = null)
    {
        List<string> arguments =
        [
            "-p", "--output-format", "stream-json", "--verbose",
            "--model", request.Model,
            .. EffortArguments(request.Effort),
            "--restricted",
            "--permission-mode", "acceptEdits", "--permission-prompts", "none",
            "--tools", ConversationTools,
            "--add-dir", request.WorkingDirectory,
            "--strict-mcp-config", "--disable-slash-commands",
            request.First ? "--session-id" : "--resume", request.SessionId,
        ];

        if (mcpConfigPath is not null && request.Tools is { } tools)
        {
            arguments.AddRange(["--mcp-config", mcpConfigPath, "--allowedTools", string.Join(',', tools.Names.Select(name => SalonToolPrefix + name))]);
        }

        if (request.CompressAt is { } compressAt)
        {
            arguments.AddRange(["--autocompact", Math.Max(compressAt, CompressFloor).ToString(CultureInfo.InvariantCulture)]);
        }

        return arguments;
    }

    /// <summary>The level goes by its own name; with none set the flag is left out and Claude Code uses its default.</summary>
    private static string[] EffortArguments(string? effort) => effort is null ? [] : ["--effort", effort];

    private static string[] SessionArguments(StepSession? session) =>
        session is null ? ["--no-session-persistence"] : [session.First ? "--session-id" : "--resume", session.SessionId];

    /// <param name="mcpConfigPath">A file holding <see cref="McpConfig"/>, when the step has tools to reach.</param>
    /// <param name="compression">
    /// Whether the run compresses the step's session: <c>/compact</c> is a slash command, and the harness refuses it with them off.
    /// </param>
    public static IReadOnlyList<string> Arguments(StepRequest request, string? mcpConfigPath = null, bool compression = false)
    {
        List<string> arguments =
        [
            "-p", "--output-format", "stream-json", "--verbose",
            "--model", request.Model,
            .. EffortArguments(request.Effort),
            "--restricted",
            "--permission-prompts", "none",
            "--tools", "",
            "--add-dir", request.ScratchDirectory,
            "--strict-mcp-config",
            .. compression ? Array.Empty<string>() : ["--disable-slash-commands"],
            .. SessionArguments(request.Session),
        ];

        if (mcpConfigPath is not null && request.Tools is { } tools)
        {
            arguments.AddRange(["--mcp-config", mcpConfigPath, "--allowedTools", string.Join(',', tools.Names.Select(name => SalonToolPrefix + name))]);
        }

        if (!compression && request.CompressAt is { } compressAt)
        {
            arguments.AddRange(["--autocompact", Math.Max(compressAt, CompressFloor).ToString(CultureInfo.InvariantCulture)]);
        }

        if (request.Kind == AgentStepKind.Verify)
        {
            arguments.AddRange(["--json-schema", VerdictSchema]);
        }

        return arguments;
    }
}
