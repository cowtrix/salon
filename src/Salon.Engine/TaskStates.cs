using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// The states of one repository's tasks, read from their logs alone. It writes nothing. What it keeps only saves
/// reading a log's start again.
/// </summary>
internal sealed class TaskStates(string repositoryRoot, TaskArchiveFactory archives)
{
    private readonly Dictionary<string, (long Offset, TaskState State, long Gate, long Escalation, (long, DateTime)? Stamp)> _read = new(StringComparer.Ordinal);
    private TaskArchive? _archive;

    public TaskArchive Archive => _archive ??= archives.For(repositoryRoot);

    /// <summary>A task's state as its log now stands. Null where the log cannot be read, which keeps no other task from being read.</summary>
    public TaskState? Read(string taskId) => ReadWithRecords(taskId)?.State;

    /// <summary>As <see cref="Read"/>, with the records that last opened a gate and last escalated; zero where none did.</summary>
    public (TaskState State, long Gate, long Escalation)? ReadWithRecords(string taskId)
    {
        try
        {
            var log = new FileInfo(Archive.Events(taskId).Path);
            // Taken before the read, so that a line written meanwhile is seen at the next ask.
            (long, DateTime)? stamp = log.Exists ? (log.Length, log.LastWriteTimeUtc) : null;
            var known = _read.TryGetValue(taskId, out var kept);
            if (known && stamp is not null && kept.Stamp == stamp)
            {
                return (kept.State, kept.Gate, kept.Escalation);
            }

            var (offset, state, gate, escalation) = known ? (kept.Offset, kept.State, kept.Gate, kept.Escalation) : (0, TaskState.Initial, 0, 0);
            var read = Archive.Events(taskId).ReadFrom(offset);
            if (read.Offset < offset)
            {
                // The log was replaced.
                (state, gate, escalation) = (TaskState.Initial, 0, 0);
                read = Archive.Events(taskId).ReadFrom(0);
            }

            state = read.Events.Aggregate(state, (s, e) => s.Apply(e));
            gate = read.Events.OfType<GateOpened>().LastOrDefault()?.Seq ?? gate;
            escalation = read.Events.OfType<Escalated>().LastOrDefault()?.Seq ?? escalation;
            // With no stamp where a line could not be read, so that it is tried again.
            _read[taskId] = (read.Offset, state, gate, escalation, read.Problem is null ? stamp : null);
            return read.Problem is null ? (state, gate, escalation) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return null;
        }
    }
}
