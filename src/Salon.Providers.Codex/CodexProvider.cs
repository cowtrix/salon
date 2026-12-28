using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace Salon.Providers.Codex;

public sealed class CodexProvider(string executable) : IAgentProvider
{
    public const string ProviderName = "codex";
    private const string Token = "SALON_MCP_TOKEN";
    private const string Schema =
        """{"type":"object","properties":{"verdict":{"type":"string","enum":["pass","fail"]}},"required":["verdict"],"additionalProperties":false}""";

    public string Name => ProviderName;

    public ProviderCapabilities Capabilities => ProviderCapabilities.AcceptsToolServer
        | ProviderCapabilities.NeedsFileTools | ProviderCapabilities.StructuredOutput;

    public async IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (request.Tools is { Names.Count: > 0 } && request.ToolEndpoint is null)
        {
            yield return new AgentFinished("Codex needs a server for the step's tools.", false, NoAnswer: true);
            yield break;
        }

        cancellationToken.ThrowIfCancellationRequested();
        await using var timer = new StepDeadline(request.Timeout, request.Waits, cancellationToken);
        var token = timer.Token;
        var directory = Directory.CreateTempSubdirectory("salon-codex-");
        try
        {
            var info = Command(request, directory.FullName);
            if (request.Kind == AgentStepKind.Verify)
            {
                await File.WriteAllTextAsync(Path.Combine(directory.FullName, "verdict.json"), Schema, cancellationToken);
            }

            using var process = Start(info);
            var stream = new CodexStream(request.Kind);
            try
            {
                var errors = TailAsync(process.StandardError, token);
                var input = WriteAsync(process.StandardInput, request.Prompt, token);
                while (!token.IsCancellationRequested)
                {
                    string? line;
                    try
                    {
                        line = await process.StandardOutput.ReadLineAsync(token);
                    }
                    catch (OperationCanceledException) when (token.IsCancellationRequested)
                    {
                        break;
                    }

                    if (line is null)
                    {
                        break;
                    }

                    if (stream.Read(Redact(line, request.ToolEndpoint)) is { } item)
                    {
                        yield return item;
                    }
                }

                try
                {
                    await process.WaitForExitAsync(token);
                    await input;
                    await errors;
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                }

                cancellationToken.ThrowIfCancellationRequested();
                var timeout = token.IsCancellationRequested;
                if (timeout && !process.HasExited)
                {
                    await process.KillAndWaitAsync();
                }

                var error = errors.IsCompletedSuccessfully ? errors.Result : "";
                yield return stream.Finish(process.ExitCode, Redact(error, request.ToolEndpoint), timeout);
            }
            finally
            {
                // A cancelled step comes through here: its run is not over while its process still is.
                if (!process.HasExited)
                {
                    await process.KillAndWaitAsync();
                }
            }
        }
        finally
        {
            DeleteDirectory(directory.FullName);
        }
    }

    /// <summary>A folder a process still holds is left after a few tries, so the run's own error is not hidden by it.</summary>
    private static void DeleteDirectory(string path)
    {
        for (var tries = 0; tries < 5; tries++)
        {
            try
            {
                Directory.Delete(path, recursive: true);
                return;
            }
            catch (DirectoryNotFoundException)
            {
                return;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Thread.Sleep(100);
            }
        }
    }

    private static Process Start(ProcessStartInfo info)
    {
        try
        {
            return Process.Start(info) ?? throw new InvalidOperationException($"Could not start Codex. {CodexRegistration.SignInAdvice}");
        }
        catch (System.ComponentModel.Win32Exception e)
        {
            throw new System.ComponentModel.Win32Exception(e.NativeErrorCode, $"{e.Message} {CodexRegistration.SignInAdvice}");
        }
    }

    private static string Redact(string text, ToolEndpoint? endpoint) =>
        endpoint is { Token.Length: > 0 } ? text.Replace(endpoint.Token, "[removed]", StringComparison.Ordinal) : text;

    private ProcessStartInfo Command(StepRequest request, string directory)
    {
        var info = new ProcessStartInfo(executable)
        {
            // Avoid discovering project instructions or configuration. File tools resolve paths in the step's copy.
            WorkingDirectory = directory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        void Add(params string[] args)
        {
            foreach (var arg in args)
            {
                info.ArgumentList.Add(arg);
            }
        }

        void Set(string key, object value) => Add("-c", $"{key}={JsonSerializer.Serialize(value)}");

        info.Environment[StepMark.Variable] = StepMark.Value;
        foreach (var key in new[] { "OPENAI_API_KEY", "CODEX_API_KEY", "OPENAI_BASE_URL", Token, Salon.Core.Rights.SearchKeyVariable })
        {
            info.Environment.Remove(key);
        }

        // Only salon writes, through the tools it grants to this attempt.
        Add("exec", "--json", "--ephemeral", "--ignore-user-config", "--ignore-rules", "--skip-git-repo-check",
            "--sandbox", "read-only", "--model", request.Model);
        Set("approval_policy", "never");
        if (request.Effort is { } effort)
        {
            Set("model_reasoning_effort", effort);
        }

        Set("project_doc_max_bytes", 0);
        Set("web_search", "disabled");
        foreach (var feature in new[] { "shell_tool", "apps", "plugins", "goals", "hooks" })
        {
            Set($"features.{feature}", false);
        }

        Set("agents.enabled", false);
        if (request.Tools is { Names.Count: > 0 } tools && request.ToolEndpoint is { } endpoint)
        {
            info.Environment[Token] = endpoint.Token;
            Set("mcp_servers.salon.url", endpoint.Address.AbsoluteUri);
            Set("mcp_servers.salon.bearer_token_env_var", Token);
            Set("mcp_servers.salon.enabled_tools", tools.Names);
            Set("mcp_servers.salon.required", true);
            Set("mcp_servers.salon.default_tools_approval_mode", "approve");
            Set("mcp_servers.salon.tool_timeout_sec", Math.Ceiling(request.ToolTimeout.TotalSeconds) + 60);
        }

        if (request.Kind == AgentStepKind.Verify)
        {
            Add("--output-schema", Path.Combine(directory, "verdict.json"));
        }

        Add("-");
        return info;
    }

    private static async Task WriteAsync(StreamWriter input, string prompt, CancellationToken token)
    {
        try
        {
            await input.WriteAsync(prompt.AsMemory(), token);
            input.Close();
        }
        catch (IOException)
        {
            // A process that closed the pipe early reports its own error.
        }
    }

    private static async Task<string> TailAsync(StreamReader reader, CancellationToken token)
    {
        var tail = new StringBuilder();
        var buffer = new char[2048];
        while (await reader.ReadAsync(buffer, token) is > 0 and var count)
        {
            tail.Append(buffer, 0, count);
            if (tail.Length > 4096)
            {
                tail.Remove(0, tail.Length - 4096);
            }
        }

        return tail.ToString().Trim();
    }
}
