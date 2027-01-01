using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>A delegated task's work held to its Specialist's grant as it stands now: before it goes on, is merged or lands.</summary>
internal static class DelegatedWork
{
    /// <summary>Why it may not, its workflow, rights or changes being beyond every bound together; null when it may.</summary>
    /// <param name="planDocument">The document of the task's plan, which salon ticks on the task's branch.</param>
    public static string? Refusal(
        SpendingLimit limit, IRepository repository, string specialist, string taskId, TaskState state, Workflow workflow,
        IReadOnlyList<string> protectedPaths, string? planDocument)
    {
        var (grant, gone) = limit.Grant(specialist);
        if (grant is null)
        {
            return gone;
        }

        var authority = new DelegatedAuthority(grant, state.Territory, protectedPaths);
        var problems = authority.Refusals(workflow, state.WorkflowGrantName).ToList();
        if (state is { BaseCommit: { } from, Head: { } head })
        {
            // Salon's own writing on the branch is not the task's: its record, and the plan it ticks.
            var salons = state.PlanSteps.Select(Addresses.ParseStep).OfType<StepAddress>()
                .SelectMany(step => PlanFiles.PathsOf(repository.RootFolder, step.Plan))
                .ToHashSet(StringComparer.Ordinal);
            if (planDocument is not null)
            {
                salons.Add(planDocument);
            }

            var outside = repository.PathsChanged(from, head)
                // Where salon alone moved a library's pointer, its files are what was changed.
                .Except(state.SalonsPointers, StringComparer.Ordinal)
                .Concat(state.LibraryFiles)
                .Where(path => !path.StartsWith(Driver.RecordPath(taskId, ""), StringComparison.Ordinal) && !salons.Contains(path)
                    && !workflow.Steps.Any(step => step.Kind == StepKind.Author && authority.Writes(step, path)))
                .ToList();
            if (outside.Count > 0)
            {
                problems.Add($"It has changed {string.Join(", ", outside)}, which Specialist {authority.Name} may not have it write now.");
            }
        }

        return problems.Count == 0 ? null : string.Join(" ", problems);
    }
}
