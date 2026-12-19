namespace Salon.Core;

/// <summary>A declaration as a chain or an edge names it. A profile and a plugin may share an id.</summary>
public sealed record DeclarationName(DeclarationKind Kind, string Id)
{
    /// <summary>On one line, whatever the id holds: a selected profile's name is not held to the pattern of ids.</summary>
    public override string ToString() => $"{(Kind == DeclarationKind.Profile ? "profile" : "plugin")} '{ProfileComparison.Printable(Id)}'";
}

/// <summary>A profile to its parent or to a plugin it enables, or a plugin to one it requires.</summary>
public sealed record SelectionEdge(DeclarationName From, DeclarationName To);

/// <param name="Digest">Of the declaration alone, not of what it names.</param>
public sealed record TracedDeclaration(DeclarationSource Source, string Revision, string Digest);

/// <param name="Plugin">The id of the plugin that supplies the choice.</param>
public sealed record SuppliedChoice(string Step, string Model, string Plugin);

/// <param name="Lineage">The selected profile first, <c>default</c> last.</param>
/// <param name="Plugins">Each selected plugin once, in ordinal order by id.</param>
/// <param name="Edges">Every edge among the selected declarations, so that every route to a plugin can be followed.</param>
/// <param name="Choices">At most one for a step, in ordinal order by step.</param>
public sealed record ProfileResolution(
    ValueList<TracedDeclaration> Lineage,
    ValueList<TracedDeclaration> Plugins,
    ValueList<SelectionEdge> Edges,
    ValueList<SuppliedChoice> Choices)
{
    /// <summary>A shortest route from the selected profile to a selected plugin.</summary>
    public IReadOnlyList<DeclarationName> ChainTo(string plugin) => ProfileResolver.Shortest(
        new(DeclarationKind.Profile, Lineage[0].Source.Id), [new(DeclarationKind.Plugin, plugin)], Edges)[0];
}

public enum ProfileRefusalKind
{
    UndeclaredProfile,
    MissingParent,
    MissingPlugin,
    ProfileCycle,
    PluginCycle,
    Conflict,
}

/// <param name="Step">The step a conflict is over; null for the other kinds.</param>
/// <param name="Chains">
/// Each runs from the selected profile to a fault: to the undeclared id, to the id that closes a cycle, or in a conflict
/// one to each supplier.
/// </param>
/// <param name="Edges">In a conflict, every edge on any route to a supplier; otherwise empty.</param>
/// <param name="Sources">Of every declared declaration the chains and edges name.</param>
public sealed record ProfileRefusal(
    ProfileRefusalKind Kind,
    string? Step,
    ValueList<ValueList<DeclarationName>> Chains,
    ValueList<SelectionEdge> Edges,
    ValueList<DeclarationSource> Sources,
    string Message);

/// <summary>Either the resolution or the refusal; never both.</summary>
public sealed record ProfileResult(ProfileResolution? Resolution, ProfileRefusal? Refusal);

/// <summary>
/// Follows a profile's parents and requirements. Only what is reached counts, the order of the document's lists does
/// not, and no walk recurses, so that a long chain cannot overflow the stack.
/// </summary>
public static class ProfileResolver
{
    /// <param name="document">Null where there is no trial, so that only the shipped profile can be selected.</param>
    public static ProfileResult Resolve(string profile, TrialDocument? document)
    {
        var profiles = ((IEnumerable<ProfileDeclaration>?)document?.Profiles ?? []).ToDictionary(p => p.Id, StringComparer.Ordinal);
        profiles[ProfileDeclaration.DefaultId] = ProfileDeclaration.Default;
        var plugins = ((IEnumerable<PluginDeclaration>?)document?.Plugins ?? []).ToDictionary(p => p.Id, StringComparer.Ordinal);

        DeclarationSource? SourceOf(DeclarationName name) => name.Kind == DeclarationKind.Profile
            ? profiles.GetValueOrDefault(name.Id)?.Source
            : plugins.GetValueOrDefault(name.Id)?.Source;

        ProfileResult Refuse(
            ProfileRefusalKind kind,
            string problem,
            IReadOnlyList<IReadOnlyList<DeclarationName>> chains,
            string? step = null,
            IReadOnlyList<SelectionEdge>? edges = null)
        {
            edges ??= [];
            string Sourced(DeclarationName name) =>
                SourceOf(name) is { } source ? $"{name} ({ProfileComparison.Printable(source.File)})" : $"{name}";

            var shown = chains.SelectMany(chain => chain.Zip(chain.Skip(1), (from, to) => new SelectionEdge(from, to))).ToHashSet();
            var lines = chains.Select(chain => $"Chain: {string.Join(" -> ", chain.Select(Sourced))}")
                .Concat(edges.Where(edge => !shown.Contains(edge)).Select(edge => $"Also: {Sourced(edge.From)} -> {Sourced(edge.To)}"));
            var sources = chains.SelectMany(chain => chain)
                .Concat(edges.SelectMany(edge => new[] { edge.From, edge.To }))
                .Distinct()
                .Select(SourceOf)
                .OfType<DeclarationSource>();
            return new(null, new(
                kind,
                step,
                new(chains.Select(chain => new ValueList<DeclarationName>(chain))),
                new(edges),
                new(sources),
                string.Join('\n', lines.Prepend($"{problem}."))));
        }

        var lineage = new List<ProfileDeclaration>();
        var followed = new HashSet<string>(StringComparer.Ordinal);
        for (var next = profile; next is not null; next = lineage[^1].Parent)
        {
            IReadOnlyList<DeclarationName> Chain() => [.. lineage.Select(p => Profile(p.Id)), Profile(next)];

            if (!followed.Add(next))
            {
                return Refuse(ProfileRefusalKind.ProfileCycle, $"{Profile(next)} is reached again through its own parents", [Chain()]);
            }

            if (!profiles.TryGetValue(next, out var declaration))
            {
                return lineage.Count == 0
                    ? Refuse(ProfileRefusalKind.UndeclaredProfile, $"{Profile(next)} is not declared", [Chain()])
                    : Refuse(
                        ProfileRefusalKind.MissingParent,
                        $"{Profile(lineage[^1].Id)} has parent {Profile(next)}, which is not declared",
                        [Chain()]);
            }

            lineage.Add(declaration);
        }

        // Each enabled plugin, with the place in the lineage of the nearest profile that enables it.
        var enabled = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var (place, declaration) in lineage.Index())
        {
            foreach (var id in declaration.Enable)
            {
                enabled.TryAdd(id, place);
            }
        }

        var selected = new SortedDictionary<string, PluginDeclaration>(StringComparer.Ordinal);
        var open = new Stack<(string Id, Queue<string> Requires)>();
        var onPath = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (root, place) in enabled)
        {
            IReadOnlyList<DeclarationName> Chain(string last) =>
            [
                .. lineage.Take(place + 1).Select(p => Profile(p.Id)),
                .. open.Reverse().Select(frame => Plugin(frame.Id)),
                Plugin(last),
            ];

            for (var next = root; next is not null;)
            {
                if (onPath.Contains(next))
                {
                    return Refuse(ProfileRefusalKind.PluginCycle, $"{Plugin(next)} is reached again through its own requirements", [Chain(next)]);
                }

                if (!selected.ContainsKey(next))
                {
                    if (!plugins.TryGetValue(next, out var declaration))
                    {
                        var referrer = open.Count == 0 ? $"{Profile(lineage[place].Id)} enables" : $"{Plugin(open.Peek().Id)} requires";
                        return Refuse(ProfileRefusalKind.MissingPlugin, $"{referrer} {Plugin(next)}, which is not declared", [Chain(next)]);
                    }

                    selected.Add(next, declaration);
                    onPath.Add(next);
                    open.Push((next, new(declaration.Requires.Order(StringComparer.Ordinal))));
                }

                next = null;
                while (next is null && open.Count > 0)
                {
                    if (!open.Peek().Requires.TryDequeue(out next))
                    {
                        onPath.Remove(open.Pop().Id);
                    }
                }
            }
        }

        var edges = new List<SelectionEdge>();
        foreach (var declaration in lineage)
        {
            if (declaration.Parent is { } parent)
            {
                edges.Add(new(Profile(declaration.Id), Profile(parent)));
            }

            edges.AddRange(declaration.Enable.Order(StringComparer.Ordinal).Select(id => new SelectionEdge(Profile(declaration.Id), Plugin(id))));
        }

        edges.AddRange(selected.Values.SelectMany(
            p => p.Requires.Order(StringComparer.Ordinal).Select(id => new SelectionEdge(Plugin(p.Id), Plugin(id)))));

        var suppliers = selected.Values.ToLookup(p => p.Review.Step, StringComparer.Ordinal);
        if (selected.Values.FirstOrDefault(p => suppliers[p.Review.Step].Skip(1).Any()) is { } contested)
        {
            var step = contested.Review.Step;
            DeclarationName[] rivals = [.. suppliers[step].Select(p => Plugin(p.Id))];
            var names = $"{string.Join(", ", rivals[..^1].AsEnumerable())} and {rivals[^1]}";
            return Refuse(
                ProfileRefusalKind.Conflict,
                $"{names} each supply step '{ProfileComparison.Printable(step)}'; a profile may select only one of them",
                Shortest(Profile(profile), rivals, edges),
                step,
                Leading(rivals, edges));
        }

        return new(
            new(
                new(lineage.Select(p => new TracedDeclaration(p.Source, p.Revision, p.Digest))),
                new(selected.Values.Select(p => new TracedDeclaration(p.Source, p.Revision, p.Digest))),
                new(edges),
                new(selected.Values
                    .Select(p => new SuppliedChoice(p.Review.Step, p.Review.Model, p.Id))
                    .OrderBy(c => c.Step, StringComparer.Ordinal))),
            null);
    }

    private static DeclarationName Profile(string id) => new(DeclarationKind.Profile, id);

    private static DeclarationName Plugin(string id) => new(DeclarationKind.Plugin, id);

    /// <summary>A shortest route from <paramref name="start"/> to each target, the earlier edge where two are as short.</summary>
    internal static List<IReadOnlyList<DeclarationName>> Shortest(
        DeclarationName start, DeclarationName[] targets, IReadOnlyList<SelectionEdge> edges)
    {
        var outgoing = edges.ToLookup(e => e.From, e => e.To);
        var from = new Dictionary<DeclarationName, DeclarationName?> { [start] = null };
        var waiting = new Queue<DeclarationName>([start]);
        while (waiting.TryDequeue(out var name))
        {
            foreach (var to in outgoing[name])
            {
                if (from.TryAdd(to, name))
                {
                    waiting.Enqueue(to);
                }
            }
        }

        return [.. targets.Select(target =>
        {
            var chain = new List<DeclarationName>();
            for (var name = target; name is not null; name = from[name])
            {
                chain.Add(name);
            }

            chain.Reverse();
            return (IReadOnlyList<DeclarationName>)chain;
        })];
    }

    /// <summary>The edges from which a target can be reached.</summary>
    private static List<SelectionEdge> Leading(DeclarationName[] targets, List<SelectionEdge> edges)
    {
        var incoming = edges.ToLookup(e => e.To, e => e.From);
        var reaching = new HashSet<DeclarationName>(targets);
        var waiting = new Queue<DeclarationName>(targets);
        while (waiting.TryDequeue(out var name))
        {
            foreach (var from in incoming[name])
            {
                if (reaching.Add(from))
                {
                    waiting.Enqueue(from);
                }
            }
        }

        return [.. edges.Where(e => reaching.Contains(e.To))];
    }
}
