using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;

namespace Salon.Providers.ClaudeCode;

/// <summary>Tasks each step attempt as one headless Claude Code process in the step's working directory.</summary>
public sealed class ClaudeCodeProvider(string executable = "claude") : IAgentProvider
{
    public const string ProviderName = "claude-code";

    public string Name => ProviderName;

    public ProviderCapabilities Capabilities =>
        ProviderCapabilities.RestrictsTools | ProviderCapabilities.StructuredOutput | ProviderCapabilities.CompressesSessions
        | ProviderCapabilities.AcceptsToolServer;

    public async IAsyncEnumerable<AgentEvent> RunStepAsync(
        StepRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var info = new ProcessStartInfo(executable)
        {
            WorkingDirectory = request.WorkingDirectory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        // Kept out of the worktree and the scratch directory: it holds the token, and neither is the adapter's to write in.
        string? mcpDirectory = null;
        string? mcpConfig = null;
        if (request.ToolEndpoint is { } endpoint && request.Tools is not null)
        {
            mcpDirectory = Directory.CreateTempSubdirectory("salon-mcp-").FullName;
            mcpConfig = Path.Combine(mcpDirectory, "mcp.json");
            await File.WriteAllTextAsync(mcpConfig, ClaudeCommand.McpConfig(endpoint), cancellationToken);
            var wait = request.ToolTimeout + ClaudeCommand.ToolTimeoutMargin;
            info.Environment["MCP_TOOL_TIMEOUT"] = ((long)wait.TotalMilliseconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        foreach (var argument in ClaudeCommand.Arguments(request, mcpConfig))
        {
            info.ArgumentList.Add(argument);
        }

        Process? started;
        try
        {
            started = Process.Start(info);
        }
        catch
        {
            Remove(mcpDirectory);
            throw;
        }

        using var process = started ?? throw new InvalidOperationException($"Could not start '{executable}'.");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var stream = new ClaudeStream(request);
        var timedOut = false;
        try
        {
            if (request.Timeout > TimeSpan.Zero)
            {
                deadline.CancelAfter(request.Timeout);
            }

            var errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
            var prompt = WritePromptAsync(process, request.Prompt);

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

                foreach (var e in stream.Read(line))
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
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None);
            }

            await prompt;
            var end = new ProcessEnd(process.ExitCode, await errors, timedOut ? request.Timeout : null);
            foreach (var e in stream.Finish(end))
            {
                yield return e;
            }
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            Remove(mcpDirectory);
        }
    }

    private static void Remove(string? directory)
    {
        for (var tries = 0; directory is not null && tries < 5; tries++)
        {
            try
            {
                Directory.Delete(directory, recursive: true);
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

    /// <summary>A process that exits without reading its input is reported by its exit, not by a broken pipe here.</summary>
    private static async Task WritePromptAsync(Process process, string prompt)
    {
        try
        {
            await process.StandardInput.WriteAsync(prompt);
            process.StandardInput.Close();
        }
        catch (IOException)
        {
        }
    }
}
