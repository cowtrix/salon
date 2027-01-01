namespace Salon.Core;

public sealed record ProviderModels(
    IReadOnlyDictionary<string, string> Models,
    IReadOnlyDictionary<string, double> Weights)
{
    /// <summary>The effort of a model, by its level name. One left out has none.</summary>
    public IReadOnlyDictionary<string, string> Efforts { get; init; } = new Dictionary<string, string>();
}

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

    /// <summary>
    /// The reasoning effort of a model by its level name. One left out has none, which is the provider's default.
    /// In the document it is the <c>effort</c> of a model given as an object with its <c>id</c>.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyDictionary<string, string> Efforts { get; init; } = new Dictionary<string, string>();

    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyDictionary<string, ProviderModels> Providers { get; init; } = new Dictionary<string, ProviderModels>();

    public IReadOnlyDictionary<string, string> RoleModels { get; init; } = new Dictionary<string, string>();

    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyDictionary<string, string> SelectedModels =>
        Provider is null ? new Dictionary<string, string>() : Providers.GetValueOrDefault(Provider)?.Models ?? Models;

    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyDictionary<string, string> SelectedEfforts =>
        Provider is null ? new Dictionary<string, string>() : Providers.TryGetValue(Provider, out var profile) ? profile.Efforts : Efforts;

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

    /// <summary>
    /// The path patterns a check ignores, as <see cref="Globs"/> matches them, by check name, for the checks given as an
    /// object with an <c>ignores</c>.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyDictionary<string, IReadOnlyList<string>> CheckIgnores { get; init; } =
        new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>The checks given with <c>"landing": true</c>: run before a plan's landing and by no task.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlySet<string> LandingOnly { get; init; } = new HashSet<string>();

    /// <summary>The checks given with <c>"alone": true</c>.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlySet<string> Alone { get; init; } = new HashSet<string>();

    /// <summary>
    /// The checks given with an <c>"advisory"</c>, each of them for landings only, by name: the check's own limit in whole
    /// minutes. The failure of such a check does not hold a landing.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyDictionary<string, int> Advisory { get; init; } = new Dictionary<string, int>();

    /// <summary>Whether a run of the check waits while another run of it in the repository is under way: of each marked alone or for landings only.</summary>
    public bool TakesTurns(string check) => Alone.Contains(check) || LandingOnly.Contains(check);

    /// <summary>The names of the checks a task runs, and a plan's branch after a merge: every check not for landings only.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<string> OrdinaryChecks => [.. Checks.Keys.Where(name => !LandingOnly.Contains(name))];

    /// <summary>The reader that a check's output is for, or null.</summary>
    public ICommandReader? ReaderOf(string check) =>
        CheckReaders.TryGetValue(check, out var name) ? CommandReaders.Find(name) : null;

    /// <summary>Added to <see cref="Policy.BuiltInProtectedPaths"/> and the registered harness folders; cannot remove from them.</summary>
    public IReadOnlyList<string> ProtectedPaths { get; init; } = [];

    /// <summary>
    /// The providers the program registers, which the program hands to whatever loads the configuration: their harness folders
    /// are protected in every run. Not part of the document. A configuration made without them has no protected paths to read.
    /// </summary>
    /// <exception cref="InvalidOperationException">The providers were never given.</exception>
    [System.Text.Json.Serialization.JsonIgnore]
    public RegisteredProviders Registered
    {
        get => _registered ?? throw new InvalidOperationException("The configuration was made without the registered providers: give Registered.");
        init => _registered = value;
    }

    private readonly RegisteredProviders? _registered;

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

    /// <summary>The rights the repository offers, and their limits. Null when the document has no <c>rights</c>: none is offered.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public RightsConfig? Rights { get; init; }

    /// <summary>Repository paths whose text is placed in every prompt. A file that does not exist is skipped.</summary>
    public IReadOnlyList<string> ContextFiles { get; init; } = [];

    /// <summary>
    /// The listed repository behind a submodule, by the submodule's path. Null when not given: the repository has not opted
    /// into sharing any submodule.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, SharedSubmoduleConfig>? SharedSubmodules { get; init; }

    /// <summary>Session size in tokens at which a provider is asked to compress. Null leaves it to the provider.</summary>
    public long? CompressAt { get; init; }

    /// <summary>
    /// Whether an author run again goes on in its session: <c>kept</c>, <c>compressed</c>, which compresses a large one first,
    /// <c>fresh</c>, which null is too, or <c>trial</c>, which gives each task one of the three.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? AuthorSessions { get; init; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool KeepsAuthorSessions => AuthorSessions is "kept" or "compressed";

    [System.Text.Json.Serialization.JsonIgnore]
    public bool CompressesAuthorSessions => AuthorSessions == "compressed";

    /// <summary>The two above then answer no: they are asked of <see cref="StepSessions.For"/>.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool TrialsAuthorSessions => AuthorSessions == "trial";

    /// <summary>How long posts on the repository's board are active, and when they are archived.</summary>
    public BoardConfig Board { get; init; } = new();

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

    /// <summary>
    /// How long after a plan's approval, landing or taking in its steps start without its branch taking the
    /// repository's branch in; 0 takes it in before every step, save while checks of the last one are owed.
    /// Null when not given, which is <see cref="DefaultTakeInIntervalMinutes"/>.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? TakeInIntervalMinutes { get; init; }

    public const int DefaultTakeInIntervalMinutes = 240;

    [System.Text.Json.Serialization.JsonIgnore]
    public TimeSpan TakeInInterval => TimeSpan.FromMinutes(TakeInIntervalMinutes ?? DefaultTakeInIntervalMinutes);

    /// <summary>
    /// The provider of a task that is started without one being named, as from the page, and of the Desk, owners and Specialists.
      /// Null where the document names none: nothing then runs on a provider by default, and <see cref="NoProviderRefusal"/> says so.
    /// </summary>
    public string? Provider { get; init; }

    /// <summary>What a refusal says where <see cref="Provider"/> is not named, with the registered names listed.</summary>
    public string NoProviderRefusal() => NoProviderRefusal(Registered);

    public static string NoProviderRefusal(RegisteredProviders registered) =>
        $"No provider is named in salon.json. Add \"provider\": \"<name>\" to docs/salon/salon.json. The registered providers are {string.Join(", ", registered.All.Select(p => p.Name))}.";

    /// <summary>The refusal where no provider is named, or null where one is.</summary>
    public string? NoProvider() => Provider is null ? NoProviderRefusal() : null;

    /// <summary>What a task is told by salon itself, and so never by a provider option of the same name.</summary>
    public static IReadOnlyList<string> ReservedOptions { get; } = ["provider", "default-provider", "budget", "description", "description-file", "task-id", "steps"];

    /// <summary>Options handed to that provider, by name, such as the path of its executable.</summary>
    public IReadOnlyDictionary<string, string> ProviderOptions { get; init; } = new Dictionary<string, string>();

    /// <summary>Total tokens, input not read from the cache plus output, per task. Zero means no limit.</summary>
    public long Budget { get; init; }

    /// <summary>The weight of a model by its concrete name: the heaviest of the role levels that name it, or 1.</summary>
    public double WeightOf(string model)
    {
        var weight = Heaviest(Models, Weights);
        foreach (var profile in Providers.Values)
        {
            weight = Math.Max(weight, Heaviest(profile.Models, profile.Weights));
        }

        return weight > 0 ? weight : 1;

        double Heaviest(IReadOnlyDictionary<string, string> models, IReadOnlyDictionary<string, double> weights) =>
            models.Where(m => m.Value == model).Select(m => weights.GetValueOrDefault(m.Key)).DefaultIfEmpty().Max();
    }

    /// <summary>The start of every address of the project: three capital letters or digits. Null takes it from the repository's name.</summary>
    public string? Prefix { get; init; }

    public const int DefaultRunning = 3;

    /// <summary>How many of the repository's tasks may run at once. Null when not given, which is <see cref="DefaultRunning"/>.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? Running { get; init; }

    [System.Text.Json.Serialization.JsonIgnore]
    public int RunningOrDefault => Running ?? DefaultRunning;

    /// <summary>The checks run before a plan's landing is shown, by name. Null when not given, which is the ordinary checks.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Landing { get; init; }

    /// <summary>The names of the checks run before a landing.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<string> LandingChecks => Landing ?? OrdinaryChecks;

    /// <summary>
    /// How work lands on the repository's branch: an approved task of no plan, and a plan's gate. Null when not given,
    /// which is <see cref="Squash"/>.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? LandAs { get; init; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool SquashesLandings => LandAs != Merge;

    public const string Merge = "merge";
    public const string Squash = "squash";

    /// <summary>What the agents above a task may do when it escalates. Null when not given.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public EscalationConfig? Escalation { get; init; }

    /// <summary>How many times one agent may act on the escalations of one step.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int EscalationActs => Escalation?.Acts ?? EscalationConfig.DefaultActs;

    /// <summary>The most a Desk may add to a plan's budget, as a part of what was approved.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public double EscalationTopUp => Escalation?.TopUp ?? EscalationConfig.DefaultTopUp;
}

/// <summary>What one entry of <c>sharedSubmodules</c> gives.</summary>
public sealed record SharedSubmoduleConfig
{
    /// <summary>The key that this machine's list of repositories gives the repository behind the submodule.</summary>
    public string Repository { get; init; } = "";
}

/// <summary>The repository's board. Both times are days counted from a post's date.</summary>
public sealed record BoardConfig
{
    /// <summary>A hundred years.</summary>
    public const int LongestDays = 36_500;

    /// <summary>The longest a post may be active, and how long one is where its author does not say.</summary>
    public int MaxActiveDays { get; init; } = 14;

    /// <summary>When a post leaves the board's ordinary view. Never less than <see cref="MaxActiveDays"/>.</summary>
    public int ArchiveDays { get; init; } = 90;
}

/// <summary>The bounds on what agents do about an escalation. One left out takes its default.</summary>
public sealed record EscalationConfig
{
    public const int DefaultActs = 1;
    public const double DefaultTopUp = 0.25;

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? Acts { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public double? TopUp { get; init; }
}

/// <summary>A territory: glob patterns relative to the repository root, and the narrower territories within them.</summary>
public sealed record ScopeConfig
{
    public IReadOnlyList<string> Paths { get; init; } = [];

    public IReadOnlyDictionary<string, ScopeConfig> Scopes { get; init; } = new Dictionary<string, ScopeConfig>();
}

/// <summary>The rights a repository offers. A right left out is not offered.</summary>
public sealed record RightsConfig
{
    [System.Text.Json.Serialization.JsonPropertyName(Rights.WebRead)]
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public WebReadConfig? WebRead { get; init; }

    [System.Text.Json.Serialization.JsonPropertyName(Rights.Search)]
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SearchConfig? Search { get; init; }
}

/// <summary>What <c>web-read</c> is offered with. A limit left out takes its default.</summary>
public sealed record WebReadConfig
{
    public const int DefaultMaxBytes = 1_000_000;
    public const int DefaultTimeoutSeconds = 30;
    public const int DefaultFetches = 20;

    /// <summary>Plain host names a step may be granted.</summary>
    public IReadOnlyList<string> Hosts { get; init; } = [];

    /// <summary>Whether a step may be granted <c>any</c> host. Off unless given.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Any { get; init; }

    /// <summary>Most bytes of one fetch's body.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? MaxBytes { get; init; }

    /// <summary>Longest a fetch may take, in seconds.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? TimeoutSeconds { get; init; }

    /// <summary>Most fetches by one step.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? Fetches { get; init; }

    [System.Text.Json.Serialization.JsonIgnore]
    public int MaxBytesOrDefault => MaxBytes ?? DefaultMaxBytes;

    [System.Text.Json.Serialization.JsonIgnore]
    public int TimeoutSecondsOrDefault => TimeoutSeconds ?? DefaultTimeoutSeconds;

    [System.Text.Json.Serialization.JsonIgnore]
    public int FetchesOrDefault => Fetches ?? DefaultFetches;

    public bool Equals(WebReadConfig? other) =>
        other is not null && Any == other.Any && MaxBytes == other.MaxBytes && TimeoutSeconds == other.TimeoutSeconds
        && Fetches == other.Fetches && Hosts.SequenceEqual(other.Hosts);

    public override int GetHashCode() => HashCode.Combine(Any, MaxBytes, TimeoutSeconds, Fetches, Hosts.Count);
}

/// <summary>What <c>search</c> is offered with.</summary>
public sealed record SearchConfig
{
    public const int DefaultQueries = 10;

    /// <summary>The one provider queries go to. Its key is not kept here.</summary>
    public string Provider { get; init; } = "";

    /// <summary>Most queries by one step.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? Queries { get; init; }

    [System.Text.Json.Serialization.JsonIgnore]
    public int QueriesOrDefault => Queries ?? DefaultQueries;
}

public static class Policy
{
    /// <summary>Salon's own paths. The harness folders come from the registered providers.</summary>
    public static IReadOnlyList<string> BuiltInProtectedPaths { get; } =
    [
        "docs/salon/salon.json",
        "docs/salon/catalogue.json",
        "docs/salon/workflows/**",
        "docs/salon/roles/**",
        "docs/salon/tasks/**",
        "docs/salon/plan-runs/**",
        $"{FollowUpRecord.Folder}/**",
        SpecialistDrafting.Protected,
    ];

    /// <summary>Where no configuration could be read: salon's own paths and the harness folder of every registered provider.</summary>
    public static IReadOnlyList<string> ProtectedPaths(RegisteredProviders registered) =>
        [.. BuiltInProtectedPaths.Concat(registered.HarnessFolders).Distinct(StringComparer.OrdinalIgnoreCase)];

    public static IReadOnlyList<string> ProtectedPaths(SalonConfig config) =>
        [.. ProtectedPaths(config.Registered), .. config.ProtectedPaths];

    /// <summary>
    /// The patterns that judge writes where a submodule's files may be written: <paramref name="protectedPaths"/>, the
    /// consumer's, as they are, then salon's own paths, the harness folders and the library's protected paths under the
    /// submodule's path. Where the library's configuration cannot be read, everything under that path is protected. The
    /// path itself, which is the submodule's pointer, is not.
    /// </summary>
    /// <param name="submodule">The submodule's path in the consumer.</param>
    /// <param name="libraryConfig">
    /// The text of the library's <see cref="SalonConfig.RelativePath"/> in the commit that the task's starting pointer
    /// names, or null where that commit has none. Never the file in the working copy: a task could then unprotect a path
    /// by its own change.
    /// </param>
    public static IReadOnlyList<string> ProtectedPathsWithLibrary(
        IReadOnlyList<string> protectedPaths, string submodule, string? libraryConfig, RegisteredProviders registered)
    {
        var folder = Globs.Normalize(submodule).TrimEnd('/');

        // A pattern is tidied only at its start, so the library's is tidied before the folder goes in front of it.
        return [.. protectedPaths, .. LibraryPaths(libraryConfig, registered).Select(pattern => $"{folder}/{Globs.Normalize(pattern)}")];
    }

    /// <summary>The library's protected paths from its own root: every path where its configuration cannot be read.</summary>
    private static IReadOnlyList<string> LibraryPaths(string? config, RegisteredProviders registered)
    {
        if (config is not null)
        {
            try
            {
                return ProtectedPaths(SalonJson.ParseConfig(config, registered));
            }
            catch (Exception)
            {
                // Whatever the parser refuses it for, what the library protects is not known.
            }
        }

        return ["**"];
    }

    public static bool IsProtected(IReadOnlyList<string> protectedPaths, string path) =>
        Globs.MatchesAny(protectedPaths, path, ignoreCase: true);
}

public enum PreflightCode
{
    UnmappedModel,
    UndefinedCheck,
    VerifierSharesModel,
    RightNotOffered,
}

public sealed record PreflightError(PreflightCode Code, string StepId, string Message);

/// <summary>Checks that need the project configuration as well as the workflow.</summary>
public static class Preflight
{
    public static IReadOnlyList<PreflightError> Check(Workflow workflow, SalonConfig config, IReadOnlyDictionary<string, string>? pinned = null)
    {
        var models = pinned ?? ModelSelection.Ids(workflow, config);
        var errors = new List<PreflightError>();
        foreach (var step in workflow.Steps)
        {
            if (step.RunsOnProvider && !models.ContainsKey(step.SelectedModel))
            {
                errors.Add(new(PreflightCode.UnmappedModel, step.Id,
                    $"Step '{step.Id}' uses model level '{step.SelectedModel}', which salon.json does not map."));
            }

            foreach (var check in step.Checks.Where(c => c != Plans.CheckName && !config.Checks.ContainsKey(c)))
            {
                errors.Add(new(PreflightCode.UndefinedCheck, step.Id,
                    $"Step '{step.Id}' names check '{check}', which salon.json does not define."));
            }

            foreach (var check in step.Checks.Where(config.LandingOnly.Contains))
            {
                errors.Add(new(PreflightCode.UndefinedCheck, step.Id,
                    $"Step '{step.Id}' names check '{check}', which salon.json keeps for landings only."));
            }

            foreach (var refusal in Rights.Refusals(step, config))
            {
                errors.Add(new(PreflightCode.RightNotOffered, step.Id, refusal));
            }

            if (step.Kind != StepKind.Verify || !models.TryGetValue(step.SelectedModel, out var verifierModel))
            {
                continue;
            }

            foreach (var authorId in step.Verifies)
            {
                var author = workflow.FindStep(authorId);
                if (author is not null
                    && models.TryGetValue(author.SelectedModel, out var authorModel)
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
