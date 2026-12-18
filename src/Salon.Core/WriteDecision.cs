namespace Salon.Core;

/// <summary>How a task's plan's document is ruled, apart from the write scope.</summary>
public interface IPlanDocumentRule
{
    bool Holds(string path);

    /// <summary>Why the change at the plan's document is not kept; empty where it is.</summary>
    IReadOnlyList<string> Refusals(string path);
}

/// <summary>Which changed paths a step may not keep: the driver's decision, and the explanation's. No I/O.</summary>
public static class WriteDecision
{
    /// <summary>The changed paths a step may not keep: outside its write scope, or protected whatever the scope says.</summary>
    /// <param name="territory">What the task's plan lets its tasks write, which is a writing step's scope (<see cref="Step.WithinTerritory"/>); null for a task that has no plan.</param>
    /// <param name="document">The task's plan's document, which an author keeps changed only as the rule allows; null for a task that has no plan.</param>
    public static IReadOnlyList<string> OutsideScope(Step step, IReadOnlyList<string> protectedPaths, IEnumerable<string> changedPaths, IReadOnlyList<string>? territory = null, IPlanDocumentRule? document = null)
    {
        var scope = step.WithinTerritory(territory).WriteScope;
        return changedPaths
            .Where(path => document is not null && document.Holds(path)
                ? scope.Count == 0 || document.Refusals(path).Count > 0
                : !Globs.MatchesAny(scope, path) || Policy.IsProtected(protectedPaths, path))
            .ToList();
    }

    /// <summary><see cref="OutsideScope"/> for a task: a delegated one is held to every bound on it together.</summary>
    /// <param name="delegated">A Specialist delegated the task.</param>
    /// <param name="authority">The bounds of that delegation; null where there is none to be had, and then nothing is within them.</param>
    public static IReadOnlyList<string> Outside(
        Step step, IReadOnlyList<string> protectedPaths, IEnumerable<string> changedPaths, IReadOnlyList<string>? territory,
        bool delegated, DelegatedAuthority? authority, IPlanDocumentRule? document = null)
    {
        if (!delegated)
        {
            return OutsideScope(step, protectedPaths, changedPaths, territory, document);
        }

        var changed = changedPaths.ToList();
        var beyondStep = OutsideScope(step, protectedPaths, changed, territory: null, document);
        return changed
            .Where(path => beyondStep.Contains(path) || (document?.Holds(path) != true && authority?.Within(path) != true))
            .ToList();
    }
}
