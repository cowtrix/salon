using System.Globalization;

namespace Salon.Providers.ClaudeCode;

/// <summary>The command line for one step attempt. The prompt is not on it; it goes in on standard input.</summary>
public static class ClaudeCommand
{
    /// <summary>Claude Code refuses to compress below this session size.</summary>
    public const long CompressFloor = 100_000;

    public const string AuthorTools = "Read,Glob,Grep,Edit,Write";

    /// <summary>Write is here only so a verifier can use its scratch directory.</summary>
    public const string VerifyTools = "Read,Glob,Grep,Write";

    public const string VerdictSchema =
        """{"type":"object","properties":{"verdict":{"type":"string","enum":["pass","fail"]},"findings":{"type":"array","items":{"type":"string"}}},"required":["verdict","findings"],"additionalProperties":false}""";

    public static IReadOnlyList<string> Arguments(StepRequest request)
    {
        List<string> arguments =
        [
            "-p", "--output-format", "stream-json", "--verbose",
            "--model", request.Model,
            "--restricted",
            "--permission-mode", "acceptEdits", "--permission-prompts", "none",
            "--tools", request.Kind == AgentStepKind.Verify ? VerifyTools : AuthorTools,
            "--add-dir", request.ScratchDirectory,
            "--strict-mcp-config", "--disable-slash-commands",
            "--no-session-persistence",
        ];

        if (request.CompressAt is { } compressAt)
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
