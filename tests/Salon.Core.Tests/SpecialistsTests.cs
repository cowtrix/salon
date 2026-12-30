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

    [Theory]
    [InlineData("""{ "everyHours": 1 }""", null)]
    [InlineData("""{ "everyHours": 24, "paths": ["src/**"] }""", null)]
    [InlineData("""{ }""", "everyHours")]
    [InlineData("""{ "everyHours": 0 }""", "everyHours")]
    [InlineData("""{ "everyHours": 1, "paths": ["src/../../x"] }""", "not a path inside the repository")]
    [InlineData("""{ "everyHours": 1, "paths": [null] }""", "null")]
    [InlineData("""{ "everyHours": 1, "paths": null }""", "null")]
    [InlineData("""{ "everyHours": 1, "path": ["src/**"] }""", "not valid")]
    public void Samples_load_only_with_a_rate_of_an_hour_or_more_and_paths_inside_the_repository(string samples, string? refused)
    {
        var text = Definition("other").Replace("\"cap\"", $"\"samples\": {samples}, \"cap\"");

        var set = Specialists.Resolve([("docs/salon/specialists/other.json", text)], Config, null, []);

        if (refused is null)
        {
            Assert.NotNull(Assert.Single(set.Loaded).Definition.Samples);
        }
        else
        {
            Assert.Contains(refused, Assert.Single(Assert.Single(set.Broken).Problems));
        }
    }
}
