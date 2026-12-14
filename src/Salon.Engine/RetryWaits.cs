using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>A task of no plan whose wait is over: the task at <paramref name="After"/> is merged, or ended unmerged.</summary>
public sealed record WaitDue(string TaskId, string After);

/// <summary>The waits of one repository's tasks that are now to be followed, read from the tasks' logs alone. It writes nothing.</summary>
public sealed class RetryWaits(string repositoryRoot, TaskArchiveFactory archives)
{
    private readonly TaskStates _tasks = new(repositoryRoot, archives);

    /// <summary>For <c>Salon.Host</c>, which registers nothing of the engine's.</summary>
    public RetryWaits(string repositoryRoot, ISourceControl sourceControl)
        : this(repositoryRoot, new TaskArchiveFactory(sourceControl))
    {
    }

    public IReadOnlyList<WaitDue> Due()
    {
        var archive = _tasks.Archive;
        var due = new List<WaitDue>();
        foreach (var id in archive.TaskIds())
        {
            // A task of a plan is its owner's to retry.
            if (_tasks.Read(id) is { Outcome: TaskOutcome.Escalated, Finished: false, GivenUp: false, Plan: null, WaitsOn: { } after }
                && Addresses.Parse(after) is { } address
                && archive.TaskIdOf(address) is { } other
                && _tasks.Read(other) is { } awaited
                && (awaited.IsMerged || awaited.EndedUnmerged))
            {
                due.Add(new WaitDue(id, after));
            }
        }

        return due;
    }
}
