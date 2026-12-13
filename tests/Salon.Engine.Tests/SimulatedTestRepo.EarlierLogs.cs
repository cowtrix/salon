using Salon.Core;

namespace Salon.Engine.Tests;

internal static class SimulatedTestRepoEarlierLogs
{
    /// <summary>
    /// Rewrites the log of a task that waits on a choice into the one an earlier salon wrote for a choice the step
    /// went on past: the choice is marked so, and its attempt succeeded. No salon writes such a log now. Resuming
    /// the task then carries it on as that salon would have.
    /// </summary>
    public static void WentOnPastItsChoices(this SimulatedTestRepo repo, string taskId)
    {
        var events = repo.Events(taskId).Select(e => e switch
        {
            ChoicesOffered offered => offered with { ProceedsMeanwhile = true },
            StepFinished { Asking: true } finished => finished with { Asking = false, Succeeded = true },
            _ => e,
        });
        File.WriteAllLines(Path.Combine(repo.TasksDirectory, taskId, "events.jsonl"), events.Select(SalonJson.SerializeEvent).ToList());
    }
}
