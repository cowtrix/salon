using System.Text.Json;

namespace Salon.Core;

/// <summary>A workflow put together from the library, or why it cannot be: the workflow is null whenever there is a problem.</summary>
public sealed record Assembled(Workflow? Workflow, IReadOnlyList<string> Problems);

/// <summary>
/// Makes a workflow of a document that only names library steps. Where a step writes is given as the repository's
/// territories by name, a check step runs every check the repository has, and the result must pass every rule a
/// workflow is held to, so nothing that comes out of here was the assembler's to loosen.
/// </summary>
public static class Assembly
{
    public const int MostSteps = 12;
    public const int HighestLoopLimit = 5;

    public static Assembled Build(string json, SalonConfig config)
    {
        Workflow parsed;
        try
        {
            parsed = SalonJson.ParseAssembled(json ?? "");
        }
        catch (Exception e) when (e is JsonException or ArgumentException or InvalidOperationException)
        {
            return new(null, [$"The workflow could not be read: {e.Message}"]);
        }

        var problems = new List<string>();
        if (parsed.Steps.Count > MostSteps)
        {
            problems.Add($"The workflow has {parsed.Steps.Count} steps. The most is {MostSteps}.");
        }

        foreach (var loop in parsed.Loops.Where(l => l.Limit > HighestLoopLimit))
        {
            problems.Add($"The loop from '{loop.From}' has a limit of {loop.Limit}. The highest is {HighestLoopLimit}.");
        }

        var known = Names(config.Scopes).ToList();
        var steps = new List<Step>();
        foreach (var step in parsed.Steps)
        {
            IReadOnlyList<string> territories = [.. (step.Territories ?? [])
                .Select(t => known.FirstOrDefault(k => string.Equals(k, t, StringComparison.OrdinalIgnoreCase)) ?? t)
                .Distinct(StringComparer.Ordinal)];
            if (territories.Count > 0 && step.Kind != StepKind.Author)
            {
                problems.Add($"Step '{step.Id}' writes nothing, and may not be given territories.");
            }

            foreach (var name in territories.Where(t => config.PathsOf(t) is null))
            {
                problems.Add($"Step '{step.Id}' names the territory '{name}', which the repository does not have. "
                    + (known.Count == 0 ? "It has none." : $"It has: {string.Join(", ", known)}."));
            }

            if (step.Kind == StepKind.Check && config.Checks.Count == 0)
            {
                problems.Add($"Step '{step.Id}' is a check, and the repository has no checks.");
            }

            steps.Add(step with
            {
                Territories = step.Kind == StepKind.Author ? territories : null,
                WriteScope = [.. territories.SelectMany(t => config.PathsOf(t) ?? []).Distinct(StringComparer.Ordinal)],
                Checks = step.Kind == StepKind.Check ? [.. config.Checks.Keys] : [],
            });
        }

        var workflow = parsed with { Steps = steps };
        if (problems.Count == 0)
        {
            problems.AddRange(Validator.Validate(workflow, Policy.ProtectedPaths(config)).Select(v => v.Message));
        }

        if (problems.Count == 0)
        {
            problems.AddRange(Preflight.Check(workflow, config).Select(e => e.Message));
        }

        return new(problems.Count == 0 ? workflow : null, problems);
    }

    private static IEnumerable<string> Names(IReadOnlyDictionary<string, ScopeConfig> scopes) =>
        scopes.SelectMany(s => Names(s.Value.Scopes).Prepend(s.Key));
}
