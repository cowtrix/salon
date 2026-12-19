using System.Text;

namespace Salon.Core.Tests;

public sealed class ProfileResolverTests
{
    private static string Plugin(string id, string? step = null, string model = "m", params string[] requires) =>
        $$$"""{"id":"{{{id}}}","revision":"1","requires":{{{Ids(requires)}}},"review":{"step":"{{{step ?? $"step-{id}"}}}","model":"{{{model}}}"}}""";

    private static string Requiring(string id, params string[] requires) => Plugin(id, requires: requires);

    private static string Profile(string id, string parent, params string[] enable) =>
        $$"""{"id":"{{id}}","parent":"{{parent}}","enable":{{Ids(enable)}}}""";

    private static string Ids(string[] ids) => $"[{string.Join(',', ids.Select(id => $"\"{id}\""))}]";

    private static TrialDocument Document(string[] plugins, params string[] profiles)
    {
        var json = $$"""{"version":1,"plugins":[{{string.Join(',', plugins)}}],"profiles":[{{string.Join(',', profiles)}}]}""";
        var reading = TrialDocument.Parse(Encoding.UTF8.GetBytes(json), "trial.json");
        Assert.Null(reading.Diagnostic);
        return reading.Document!;
    }

    private static TrialDocument Reversed(TrialDocument document) => new(
        new(document.Plugins.Reverse().Select(p => p with { Requires = new(p.Requires.Reverse()) })),
        new(document.Profiles.Reverse().Select(p => p with { Enable = new(p.Enable.Reverse()) })));

    private static ProfileResolution Resolved(string profile, TrialDocument? document)
    {
        var result = ProfileResolver.Resolve(profile, document);
        Assert.Null(result.Refusal);
        return result.Resolution!;
    }

    private static ProfileRefusal Refused(string profile, TrialDocument? document)
    {
        var result = ProfileResolver.Resolve(profile, document);
        Assert.Null(result.Resolution);
        return result.Refusal!;
    }

    private static string Link(DeclarationName name) => $"{(name.Kind == DeclarationKind.Profile ? "profile" : "plugin")}:{name.Id}";

    private static string[] Edges(IEnumerable<SelectionEdge> edges) => [.. edges.Select(e => $"{Link(e.From)}>{Link(e.To)}")];

    private static string[] Chains(ProfileRefusal refusal) => [.. refusal.Chains.Select(c => string.Join(' ', c.Select(Link)))];

    private static string[] Lineage(ProfileResolution resolution) => [.. resolution.Lineage.Select(d => d.Source.Id)];

    private static string[] Selected(ProfileResolution resolution) => [.. resolution.Plugins.Select(d => d.Source.Id)];

    [Fact]
    public void Default_is_selected_without_a_document_and_is_the_same_with_one()
    {
        var alone = Resolved("default", null);
        var beside = Resolved("default", Document([Requiring("x", "gone")], Profile("other", "nowhere", "x")));

        var root = Assert.Single(alone.Lineage);
        Assert.Equal(new DeclarationSource("builtin:default", DeclarationKind.Profile, "default"), root.Source);
        Assert.Equal("1", root.Revision);
        Assert.Equal(ProfileDeclaration.Default.Digest, root.Digest);
        Assert.Empty(alone.Plugins);
        Assert.Empty(alone.Edges);
        Assert.Empty(alone.Choices);
        Assert.Equal(alone, beside);
    }

    [Fact]
    public void The_plans_example_selects_its_one_supplier()
    {
        var document = Document([Plugin("alternative", "review", "other")], Profile("second", "default", "alternative"));

        var resolution = Resolved("second", document);

        Assert.Equal(["second", "default"], Lineage(resolution));
        Assert.Equal(["profile:second>profile:default", "profile:second>plugin:alternative"], Edges(resolution.Edges));
        Assert.Equal([new SuppliedChoice("review", "other", "alternative")], resolution.Choices);
        var plugin = Assert.Single(resolution.Plugins);
        Assert.Equal(new DeclarationSource("trial.json", DeclarationKind.Plugin, "alternative"), plugin.Source);
        Assert.Equal("1", plugin.Revision);
        Assert.Equal(document.Plugins[0].Digest, plugin.Digest);
    }

    [Fact]
    public void A_child_adds_to_what_its_parents_enable_and_a_plugin_enabled_twice_is_selected_once()
    {
        var document = Document(
            [Plugin("a", "one"), Plugin("b", "two"), Plugin("c", "Two")],
            Profile("child", "mid", "b", "c"),
            Profile("mid", "base", "b"),
            Profile("base", "default", "a"));

        var resolution = Resolved("child", document);

        Assert.Equal(["child", "mid", "base", "default"], Lineage(resolution));
        Assert.Equal(["a", "b", "c"], Selected(resolution));
        Assert.Equal(
            [
                "profile:child>profile:mid", "profile:child>plugin:b", "profile:child>plugin:c",
                "profile:mid>profile:base", "profile:mid>plugin:b",
                "profile:base>profile:default", "profile:base>plugin:a",
            ],
            Edges(resolution.Edges));
        Assert.Equal(
            [new SuppliedChoice("Two", "m", "c"), new SuppliedChoice("one", "m", "a"), new SuppliedChoice("two", "m", "b")],
            resolution.Choices);
    }

    [Fact]
    public void A_shared_requirement_is_selected_once_and_keeps_every_incoming_edge()
    {
        // The profile and one plugin share an id, which makes no cycle.
        var document = Document(
            [Requiring("p", "shared"), Requiring("y", "shared"), Plugin("shared", "review")],
            Profile("p", "default", "p", "y"));

        var resolution = Resolved("p", document);

        Assert.Equal(["p", "shared", "y"], Selected(resolution));
        Assert.Equal(
            [
                "profile:p>profile:default", "profile:p>plugin:p", "profile:p>plugin:y",
                "plugin:p>plugin:shared", "plugin:y>plugin:shared",
            ],
            Edges(resolution.Edges));
    }

    [Fact]
    public void A_profile_that_is_not_declared_is_refused()
    {
        var refusal = Refused("second", null);

        Assert.Equal(ProfileRefusalKind.UndeclaredProfile, refusal.Kind);
        Assert.Equal(["profile:second"], Chains(refusal));
        Assert.Empty(refusal.Sources);
        Assert.Contains("profile 'second'", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_missing_parent_is_refused_with_the_lineage_that_reaches_it()
    {
        var document = Document([], Profile("child", "mid"), Profile("mid", "nowhere"));

        var refusal = Refused("child", document);

        Assert.Equal(ProfileRefusalKind.MissingParent, refusal.Kind);
        Assert.Equal(["profile:child profile:mid profile:nowhere"], Chains(refusal));
        Assert.Equal(
            [
                new DeclarationSource("trial.json", DeclarationKind.Profile, "child"),
                new DeclarationSource("trial.json", DeclarationKind.Profile, "mid"),
            ],
            refusal.Sources);
        Assert.Contains("profile 'mid' (trial.json) -> profile 'nowhere'", refusal.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("gone", "profile:child profile:base plugin:gone")]
    [InlineData("a", "profile:child profile:base plugin:a plugin:b plugin:c plugin:gone")]
    public void A_missing_plugin_is_refused_with_the_whole_chain_to_it(string enabled, string chain)
    {
        var document = Document(
            [Requiring("a", "b"), Requiring("b", "c"), Requiring("c", "gone")],
            Profile("child", "base"),
            Profile("base", "default", enabled));

        var refusal = Refused("child", document);

        Assert.Equal(ProfileRefusalKind.MissingPlugin, refusal.Kind);
        Assert.Equal([chain], Chains(refusal));
    }

    [Theory]
    [InlineData("self", "profile:self profile:self")]
    [InlineData("start", "profile:start profile:a profile:b profile:c profile:a")]
    public void A_cycle_of_parents_is_refused_and_ends_at_the_id_that_closes_it(string selected, string chain)
    {
        var document = Document(
            [], Profile("self", "self"), Profile("start", "a"), Profile("a", "b"), Profile("b", "c"), Profile("c", "a"));

        var refusal = Refused(selected, document);

        Assert.Equal(ProfileRefusalKind.ProfileCycle, refusal.Kind);
        Assert.Equal([chain], Chains(refusal));
    }

    [Theory]
    [InlineData("self", "profile:p plugin:self plugin:self")]
    [InlineData("x", "profile:p plugin:x plugin:y plugin:z plugin:y")]
    public void A_cycle_of_requirements_is_refused_and_ends_at_the_id_that_closes_it(string enabled, string chain)
    {
        var document = Document(
            [Requiring("self", "self"), Requiring("x", "y"), Requiring("y", "z"), Requiring("z", "y")],
            Profile("p", "default", enabled));

        var refusal = Refused("p", document);

        Assert.Equal(ProfileRefusalKind.PluginCycle, refusal.Kind);
        Assert.Equal([chain], Chains(refusal));
    }

    [Theory]
    [InlineData("other")]
    [InlineData("m")]
    public void A_childs_plugin_conflicts_with_an_inherited_one_even_where_the_models_agree(string model)
    {
        var document = Document(
            [Plugin("x", "review"), Plugin("y", "review", model)],
            Profile("child", "base", "y"),
            Profile("base", "default", "x"));

        var refusal = Refused("child", document);

        Assert.Equal(ProfileRefusalKind.Conflict, refusal.Kind);
        Assert.Equal("review", refusal.Step);
        Assert.Equal(["profile:child profile:base plugin:x", "profile:child plugin:y"], Chains(refusal));
        Assert.Equal(["profile:child>profile:base", "profile:child>plugin:y", "profile:base>plugin:x"], Edges(refusal.Edges));
        Assert.Contains("plugin 'x' and plugin 'y' each supply step 'review'", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_conflict_reaches_through_a_parents_requirement()
    {
        var document = Document(
            [Requiring("w", "x"), Plugin("x", "review"), Plugin("y", "review")],
            Profile("child", "base", "y"),
            Profile("base", "default", "w"));

        var refusal = Refused("child", document);

        Assert.Equal(["profile:child profile:base plugin:w plugin:x", "profile:child plugin:y"], Chains(refusal));
    }

    [Fact]
    public void A_conflict_names_every_supplier()
    {
        var document = Document(
            [Plugin("x", "review"), Plugin("y", "review"), Plugin("z", "review")],
            Profile("p", "default", "x", "y", "z"));

        var refusal = Refused("p", document);

        Assert.Equal(["profile:p plugin:x", "profile:p plugin:y", "profile:p plugin:z"], Chains(refusal));
    }

    [Fact]
    public void A_conflict_keeps_every_route_to_a_supplier()
    {
        var document = Document(
            [Requiring("a", "s"), Requiring("b", "s"), Plugin("s", "review"), Plugin("other", "review")],
            Profile("p", "default", "a", "b", "other"));

        var refusal = Refused("p", document);

        Assert.Equal(["profile:p plugin:other", "profile:p plugin:a plugin:s"], Chains(refusal));
        Assert.Equal(
            ["profile:p>plugin:a", "profile:p>plugin:b", "profile:p>plugin:other", "plugin:a>plugin:s", "plugin:b>plugin:s"],
            Edges(refusal.Edges));
        Assert.Contains("plugin 'b' (trial.json) -> plugin 's' (trial.json)", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Faults_that_are_not_reached_change_nothing()
    {
        string[] plugins = [Plugin("a", "review")];
        var clean = Document(plugins, Profile("p", "default", "a"));
        var faulty = Document(
            [.. plugins, Requiring("loop", "loop"), Requiring("broken", "gone"), Plugin("rival", "review")],
            Profile("p", "default", "a"),
            Profile("orphan", "nowhere", "gone"),
            Profile("round", "round"),
            Profile("clash", "p", "rival"));

        Assert.Equal(Resolved("p", clean), Resolved("p", faulty));
    }

    [Theory]
    // A fault of lineage comes before one of a plugin.
    [InlineData("orphan", ProfileRefusalKind.MissingParent, "profile:orphan profile:nowhere")]
    // Plugins are walked by id, whichever profile enables them, and before conflicts are looked for.
    [InlineData("child", ProfileRefusalKind.MissingPlugin, "profile:child profile:base plugin:a-gone")]
    // Of two conflicts, the one with the first supplier by id.
    [InlineData("twice", ProfileRefusalKind.Conflict, "profile:twice plugin:c|profile:twice plugin:f")]
    public void Of_several_faults_the_same_one_is_reported_in_either_order(
        string selected, ProfileRefusalKind kind, string chains)
    {
        var document = Document(
            [Plugin("c", "zz"), Plugin("d", "aa"), Plugin("e", "aa"), Plugin("f", "zz"), Requiring("loop", "loop")],
            Profile("orphan", "nowhere", "a-gone"),
            Profile("child", "base", "loop", "c", "f"),
            Profile("base", "default", "z-gone", "a-gone"),
            Profile("twice", "default", "f", "e", "d", "c"));

        foreach (var given in new[] { document, Reversed(document) })
        {
            var refusal = Refused(selected, given);

            Assert.Equal(kind, refusal.Kind);
            Assert.Equal(chains.Split('|'), Chains(refusal));
        }
    }

    [Theory]
    [InlineData("good", null)]
    [InlineData("absent", ProfileRefusalKind.UndeclaredProfile)]
    [InlineData("orphan", ProfileRefusalKind.MissingParent)]
    [InlineData("short", ProfileRefusalKind.MissingPlugin)]
    [InlineData("round", ProfileRefusalKind.ProfileCycle)]
    [InlineData("loop", ProfileRefusalKind.PluginCycle)]
    [InlineData("clash", ProfileRefusalKind.Conflict)]
    public void The_order_of_declarations_and_references_changes_nothing(string selected, ProfileRefusalKind? kind)
    {
        var document = Document(
            [
                Requiring("a", "s", "t"), Requiring("b", "s"), Plugin("s", "review"), Plugin("t"), Plugin("u", "review"),
                Requiring("m", "gone-1", "gone-2"), Requiring("n", "o", "q"), Requiring("o", "n"), Requiring("q", "n"),
            ],
            Profile("good", "base", "b", "a"),
            Profile("base", "default", "t", "b"),
            Profile("orphan", "nowhere"),
            Profile("short", "base", "m"),
            Profile("round", "back"),
            Profile("back", "round"),
            Profile("loop", "base", "n", "a"),
            Profile("clash", "good", "u"));

        var result = ProfileResolver.Resolve(selected, document);

        Assert.Equal(kind, result.Refusal?.Kind);
        Assert.Equal(result, ProfileResolver.Resolve(selected, Reversed(document)));
    }

    [Fact]
    public void Changing_a_required_plugin_changes_only_its_own_entry_in_the_trace()
    {
        TrialDocument With(string model) => Document(
            [Requiring("top", "dep"), Plugin("dep", "review", model)],
            Profile("p", "default", "top"));

        var before = Resolved("p", With("one"));
        var after = Resolved("p", With("two"));

        Assert.Equal(before.Lineage, after.Lineage);
        Assert.Equal(before.Edges, after.Edges);
        Assert.Equal(["dep", "top"], Selected(after));
        Assert.Equal(before.Plugins[0].Revision, after.Plugins[0].Revision);
        Assert.NotEqual(before.Plugins[0].Digest, after.Plugins[0].Digest);
        Assert.Equal(before.Plugins[1], after.Plugins[1]);
    }

    [Fact]
    public void Long_chains_of_parents_and_requirements_are_followed()
    {
        const int length = 100_000;
        var plugins = Enumerable.Range(0, length).Select(i => new PluginDeclaration(
            $"g{i}", "1", new([$"g{i + 1}"]), new($"s{i}", "m"), new("trial.json", DeclarationKind.Plugin, $"g{i}")));
        var profiles = Enumerable.Range(0, length).Select(i => new ProfileDeclaration(
            $"r{i}", i == length - 1 ? "default" : $"r{i + 1}", new(i == length - 1 ? ["g0"] : []), "1",
            new("trial.json", DeclarationKind.Profile, $"r{i}")));

        var refusal = Refused("r0", new(new(plugins), new(profiles)));

        Assert.Equal(ProfileRefusalKind.MissingPlugin, refusal.Kind);
        Assert.Equal((2 * length) + 1, Assert.Single(refusal.Chains).Count);
    }
}
