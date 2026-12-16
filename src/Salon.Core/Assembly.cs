using System.Text.Json;
using System.Text.Json.Nodes;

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

    /// <summary>The id of a workflow that was assembled for one task and is no workflow of the repository.</summary>
    public const string Id = "assembled";

    /// <summary>The repository's territories by name, nested ones after the one they lie in.</summary>
    public static IReadOnlyList<string> Territories(SalonConfig config) => [.. Names(config.Scopes)];

    /// <param name="id">The id the workflow is given, whatever the document says of its own. Null keeps the document's.</param>
    public static Assembled Build(string json, SalonConfig config, string? id = null, IReadOnlyDictionary<string, string>? stepModels = null)
    {
        Workflow parsed;
        try
        {
            if (id is not null)
            {
                var document = JsonNode.Parse(json ?? "", documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }) as JsonObject
                    ?? throw new JsonException("A workflow is an object with steps.");
                document["id"] = id;
                json = document.ToJsonString();
            }

            parsed = SalonJson.ParseAssembled(json ?? "");
        }
        catch (Exception e) when (e is JsonException or ArgumentException or InvalidOperationException)
        {
            return new(null, [$"The workflow could not be read: {e.Message}"]);
        }

        var known = Territories(config);

        // Territories are put in the names the repository uses, and the scope and checks filled in as the rules say they must be.
        // A non-author keeps what it named so that Hold can refuse it; with no problem it names none.
        var steps = parsed.Steps.Select(step =>
        {
            IReadOnlyList<string> territories = [.. (step.Territories ?? [])
                .Select(t => known.FirstOrDefault(k => string.Equals(k, t, StringComparison.OrdinalIgnoreCase)) ?? t)
                .Distinct(StringComparer.Ordinal)];
            return step with
            {
                Territories = territories,
                WriteScope = ScopeOf(territories, config, step.Kind),
                Checks = step.Kind == StepKind.Check ? config.OrdinaryChecks : [],
            };
        }).ToList();

        var problems = Hold(parsed with { Steps = steps, Assembled = true }, config).ToList();
        var workflow = parsed with
        {
            Assembled = true,
            Steps = [.. steps.Select(s => s with
            {
                Territories = s.Kind == StepKind.Author ? s.Territories : null,
                Rights = s.Kind == StepKind.Author && s.Rights is { Count: > 0 } ? s.Rights : null,
            })],
        };
        workflow = ModelSelection.Bind(workflow with { StepModels = stepModels }, config, out var refusal);
        if (refusal is not null)
        {
            problems.Add(refusal);
        }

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

    /// <summary>
    /// The rules only an assembled workflow is held to, against the repository's configuration as it is now. Build holds what it
    /// builds to them, and a task that starts from an assembled workflow is held to them again. Empty when none is broken.
    /// </summary>
    public static IReadOnlyList<string> Hold(Workflow workflow, SalonConfig config)
    {
        var problems = new List<string>();
        if (workflow.Steps.Count > MostSteps)
        {
            problems.Add($"The workflow has {workflow.Steps.Count} steps. The most is {MostSteps}.");
        }

        foreach (var loop in workflow.Loops.Where(l => l.Limit > HighestLoopLimit))
        {
            problems.Add($"The loop from '{loop.From}' has a limit of {loop.Limit}. The highest is {HighestLoopLimit}.");
        }

        var known = Territories(config);
        foreach (var step in workflow.Steps)
        {
            var territories = step.Territories ?? [];
            if (territories.Count > 0 && step.Kind != StepKind.Author)
            {
                problems.Add($"Step '{step.Id}' writes nothing, and may not be given territories.");
            }

            if (territories.Count == 0 && step.Kind == StepKind.Author)
            {
                problems.Add($"Step '{step.Id}' is an author and names no territory, so it could change nothing.");
            }

            foreach (var name in territories.Where(t => config.PathsOf(t) is null))
            {
                problems.Add($"Step '{step.Id}' names the territory '{name}', which the repository does not have. "
                    + (known.Count == 0 ? "It has none." : $"It has: {string.Join(", ", known)}."));
            }

            // A non-author keeps what it named in Build so that it is refused here, as territories are.
            problems.AddRange(Rights.Refusals(step, config));

            if (step.Kind == StepKind.Check && config.OrdinaryChecks.Count == 0)
            {
                problems.Add($"Step '{step.Id}' is a check, and the repository has no checks.");
            }

            if (!SameSet(step.WriteScope, ScopeOf(territories, config, step.Kind)))
            {
                problems.Add($"Step '{step.Id}' has a write scope that is not what its territories say: "
                    + $"[{string.Join(", ", step.WriteScope)}], where the repository's territories give [{string.Join(", ", ScopeOf(territories, config, step.Kind))}].");
            }

            var checks = step.Kind == StepKind.Check ? config.OrdinaryChecks : [];
            if (!SameSet(step.Checks, checks))
            {
                problems.Add($"Step '{step.Id}' has checks [{string.Join(", ", step.Checks)}], which are not exactly the repository's"
                    + (step.Kind == StepKind.Check ? $" [{string.Join(", ", checks)}]." : "; only a check step has any."));
            }
        }

        return problems;
    }

    private static IReadOnlyList<string> ScopeOf(IReadOnlyList<string> territories, SalonConfig config, StepKind kind) =>
        kind == StepKind.Author ? [.. territories.SelectMany(t => config.PathsOf(t) ?? []).Distinct(StringComparer.Ordinal)] : [];

    private static bool SameSet(IReadOnlyList<string> a, IReadOnlyList<string> b) =>
        a.ToHashSet(StringComparer.Ordinal).SetEquals(b);

    private static IEnumerable<string> Names(IReadOnlyDictionary<string, ScopeConfig> scopes) =>
        scopes.SelectMany(s => Names(s.Value.Scopes).Prepend(s.Key));
}
