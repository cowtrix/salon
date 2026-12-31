using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Salon.Core;

/// <summary>
/// Reflection-based on purpose: the source generator assigns every init-only property,
/// so a property missing from the document would lose its default value.
/// </summary>
public static class SalonJson
{
    private static readonly JsonSerializerOptions Indented = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        NewLine = "\n",
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly JsonSerializerOptions Line = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly JsonSerializerOptions Grants = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        // A misspelt key would otherwise narrow or widen a grant without a word.
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    private static readonly JsonSerializerOptions Records = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(), new QuestionPutConverter() },
    };

    // A question is held by its abstract form, which only the event's own list of types can read back.
    private sealed class QuestionPutConverter : JsonConverter<QuestionPut>
    {
        public override QuestionPut Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            JsonSerializer.Deserialize<TaskEvent>(ref reader, options) as QuestionPut ?? throw new JsonException("The record holds no question.");

        public override void Write(Utf8JsonWriter writer, QuestionPut value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize<TaskEvent>(writer, value, options);
    }

    public static string SerializeRecord(TaskRecord record) => JsonSerializer.Serialize(record, Records);

    /// <summary>The record the text holds, or null for one that cannot be read or is of another version.</summary>
    public static TaskRecord? ParseRecord(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<TaskRecord>(json, Records) is { Version: TaskRecord.CurrentVersion, View: not null } record ? record : null;
        }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>
    /// Reads the rights a proposal adds to a named workflow, by step id, each written as a step writes <c>rights</c>.
    /// Throws <see cref="JsonException"/> for any other shape, a null, a step id or a key given twice, and an unknown key.
    /// </summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<StepRight>> ParseAddedRights(string json) =>
        JsonSerializer.Deserialize<Dictionary<string, IReadOnlyList<StepRight>>>(json, Grants) is { } read
        && read.Values.All(rights => rights is not null && rights.All(right => right is not null))
            ? read
            : throw new JsonException("The rights hold a null.");

    /// <summary>
    /// Reads a workflow. A step that names a step of the library and gives no kind, role or title of its own takes the
    /// library's; one that gives them keeps them, since a task's own record holds them as they were when it started.
    /// </summary>
    public static Workflow ParseWorkflow(string json) => ParseWorkflow(json, assembled: false);

    /// <summary>Reads a workflow that may only be put together from the library: every step names one of its steps and gives no kind or role.</summary>
    public static Workflow ParseAssembled(string json) => ParseWorkflow(json, assembled: true);

    private static Workflow ParseWorkflow(string json, bool assembled)
    {
        var document = JsonNode.Parse(json, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        try
        {
            TakeFromLibrary(document, assembled);
        }
        catch (ArgumentException e)
        {
            throw new JsonException($"The workflow document names something twice: {e.Message}");
        }
        catch (JsonException e) when (e.Path is null)
        {
            throw Bad("steps", e.Message);
        }

        var workflow = document.Deserialize<Workflow>(Indented) ?? throw new JsonException("The workflow document is empty.");
        object?[] values =
        [
            workflow.Id, workflow.Steps, workflow.Loops,
            .. workflow.Steps?.SelectMany(s => s is null
                ? [null]
                : new object?[] { s.Id, s.Role, s.Model, s.Inputs, s.WriteScope, s.Verifies, s.Checks }) ?? [],
            .. workflow.Loops?.SelectMany(l => l is null ? [null] : new object?[] { l.From, l.BackTo }) ?? [],
        ];
        if (values.Contains(null)
            || workflow.Steps!.Any(s => s.Inputs.Concat(s.WriteScope).Concat(s.Verifies).Concat(s.Checks).Contains(null)
                || (s.Rights is not null && s.Rights.Any(r => r is null || r.Name is null || (r.Hosts is not null && r.Hosts.Contains(null!))))))
        {
            throw new JsonException("The workflow document contains a null where a value is required.");
        }

        return workflow;
    }

    private static readonly string[] AssembledStepGives = ["id", "step", "model", "territories", "rights", "inputs", "verifies", "goesTo"];

    private static void TakeFromLibrary(JsonNode? document, bool assembled)
    {
        if (document is not JsonObject root || root["steps"] is not JsonArray steps)
        {
            return;
        }

        var known = string.Join(", ", (assembled ? StepLibrary.ForAssembly : StepLibrary.Steps).Select(s => s.Name));
        foreach (var step in steps.OfType<JsonObject>())
        {
            var id = step["id"] is JsonValue given && given.GetValueKind() == JsonValueKind.String ? given.GetValue<string>() : "?";
            var gives = step.ContainsKey("kind") || step.ContainsKey("role");
            if (step["step"] is not JsonValue named || named.GetValueKind() != JsonValueKind.String)
            {
                if (assembled || step.ContainsKey("step"))
                {
                    throw new JsonException($"Step '{id}' must name a step of the library. The steps are: {known}.");
                }

                continue;
            }

            var name = named.GetValue<string>();
            if (assembled && gives)
            {
                throw new JsonException($"Step '{id}' is the library's '{name}' and may not give a kind or a role of its own.");
            }

            if (assembled && step.ContainsKey("writeScope"))
            {
                throw new JsonException($"Step '{id}' may not give a write scope as patterns. Name the repository's territories it writes in, as its territories.");
            }

            if (assembled && step.ContainsKey("checks"))
            {
                throw new JsonException($"Step '{id}' may not choose its checks. A check step runs every check the repository has.");
            }

            if (assembled && step.Select(p => p.Key).FirstOrDefault(k => !AssembledStepGives.Contains(k)) is { } unknown)
            {
                throw new JsonException($"Step '{id}' gives '{unknown}'. An assembled step may give only: {string.Join(", ", AssembledStepGives)}.");
            }

            if (StepLibrary.Find(name) is not { } library || (assembled && !library.Assembles))
            {
                if (step.ContainsKey("kind"))
                {
                    continue;
                }

                throw new JsonException($"Step '{id}' names '{name}', which is not a step of the library. The steps are: {known}.");
            }

            if (!step.ContainsKey("kind"))
            {
                step["kind"] = library.Kind.ToString();
            }

            if (!step.ContainsKey("role"))
            {
                step["role"] = library.Role;
            }

            if (!step.ContainsKey("title") && library.Title is { } title)
            {
                step["title"] = title;
            }
        }
    }

    public static string Serialize(Workflow workflow) => JsonSerializer.Serialize(workflow, Indented);

    /// <summary>
    /// The configuration without the registered providers: reading its protected paths throws, and its scopes are checked against
    /// salon's own paths and the configuration's alone. A program reading a repository's configuration gives the providers.
    /// </summary>
    public static SalonConfig ParseConfig(string json) => Parse(json, null);

    /// <summary>The configuration carrying the registered providers, whose harness folders its scopes may not take.</summary>
    public static SalonConfig ParseConfig(string json, RegisteredProviders registered) => Parse(json, registered);

    private static SalonConfig Parse(string json, RegisteredProviders? registered)
    {
        var document = JsonNode.Parse(json, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var (weights, efforts) = In("models", () => Weights(document));
        var providers = In("providers", () => Providers(document));
        In("rights", () => { CheckRightsShape(document); return true; });
        Dictionary<string, IReadOnlyDictionary<string, int>> claims = [];
        Dictionary<string, IReadOnlyList<string>> ignores = [];
        HashSet<string> landingOnly = [], alone = [];
        Dictionary<string, int> advisory = [];
        var readers = In("checks", () => CheckForms(document, out claims, out ignores, out landingOnly, out alone, out advisory));
        In("tools", () => { ToolClaims(document); return true; });
        using (var raw = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }))
        {
            if (raw.RootElement.ValueKind == JsonValueKind.Object && raw.RootElement.TryGetProperty("scopes", out var scopes))
            {
                In("scopes", () => { RefuseRepeatedScopes(scopes); return true; });
            }
        }

        var config = document.Deserialize<SalonConfig>(Indented) ?? throw new JsonException("The configuration document is empty.");
        config = config with { Weights = weights, Efforts = efforts, Providers = providers, CheckReaders = readers, CheckClaims = claims, CheckIgnores = ignores, LandingOnly = landingOnly, Alone = alone, Advisory = advisory };
        if (registered is not null)
        {
            config = config with { Registered = registered };
        }

        if (config.Limit is { Tokens: <= 0 } or { Hours: < 1 or > 24 })
        {
            throw Bad("limit", "limit must have tokens greater than zero, and hours from 1 to 24.");
        }

        if (config.Models is null || config.Checks is null || config.ProtectedPaths is null || config.ContextFiles is null
            || config.Models.Values.Concat(config.Checks.Values).Concat(config.ProtectedPaths).Concat(config.ContextFiles).Any(string.IsNullOrWhiteSpace))
        {
            throw new JsonException("The configuration contains an empty or null value where a name, command or path is required.");
        }

        if (config.StepTimeoutMinutes is <= 0 or > SalonConfig.LongestStepTimeoutMinutes || config.CompressAt <= 0)
        {
            throw Bad(
                config.CompressAt <= 0 ? "compressAt" : "stepTimeoutMinutes",
                $"stepTimeoutMinutes must be from 1 to {SalonConfig.LongestStepTimeoutMinutes}, and compressAt greater than zero.");
        }

        if (config.AuthorSessions is not (null or "fresh" or "kept" or "compressed" or "trial"))
        {
            throw Bad("authorSessions", "authorSessions must be fresh, kept, compressed or trial.");
        }

        if (config.ToolTimeoutMinutes is <= 0 or > SalonConfig.LongestStepTimeoutMinutes)
        {
            throw Bad("toolTimeoutMinutes", $"toolTimeoutMinutes must be from 1 to {SalonConfig.LongestStepTimeoutMinutes}.");
        }

        if (config.CheckTimeoutMinutes is <= 0 or > SalonConfig.LongestStepTimeoutMinutes)
        {
            throw Bad("checkTimeoutMinutes", $"checkTimeoutMinutes must be from 1 to {SalonConfig.LongestStepTimeoutMinutes}.");
        }

        if (config.TakeInIntervalMinutes is < 0 or > SalonConfig.LongestStepTimeoutMinutes)
        {
            throw Bad("takeInIntervalMinutes", $"takeInIntervalMinutes must be from 0 to {SalonConfig.LongestStepTimeoutMinutes}.");
        }

        if (config.Board is not { MaxActiveDays: >= 1 and <= BoardConfig.LongestDays, ArchiveDays: >= 1 and <= BoardConfig.LongestDays })
        {
            throw Bad("board", $"board must have maxActiveDays and archiveDays from 1 to {BoardConfig.LongestDays}.");
        }

        if (config.Board.ArchiveDays < config.Board.MaxActiveDays)
        {
            throw Bad("board.archiveDays", $"board.archiveDays is {config.Board.ArchiveDays} and may not be less than board.maxActiveDays, which is {config.Board.MaxActiveDays}.");
        }

        var blankProvider = config.Provider is not null && string.IsNullOrWhiteSpace(config.Provider);
        if (blankProvider || config.ProviderOptions is null
            || config.ProviderOptions.Any(o => o.Value is null || !o.Key.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') || o.Key.Length == 0 || o.Key.StartsWith('-')))
        {
            throw Bad(
                blankProvider ? "provider" : "providerOptions",
                "provider, where given, must be a name, and each of providerOptions must have a name of letters, digits and hyphens and a value.");
        }

        if (config.RoleModels is null)
        {
            throw Bad("roleModels", "roleModels must map roles to model names.");
        }

        foreach (var (role, name) in config.RoleModels)
        {
            if (string.IsNullOrWhiteSpace(name) || ModelSelection.Find(config, name) is not { } choice)
            {
                throw Bad("roleModels", $"The role '{role}' names an unknown model '{name}'.");
            }

            if (role is "desk" or "owner" or "specialist")
            {
                if (config.Provider is null)
                {
                    throw Bad("roleModels", $"Name a provider in salon.json before giving '{role}' a model.");
                }
            }
            else if (StepLibrary.Find(role)?.Kind is not (StepKind.Author or StepKind.Verify))
            {
                throw Bad("roleModels", $"Give '{role}' a library agent role, or desk, owner or specialist.");
            }
        }

        if (config.Prefix is not null && !Addresses.IsPrefix(config.Prefix))
        {
            throw Bad("prefix", $"prefix must be three capital letters or digits, and is '{config.Prefix}'.");
        }

        if (config.Running is < 1)
        {
            throw Bad("running", $"running must be 1 or more, and is {config.Running}.");
        }

        if (config.LandAs is not (null or SalonConfig.Merge or SalonConfig.Squash))
        {
            throw Bad("landAs", $"landAs must be \"{SalonConfig.Merge}\" or \"{SalonConfig.Squash}\", and is \"{config.LandAs}\".");
        }

        if (config.Checks.ContainsKey(Plans.CheckName))
        {
            throw Bad("checks", $"checks may not define '{Plans.CheckName}': it is salon's own check of the plans.");
        }

        if (config.Landing is { } landing && (landing.Count == 0 || landing.Any(c => c is null || !config.Checks.ContainsKey(c))))
        {
            throw Bad("landing", "landing must name one or more checks, each defined among checks. Leave it out to run the checks a task runs.");
        }

        if (config.LandingOnly.FirstOrDefault(c => config.Landing?.Contains(c) != true) is { } unrun)
        {
            throw Bad("checks", $"The check '{unrun}' is for landings only, and landing does not name it, so nothing would run it.");
        }

        if (config.Escalation is { Acts: < 0 } or { TopUp: <= 0 or > 1 } || config.Escalation?.TopUp is { } part && double.IsNaN(part))
        {
            throw Bad("escalation", "escalation must have acts of 0 or more, and topUp above 0 and at most 1.");
        }

        if (config.ProviderOptions.Keys.FirstOrDefault(SalonConfig.ReservedOptions.Contains) is { } reserved)
        {
            throw Bad("providerOptions", $"providerOptions names '{reserved}', which salon sets itself.");
        }

        if (config.Tools is null || ToolCommands.Problem(config) is not null)
        {
            throw Bad("tools", config.Tools is null ? "tools is null." : ToolCommands.Problem(config)!);
        }

        var outside = config.ContextFiles.FirstOrDefault(LeavesRepository);
        if (outside is not null)
        {
            throw Bad("contextFiles", $"contextFiles names '{outside}', which is not a path inside the repository.");
        }

        // Left out reads as null too, so a written null is told apart in the document.
        if (config.SharedSubmodules is null && document is JsonObject given && given.ContainsKey("sharedSubmodules"))
        {
            throw Bad("sharedSubmodules", "sharedSubmodules is null.");
        }

        foreach (var (path, shared) in config.SharedSubmodules ?? new Dictionary<string, SharedSubmoduleConfig>())
        {
            if (string.IsNullOrWhiteSpace(path) || LeavesRepository(path))
            {
                throw Bad("sharedSubmodules", $"sharedSubmodules names '{path}', which is not a path inside the repository.");
            }

            if (string.IsNullOrWhiteSpace(shared?.Repository))
            {
                throw Bad("sharedSubmodules", $"sharedSubmodules must give '{path}' a repository: the key of a listed repository.");
            }
        }

        if (config.Scopes is null)
        {
            throw Bad("scopes", "scopes is null.");
        }

        In("scopes", () =>
        {
            CheckScopes(config.Scopes, null, null, registered is null ? [.. Policy.BuiltInProtectedPaths, .. config.ProtectedPaths] : Policy.ProtectedPaths(config), new HashSet<string>(StringComparer.OrdinalIgnoreCase));
            return true;
        });
        In("rights", () => { CheckRights(config.Rights); return true; });
        return config;
    }

    /// <summary>The fault with the setting as its path, so that it can be named without the message, which may quote the file.</summary>
    private static JsonException Bad(string setting, string message) => new(message, $"$.{setting}", null, null);

    private static T In<T>(string setting, Func<T> read)
    {
        try
        {
            return read();
        }
        catch (JsonException e) when (e.Path is null)
        {
            throw Bad(setting, e.Message);
        }
    }

    private static readonly string[] WebReadKeys = ["hosts", "any", "maxBytes", "timeoutSeconds", "fetches"];
    private static readonly string[] SearchKeys = ["provider", "queries"];

    /// <summary>Refuses a right salon does not know, and a key a right does not take, before the document is read into the record.</summary>
    private static void CheckRightsShape(JsonNode? document)
    {
        if (document is not JsonObject root || root["rights"] is null)
        {
            return;
        }

        if (root["rights"] is not JsonObject rights)
        {
            throw new JsonException("rights must be an object naming the rights the repository offers.");
        }

        foreach (var (name, value) in rights)
        {
            if (!Rights.Offerable.Contains(name))
            {
                throw new JsonException($"rights names '{name}', which is not a right salon.json may offer. The rights are: {string.Join(", ", Rights.Offerable)}.");
            }

            if (value is not JsonObject settings)
            {
                throw new JsonException($"rights.{name} must be an object.");
            }

            var keys = name == Rights.WebRead ? WebReadKeys : SearchKeys;
            if (settings.Select(p => p.Key).FirstOrDefault(k => !keys.Contains(k)) is { } unknown)
            {
                throw new JsonException($"rights.{name} gives '{unknown}'. It may give only: {string.Join(", ", keys)}.");
            }
        }
    }

    private static void CheckRights(RightsConfig? rights)
    {
        if (rights is null)
        {
            return;
        }

        if (rights.WebRead is { } web)
        {
            if (web.Hosts is null || web.Hosts.Any(h => h is null))
            {
                throw new JsonException("rights.web-read has hosts that is null or holds a null.");
            }

            if (web.Hosts.FirstOrDefault(h => !IsPlainHost(h)) is { } bad)
            {
                throw new JsonException($"rights.web-read names the host '{bad}', which is not a plain host name: no scheme, path, query, port, wildcard or spaces.");
            }

            Limit("rights.web-read maxBytes", web.MaxBytes);
            Limit("rights.web-read timeoutSeconds", web.TimeoutSeconds);
            Limit("rights.web-read fetches", web.Fetches);
        }

        if (rights.Search is { } search)
        {
            if (search.Provider != "tavily")
            {
                throw new JsonException("rights.search.provider must be tavily, the one search provider salon has.");
            }

            Limit("rights.search queries", search.Queries);
        }

        static void Limit(string what, int? value)
        {
            if (value is < 1)
            {
                throw new JsonException($"{what} must be 1 or more, and is {value}.");
            }
        }
    }

    /// <summary>Letters, digits, hyphens and underscores in labels joined by single dots.</summary>
    private static bool IsPlainHost(string host) =>
        host.Length is > 0 and <= 253
        && host.Split('.').All(label => label.Length > 0 && label.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'));

    /// <summary>A name written twice in one object would otherwise be read as its last value alone.</summary>
    private static void RefuseRepeatedScopes(JsonElement scopes)
    {
        if (scopes.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var scope in scopes.EnumerateObject())
        {
            if (!names.Add(scope.Name))
            {
                throw new JsonException($"The scope name '{scope.Name}' is used more than once.");
            }

            if (scope.Value.ValueKind == JsonValueKind.Object && scope.Value.TryGetProperty("scopes", out var nested))
            {
                RefuseRepeatedScopes(nested);
            }
        }
    }

    private static void CheckScopes(IReadOnlyDictionary<string, ScopeConfig> scopes, string? parentName, ScopeConfig? parent,
        IReadOnlyList<string> protectedPaths, HashSet<string> names)
    {
        foreach (var (name, scope) in scopes)
        {
            if (!Validator.IsValidId(name))
            {
                throw new JsonException($"The scope name '{name}' must be letters, digits, hyphens and underscores, beginning with a letter or digit.");
            }

            if (!names.Add(name))
            {
                throw new JsonException($"The scope name '{name}' is used more than once.");
            }

            if (scope?.Paths is null || scope.Scopes is null || scope.Paths.Count == 0 || scope.Paths.Any(string.IsNullOrWhiteSpace))
            {
                throw new JsonException($"The scope '{name}' must have paths, none of them empty.");
            }

            foreach (var path in scope.Paths)
            {
                if (LeavesRepository(path))
                {
                    throw new JsonException($"The scope '{name}' names '{path}', which is not a path inside the repository.");
                }

                if (protectedPaths.FirstOrDefault(p => Globs.Overlaps(path, p)) is { } hit)
                {
                    throw new JsonException($"The scope '{name}' names '{path}', which overlaps the protected path '{hit}'.");
                }

                if (parent is not null && !parent.Paths.Any(outer => Globs.Within(path, outer)))
                {
                    throw new JsonException($"The scope '{name}' names '{path}', which is not seen to lie within its parent '{parentName}'. A narrower scope's path is its parent's own, or under a path of its parent's that ends in '/**'.");
                }
            }
        }

        var beside = scopes.ToList();
        for (var i = 0; i < beside.Count; i++)
        {
            for (var j = i + 1; j < beside.Count; j++)
            {
                var shared = beside[i].Value.Paths.SelectMany(a => beside[j].Value.Paths.Where(b => Globs.Overlaps(a, b)).Select(b => (a, b))).FirstOrDefault();
                if (shared.a is not null)
                {
                    throw new JsonException($"The scopes '{beside[i].Key}' and '{beside[j].Key}' overlap: '{shared.a}' and '{shared.b}'. What two scopes share belongs to the one above them.");
                }
            }
        }

        foreach (var (name, scope) in scopes)
        {
            CheckScopes(scope.Scopes, name, scope, protectedPaths, names);
        }
    }

    internal static bool LeavesRepository(string path) =>
        path[0] is '/' or '\\' || path.Contains(':') || path.Split('/', '\\').Contains("..");


    private static Dictionary<string, ProviderModels> Providers(JsonNode? document)
    {
        var result = new Dictionary<string, ProviderModels>();
        if (document is not JsonObject root || !root.TryGetPropertyValue("providers", out var node))
        {
            return result;
        }

        if (node is not JsonObject providers)
        {
            throw new JsonException("providers must map provider names to their models.");
        }

        foreach (var (name, entry) in providers)
        {
            if (string.IsNullOrWhiteSpace(name) || entry is not JsonObject { Count: 1 } profile
                || profile["models"] is not JsonObject { Count: > 0 } models)
            {
                throw new JsonException($"The provider '{name}' must give a models map and nothing else.");
            }

            var (weights, efforts) = Weights(profile);
            var ids = models.Deserialize<Dictionary<string, string>>(Indented)!;
            if (ids.Any(m => string.IsNullOrWhiteSpace(m.Key) || string.IsNullOrWhiteSpace(m.Value)))
            {
                throw new JsonException($"The provider '{name}' needs a level and an id for each model.");
            }

            result.Add(name, new(ids, weights) { Efforts = efforts });
        }

        return result;
    }

    /// <summary>Takes the weight out of each model given as an object, leaving its id in its place.</summary>
    private static (Dictionary<string, double> Weights, Dictionary<string, string> Efforts) Weights(JsonNode? document)
    {
        var weights = new Dictionary<string, double>();
        var efforts = new Dictionary<string, string>();
        if (document is not JsonObject root || root["models"] is not JsonObject models)
        {
            return (weights, efforts);
        }

        foreach (var (name, value) in models.ToList())
        {
            if (name.Contains(':'))
            {
                throw new JsonException($"The model name '{name}' must not contain ':', which gives an effort in a task's stepModels.");
            }

            if (value is not JsonObject profile)
            {
                continue;
            }

            if (profile.Any(p => p.Key is not ("id" or "weight" or "effort"))
                || profile["id"] is not JsonValue id || id.GetValueKind() != JsonValueKind.String
                || profile["weight"] is not (null or JsonValue)
                || profile["effort"] is not (null or JsonValue))
            {
                throw new JsonException($"The model '{name}' must be its id, or an object with an id, a weight and an effort.");
            }

            if (profile["effort"] is JsonValue effort)
            {
                var given = effort.GetValueKind() == JsonValueKind.String ? effort.GetValue<string>() : null;
                if (!Effort.IsKnown(given))
                {
                    throw new JsonException($"The effort of the model '{name}' must be {Effort.Listed}.");
                }

                efforts[name] = given!;
            }

            if (profile["weight"] is JsonValue shown)
            {
                var weight = shown.GetValueKind() == JsonValueKind.Number ? shown.GetValue<double>() : 0;
                if (weight is not (> 0 and < double.PositiveInfinity))
                {
                    throw new JsonException($"The weight of the model '{name}' must be a number greater than zero.");
                }

                weights[name] = weight;
            }

            models[name] = id.GetValue<string>();
        }

        return (weights, efforts);
    }

    /// <summary>
    /// Takes each check given as an object out, leaving its command in its place, and returns the reader each named
    /// (null for none) by check name. A reader the lookup does not know is refused.
    /// </summary>
    private static Dictionary<string, string?> CheckForms(JsonNode? document, out Dictionary<string, IReadOnlyDictionary<string, int>> claims,
        out Dictionary<string, IReadOnlyList<string>> ignores, out HashSet<string> landingOnly, out HashSet<string> alone,
        out Dictionary<string, int> advisory)
    {
        var readers = new Dictionary<string, string?>();
        claims = [];
        ignores = [];
        landingOnly = [];
        alone = [];
        advisory = [];
        if (document is not JsonObject root || root["checks"] is not JsonObject checks)
        {
            return readers;
        }

        foreach (var (name, value) in checks.ToList())
        {
            if (value is not JsonObject form)
            {
                continue;
            }

            if (form.Any(p => p.Key is not ("run" or "reads" or "claims" or "ignores" or "landing" or "alone" or "advisory"))
                || form["run"] is not JsonValue run || run.GetValueKind() != JsonValueKind.String
                || form["reads"] is not (null or JsonValue))
            {
                throw new JsonException($"The check '{name}' must be its command line, or an object with a run and optionally a reads, claims, ignores, landing, alone and advisory.");
            }

            if (Marked(form, "landing", name))
            {
                landingOnly.Add(name);
            }

            if (Marked(form, "alone", name))
            {
                alone.Add(name);
            }

            if (form.ContainsKey("advisory"))
            {
                advisory[name] = landingOnly.Contains(name)
                    ? ReadAdvisory(form["advisory"], name)
                    : throw new JsonException($"The check '{name}' has an advisory and no \"landing\": true. Only a check for landings only may be advisory.");
            }

            if (form["claims"] is { } givenClaims)
            {
                claims[name] = ReadClaims(givenClaims, $"The check '{name}'");
            }

            if (form.ContainsKey("ignores"))
            {
                ignores[name] = ReadIgnores(form["ignores"], name);
            }

            string? reads = null;
            if (form["reads"] is JsonValue given)
            {
                if (given.GetValueKind() != JsonValueKind.String)
                {
                    throw new JsonException($"The check '{name}' has a reads that is not a reader's name.");
                }

                reads = given.GetValue<string>();
                if (CommandReaders.Find(reads) is null)
                {
                    throw new JsonException(
                        $"The check '{name}' reads '{reads}', which is not a reader salon has. The readers are: {string.Join(", ", CommandReaders.Names)}.");
                }
            }

            readers[name] = reads;
            checks[name] = run.GetValue<string>();
        }

        return readers;
    }

    private static bool Marked(JsonObject form, string key, string check)
    {
        if (form[key] is not { } mark)
        {
            return false;
        }

        return mark.GetValueKind() is JsonValueKind.True or JsonValueKind.False
            ? mark.GetValue<bool>()
            : throw new JsonException($"The check '{check}' has a {key} that is not true or false.");
    }

    private static int ReadAdvisory(JsonNode? node, string check)
    {
        var minutes = node is JsonValue number && number.GetValueKind() == JsonValueKind.Number ? number.GetValue<double>() : 0;
        return minutes >= 1 && minutes <= int.MaxValue && minutes == Math.Floor(minutes)
            ? (int)minutes
            : throw new JsonException($"The check '{check}' has an advisory that is not a whole number of minutes from 1 to {int.MaxValue}.");
    }

    private static List<string> ReadIgnores(JsonNode? node, string check)
    {
        if (node is not JsonArray list
            || !list.All(item => item is JsonValue value && value.GetValueKind() == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetValue<string>())))
        {
            throw new JsonException($"The check '{check}' has an ignores that is not a list of path patterns, none of them empty, like [\"docs/**\", \"*.md\"].");
        }

        return [.. list.Select(item => item!.GetValue<string>())];
    }

    /// <summary>Checks the <c>claims</c> of each of <c>tools</c>, and puts each in its plain form for the reader.</summary>
    private static void ToolClaims(JsonNode? document)
    {
        if (document is not JsonObject root || root["tools"] is not JsonObject tools)
        {
            return;
        }

        foreach (var tool in new[] { ToolCommands.Build, ToolCommands.Test, ToolCommands.Look })
        {
            if (tools[tool] is not JsonObject settings || !settings.ContainsKey("claims"))
            {
                continue;
            }

            if (settings["claims"] is null)
            {
                settings.Remove("claims");
                continue;
            }

            var read = ReadClaims(settings["claims"], $"tools.{tool}");
            var plain = new JsonObject();
            foreach (var (resource, amount) in read)
            {
                plain[resource] = amount;
            }

            settings["claims"] = plain;
        }
    }

    /// <summary>A map of resource name to a whole number, zero or more. Anything else is refused, naming <paramref name="what"/>.</summary>
    private static Dictionary<string, int> ReadClaims(JsonNode? node, string what)
    {
        if (node is not JsonObject map)
        {
            throw new JsonException($"{what} has a claims that is not an object of resource names and whole numbers.");
        }

        var read = new Dictionary<string, int>();
        foreach (var (resource, value) in map)
        {
            if (!ResourceNames.All.Contains(resource))
            {
                throw new JsonException($"{what} claims '{resource}', which is not a resource. The resources are: {string.Join(", ", ResourceNames.All)}.");
            }

            if (value is not JsonValue number || number.GetValueKind() != JsonValueKind.Number)
            {
                throw new JsonException($"{what} claims '{resource}' as something that is not a number.");
            }

            var amount = number.GetValue<double>();
            if (amount != Math.Floor(amount))
            {
                throw new JsonException($"{what} claims '{resource}' as a fraction; a claim is a whole number.");
            }

            if (amount < 0)
            {
                throw new JsonException($"{what} claims '{resource}' as a negative amount; a claim is zero or more.");
            }

            if (amount > int.MaxValue)
            {
                throw new JsonException($"{what} claims '{resource}' as more than {int.MaxValue}.");
            }

            read[resource] = (int)amount;
        }

        return read;
    }

    public static string Serialize(SalonConfig config)
    {
        if (config.Providers.Count == 0 && config.Weights.Count == 0 && config.Efforts.Count == 0 && config.CheckReaders.Count == 0 && config.CheckClaims.Count == 0 && config.CheckIgnores.Count == 0
            && config.LandingOnly.Count == 0 && config.Alone.Count == 0 && config.Advisory.Count == 0)
        {
            return JsonSerializer.Serialize(config, Indented);
        }

        var document = JsonSerializer.SerializeToNode(config, Indented)!;
        WriteWeights(document["models"]!.AsObject(), config.Weights, config.Efforts);
        if (config.Providers.Count > 0)
        {
            var providers = new JsonObject();
            foreach (var (name, profile) in config.Providers)
            {
                var models = JsonSerializer.SerializeToNode(profile.Models, Indented)!.AsObject();
                WriteWeights(models, profile.Weights, profile.Efforts);
                providers[name] = new JsonObject { ["models"] = models };
            }

            document["providers"] = providers;
        }

        static void WriteWeights(JsonObject models, IReadOnlyDictionary<string, double> weights, IReadOnlyDictionary<string, string> efforts)
        {
            foreach (var name in weights.Keys.Concat(efforts.Keys).Distinct())
            {
                if (models[name] is JsonValue id)
                {
                    var written = new JsonObject { ["id"] = id.GetValue<string>() };
                    if (weights.TryGetValue(name, out var weight))
                    {
                        written["weight"] = weight;
                    }

                    if (efforts.TryGetValue(name, out var effort))
                    {
                        written["effort"] = effort;
                    }

                    models[name] = written;
                }
            }
        }

        var checks = document["checks"]!.AsObject();
        var objects = config.CheckReaders.Keys.Concat(config.CheckClaims.Keys).Concat(config.CheckIgnores.Keys).Concat(config.LandingOnly).Concat(config.Alone).Concat(config.Advisory.Keys);
        foreach (var name in objects.Distinct().Where(config.Checks.ContainsKey))
        {
            var form = new JsonObject { ["run"] = config.Checks[name] };
            if (config.CheckReaders.GetValueOrDefault(name) is { } reads)
            {
                form["reads"] = reads;
            }

            if (config.CheckClaims.TryGetValue(name, out var claims))
            {
                var written = new JsonObject();
                foreach (var (resource, amount) in claims)
                {
                    written[resource] = amount;
                }

                form["claims"] = written;
            }

            if (config.CheckIgnores.TryGetValue(name, out var ignores))
            {
                form["ignores"] = new JsonArray([.. ignores.Select(pattern => JsonValue.Create(pattern))]);
            }

            if (config.LandingOnly.Contains(name))
            {
                form["landing"] = true;
            }

            if (config.Alone.Contains(name))
            {
                form["alone"] = true;
            }

            if (config.Advisory.TryGetValue(name, out var advisory))
            {
                form["advisory"] = advisory;
            }

            checks[name] = form;
        }

        return document.ToJsonString(Indented);
    }

    /// <summary>One line, no trailing newline.</summary>
    public static string SerializeEvent(TaskEvent e) => JsonSerializer.Serialize(e, Line);

    public static string SerializePlanEvent(PlanEvent e) => JsonSerializer.Serialize(e, Line);

    public static PlanEvent ParsePlanEvent(string line) =>
        JsonSerializer.Deserialize<PlanEvent>(line, Line) ?? throw new JsonException("The event line is empty.");

    public static TaskEvent ParseEvent(string line)
    {
        try
        {
            return JsonSerializer.Deserialize<TaskEvent>(line, Line) ?? throw new JsonException("The event line is empty.");
        }
        catch (Exception e) when (e is JsonException or NotSupportedException && UnknownType(line) is not null)
        {
            throw new NotSupportedException($"the event type \"{UnknownType(line)}\" is not known to this build; a newer build wrote it", e);
        }
    }

    /// <summary>
    /// Whether the line is a JSON object of a type this build does not know that says <c>"passable":true</c>
    /// (<see cref="TaskEvent.Passable"/>). A line without a type, or not JSON, is not. <see cref="ParseEvent"/> throws
    /// <see cref="NotSupportedException"/> for an unknown type, and <see cref="JsonException"/> for a damaged line.
    /// </summary>
    public static bool IsPassableUnknown(string line)
    {
        if (UnknownType(line) is null)
        {
            return false;
        }

        using var document = JsonDocument.Parse(line);
        return document.RootElement.TryGetProperty("passable", out var passable) && passable.ValueKind == JsonValueKind.True;
    }

    private static readonly HashSet<string> KnownTypes =
    [
        .. typeof(TaskEvent).GetCustomAttributes(typeof(JsonDerivedTypeAttribute), inherit: false)
            .Cast<JsonDerivedTypeAttribute>()
            .Select(a => (string)a.TypeDiscriminator!),
    ];

    /// <summary>The <c>type</c> of a JSON object line where this build knows no such event; null for any other line.</summary>
    private static string? UnknownType(string line)
    {
        try
        {
            using var document = JsonDocument.Parse(line);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("type", out var type)
                && type.ValueKind == JsonValueKind.String
                && type.GetString() is { } name
                && !KnownTypes.Contains(name)
                    ? name
                    : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
