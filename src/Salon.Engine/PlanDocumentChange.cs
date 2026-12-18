using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// A task's change to its plan's document: the document read where the task began and as its step left it. The
/// task keeps it only where it ticks and splits the task's own steps (<see cref="TaskPlanChanges"/>).
/// </summary>
/// <param name="Steps">The letters of the task's steps and parts in the plan.</param>
/// <param name="Before">The text at a path where the task began; null where there was none.</param>
/// <param name="After">The text at a path as the step left it; null where there is none.</param>
internal sealed record PlanDocumentChange(Address Plan, IReadOnlyCollection<string> Steps, Address? Task, Func<string, string?> Before, Func<string, string?> After) : IPlanDocumentRule
{
    /// <summary>Whether the task may tick and split its steps: it has an address and builds steps of the plan.</summary>
    public bool Offered => Task is not null && Steps.Count > 0;

    public bool Holds(string path) => PlanTasks.IsDocumentOf(Plan, Globs.Normalize(path));

    /// <summary>Why the change at the plan's document is not kept; empty where it is.</summary>
    public IReadOnlyList<string> Refusals(string path) => Refusals(path, After(Globs.Normalize(path)));

    /// <summary>Why the plan's document, were it to hold <paramref name="after"/>, would not be kept; empty where it would.</summary>
    public IReadOnlyList<string> Refusals(string path, string? after)
    {
        var normalized = Globs.Normalize(path);
        return (Before(normalized), after) switch
        {
            (null, _) => [$"{normalized} is not {Plan}'s document where the task began. A task changes only the document its plan has."],
            (_, null) => [$"{normalized} is taken away. A task ticks its steps in its plan's document and leaves the rest."],
            ({ } was, { } now) => TaskPlanChanges.Refusals(Plan, was, now, Steps, Task),
        };
    }

    /// <summary>The paths given, with why the plan's document among them is not kept.</summary>
    public static string Explain(IEnumerable<string> paths, PlanDocumentChange? document) =>
        string.Join(", ", paths.Select(path => document is not null && document.Holds(path) && document.Refusals(path) is { Count: > 0 } refused
            ? $"{path} ({string.Join(" ", refused)})"
            : path));
}
