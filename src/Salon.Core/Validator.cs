using System.Text.RegularExpressions;

namespace Salon.Core;

public sealed record Violation(string Code, string? StepId, string Message);

public static partial class Validator
{
    public const string UnverifiedAuthor = "SAL001";
    public const string VerifierSharesModelLevel = "SAL002";
    public const string ScopeOverlapsProtectedPath = "SAL003";
    public const string VerifierCanWrite = "SAL004";
    public const string NoCheckBeforeVerify = "SAL005";
    public const string LoopWithoutLimit = "SAL006";
    public const string NoFinalHumanGate = "SAL007";
    public const string Structure = "SAL008";
    public const string LastGateNotTheUsers = "SAL009";
    public const string RightOnNonProviderStep = "SAL010";
    public const string UsersGateInPlan = "SAL011";
    public const string NoReviewInPlan = "SAL012";
    public const string UncheckedInTerritory = "SAL013";

    /// <summary>
    /// Structural violations are returned alone: the other rules assume references resolve.
    /// <paramref name="inPlan"/> holds the workflow to what a task of a plan runs: no gate of the user's, since its
    /// work is merged into the plan's branch once reviewed, and so a review of its own.
    /// </summary>
    public static IReadOnlyList<Violation> Validate(Workflow workflow, IReadOnlyList<string>? protectedPaths = null, bool inPlan = false)
    {
        // A plan's task runs without the person's gate, so it is never the drafting workflow.
        protectedPaths = SpecialistDrafting.Guarding(protectedPaths ?? Policy.BuiltInProtectedPaths, !inPlan && SpecialistDrafting.Is(workflow));

        var structural = CheckStructure(workflow);
        if (structural.Count > 0)
        {
            return structural;
        }

        var violations = new List<Violation>();
        var steps = workflow.Steps;

        for (var i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            if (!step.RunsOnProvider && step.Rights is { Count: > 0 })
            {
                violations.Add(new(RightOnNonProviderStep, step.Id,
                    $"Step '{step.Id}' is not a provider step, and holds no right."));
            }

            switch (step.Kind)
            {
                case StepKind.Author:
                    if (step.WriteScope.Count > 0 && !steps.Skip(i + 1).Any(s => s.Kind == StepKind.Verify && s.Verifies.Contains(step.Id)))
                    {
                        violations.Add(new(UnverifiedAuthor, step.Id,
                            $"Author step '{step.Id}' changes files but no later Verify step verifies it."));
                    }

                    foreach (var scope in step.WriteScope)
                    {
                        var hit = protectedPaths.FirstOrDefault(p => Globs.Overlaps(scope, p));
                        if (hit is not null)
                        {
                            violations.Add(new(ScopeOverlapsProtectedPath, step.Id,
                                $"Write scope '{scope}' of step '{step.Id}' overlaps protected path '{hit}'."));
                        }
                    }

                    break;

                case StepKind.Verify:
                    if (step.WriteScope.Count > 0)
                    {
                        violations.Add(new(VerifierCanWrite, step.Id, $"Verify step '{step.Id}' has a write scope."));
                    }

                    foreach (var authorId in step.Verifies)
                    {
                        var authorIndex = workflow.IndexOf(authorId);
                        var author = steps[authorIndex];
                        if (author.SelectedModel.Length > 0 && string.Equals(author.SelectedModel, step.SelectedModel, StringComparison.OrdinalIgnoreCase))
                        {
                            violations.Add(new(VerifierSharesModelLevel, step.Id,
                                $"Verify step '{step.Id}' uses the same model level as '{authorId}', which it verifies."));
                        }

                        if (!IsDocumentationScope(author.WriteScope) && !CheckBetween(workflow, authorIndex, i))
                        {
                            violations.Add(new(NoCheckBeforeVerify, step.Id,
                                $"No Check step runs between '{authorId}' and the Verify step '{step.Id}'. A check is not needed where the author writes only under docs/."));
                        }
                    }

                    break;
            }
        }

        foreach (var loop in workflow.Loops.Where(l => l.Limit < 1))
        {
            violations.Add(new(LoopWithoutLimit, loop.From, $"The loop from '{loop.From}' has a limit below 1."));
        }

        if (inPlan)
        {
            foreach (var gate in steps.Where(s => s.Kind == StepKind.HumanGate && !s.GoesToDesk))
            {
                violations.Add(new(UsersGateInPlan, gate.Id,
                    $"Gate '{gate.Id}' is the user's. A task of a plan has none: its work is merged into the plan's branch once its review has passed."));
            }

            if (!steps.Any(s => s.Kind == StepKind.Verify))
            {
                violations.Add(new(NoReviewInPlan, null,
                    "The workflow has no Verify step. A task of a plan is merged with no gate of the user's, so its workflow must review its own work."));
            }
        }
        else if (steps.Count == 0 || steps[^1].Kind != StepKind.HumanGate)
        {
            violations.Add(new(NoFinalHumanGate, steps.Count == 0 ? null : steps[^1].Id, "The last step is not a HumanGate."));
        }

        if (steps.Count > 0 && steps[^1].GoesToDesk)
        {
            violations.Add(new(LastGateNotTheUsers, steps[^1].Id, $"The last gate '{steps[^1].Id}' goes to the Desk. The last gate of every workflow is the user's."));
        }

        return violations;
    }

    /// <summary>
    /// What a task of a plan with this territory is refused for at its start, beside what <see cref="Validate"/>
    /// says of the workflow's own scopes: an author that may write past documentation as the task runs it
    /// (<see cref="Workflow.WithinTerritory"/>), with no check before its review. The workflow must have passed
    /// <see cref="Validate"/>.
    /// </summary>
    public static IReadOnlyList<Violation> ValidateWithinTerritory(Workflow workflow, IReadOnlyList<string> territory)
    {
        var within = workflow.WithinTerritory(territory);
        var violations = new List<Violation>();
        for (var i = 0; i < within.Steps.Count; i++)
        {
            var step = within.Steps[i];
            foreach (var authorId in step.Kind == StepKind.Verify ? step.Verifies : [])
            {
                var authorIndex = within.IndexOf(authorId);
                var scope = within.Steps[authorIndex].WriteScope;
                if (scope.Count > 0 && !IsDocumentationScope(scope) && !CheckBetween(within, authorIndex, i))
                {
                    violations.Add(new(UncheckedInTerritory, step.Id,
                        $"No Check step runs between '{authorId}' and the Verify step '{step.Id}', and in this task '{authorId}' may write the plan's territory, which reaches past documentation. Put a check step between the author and its review, or use a workflow that has one, such as 'reviewed'."));
                }
            }
        }

        return violations;
    }

    private static bool CheckBetween(Workflow workflow, int author, int verify) =>
        workflow.Steps.Skip(author + 1).Take(verify - author - 1).Any(s => s.Kind == StepKind.Check);

    /// <summary>
    /// True when the scope is non-empty and every pattern is a documentation pattern: it begins with the
    /// literal, case-sensitive text "docs/", and has no ".." segment, backslash, drive letter, leading "/"
    /// or leading "./".
    /// </summary>
    public static bool IsDocumentationScope(IReadOnlyList<string> writeScope) =>
        writeScope.Count > 0 && writeScope.All(IsDocumentationPattern);

    private static bool IsDocumentationPattern(string pattern) =>
        pattern.StartsWith("docs/", StringComparison.Ordinal)
        && !pattern.Contains('\\')
        && !pattern.Split('/').Contains("..");

    /// <summary>Ids become file names and branch names, so they are limited to characters safe in both.</summary>
    public static bool IsValidId(string? id) => id is not null && id.Length <= 48 && IdPattern().IsMatch(id);

    /// <summary>Longer than a workflow id, because a task id is a timestamp, a workflow id and a counter.</summary>
    public static bool IsValidTaskId(string? id) => id is not null && id.Length <= 80 && IdPattern().IsMatch(id);

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9_-]*$")]
    private static partial Regex IdPattern();

    private static List<Violation> CheckStructure(Workflow workflow)
    {
        var violations = new List<Violation>();
        var steps = workflow.Steps;

        if (!IsValidId(workflow.Id))
        {
            violations.Add(new(Structure, null, $"Workflow id '{workflow.Id}' must be 1 to 48 letters, digits, '-' or '_'."));
        }

        foreach (var step in steps)
        {
            if (!IsValidId(step.Id))
            {
                violations.Add(new(Structure, step.Id, $"Step id '{step.Id}' must be 1 to 48 letters, digits, '-' or '_'."));
            }

            if (step.Title is { } title && title.Any(char.IsWhiteSpace))
            {
                violations.Add(new(Structure, step.Id, $"Step '{step.Id}' has the title '{title}'. A title is one word, with no space in it."));
            }

            if (step.GoesTo is not null && step.Kind != StepKind.HumanGate)
            {
                violations.Add(new(Structure, step.Id, $"Step '{step.Id}' names who it goes to, and only a HumanGate may."));
            }
            else if (step.GoesTo is not (null or GateTo.User or GateTo.Desk))
            {
                violations.Add(new(Structure, step.Id, $"Gate '{step.Id}' goes to '{step.GoesTo}', which is neither '{GateTo.User}' nor '{GateTo.Desk}'."));
            }

            if (step.Kind == StepKind.Check && step.Checks.Count == 0)
            {
                violations.Add(new(Structure, step.Id, $"Check step '{step.Id}' names no checks."));
            }
        }

        foreach (var duplicate in steps.GroupBy(s => s.Id).Where(g => g.Count() > 1))
        {
            violations.Add(new(Structure, duplicate.Key, $"Step id '{duplicate.Key}' is used more than once."));
        }

        for (var i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            var earlier = steps.Take(i).Select(s => s.Id).ToHashSet();
            foreach (var reference in step.Verifies.Concat(step.Inputs).Where(r => !earlier.Contains(r)))
            {
                violations.Add(new(Structure, step.Id, $"Step '{step.Id}' refers to '{reference}', which is not an earlier step."));
            }
        }

        foreach (var loop in workflow.Loops)
        {
            var from = workflow.IndexOf(loop.From);
            var backTo = workflow.IndexOf(loop.BackTo);
            if (from < 0 || backTo < 0)
            {
                violations.Add(new(Structure, loop.From, $"The loop from '{loop.From}' to '{loop.BackTo}' refers to a step that does not exist."));
            }
            else if (backTo >= from)
            {
                violations.Add(new(Structure, loop.From, $"The loop from '{loop.From}' does not go back to an earlier step."));
            }
            else if (steps[from].Kind == StepKind.HumanGate)
            {
                violations.Add(new(Structure, loop.From, $"The loop from '{loop.From}' starts at a HumanGate."));
            }
        }

        foreach (var shared in workflow.Loops.GroupBy(l => l.From).Where(g => g.Count() > 1))
        {
            violations.Add(new(Structure, shared.Key, $"More than one loop starts at '{shared.Key}'."));
        }

        return violations;
    }
}
