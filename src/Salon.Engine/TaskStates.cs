using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// The states of one repository's tasks, read from their logs alone. It writes nothing. What it keeps only saves
/// reading a log's start again.
/// </summary>
internal sealed class TaskStates(string repositoryRoot, ISourceControl? sourceControl)
{
    private readonly Dictionary<string, (long Offset, TaskState State)> _read = new(StringComparer.Ordinal);
    private TaskArchive? _archive;

    public TaskArchive Archive => _archive ??= new TaskArchive(repositoryRoot, sourceControl);

    /// <summary>A task's state as its log now stands. Null where the log cannot be read, which keeps no other task from being read.</summary>
    public TaskState? Read(string taskId)
    {
        try
        {
            var (offset, state) = _read.TryGetValue(taskId, out var kept) ? kept : (0, TaskState.Initial);
            var read = Archive.Events(taskId).ReadFrom(offset);
            if (read.Offset < offset)
            {
                // The log was replaced.
                state = TaskState.Initial;
                read = Archive.Events(taskId).ReadFrom(0);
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
