using System.Diagnostics;
using Salon.Core;
using Salon.Engine;
using Salon.UI;

namespace Salon.Cli;

/// <summary>
/// Carries out a page's commands by starting salon again as a process of its own, which drives the run and goes
/// on when this one ends. The command is <paramref name="fileName"/> with <paramref name="leading"/> before the rest.
/// </summary>
internal sealed class RunLauncher(string repositoryRoot, string fileName, IReadOnlyList<string> leading) : IRunCommands
{
    public const string Detached = "--detached";
    public const string DrivingPrefix = "driving ";

    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(1);

    private string WorkflowFolder => Path.Combine(repositoryRoot, "docs", "salon", "workflows");

    public IReadOnlyList<string> Workflows =>
    [
        .. Templates.Names,
        .. Directory.Exists(WorkflowFolder)
            ? Directory.GetFiles(WorkflowFolder, "*.json").Select(f => Path.GetFileName(f)!).Except(Templates.Names).Order(StringComparer.Ordinal)
            : Enumerable.Empty<string>(),
    ];

    public async Task<CommandOutcome> StartAsync(string task, string workflow, long? budget)
    {
        if (string.IsNullOrWhiteSpace(task))
        {
            return new CommandOutcome(false, "Say what the run is to do.");
        }

        if (!Workflows.Contains(workflow))
        {
            return new CommandOutcome(false, $"'{workflow}' is not a workflow of this repository.");
        }

        if (budget < 0)
        {
            return new CommandOutcome(false, "A budget is a whole number of tokens, zero or more.");
        }

        SalonConfig config;
        try
        {
            config = ConfigLoader.Load(repositoryRoot);
        }
        catch (SalonSetupException e)
        {
            return new CommandOutcome(false, e.Message);
        }

        // The task goes in a file, so that no command line carries its text.
        var folder = Directory.CreateTempSubdirectory("salon-start-").FullName;
        try
        {
            var taskFile = Path.Combine(folder, "task.txt");
            File.WriteAllText(taskFile, task);
            List<string> arguments =
            [
                Detached, "run", Templates.Names.Contains(workflow) ? workflow : Path.Combine(WorkflowFolder, workflow),
                "--provider", config.Provider, "--task-file", taskFile,
            ];
            if (budget is { } tokens)
            {
                arguments.AddRange(["--budget", tokens.ToString(System.Globalization.CultureInfo.InvariantCulture)]);
            }

            foreach (var (name, value) in config.ProviderOptions)
            {
                arguments.AddRange([$"--{name}", value]);
            }

            return await LaunchAsync(arguments);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    public Task<CommandOutcome> DecideAsync(string runId, bool approve, string reason)
    {
        if (!Validator.IsValidRunId(runId))
        {
            return Task.FromResult(new CommandOutcome(false, $"'{runId}' is not a run id."));
        }

        List<string> arguments = [Detached, "decide", runId, approve ? "approve" : "reject"];
        if (!string.IsNullOrWhiteSpace(reason))
        {
            arguments.AddRange(["--reason", reason.Trim()]);
        }

        return LaunchAsync(arguments);
    }

    /// <summary>Starts the command and waits until it says it is driving a run, or ends, whichever is first.</summary>
    private async Task<CommandOutcome> LaunchAsync(IEnumerable<string> arguments)
    {
        // The process gets pipes of its own: handles shared with this one would tie the two together.
        var info = new ProcessStartInfo(fileName)
        {
            WorkingDirectory = repositoryRoot,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in leading.Concat(arguments))
        {
            info.ArgumentList.Add(argument);
        }

        Process process;
        try
        {
            ChildProcesses.KeepStandardHandles();
            process = Process.Start(info)!;
        }
        catch (System.ComponentModel.Win32Exception e)
        {
            return new CommandOutcome(false, $"salon could not be started from {fileName}: {e.Message}");
        }

        using (process)
        {
            process.StandardInput.Close();
            var error = process.StandardError.ReadToEndAsync();
            using var limit = new CancellationTokenSource(Patience);
            try
            {
                while (await process.StandardOutput.ReadLineAsync(limit.Token) is { } line)
                {
                    if (line.StartsWith(DrivingPrefix, StringComparison.Ordinal))
                    {
                        var runId = line[DrivingPrefix.Length..].Trim();
                        return new CommandOutcome(true, $"Run {runId} is being driven.", runId);
                    }
                }

                await process.WaitForExitAsync(limit.Token);
                var said = (await error).Trim();
                return new CommandOutcome(false, said.Length > 0 ? said : $"salon ended with exit code {process.ExitCode} and said nothing.");
            }
            catch (OperationCanceledException)
            {
                return new CommandOutcome(false, "salon was started and has not said in a minute that it is driving the run. It may still be starting; look for the run in the list.");
            }
        }
    }
}
