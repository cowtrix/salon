namespace Salon.Core;

public sealed record SalonConfig
{
    public const string RelativePath = "docs/salon/salon.json";

    public int SchemaVersion { get; init; } = 1;

    /// <summary>Role level to concrete model name.</summary>
    public IReadOnlyDictionary<string, string> Models { get; init; } = new Dictionary<string, string>();

    /// <summary>Check name to command line.</summary>
    public IReadOnlyDictionary<string, string> Checks { get; init; } = new Dictionary<string, string>();

    /// <summary>Added to <see cref="Policy.BuiltInProtectedPaths"/>; cannot remove from it.</summary>
    public IReadOnlyList<string> ProtectedPaths { get; init; } = [];

    /// <summary>Total tokens, input plus output, per run. Zero means no limit.</summary>
    public long Budget { get; init; }
}

public static class Policy
{
    public static IReadOnlyList<string> BuiltInProtectedPaths { get; } =
    [
        "docs/salon/salon.json",
        "docs/salon/workflows/**",
        "docs/salon/roles/**",
        "docs/salon/runs/**",
    ];

    public static IReadOnlyList<string> ProtectedPaths(SalonConfig? config) =>
        config is null ? BuiltInProtectedPaths : [.. BuiltInProtectedPaths, .. config.ProtectedPaths];

    public static bool IsProtected(IReadOnlyList<string> protectedPaths, string path) =>
        Globs.MatchesAny(protectedPaths, path, ignoreCase: true);
}

public enum PreflightCode
{
    UnmappedModel,
    UndefinedCheck,
    VerifierSharesModel,
}

public sealed record PreflightError(PreflightCode Code, string StepId, string Message);

/// <summary>Checks that need the project configuration as well as the workflow.</summary>
public static class Preflight
{
    public static IReadOnlyList<PreflightError> Check(Workflow workflow, SalonConfig config)
    {
        var errors = new List<PreflightError>();
        foreach (var step in workflow.Steps)
        {
            if (step.RunsOnProvider && !config.Models.ContainsKey(step.Model))
            {
                errors.Add(new(PreflightCode.UnmappedModel, step.Id,
                    $"Step '{step.Id}' uses model level '{step.Model}', which salon.json does not map."));
            }

            foreach (var check in step.Checks.Where(c => !config.Checks.ContainsKey(c)))
            {
                errors.Add(new(PreflightCode.UndefinedCheck, step.Id,
                    $"Step '{step.Id}' names check '{check}', which salon.json does not define."));
            }

            if (step.Kind != StepKind.Verify || !config.Models.TryGetValue(step.Model, out var verifierModel))
            {
                continue;
            }

            foreach (var authorId in step.Verifies)
            {
                var author = workflow.FindStep(authorId);
                if (author is not null
                    && config.Models.TryGetValue(author.Model, out var authorModel)
                    && string.Equals(authorModel, verifierModel, StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add(new(PreflightCode.VerifierSharesModel, step.Id,
                        $"Step '{step.Id}' and '{authorId}', which it verifies, both resolve to model '{verifierModel}'."));
                }
            }
        }

        return errors;
    }
}
