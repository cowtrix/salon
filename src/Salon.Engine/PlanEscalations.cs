using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

/// <summary>What of an approved plan waits on someone above its tasks, read from the plan's log and its tasks' logs.</summary>
public static class PlanEscalations
{
    /// <summary>The plan's tasks that are neither merged nor ended, as their own logs have them. One that cannot be read is left out.</summary>
    public static IReadOnlyList<TaskView> Waiting(TaskArchive archive, PlanState state)
    {
        // The archive is of the repository's main checkout, whose salon.json gives the weights.
        var weights = ConfigLoader.TryWeights(archive.Root);
        var views = new List<TaskView>();
        foreach (var task in state.Tasks.Where(task => !task.Dropped && task.Merged is null))
        {
            try
            {
                var read = archive.Events(task.TaskId).ReadFrom(0);
                if (read.Problem is null)
                {
                    views.Add(TaskView.Build(task.TaskId, archive.Workflow(task.TaskId), read.Events, weights: weights) with { DrivenBy = archive.DrivenBy(task.TaskId) });
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
            }
        }

        return views;
    }

    public static IReadOnlyList<PlanEscalation> Current(TaskArchive archive, PlanState state, PlanSpent? spent) =>
        Owner.Escalations(state, Waiting(archive, state), spent);

    /// <summary>
    /// Those of the plan's escalations an agent names by <paramref name="about"/>: by what salon named each by,
    /// or, for a task's, by the task's id or address.
    /// </summary>
    public static IReadOnlyList<PlanEscalation> Named(TaskArchive archive, PlanState state, PlanSpent? spent, string about)
    {
        about = about.Trim();
        var task = state.Tasks.FirstOrDefault(task => !task.NeverBegan && (task.TaskId == about || (task.Address.Length > 0 && task.Address == about)));
        return [.. Current(archive, state, spent).Where(escalation =>
            string.Equals(escalation.About, about, StringComparison.OrdinalIgnoreCase)
            || (task is not null && escalation.Key.StartsWith($"task:{task.TaskId}:", StringComparison.Ordinal)))];
    }
}
