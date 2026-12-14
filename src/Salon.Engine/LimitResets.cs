using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>A task stopped at the provider's limit whose reset has passed. <paramref name="Stop"/> is that stop's number in the task's log.</summary>
public sealed record ResumeDue(string TaskId, long Stop);

/// <summary>
/// The tasks of one repository, of a plan or not, that are now to be resumed after the provider's limit, read from
/// the tasks' logs alone. It writes nothing. A task whose latest stop names no reset is never one.
/// </summary>
public sealed class LimitResets(string repositoryRoot, TaskArchiveFactory archives)
{
    /// <summary>For <c>Salon.Host</c>, which registers nothing of the engine's.</summary>
    public LimitResets(string repositoryRoot, ISourceControl sourceControl)
        : this(repositoryRoot, new TaskArchiveFactory(sourceControl))
    {
    }

    /// <summary>The least a task is left stopped where the reset named had already passed as the stop was recorded.</summary>
    public static readonly TimeSpan PastReset = TimeSpan.FromMinutes(5);

    private readonly TaskStates _tasks = new(repositoryRoot, archives);

    public IReadOnlyList<ResumeDue> Due(DateTimeOffset now)
    {
        var due = new List<ResumeDue>();
        foreach (var id in _tasks.Archive.TaskIds())
        {
            if (_tasks.Read(id) is { Outcome: TaskOutcome.ProviderLimit, Finished: false, GivenUp: false, ProviderStop: { Until: { } until } stop }
                && now >= until
                // Without this, a provider that keeps naming a time gone by would have the step run over and over.
                && (until > stop.At || now >= stop.At + PastReset))
            {
                due.Add(new ResumeDue(id, stop.Seq));
            }
        }

        return due;
    }
}
