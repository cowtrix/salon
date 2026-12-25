namespace Salon.Core;

/// <summary>Who can write where: the authors of a workflow together, or a territory.</summary>
/// <param name="Scopes">The write scopes of all of them, so that parts of one entry may be reached by different ones.</param>
/// <param name="Protected">The paths they are kept out of.</param>
public sealed record Writers(string Name, IReadOnlyList<string> Scopes, IReadOnlyList<string> Protected);

/// <summary>What a proposed task says it must change, and what it is judged against. A null is something that could not be read.</summary>
public sealed record ProposalFacts
{
    public required IReadOnlyList<string> Writes { get; init; }

    public required string Description { get; init; }

    public required Writers? Workflow { get; init; }

    /// <summary>The repository's workflows, to say who else reaches what is refused.</summary>
    public IReadOnlyList<Writers> Workflows { get; init; } = [];

    public IReadOnlyList<Writers> Territories { get; init; } = [];

    public required IReadOnlyList<string>? Uncommitted { get; init; }

    public required IReadOnlyList<string>? Committed { get; init; }

    /// <summary>Whether the protected paths hold those of the configuration.</summary>
    public bool Configured { get; init; } = true;
}

/// <summary>What the check of a proposal found.</summary>
public sealed record ProposalCheck
{
    /// <summary>The entries as read.</summary>
    public required IReadOnlyList<string> Entries { get; init; }

    /// <summary>Everything that refuses the proposal; null where it goes through.</summary>
    public required string? Refusal { get; init; }

    /// <summary>What is said of a proposal that goes through; empty where there is nothing to say.</summary>
    public required IReadOnlyList<string> Notes { get; init; }

    public required IReadOnlyList<string> Outside { get; init; }

    public required IReadOnlyList<string> Protected { get; init; }

    public required IReadOnlyList<string> Uncommitted { get; init; }
}

/// <summary>
/// Whether a proposed task can write what it says it must change, and whether its description rests on uncommitted files.
/// Nothing that could not be read refuses a proposal.
/// </summary>
public static class ProposalWrites
{
    private const int Listed = 10;

    private enum Reach { Nothing, Part, All }

    public static ProposalCheck Check(ProposalFacts facts)
    {
        var faults = new List<string>();
        var entries = Read(facts.Writes, faults);
        if (entries.Count == 0 && faults.Count == 0 && facts.Workflow is not { Scopes.Count: 0 })
        {
            faults.Add("Give `writes`: the paths the task must change, as a list from the repository's root, such as [\"src/App/Menu.cs\", \"tests/**\"]. Give a file by its path where you know it, and the narrowest folder or pattern where you do not.");
        }

        var outside = new List<string>();
        var guarded = new List<string>();
        var partly = new List<string>();
        if (facts.Workflow is { } workflow)
        {
            foreach (var entry in entries)
            {
                switch (Judge(entry, workflow))
                {
                    case Reach.Nothing:
                        // Protected unless the scopes hold no path of it and some path of it is open.
                        var beyond = GlobIntersection.Any([[entry]], workflow.Protected) && !GlobIntersection.Any([[entry], workflow.Scopes], []);
                        (beyond ? outside : guarded).Add(entry);
                        faults.Add(Unwritable(entry, beyond, workflow, facts));
                        break;
                    case Reach.Part:
                        partly.Add(Partly(entry, workflow, facts.Committed));
                        break;
                }
            }
        }

        var description = facts.Description.Replace('\\', '/');
        List<string> named = [.. (facts.Uncommitted ?? []).Where(path => Names(description, path))];
        if (named.Count > 0)
        {
            faults.Add($"The description names what is not committed, which the task will not see: {Quoted(named)}. Have it committed first, or leave it out of the description where the task does not need it.");
        }

        var notes = new List<string>();
        if (faults.Count == 0)
        {
            notes.AddRange(partly);
            List<string> unseen = [.. (facts.Uncommitted ?? []).Where(path => Globs.MatchesAny(entries, path))];
            if (unseen.Count > 0)
            {
                notes.Add($"The task will not see these uncommitted files that `writes` matches: {Some(unseen)}.");
            }

            if (facts.Workflow is null)
            {
                notes.Add("The workflow could not be read, so `writes` is kept and was not checked against what it can write.");
            }
            else if (!facts.Configured)
            {
                notes.Add("There is no configuration, so the protected paths of the configuration were not checked.");
            }

            if (facts.Uncommitted is null)
            {
                notes.Add("Source control could not be read, so the description and `writes` were not compared with the uncommitted paths.");
            }
        }

        return new()
        {
            Entries = entries,
            Refusal = faults.Count == 0 ? null : string.Join("\n", faults.Select(fault => $"- {fault}").Prepend("This task cannot be proposed as it is.")),
            Notes = notes,
            Outside = outside,
            Protected = guarded,
            Uncommitted = named,
        };
    }

    /// <summary>The entries in the form of write scopes; what is badly formed is added to <paramref name="faults"/>.</summary>
    private static List<string> Read(IReadOnlyList<string> writes, List<string> faults)
    {
        var entries = new List<string>();
        foreach (var given in writes.Select(entry => entry.Trim().Replace('\\', '/')).Where(entry => entry.Length > 0))
        {
            // Looked for before Normalize, which drops a leading '/'.
            if (given.StartsWith('/') || (given.Length > 1 && char.IsAsciiLetter(given[0]) && given[1] == ':') || given.Split('/').Contains(".."))
            {
                faults.Add($"`{given}` is not a path from the repository's root. Write it as `src/App/Menu.cs` or `tests/**`, with no leading `/`, drive or `..`.");
                continue;
            }

            // A repeated '/' would leave an empty segment, which no path matches.
            var joined = string.Join('/', given.Split('/', StringSplitOptions.RemoveEmptyEntries));
            var entry = Globs.Normalize(given.EndsWith('/') ? joined + "/**" : joined);
            if (!entry.Any(char.IsLetterOrDigit))
            {
                faults.Add($"`{given}` names nothing. Name the top folders or the kind of file, such as `src/**`, `tests/**` or `**/*.cs`.");
            }
            else if (!entries.Contains(entry, StringComparer.Ordinal))
            {
                entries.Add(entry);
            }
        }

        return entries;
    }

    private static Reach Judge(string entry, Writers writers) =>
        !GlobIntersection.Any([[entry], writers.Scopes], writers.Protected) ? Reach.Nothing
        : GlobIntersection.Any([[entry]], writers.Scopes, withoutIgnoresCase: false) || Meets(entry, writers.Protected) ? Reach.Part
        : Reach.All;

    private static bool Meets(string entry, IReadOnlyList<string> protectedPaths) =>
        GlobIntersection.Any([[entry]], [], alsoIgnoringCase: protectedPaths);

    private static string CanWrite(Writers workflow) =>
        $"the authors of '{workflow.Name}' can write {(workflow.Scopes.Count == 0 ? "nothing" : Quoted(workflow.Scopes))}";

    private static string Unwritable(string entry, bool beyond, Writers workflow, ProposalFacts facts)
    {
        var why = beyond ? "is outside what the workflow writes" : "is protected";
        List<string> reaching =
        [
            .. Reaching(entry, "workflow", facts.Workflows),
            .. Reaching(entry, "territory", facts.Territories),
        ];
        var others = reaching.Count == 0 ? "No workflow or territory reaches it." : $"It is reached by {string.Join(", ", reaching)}.";
        var folder = !entry.Contains('*') && !entry.Contains('?') && Judge($"{entry}/**", workflow) != Reach.Nothing
            ? $" Where it is a folder, write it as `{entry}/**`."
            : "";
        return $"`{entry}` {why}: {CanWrite(workflow)}. {others}{folder}";
    }

    private static IEnumerable<string> Reaching(string entry, string kind, IReadOnlyList<Writers> all) =>
        from writers in all
        let reach = Judge(entry, writers)
        where reach != Reach.Nothing
        select $"{kind} '{writers.Name}' ({(reach == Reach.All ? "wholly" : "in part")})";

    private static string Partly(string entry, Writers workflow, IReadOnlyList<string>? committed)
    {
        var text = $"Only part of `{entry}` can be written: {CanWrite(workflow)}.";
        List<string> met = [.. workflow.Protected.Where(path => Meets(entry, [path]))];
        if (met.Count > 0)
        {
            text += $" It meets the protected {Quoted(met)}.";
        }

        List<string> unreached =
        [
            .. (committed ?? []).Where(path => Globs.Matches(entry, path)
                && (!Globs.MatchesAny(workflow.Scopes, path) || Policy.IsProtected(workflow.Protected, path))),
        ];
        if (unreached.Count > 0)
        {
            text += $" Committed files it matches that cannot be written: {Some(unreached)}.";
        }

        return text;
    }

    /// <summary>Whether the description holds this exact path, and not as part of a longer one.</summary>
    private static bool Names(string description, string path)
    {
        static bool Joins(char c) => char.IsLetterOrDigit(c) || c is '_' or '-' or '/';

        for (var at = description.IndexOf(path, StringComparison.Ordinal); at >= 0; at = description.IndexOf(path, at + 1, StringComparison.Ordinal))
        {
            var end = at + path.Length;
            var before = at > 0 && (Joins(description[at - 1]) || description[at - 1] == '.');
            var after = end < description.Length
                && (Joins(description[end]) || (description[end] == '.' && end + 1 < description.Length && char.IsLetterOrDigit(description[end + 1])));
            if (!before && !after)
            {
                return true;
            }
        }

        return false;
    }

    private static string Quoted(IEnumerable<string> paths) => string.Join(", ", paths.Select(path => $"`{path}`"));

    private static string Some(IReadOnlyList<string> paths) =>
        Quoted(paths.Take(Listed)) + (paths.Count > Listed ? $" and {paths.Count - Listed} more" : "");
}
