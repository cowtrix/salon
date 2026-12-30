using System.Text.Json;
using System.Text.Json.Serialization;

namespace Salon.Core;

/// <summary>
/// A Specialist as the repository shares it, in <c>docs/salon/specialists/&lt;name&gt;.json</c>. Nothing kept by one
/// machine is part of it: activation, local adjustments, notes and spending.
/// </summary>
public sealed record SpecialistDefinition
{
    public const string Folder = "docs/salon/specialists";

    /// <summary>The parent that is the repository's Desk, and the one parent a Specialist may have so far.</summary>
    public const string DeskParent = "desk";

    public const string ReadsFeedback = "feedback";

    public const string ReadsFriction = "friction";

    /// <summary>What <see cref="Reads"/> may hold.</summary>
    public static IReadOnlyList<string> Readings { get; } = [ReadsFeedback, ReadsFriction];

    public string Name { get; init; } = "";

    public string Parent { get; init; } = "";

    public string Goal { get; init; } = "";

    /// <summary>The documents the goal is about, as repository paths. Naming one grants nothing.</summary>
    public IReadOnlyList<string> Sources { get; init; } = [];

    /// <summary>How progress is judged.</summary>
    public string Progress { get; init; } = "";

    /// <summary>The name of one of <see cref="SalonConfig.Scopes"/>: where its tasks may write.</summary>
    public string Territory { get; init; } = "";

    /// <summary>The workflows its tasks may run, by name: a built-in one, or a file of the repository's own.</summary>
    public IReadOnlyList<string> Workflows { get; init; } = [];

    public IReadOnlyList<StepRight> Rights { get; init; } = [];

    /// <summary>Which of <see cref="Readings"/> it may read, beyond the repository's files.</summary>
    public IReadOnlyList<string> Reads { get; init; } = [];

    /// <summary>What it is told of by default. What it listens to gives it no leave to write there.</summary>
    public IReadOnlyList<SpecialistListener> Listeners { get; init; } = [];

    /// <summary>The samples of landed work it asks for; null where it asks for none.</summary>
    // Left out where null, so that the fingerprint of a difference declined by a build without the key still matches.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SpecialistSamples? Samples { get; init; }

    /// <summary>The most it may spend in a period, in weighted tokens. A cap, not a share set aside for it.</summary>
    public long Cap { get; init; }
}

/// <summary>A listener: filters only, on what happens to the assignment, on changed paths and on whose change it is.</summary>
public sealed record SpecialistListener
{
    /// <summary>New pieces of the person's feedback. Only a grant that reads feedback may listen to it.</summary>
    public const string FeedbackGiven = "feedback-given";

    public static IReadOnlyList<string> Events { get; } =
        ["activated", "definition-changed", "message", "task-started", "task-landed", "task-declined", "task-needs-help", FeedbackGiven];

    /// <summary>Changes of its own tasks, of anyone else, or both.</summary>
    public static IReadOnlyList<string> Origins { get; } = ["any", "own", "others"];

    public string Name { get; init; } = "";

    /// <summary>Which of <see cref="Events"/> it hears.</summary>
    public IReadOnlyList<string> Assignment { get; init; } = [];

    /// <summary>Path patterns whose committed changes it hears.</summary>
    public IReadOnlyList<string> Paths { get; init; } = [];

    public string Origin { get; init; } = "any";
}

/// <summary>How often a sample of landed work is asked for, and from which of it.</summary>
public sealed record SpecialistSamples
{
    /// <summary>At most one sample is given in this many hours.</summary>
    public int EveryHours { get; init; }

    /// <summary>Path patterns of the work that is sampled. None means every path.</summary>
    public IReadOnlyList<string> Paths { get; init; } = [];
}

/// <summary>A definition that holds against the repository's configuration.</summary>
/// <param name="Path">The definition's file.</param>
/// <param name="Writes">The patterns of its territory.</param>
public sealed record Specialist(string Path, SpecialistDefinition Definition, IReadOnlyList<string> Writes);

/// <summary>A definition that does not hold, and everything seen to be wrong with it.</summary>
public sealed record BrokenSpecialist(string Path, IReadOnlyList<string> Problems);

public sealed record SpecialistSet(IReadOnlyList<Specialist> Loaded, IReadOnlyList<BrokenSpecialist> Broken);

public static class Specialists
{
    private static readonly JsonSerializerOptions Strict = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        AllowDuplicateProperties = false,
        // A misspelt key would otherwise narrow or widen a grant without a word.
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    /// <summary>Resolves each definition on its own: one that is broken does not keep another from loading.</summary>
    /// <param name="files">Each definition's path and its text, null where it cannot be read.</param>
    /// <param name="config">The configuration the grants are held to, or null with <paramref name="configProblem"/>.</param>
    /// <param name="workflows">The names of the workflows there are.</param>
    public static SpecialistSet Resolve(
        IReadOnlyList<(string Path, string? Text)> files, SalonConfig? config, string? configProblem, IReadOnlyCollection<string> workflows)
    {
        var loaded = new List<Specialist>();
        var broken = new List<BrokenSpecialist>();
        foreach (var (path, text) in files)
        {
            var problems = new List<string>();
            var definition = Parse(text, problems);
            if (definition is not null)
            {
                CheckIdentity(definition, path, files.Select(f => f.Path), problems);
                CheckFields(definition, problems);
                if (config is null)
                {
                    problems.Add(configProblem!);
                }
                else
                {
                    CheckGrant(definition, config, workflows, problems);
                }
            }

            if (problems.Count == 0)
            {
                loaded.Add(new(path, definition!, config!.PathsOf(definition!.Territory)!));
            }
            else
            {
                broken.Add(new(path, problems));
            }
        }

        return new(loaded, broken);
    }

    private static SpecialistDefinition? Parse(string? text, List<string> problems)
    {
        if (text is null)
        {
            problems.Add("The file could not be read: it is not a regular file.");
            return null;
        }

        try
        {
            var definition = JsonSerializer.Deserialize<SpecialistDefinition>(text.TrimStart('﻿'), Strict);
            if (definition is null
                || definition.Name is null || definition.Parent is null || definition.Goal is null || definition.Progress is null || definition.Territory is null
                || definition.Sources is null || definition.Sources.Contains(null!)
                || definition.Workflows is null || definition.Workflows.Contains(null!)
                || definition.Rights is null || definition.Rights.Any(r => r?.Name is null || r.Hosts?.Contains(null!) == true)
                || definition.Reads is null || definition.Reads.Contains(null!)
                || definition.Listeners is null || definition.Listeners.Any(l => l?.Name is null || l.Origin is null
                    || l.Assignment is null || l.Assignment.Contains(null!) || l.Paths is null || l.Paths.Contains(null!))
                || (definition.Samples is { } samples && (samples.Paths is null || samples.Paths.Contains(null!))))
            {
                problems.Add("The definition contains a null where a value is required.");
                return null;
            }

            return definition;
        }
        catch (JsonException e)
        {
            problems.Add($"The definition is not valid: {e.Message}");
            return null;
        }
    }

    private static void CheckIdentity(SpecialistDefinition definition, string path, IEnumerable<string> paths, List<string> problems)
    {
        var file = Stem(path);
        var name = definition.Name;
        if (!Validator.IsValidId(name))
        {
            problems.Add($"The name '{name}' must be letters, digits, hyphens and underscores, beginning with a letter or digit.");
        }

        if (string.Equals(name, SpecialistDefinition.DeskParent, StringComparison.OrdinalIgnoreCase))
        {
            problems.Add($"Duplicate identity: '{name}' is the Desk's name.");
        }

        foreach (var other in paths.Where(p => p != path && string.Equals(Stem(p), file, StringComparison.OrdinalIgnoreCase)))
        {
            problems.Add($"Duplicate identity: the file's name differs only in case from that of {other}.");
        }

        if (!string.Equals(name, file, StringComparison.OrdinalIgnoreCase))
        {
            var taken = paths.FirstOrDefault(p => p != path && string.Equals(Stem(p), name, StringComparison.OrdinalIgnoreCase));
            problems.Add(taken is null
                ? $"The name '{name}' is not the file's: a Specialist named '{name}' is kept in {SpecialistDefinition.Folder}/{name}.json, whatever the case."
                : $"Duplicate identity: '{name}' is the name of the Specialist in {taken}.");
        }

        static string Stem(string path) => path[(path.LastIndexOf('/') + 1)..path.LastIndexOf('.')];
    }

    private static void CheckFields(SpecialistDefinition definition, List<string> problems)
    {
        foreach (var (key, value) in new[] { ("goal", definition.Goal), ("progress", definition.Progress), ("territory", definition.Territory) })
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                problems.Add($"The definition gives no {key}.");
            }
        }

        if (definition.Parent != SpecialistDefinition.DeskParent)
        {
            problems.Add($"The parent is '{definition.Parent}'. It must be '{SpecialistDefinition.DeskParent}': nested Specialists are not supported.");
        }

        if (definition.Cap <= 0)
        {
            problems.Add("The cap must be a number of weighted tokens greater than zero.");
        }

        foreach (var source in definition.Sources.Where(source => !InRepository(source)))
        {
            problems.Add($"The source '{source}' is not a path inside the repository.");
        }

        foreach (var unknown in definition.Reads.Except(SpecialistDefinition.Readings))
        {
            problems.Add($"The definition names the reading '{unknown}'. The readings are: {string.Join(", ", SpecialistDefinition.Readings)}.");
        }

        foreach (var twice in definition.Reads.GroupBy(word => word, StringComparer.Ordinal).Where(words => words.Count() > 1))
        {
            problems.Add($"The reading '{twice.Key}' is named twice.");
        }

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var listener in definition.Listeners)
        {
            if (Validator.IsValidId(listener.Name) && !names.Add(listener.Name))
            {
                problems.Add($"The listener '{listener.Name}' is named twice.");
            }

            CheckListener(listener, definition.Reads, problems);
        }

        if (definition.Samples is { } samples)
        {
            if (samples.EveryHours < 1)
            {
                problems.Add("The samples must give `everyHours`, a whole number of hours of 1 or more.");
            }

            foreach (var outside in samples.Paths.Where(p => !InRepository(p)))
            {
                problems.Add($"The samples name '{outside}', which is not a path inside the repository.");
            }
        }
    }

    /// <summary>What is wrong with one listener, as a definition's or a local one, of a Specialist that reads these.</summary>
    public static void CheckListener(SpecialistListener listener, IReadOnlyList<string> reads, List<string> problems)
    {
        var who = $"The listener '{listener.Name}'";
        if (!Validator.IsValidId(listener.Name))
        {
            problems.Add($"{who} must have a name of letters, digits, hyphens and underscores, beginning with a letter or digit.");
        }

        if (listener.Assignment.Count == 0 && listener.Paths.Count == 0)
        {
            problems.Add($"{who} hears nothing: give it assignment events or paths.");
        }

        foreach (var unknown in listener.Assignment.Except(SpecialistListener.Events))
        {
            problems.Add($"{who} names the event '{unknown}'. The events are: {string.Join(", ", SpecialistListener.Events)}.");
        }

        if (listener.Assignment.Contains(SpecialistListener.FeedbackGiven) && !reads.Contains(SpecialistDefinition.ReadsFeedback))
        {
            problems.Add($"{who} names the event '{SpecialistListener.FeedbackGiven}', so `reads` must have `{SpecialistDefinition.ReadsFeedback}`.");
        }

        foreach (var outside in listener.Paths.Where(p => !InRepository(p)))
        {
            problems.Add($"{who} names '{outside}', which is not a path inside the repository.");
        }

        if (!SpecialistListener.Origins.Contains(listener.Origin))
        {
            problems.Add($"{who} has the origin '{listener.Origin}'. The origins are: {string.Join(", ", SpecialistListener.Origins)}.");
        }
    }

    private static bool InRepository(string path) => !string.IsNullOrWhiteSpace(path) && !SalonJson.LeavesRepository(path);

    /// <summary>A Specialist is given no more than the Desk has.</summary>
    private static void CheckGrant(SpecialistDefinition definition, SalonConfig config, IReadOnlyCollection<string> workflows, List<string> problems)
    {
        if (!string.IsNullOrWhiteSpace(definition.Territory))
        {
            if (config.PathsOf(definition.Territory) is not { } writes)
            {
                problems.Add($"The territory '{definition.Territory}' is not a scope of {SalonConfig.RelativePath}.");
            }
            else
            {
                var guarded = Policy.ProtectedPaths(config);
                foreach (var path in writes)
                {
                    if (guarded.FirstOrDefault(p => Globs.Overlaps(path, p)) is { } hit)
                    {
                        problems.Add($"The territory '{definition.Territory}' would write '{path}', which overlaps the protected path '{hit}'.");
                    }
                }
            }
        }

        if (definition.Workflows.Contains(SpecialistDrafting.Workflow))
        {
            problems.Add($"The workflow '{SpecialistDrafting.Workflow}' drafts definitions and is not granted to a Specialist.");
        }

        foreach (var workflow in definition.Workflows.Where(w => w != SpecialistDrafting.Workflow && !workflows.Contains(w)))
        {
            problems.Add($"The workflow '{workflow}' does not exist. The workflows are: {string.Join(", ", workflows)}.");
        }

        problems.AddRange(Rights.Refusals("The Specialist", definition.Rights, config));

        if (config.Limit is { } limit && definition.Cap > limit.Tokens)
        {
            problems.Add($"The cap of {definition.Cap} is above the repository's limit of {limit.Tokens}.");
        }
    }
}
