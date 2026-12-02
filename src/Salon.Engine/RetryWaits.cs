using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>A task of no plan whose wait is over: the task at <paramref name="After"/> is merged, or ended unmerged.</summary>
public sealed record WaitDue(string TaskId, string After);

/// <summary>
/// The waits of one repository's tasks that are now to be followed, read from the tasks' logs alone. It writes
/// nothing. What it keeps only saves reading a log's start again.
/// </summary>
public sealed class RetryWaits(string repositoryRoot, ISourceControl? sourceControl = null)
{
    private readonly Dictionary<string, (long Offset, TaskState State)> _read = new(StringComparer.Ordinal);
    private TaskArchive? _archive;

    public IReadOnlyList<WaitDue> Due()
    {
        var archive = _archive ??= new TaskArchive(repositoryRoot, sourceControl);
        var due = new List<WaitDue>();
        foreach (var id in archive.TaskIds())
        {
            // A task of a plan is its owner's to retry.
            if (Read(archive, id) is { Outcome: TaskOutcome.Escalated, Finished: false, GivenUp: false, Plan: null, WaitsOn: { } after }
                && Addresses.Parse(after) is { } address
                && archive.TaskIdOf(address) is { } other
                && Read(archive, other) is { } awaited
                && (awaited.IsMerged || awaited.EndedUnmerged))
            {
                due.Add(new WaitDue(id, after));
            }
        }

        return due;
    }

    /// <summary>A task's state as its log now stands. Null where the log cannot be read, which keeps no other task from being read.</summary>
    private TaskState? Read(TaskArchive archive, string taskId)
    {
        try
        {
            var (offset, state) = _read.TryGetValue(taskId, out var kept) ? kept : (0, TaskState.Initial);
            var read = archive.Events(taskId).ReadFrom(offset);
            if (read.Offset < offset)
            {
                // The log was replaced.
                state = TaskState.Initial;
                read = archive.Events(taskId).ReadFrom(0);
            }

            state = read.Events.Aggregate(state, (s, e) => s.Apply(e));
            _read[taskId] = (read.Offset, state);
            return read.Problem is null ? state : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return null;
        }
    }
}
