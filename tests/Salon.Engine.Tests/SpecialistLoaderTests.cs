using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

public sealed class SpecialistLoaderTests
{
    private static readonly SalonConfig Config = SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig>
        {
            ["docs"] = new() { Paths = ["notes/**"], Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/concepts/**"] } } },
        },
        Limit = new LimitConfig { Tokens = 1000 },
        Rights = new RightsConfig { WebRead = new WebReadConfig { Hosts = ["example.org"] } },
    };

    private static string Definition(string name, string territory = "concepts", string parent = "desk", string workflow = "docs", int cap = 800, string extra = "") =>
        $$"""
        {
          "name": "{{name}}",
          "parent": "{{parent}}",
          "goal": "Document what is observed.",
          "sources": ["docs/plan/a.md"],
          "progress": "Each claim is covered or deferred.",
          "territory": "{{territory}}",
          "workflows": ["{{workflow}}"],
          "listeners": [
            { "name": "sources", "paths": ["docs/plan/**"], "origin": "others" },
            { "name": "outcomes", "assignment": ["task-landed", "task-declined"] }
          ],
          "cap": {{cap}}{{extra}}
        }
        """;

    private static void Define(SimulatedTestRepo repo, string file, string text) => repo.Write($"docs/salon/specialists/{file}.json", text);

    private static SpecialistSet Load(SimulatedTestRepo repo) => SpecialistLoader.Load(repo.Source.Open(repo.Root, new("test", "test@localhost")));

    [Fact]
    public void Valid_siblings_load_and_each_bad_definition_beside_them_is_named_with_what_is_wrong()
    {
        using var repo = new SimulatedTestRepo(Config);
        repo.Write("docs/salon/workflows/ours.json", "{}");
        // Overlapping territories and caps that add up to more than the limit.
        Define(repo, "migration", Definition("migration", extra: """, "rights": [{ "name": "web-read", "hosts": ["example.org"] }]"""));
        Define(repo, "writing", Definition("writing", territory: "docs", workflow: "ours.json"));
        var bad = new Dictionary<string, (string Text, string Says)>
        {
            ["broken"] = ("{ nonsense", "not valid"),
            ["misspelt"] = (Definition("misspelt", extra: """, "activated": true"""), "activated"),
            ["lost"] = (Definition("lost", territory: "netcode"), "'netcode' is not a scope"),
            ["again"] = (Definition("MIGRATION"), "Duplicate identity"),
            ["nested"] = (Definition("nested", parent: "migration"), "nested Specialists"),
            ["flow"] = (Definition("flow", workflow: "nothing.json"), "'nothing.json' does not exist"),
            ["right"] = (Definition("right", extra: """, "rights": [{ "name": "search" }]"""), "'search', which the repository does not offer"),
            ["host"] = (Definition("host", extra: """, "rights": [{ "name": "web-read", "hosts": ["example.com"] }]"""), "'example.com'"),
            ["rich"] = (Definition("rich", cap: 1001), "above the repository's limit"),
        };
        foreach (var (file, (text, _)) in bad)
        {
            Define(repo, file, text);
        }

        repo.Commit("specialists");

        var set = Load(repo);

        Assert.Equal(["migration", "writing"], set.Loaded.Select(s => s.Definition.Name));
        Assert.Equal(["notes/concepts/**"], set.Loaded[0].Writes);
        Assert.Equal(bad.Keys.Order(StringComparer.Ordinal).Select(f => $"docs/salon/specialists/{f}.json"), set.Broken.Select(b => b.Path));
        foreach (var broken in set.Broken)
        {
            Assert.Contains(bad[Path.GetFileNameWithoutExtension(broken.Path)].Says, Assert.Single(broken.Problems));
        }
    }

    [Fact]
    public void A_name_that_differs_from_its_files_only_in_case_loads()
    {
        using var repo = new SimulatedTestRepo(Config);
        Define(repo, "migration", Definition("Migration"));
        repo.Commit("specialists");

        var set = Load(repo);

        Assert.Equal("Migration", Assert.Single(set.Loaded).Definition.Name);
        Assert.Empty(set.Broken);
    }

    [Fact]
    public void A_committed_scope_over_a_protected_path_refuses_the_definitions_that_would_be_granted_it()
    {
        using var repo = new SimulatedTestRepo(Config with
        {
            Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["docs/salon/**"] } },
        });
        Define(repo, "migration", Definition("migration"));
        repo.Commit("specialists");

        var set = Load(repo);

        Assert.Empty(set.Loaded);
        Assert.Contains("overlaps the protected path", Assert.Single(Assert.Single(set.Broken).Problems));
    }

    [Fact]
    public void What_is_not_committed_changes_nothing_that_is_loaded()
    {
        using var repo = new SimulatedTestRepo(Config);
        Define(repo, "migration", Definition("migration"));
        repo.Commit("specialists");

        Define(repo, "migration", Definition("migration", cap: 5));
        Define(repo, "draft", Definition("draft"));
        repo.WriteConfig(SimulatedTestRepo.DefaultConfig);
        var set = Load(repo);

        Assert.Equal(800, Assert.Single(set.Loaded).Definition.Cap);
        Assert.Empty(set.Broken);
    }

    [Fact]
    public void A_repository_with_no_Specialist_loads_none()
    {
        using var repo = new SimulatedTestRepo(Config);

        var set = Load(repo);

        Assert.Empty(set.Loaded);
        Assert.Empty(set.Broken);
    }
}
