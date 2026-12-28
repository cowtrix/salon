using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// The tasks of one repository that stalled and are to be resumed, read from the logs. It writes nothing. A task
/// whose driver died since its last finished step is left to the person, and so is a plan's task unless that plan is
/// approved and still waits for it.
/// </summary>
/// <param name="gone">Whether the process that drove the task in that folder has certainly ended.</param>
public sealed class StalledTasks(string repositoryRoot, TaskArchiveFactory archives, Func<string, bool>? gone = null)
{
    private readonly TaskStates _tasks = new(repositoryRoot, archives);
    private readonly Func<string, bool> _gone = gone ?? TaskLock.DriverGone;

    public IReadOnlyList<string> Due()
    {
        var due = new List<string>();
        foreach (var id in _tasks.Archive.TaskIds())
        {
            try
            {
                if (_tasks.Read(id) is { Outcome: TaskOutcome.Running, Finished: false, GivenUp: false, WaitsOnAnswers: false, DiedSinceStep: false } task
                    && (task.Plan is not { } plan || PlanWaitsFor(repositoryRoot, plan, id))
                    && _gone(Path.Combine(Driver.TasksDirectory(repositoryRoot), id)))
                {
                    due.Add(id);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                // A look that fails says nothing about a task.
            }
        }

        return due;
    }

    /// <summary>Whether that plan is approved and still waits for the task.</summary>
    internal static bool PlanWaitsFor(string repositoryRoot, string plan, string id) =>
        Addresses.Parse(plan) is { } address
        && new PlanLog(repositoryRoot, address).State() is { Approved: true, Declined: null } state
        && state.Tasks.Any(task => task.TaskId == id && task is { Dropped: false, Discarded: false, Merged: null });
}
