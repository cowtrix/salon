using System.Text.Json;
using Salon.Core;

namespace Salon.Core.Tests;

public class ScopeConfigTests
{
    private static SalonConfig Parse(string scopes) => SalonJson.ParseConfig($$"""{ "scopes": {{scopes}} }""");

    private static string Refused(string scopes) => Assert.Throws<JsonException>(() => Parse(scopes)).Message;

    [Fact]
    public void A_configuration_without_scopes_has_none()
    {
        Assert.Empty(SalonJson.ParseConfig("{}").Scopes);
        Assert.Null(SalonJson.ParseConfig("{}").PathsOf("code"));
    }

    [Fact]
    public void Scopes_are_read_by_name_with_their_paths_and_the_narrower_ones_within_them()
    {
        var config = Parse("""
            {
              "code": { "paths": ["src/**", "tests/**"], "scopes": { "ui": { "paths": ["src/Salon.UI/**", "tests/Salon.UI.Tests/**"] } } },
              "docs": { "paths": ["docs/salon/plans/**", "docs/salon/design.md"] }
            }
            """);

        Assert.Equal((string[])["code", "docs"], config.Scopes.Keys);
        Assert.Equal((string[])["src/**", "tests/**"], config.PathsOf("code"));
        Assert.Equal((string[])["src/Salon.UI/**", "tests/Salon.UI.Tests/**"], config.PathsOf("ui"));
        Assert.Equal((string[])["docs/salon/plans/**", "docs/salon/design.md"], config.PathsOf("DOCS"));
        Assert.Null(config.PathsOf("netcode"));
    }

    [Fact]
    public void Scopes_survive_being_written_and_read_again()
    {
        var config = Parse("""{ "code": { "paths": ["src/**"], "scopes": { "ui": { "paths": ["src/Salon.UI/**"] } } } }""");

        var again = SalonJson.ParseConfig(SalonJson.Serialize(config));

        Assert.Equal((string[])["src/Salon.UI/**"], again.PathsOf("ui"));
    }

    [Theory]
    [InlineData("""{ "a b": { "paths": ["src/**"] } }""", "'a b' must be letters")]
    [InlineData("""{ "code": { "paths": [] } }""", "'code' must have paths")]
    [InlineData("""{ "code": { } }""", "'code' must have paths")]
    [InlineData("""{ "code": { "paths": [" "] } }""", "'code' must have paths")]
    [InlineData("""{ "code": null }""", "'code' must have paths")]
    [InlineData("""{ "code": { "paths": ["../other/**"] } }""", "not a path inside the repository")]
    [InlineData("""{ "code": { "paths": ["C:/other/**"] } }""", "not a path inside the repository")]
    public void A_scope_without_a_usable_name_or_paths_is_refused(string scopes, string reason) =>
        Assert.Contains(reason, Refused(scopes));

    [Theory]
    [InlineData("**")]
    [InlineData("docs/**")]
    [InlineData("docs/salon/salon.json")]
    [InlineData("docs/salon/tasks/**")]
    [InlineData(".claude/skills/**")]
    public void A_scope_that_takes_in_a_protected_path_is_refused(string path) =>
        Assert.Contains("overlaps the protected path", Refused($$"""{ "all": { "paths": ["{{path}}"] } }"""));

    [Fact]
    public void A_scope_may_not_take_in_a_path_the_project_protects()
    {
        var e = Assert.Throws<JsonException>(() => SalonJson.ParseConfig("""{ "protectedPaths": ["src/Generated/**"], "scopes": { "code": { "paths": ["src/**"] } } }"""));

        Assert.Contains("'src/Generated/**'", e.Message);
    }

    [Fact]
    public void Scopes_beside_one_another_may_not_overlap()
    {
        Assert.Contains("'code' and 'ui' overlap: 'src/**' and 'src/Salon.UI/**'",
            Refused("""{ "code": { "paths": ["src/**"] }, "ui": { "paths": ["src/Salon.UI/**"] } }"""));
        Assert.Contains("'net' and 'ui' overlap",
            Refused("""{ "code": { "paths": ["src/**"], "scopes": { "net": { "paths": ["src/Net/**", "src/Shared/**"] }, "ui": { "paths": ["src/Shared/Ui/**"] } } } }"""));
    }

    [Theory]
    [InlineData("tests/**")]
    [InlineData("sr/**")]
    [InlineData("src2/**")]
    [InlineData("SRC/**")]
    [InlineData("src")]
    public void A_narrower_scope_must_lie_within_its_parent(string path) =>
        Assert.Contains("not seen to lie within its parent 'code'",
            Refused($$"""{ "code": { "paths": ["src/**"], "scopes": { "ui": { "paths": ["{{path}}"] } } } }"""));

    [Fact]
    public void A_narrower_scope_under_a_parent_path_that_is_not_a_whole_folder_is_refused_unless_it_is_that_path()
    {
        Assert.Contains("not seen to lie within its parent 'notes'",
            Refused("""{ "notes": { "paths": ["notes/*.md"], "scopes": { "one": { "paths": ["notes/a.md"] } } } }"""));
        Assert.Equal((string[])["notes/*.md"], Parse("""{ "notes": { "paths": ["notes/*.md"], "scopes": { "one": { "paths": ["notes/*.md"] } } } }""").PathsOf("one"));
    }

    [Fact]
    public void Scopes_beside_one_another_that_differ_only_in_case_overlap() =>
        Assert.Contains("overlap", Refused("""{ "a": { "paths": ["src/**"] }, "b": { "paths": ["SRC/Ui/**"] } }"""));

    [Fact]
    public void A_name_written_twice_in_one_object_or_taken_from_an_ancestor_is_refused()
    {
        Assert.Contains("'code' is used more than once",
            Refused("""{ "code": { "paths": ["src/**"] }, "code": { "paths": ["tests/**"] } }"""));
        Assert.Contains("'ui' is used more than once",
            Refused("""{ "code": { "paths": ["src/**"], "scopes": { "ui": { "paths": ["src/A/**"] }, "ui": { "paths": ["src/B/**"] } } } }"""));
        Assert.Contains("'code' is used more than once",
            Refused("""{ "code": { "paths": ["src/**"], "scopes": { "code": { "paths": ["src/A/**"] } } } }"""));
    }

    [Fact]
    public void A_name_is_used_once_in_the_whole_tree()
    {
        Assert.Contains("'ui' is used more than once",
            Refused("""{ "code": { "paths": ["src/**"], "scopes": { "ui": { "paths": ["src/A/**"] } } }, "UI": { "paths": ["tests/**"] } }"""));
    }

    [Theory]
    [InlineData("src/Salon.UI/**", "src/**", true)]
    [InlineData("src/Salon.UI/Plane/a.cs", "src/**", true)]
    [InlineData("SRC/x/*.cs", "src/**", false)]
    [InlineData("src", "src/**", false)]
    [InlineData("src/x", "src/x/**", false)]
    [InlineData("src/*", "src/**", true)]
    [InlineData("./src\\a/**", "src/**", true)]
    [InlineData("src/**", "src/**", true)]
    [InlineData("docs/design.md", "docs/design.md", true)]
    [InlineData("src/**", "src/Salon.UI/**", false)]
    [InlineData("src2/**", "src/**", false)]
    [InlineData("**", "src/**", false)]
    [InlineData("src/a.cs", "src/*.cs", false)]
    [InlineData("src/a/b.cs", "**", true)]
    public void Within_is_seen_only_for_the_same_pattern_or_under_a_whole_folder(string inner, string outer, bool within) =>
        Assert.Equal(within, Globs.Within(inner, outer));
}
