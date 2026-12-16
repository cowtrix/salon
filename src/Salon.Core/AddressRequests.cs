namespace Salon.Core;

/// <summary>Which new addresses a task may ask for, as its validated workflow says. No right grants it, and none widens it. No I/O.</summary>
public static class AddressRequests
{
    public const string Tool = "request_address";

    /// <summary>Whether an author step may write the file of a concept that is not there yet.</summary>
    public static bool WritesNewConcept(Step step, SalonConfig config)
    {
        var file = NewConceptFile(config);
        return step.Kind == StepKind.Author
            && Globs.MatchesAny(step.WriteScope, file)
            && !Policy.IsProtected(Policy.ProtectedPaths(config), file);
    }

    /// <summary>The file of a concept no repository has: a scope that names concepts one by one changes them and makes none.</summary>
    public static string NewConceptFile(SalonConfig config) => $"docs/salon/concepts/{config.Prefix ?? "AAA"}-CN-999999999-term.md";

    public static bool OfferedTo(Step step, SalonConfig config) => step.RunsOnProvider && WritesNewConcept(step, config);

    /// <summary>
    /// Why an address of a kind may not be asked for; null when it may. <paramref name="steps"/> are those of the
    /// workflow as the task runs it, narrowed to its territory, or the one step that asks.
    /// </summary>
    /// <param name="writesPlan">Whether the task writes a new plan, whose address comes with its start.</param>
    public static string? Refusal(string kind, IEnumerable<Step> steps, SalonConfig config, bool writesPlan) => kind switch
    {
        Addresses.Concept => steps.Any(step => WritesNewConcept(step, config))
            ? null
            : "No CN address is given: no step here may write a new concept under docs/salon/concepts/.",
        Addresses.Plan => writesPlan
            ? null
            : "No PL address is given: only a task of the plan workflow that writes a new plan has one.",
        _ => $"No address of kind '{kind}' is given on request: ask for {Addresses.Concept}.",
    };
}
