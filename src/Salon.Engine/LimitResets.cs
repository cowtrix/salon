using Salon.Core;

namespace Salon.Engine;

/// <summary>A task stopped at the provider's limit that may be tried again. <paramref name="Stop"/> is that stop's number in the task's log.</summary>
public sealed record ResumeDue(string TaskId, long Stop);

/// <summary>
/// The tasks of one repository, of a plan or not, that are now to be resumed after the provider's limit, by
/// <see cref="LimitRetry"/>, read from the tasks' logs alone. It writes nothing.
/// </summary>
public sealed class LimitResets(TaskStates tasks)
{
    private readonly TaskStates _tasks = tasks;

    public IReadOnlyList<ResumeDue> Due(DateTimeOffset now)
    {
        var due = new List<ResumeDue>();
        foreach (var id in _tasks.Archive.TaskIds())
        {
            if (_tasks.Read(id) is { Outcome: TaskOutcome.ProviderLimit, Finished: false, GivenUp: false, ProviderStop: { } stop }
                && now >= LimitRetry.At(stop.At, stop.Until))
            {
                due.Add(new ResumeDue(id, stop.Seq));
            }
        }

        return due;
    }
}
