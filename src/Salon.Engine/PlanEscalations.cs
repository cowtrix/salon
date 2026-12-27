using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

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
                if (new TaskRecords(archive, mayWrite: false).Kept(task.TaskId) is { } record)
                {
                    views.Add(record.ViewWith(weights) with { DrivenBy = archive.DrivenBy(task.TaskId) });
                    continue;
                }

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
        Owner.Escalations(state, Judged(archive.Source, state), Waiting(archive, state), spent);

    /// <summary>
    /// The plan's document as its failed steps are judged from: as its branch has it, ticked as the log and, once the
    /// last gate has landed, the repository's branch have it. Null where it cannot be read, and where no step of the
    /// plan has failed, so that it is then not read.
    /// </summary>
    public static PlanDocument? Judged(IRepository repository, PlanState state)
    {
        if (state is not { Failures.Count: > 0, Plan: { } name, Branch: { } branch, Document: { } path }
            || Addresses.Parse(name) is not { Kind: Addresses.Plan } plan)
        {
            return null;
        }

        try
        {
            return repository.ReadFileAt(repository.ResolveBranch(branch), path) is { } text
                ? HumanSteps.Ticked(Plans.Read(plan, state.WithAdded(text)), state, PlanMarksDone.OnInto(repository, plan, state))
                : null;
        }
        catch (SourceControlException)
        {
            return null;
        }
    }

    /// <summary>
    /// Whether the plan's problem of <paramref name="key"/> no longer stands. False where that cannot be told: its task's log
    /// cannot be read, it is the budget's and what was used cannot be counted, or it is a failed step's and the plan's
    /// document cannot be read.
    /// </summary>
    public static bool Gone(TaskArchive archive, PlanState state, PlanSpent? spent, string key)
    {
        if (spent is null && key.StartsWith("budget:", StringComparison.Ordinal))
        {
            return false;
        }

        var document = Judged(archive.Source, state);
        if (document is null && Escalations.FailureKeyed(key))
        {
            return false;
        }

        var waiting = Waiting(archive, state);
        var unread = state.Tasks.Any(task => !task.Dropped && task.Merged is null && !task.NeverBegan
            && key.StartsWith($"task:{task.TaskId}:", StringComparison.Ordinal) && waiting.All(view => view.TaskId != task.TaskId));
        return !unread && Owner.Escalations(state, document, waiting, spent).All(escalation => escalation.Key != key);
    }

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
