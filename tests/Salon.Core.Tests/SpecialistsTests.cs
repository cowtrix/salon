using Salon.Core;

namespace Salon.Core.Tests;

/// <summary>What the loading path cannot be given on every machine: a link, and two files whose names differ only in case.</summary>
public sealed class SpecialistsTests
{
    private static readonly SalonConfig Config = new()
    {
        Registered = TestProviders.Registered,
        Scopes = new Dictionary<string, ScopeConfig> { ["docs"] = new() { Paths = ["notes/**"] } },
    };

    private static string Definition(string name) =>
        $$"""{ "name": "{{name}}", "parent": "desk", "goal": "g", "progress": "p", "territory": "docs", "cap": 1 }""";

    [Fact]
    public void Files_whose_names_differ_only_in_case_are_both_refused_and_an_unreadable_one_is_named()
    {
        var set = Specialists.Resolve(
            [
                ("docs/salon/specialists/Migration.json", Definition("Migration")),
                ("docs/salon/specialists/link.json", null),
                ("docs/salon/specialists/migration.json", Definition("migration")),
                ("docs/salon/specialists/other.json", Definition("other")),
            ],
            Config, null, []);

        Assert.Equal("other",Assert.Single(set.Loaded).Definition.Name);
        Assert.Equal(3, set.Broken.Count);
        Assert.Contains("could not be read", Assert.Single(set.Broken[1].Problems));
        Assert.Contains("Duplicate identity", Assert.Single(set.Broken[0].Problems));
        Assert.Contains("Duplicate identity", Assert.Single(set.Broken[2].Problems));
    }
}
