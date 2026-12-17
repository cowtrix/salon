namespace Salon.Core;

/// <summary>
/// The one workflow that may change a Specialist definition. It is known by its shape, not its name alone: a workflow
/// that is called the same and lacks the review or the person's gate is held to the protected paths like any other.
/// </summary>
public static class SpecialistDrafting
{
    public const string Workflow = "specialist";

    /// <summary>The tool that runs the check landing applies to the draft in the working copy.</summary>
    public const string CheckTool = "check_definition";

    /// <summary>Whether the step is offered <see cref="CheckTool"/>: the author or the reviewer of the drafting workflow.</summary>
    public static bool OfferedTo(Step step, bool drafting) => drafting && step.RunsOnProvider && step.Kind is StepKind.Author or StepKind.Verify;

    /// <summary>The definitions as a protected path.</summary>
    public const string Protected = $"{SpecialistDefinition.Folder}/**";

    /// <summary>Where the drafting workflow's author may write.</summary>
    public const string WriteScope = $"{SpecialistDefinition.Folder}/*.json";

    public static bool Is(Workflow workflow) =>
        workflow is { Id: Workflow, Assembled: false, Steps: [var write, var review, var gate] }
        && write is { Kind: StepKind.Author, WriteScope: [WriteScope] }
        && review.Kind == StepKind.Verify && review.Verifies.Contains(write.Id)
        && gate.Kind == StepKind.HumanGate && gate.GoesTo != Desk.Dispatcher
        && workflow.Steps.All(s => s.Rights is not { Count: > 0 });

    /// <summary>The protected paths a step is held to: the definitions are open to the drafting workflow alone.</summary>
    public static IReadOnlyList<string> Guarding(IReadOnlyList<string> protectedPaths, bool drafting)
    {
        if (!drafting)
        {
            return protectedPaths;
        }

        // The first is salon's own entry; one the repository's configuration repeats still holds.
        var rest = protectedPaths.ToList();
        rest.Remove(Protected);
        return rest;
    }

    public static bool IsDefinition(string path) =>
        path.StartsWith($"{SpecialistDefinition.Folder}/", StringComparison.Ordinal)
        && path.EndsWith(".json", StringComparison.Ordinal)
        && path.IndexOf('/', SpecialistDefinition.Folder.Length + 1) < 0;

    /// <summary>What of the changed paths is the draft: salon's records of the task are not.</summary>
    public static IReadOnlyList<string> Drafted(IEnumerable<string> changed) =>
        [.. changed.Where(path => !path.StartsWith("docs/salon/tasks/", StringComparison.Ordinal))];

    /// <summary>Why these changed paths are more than a draft may change, or null.</summary>
    public static string? Reaches(IEnumerable<string> changed)
    {
        var drafted = Drafted(changed);
        return drafted.Count > 1 || drafted.Any(path => !IsDefinition(path))
            ? $"A draft changes exactly one definition file and nothing else. This one changes {string.Join(", ", drafted)}."
            : null;
    }
}
