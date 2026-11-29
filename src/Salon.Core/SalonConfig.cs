namespace Salon.Core;

public sealed record SalonConfig
{
    public const string RelativePath = "docs/salon/salon.json";

    /// <summary>One week.</summary>
    public const int LongestStepTimeoutMinutes = 10_080;

    public int SchemaVersion { get; init; } = 1;

    /// <summary>Role level to concrete model name.</summary>
    public IReadOnlyDictionary<string, string> Models { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// What a token of a model counts for beside the others', by role level. One left out counts for 1.
    /// In the document it is the <c>weight</c> of a model given as an object with its <c>id</c>.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyDictionary<string, double> Weights { get; init; } = new Dictionary<string, double>();

    /// <summary>What the repository may spend in each period, in weighted tokens. Null means cost is not minded.</summary>
    public LimitConfig? Limit { get; init; }

    /// <summary>Check name to command line.</summary>
    public IReadOnlyDictionary<string, string> Checks { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// The checks given in the document as an object, <c>{ "run": ..., "reads": ... }</c>, by name: the name of the
    /// reader of its output, or null when the object names none. A check not in here was given as a plain string and has no reader.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyDictionary<string, string?> CheckReaders { get; init; } = new Dictionary<string, string?>();

    /// <summary>
    /// What a check claims of the machine while it runs, by check name, for the checks given as an object with a
    /// <c>claims</c>. An empty map is a check that says it claims nothing. A check not in here has declared nothing.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, int>> CheckClaims { get; init; } =
        new Dictionary<string, IReadOnlyDictionary<string, int>>();

    /// <summary>The reader that a check's output is for, or null.</summary>
    public ICommandReader? ReaderOf(string check) =>
        CheckReaders.TryGetValue(check, out var name) ? CommandReaders.Find(name) : null;

    /// <summary>Added to <see cref="Policy.BuiltInProtectedPaths"/>; cannot remove from it.</summary>
    public IReadOnlyList<string> ProtectedPaths { get; init; } = [];

    /// <summary>
    /// The repository's named territories, by name: where work may be given to write. Each may hold narrower ones.
    /// A name is used once in the whole tree.
    /// </summary>
    public IReadOnlyDictionary<string, ScopeConfig> Scopes { get; init; } = new Dictionary<string, ScopeConfig>();

    /// <summary>The patterns of the territory of that name, wherever it is nested, or null when there is none.</summary>
    public IReadOnlyList<string>? PathsOf(string scope) => Find(Scopes, scope)?.Paths;

    private static ScopeConfig? Find(IReadOnlyDictionary<string, ScopeConfig> scopes, string name) =>
        scopes.FirstOrDefault(s => string.Equals(s.Key, name, StringComparison.OrdinalIgnoreCase)).Value
        ?? scopes.Values.Select(s => Find(s.Scopes, name)).FirstOrDefault(found => found is not null);

    /// <summary>Repository paths whose text is placed in every prompt. A file that does not exist is skipped.</summary>
    public IReadOnlyList<string> ContextFiles { get; init; } = ["CLAUDE.md"];

    /// <summary>Session size in tokens at which a provider is asked to compress. Null leaves it to the provider.</summary>
    public long? CompressAt { get; init; }

    /// <summary>A provider step still running after this long is stopped and fails.</summary>
    public int StepTimeoutMinutes { get; init; } = 30;

    /// <summary>How the tools salon offers agents are carried out.</summary>
    public ToolsConfig Tools { get; init; } = new();

    /// <summary>A tool call still running after this long is stopped.</summary>
    public int ToolTimeoutMinutes { get; init; } = 10;

    /// <summary>A check still running after this many minutes is stopped and fails. Null when not given, which is <see cref="DefaultCheckTimeoutMinutes"/>.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? CheckTimeoutMinutes { get; init; }

    public const int DefaultCheckTimeoutMinutes = 60;

    /// <summary>How long a check may run, in minutes.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int CheckTimeoutOrDefault => CheckTimeoutMinutes ?? DefaultCheckTimeoutMinutes;

    /// <summary>The provider of a task that is started without one being named, as from the page.</summary>
    public string Provider { get; init; } = "claude-code";

    /// <summary>What a task is told by salon itself, and so never by a provider option of the same name.</summary>
    public static IReadOnlyList<string> ReservedOptions { get; } = ["provider", "budget", "description", "description-file", "task-id"];

    /// <summary>Options handed to that provider, by name, such as the path of its executable.</summary>
    public IReadOnlyDictionary<string, string> ProviderOptions { get; init; } = new Dictionary<string, string>();

    /// <summary>Total tokens, input not read from the cache plus output, per task. Zero means no limit.</summary>
    public long Budget { get; init; }

    /// <summary>The weight of a model by its concrete name: the heaviest of the role levels that name it, or 1.</summary>
    public double WeightOf(string model) =>
        Models.Where(m => m.Value == model && Weights.ContainsKey(m.Key)).Select(m => Weights[m.Key]).DefaultIfEmpty(1).Max();

    /// <summary>The start of every address of the project: three capital letters or digits. Null takes it from the repository's name.</summary>
    public string? Prefix { get; init; }
}

/// <summary>A territory: glob patterns relative to the repository root, and the narrower territories within them.</summary>
public sealed record ScopeConfig
{
    public IReadOnlyList<string> Paths { get; init; } = [];

    public IReadOnlyDictionary<string, ScopeConfig> Scopes { get; init; } = new Dictionary<string, ScopeConfig>();
}

public static class Policy
{
    public static IReadOnlyList<string> BuiltInProtectedPaths { get; } =
    [
        "docs/salon/salon.json",
        "docs/salon/catalogue.json",
        "docs/salon/workflows/**",
        "docs/salon/roles/**",
        "docs/salon/tasks/**",
        ".claude/**",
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
