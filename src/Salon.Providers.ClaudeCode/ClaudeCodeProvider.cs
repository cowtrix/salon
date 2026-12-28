using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;

namespace Salon.Providers.ClaudeCode;

/// <summary>
/// Runs each step attempt, and each turn of a conversation, as one headless Claude Code process in its working
/// directory. A conversation's session, and a step's where it is given one, is kept by the harness, under the id
/// salon gave it.
/// </summary>
/// <param name="userProfile">The folder the harness keeps its sessions under; null for the user's profile.</param>
public sealed class ClaudeCodeProvider(TimeProvider time, string executable = "claude", string? userProfile = null)
    : IAgentProvider, IConversationProvider, ISessionRemover, ISessionCompressor
{
    public const string ProviderName = "claude-code";

    private readonly ClaudeSessions _sessions = new(userProfile ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    public string Name => ProviderName;

    public ProviderCapabilities Capabilities =>
        ProviderCapabilities.RestrictsTools | ProviderCapabilities.StructuredOutput | ProviderCapabilities.CompressesSessions
        | ProviderCapabilities.AcceptsToolServer | ProviderCapabilities.NeedsFileTools | ProviderCapabilities.Resume;

    public IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken) =>
        RunAsync(
            request.WorkingDirectory,
            mcpConfig => ClaudeCommand.Arguments(request, mcpConfig),
            request.Prompt,
            request.Tools is null ? null : request.ToolEndpoint,
            request.ToolTimeout,
            request.Timeout,
            request.Waits,
            new ClaudeStream(request, time),
            cancellationToken);

    // Only a single line of standard input was probed as a /compact with words.
    public IAsyncEnumerable<AgentEvent> CompressAsync(StepRequest request, string words, CancellationToken cancellationToken) =>
        RunAsync(
            request.WorkingDirectory,
            mcpConfig => ClaudeCommand.Arguments(request, mcpConfig, compression: true),
            "/compact " + words.ReplaceLineEndings(" ").Trim(),
            request.Tools is null ? null : request.ToolEndpoint,
            request.ToolTimeout,
            request.Timeout,
            request.Waits,
            new ClaudeStream(request, time),
            cancellationToken);

    public IAsyncEnumerable<AgentEvent> RunTurnAsync(TurnRequest request, CancellationToken cancellationToken) =>
        RunAsync(
            request.HomeDirectory,
            mcpConfig => ClaudeCommand.TurnArguments(request, mcpConfig),
            request.Message,
            request.Tools is null ? null : request.ToolEndpoint,
            request.ToolTimeout,
            request.Timeout,
            waits: null,
            new ClaudeStream(request.WorkingDirectory, verdict: false, time),
            cancellationToken);

    public Task RemoveSessionAsync(string sessionId, CancellationToken cancellationToken) =>
        _sessions.RemoveAsync(sessionId, cancellationToken);

    /// <param name="arguments">The command line, given the file that points the harness at salon's tools when there is one.</param>
    /// <param name="input">What the agent is told, written to the process's standard input.</param>
    private async IAsyncEnumerable<AgentEvent> RunAsync(
        string workingDirectory,
        Func<string?, IReadOnlyList<string>> arguments,
        string input,
        ToolEndpoint? endpoint,
        TimeSpan toolTimeout,
        TimeSpan timeout,
        StepWaits? waits,
        ClaudeStream stream,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var info = new ProcessStartInfo(executable)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var name in ClaudeCommand.Dropped(info.Environment))
        {
            info.Environment.Remove(name);
        }

        info.Environment[StepMark.Variable] = StepMark.Value;

        // Kept out of the worktree and the scratch directory: it holds the token, and neither is the adapter's to write in.
        // Declared first, so that it goes however the run ends, and after the process has.
        using var mcpDirectory = endpoint is null ? null : new TokenDirectory();
        string? mcpConfig = null;
        if (endpoint is not null)
        {
            mcpConfig = Path.Combine(mcpDirectory!.Path, "mcp.json");
            var wait = toolTimeout + ClaudeCommand.ToolTimeoutMargin;
            await File.WriteAllTextAsync(mcpConfig, ClaudeCommand.McpConfig(endpoint, wait), cancellationToken);
            info.Environment["MCP_TOOL_TIMEOUT"] = ((long)wait.TotalMilliseconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        foreach (var argument in arguments(mcpConfig))
        {
            info.ArgumentList.Add(argument);
        }

        Process? started;
        try
        {
            started = Process.Start(info);
        }
        catch (System.ComponentModel.Win32Exception e)
        {
            throw new System.ComponentModel.Win32Exception(e.NativeErrorCode, $"{e.Message} {ClaudeCodeRegistration.SignInAdvice}");
        }

        using var process = started ?? throw new InvalidOperationException($"Could not start '{executable}'. {ClaudeCodeRegistration.SignInAdvice}");
        await using var deadline = new StepDeadline(timeout, waits, cancellationToken);
        var timedOut = false;
        try
        {
            var errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
            var written = WriteInputAsync(process, input);

            while (true)
            {
                string? line;
                try
                {
                    line = await process.StandardOutput.ReadLineAsync(deadline.Token);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    timedOut = true;
                    break;
                }

                if (line is null)
                {
                    break;
                }

                foreach (var e in stream.Read(Redact(line, endpoint)))
                {
                    yield return e;
                }
            }

            if (!timedOut)
            {
                try
                {
                    await process.WaitForExitAsync(deadline.Token);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    timedOut = true;
                }
            }

            if (timedOut)
            {
                await process.KillAndWaitAsync();
            }

            await written;
            var end = new ProcessEnd(process.ExitCode, Redact(await errors, endpoint), timedOut ? timeout : null);
            foreach (var e in stream.Finish(end))
            {
                yield return e;
            }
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

    private static string Redact(string text, ToolEndpoint? endpoint) =>
        endpoint is { Token.Length: > 0 } ? text.Replace(endpoint.Token, "[removed]", StringComparison.Ordinal) : text;

    /// <summary>A folder of a run's own for the file that holds its token.</summary>
    private sealed class TokenDirectory : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory("salon-mcp-").FullName;

        public void Dispose()
        {
            for (var tries = 0; tries < 5; tries++)
            {
                try
                {
                    Directory.Delete(Path, recursive: true);
                    return;
                }
                catch (DirectoryNotFoundException)
                {
                    return;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    // A harness that has not let go of the file yet. The token in it dies with the attempt.
                    Thread.Sleep(100);
                }
            }
        }
    }

    /// <summary>A process that exits without reading its input is reported by its exit, not by a broken pipe here.</summary>
    private static async Task WriteInputAsync(Process process, string input)
    {
        try
        {
            await process.StandardInput.WriteAsync(input);
            process.StandardInput.Close();
        }
        catch (IOException)
        {
        }
    }
}
