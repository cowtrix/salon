using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;

namespace Salon.Providers.ClaudeCode;

/// <summary>Runs each step attempt as one headless Claude Code process in the step's working directory.</summary>
public sealed class ClaudeCodeProvider(string executable = "claude") : IAgentProvider
{
    public const string ProviderName = "claude-code";

    public string Name => ProviderName;

    public ProviderCapabilities Capabilities =>
        ProviderCapabilities.RestrictsTools | ProviderCapabilities.StructuredOutput | ProviderCapabilities.CompressesSessions;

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
        foreach (var argument in ClaudeCommand.Arguments(request))
        {
            info.ArgumentList.Add(argument);
        }

        using var process = Process.Start(info) ?? throw new InvalidOperationException($"Could not start '{executable}'.");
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
