using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// Reads, for <c>read_log</c>, the log of a task or plan run that a task's description cites, from the main checkout
/// of one repository. It reads nothing through a link and takes no path: what it is given is an address or a task's
/// id, and only a task found in the tasks folder, or a plan's address, is made into a path.
/// </summary>
internal sealed class CitedLogReader(IRepository repository)
{
    /// <summary>The log that was asked for, and what it says.</summary>
    internal sealed record Read(string Log, string Said);

    /// <summary>What the log says, or why it is not given; one of the two is null.</summary>
    public (Read? Log, string? Refusal) Of(string description, string asked, string? step)
    {
        var cited = CitedLogs.Cited(description);
        var address = Addresses.Parse(asked);
        if (address is null && !Validator.IsValidTaskId(asked))
        {
            return Refused("Give the address or the id of one task or plan run, such as SAL-TK-4 or SAL-PL-2. read_log takes no path.");
        }

        try
        {
            if (address is { Kind: Addresses.Plan } plan)
            {
                return cited.Contains(plan) ? PlanRun(plan, step) : NotCited(asked);
            }

            return Task(description, cited, asked, address, step);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return Refused($"The log of {asked} could not be read: {e.GetType().Name}.");
        }
    }

    private (Read?, string?) Task(string description, IReadOnlySet<Address> cited, string asked, Address? address, string? step)
    {
        var archive = TaskArchive.OfMain(repository);
        var taskId = address is { Kind: Addresses.Task } task ? archive.TaskIdOf(task)
            : address is null && archive.TaskIds().Contains(asked, StringComparer.Ordinal) ? asked
            : null;
        var given = address is { } a
            ? cited.Contains(a) || (taskId is not null && CitedLogs.Names(description, taskId))
            : CitedLogs.Names(description, asked) || (taskId is not null && cited.Any(c => c.Kind == Addresses.Task && archive.TaskIdOf(c) == taskId));
        if (!given)
        {
            return NotCited(asked);
        }

        if (taskId is null)
        {
            return Refused($"This repository has no log of a task {asked}. A linked file or folder is not read.");
        }

        var read = archive.Events(taskId).ReadFrom(0);
        var said = CitedLogs.Of(read.Events, step);
        return (new Read(address?.ToString() ?? taskId, read.Problem is null ? said : $"{said}The rest of the log could not be read.\n"), null);
    }

    private (Read?, string?) PlanRun(Address plan, string? step)
    {
        var root = repository.MainRootFolder;
        var log = new PlanLog(root, plan);
        if (!File.Exists(log.File) || IsLinked(root, log.File))
        {
            return Refused($"This repository has no log of a run of {plan}. A linked file or folder is not read.");
        }

        return (new Read(plan.ToString(), CitedLogs.Of(log.Read(), step)), null);
    }

    /// <summary>Whether the file, or a folder between it and the root, is a link.</summary>
    private static bool IsLinked(string root, string file)
    {
        for (var path = file; path.Length > root.Length; path = Path.GetDirectoryName(path)!)
        {
            FileSystemInfo entry = Directory.Exists(path) ? new DirectoryInfo(path) : new FileInfo(path);
            if (entry.LinkTarget is not null)
            {
                return true;
            }
        }

        return false;
    }

    private static (Read?, string?) NotCited(string asked) =>
        Refused($"The task's description does not cite {asked}, so its log is not given.");

    private static (Read?, string?) Refused(string why) => (null, why);
}
