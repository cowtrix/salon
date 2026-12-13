using System.Diagnostics;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>One command line to run: where, for how long, and how much of its output to keep.</summary>
/// <param name="OutputLimit">The most output kept; null for the default, <see cref="int.MaxValue"/> for all of it.</param>
/// <param name="Started">Called with the started process, for the resource queue's attach. A runner that starts none never calls it.</param>
internal sealed record CommandRequest(
    string CommandLine,
    string WorkingDirectory,
    TimeSpan Timeout,
    int? OutputLimit = null,
    Action<Process>? Started = null,
    string? JobName = null);

/// <summary>The one way checks and an agent's tool commands are run.</summary>
internal interface ICommandRunner
{
    Task<ToolProcessResult> RunAsync(CommandRequest request, CancellationToken cancellationToken);
}

/// <summary>Runs a command line in a shell, as a process.</summary>
internal sealed class ShellCommandRunner(ISourceControl? sourceControl = null) : ICommandRunner
{
    public static ShellCommandRunner Instance { get; } = new();

    public Task<ToolProcessResult> RunAsync(CommandRequest request, CancellationToken cancellationToken) =>
        ToolProcess.RunShellAsync(request.CommandLine, request.WorkingDirectory, request.Timeout, cancellationToken, request.Started, request.OutputLimit, request.JobName, sourceControl);
}
