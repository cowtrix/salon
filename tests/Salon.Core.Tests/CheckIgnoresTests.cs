using System.Text.Json;
using Salon.Core;

namespace Salon.Core.Tests;

public class CheckIgnoresTests
{
    [Fact]
    public void A_check_may_give_the_paths_it_ignores()
    {
        var config = SalonJson.ParseConfig("""
            { "checks": { "build": "cb", "test": { "run": "ct", "ignores": ["docs/**", "*.md"] }, "lint": { "run": "l" } } }
            """);

        Assert.Equal(["docs/**", "*.md"], config.CheckIgnores["test"]);
        Assert.Equal(["test"], config.CheckIgnores.Keys);
        Assert.Equal("ct", config.Checks["test"]);
    }

    [Theory]
    [InlineData("\"docs/**\"")]
    [InlineData("3")]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("[\"docs/**\", 3]")]
    [InlineData("[null]")]
    [InlineData("[[\"docs/**\"]]")]
    [InlineData("[\"docs/**\", \"\"]")]
    [InlineData("[\"  \"]")]
    public void An_ignores_that_is_not_a_list_of_patterns_is_refused_with_the_right_form(string ignores)
    {
        var error = Assert.Throws<JsonException>(() =>
            SalonJson.ParseConfig($$"""{ "checks": { "test": { "run": "ct", "ignores": {{ignores}} } } }"""));

        Assert.Contains("'test'", error.Message);
        Assert.Contains("""a list of path patterns, none of them empty, like ["docs/**", "*.md"]""", error.Message);
    }

    [Theory]
    [InlineData("""{ "run": "ct", "ignores": ["docs/**", "*.md"] }""")]
    [InlineData("""{ "run": "ct", "reads": "dotnet-test", "claims": { "cpus": 4 }, "ignores": ["docs/**", "*.md"], "landing": true }""")]
    public void The_paths_a_check_ignores_are_kept_through_writing_back(string check)
    {
        var config = SalonJson.ParseConfig($$"""{ "checks": { "build": "cb", "test": {{check}} }, "landing": ["build", "test"] }""");

        var again = SalonJson.ParseConfig(SalonJson.Serialize(config));

        Assert.Equal(["docs/**", "*.md"], again.CheckIgnores["test"]);
        Assert.Equal(config.Checks, again.Checks);
        Assert.Equal(config.CheckReaders, again.CheckReaders);
        Assert.Equal(config.CheckClaims.Keys, again.CheckClaims.Keys);
        Assert.Equal(config.LandingOnly, again.LandingOnly);
    }

    [Fact]
    public void The_marks_that_make_a_check_take_turns_are_kept_through_writing_back()
    {
        var config = SalonJson.ParseConfig("""{ "checks": { "build": "cb", "test": { "run": "ct", "alone": true }, "slow": { "run": "cs", "landing": true } }, "landing": ["build", "test", "slow"] }""");

        var again = SalonJson.ParseConfig(SalonJson.Serialize(config));

        Assert.Equal(["test"], again.Alone);
        Assert.Equal((false, true, true), (again.TakesTurns("build"), again.TakesTurns("test"), again.TakesTurns("slow")));
    }

    [Fact]
    public void Paths_ignored_are_written_where_nothing_else_makes_the_check_an_object()
    {
        var config = new SalonConfig
        {
            Checks = new Dictionary<string, string> { ["test"] = "ct" },
            CheckIgnores = new Dictionary<string, IReadOnlyList<string>> { ["test"] = ["docs/**"] },
        };

        var again = SalonJson.ParseConfig(SalonJson.Serialize(config));

        Assert.Equal(["docs/**"], again.CheckIgnores["test"]);
    }

    [Fact]
    public void A_check_without_ignores_is_written_without_one()
    {
        var config = SalonJson.ParseConfig("""{ "checks": { "build": "cb", "test": { "run": "ct", "reads": "dotnet-test" } } }""");

        var written = SalonJson.Serialize(config);
        var checks = JsonDocument.Parse(written).RootElement.GetProperty("checks");

        Assert.Empty(config.CheckIgnores);
        Assert.Equal(JsonValueKind.String, checks.GetProperty("build").ValueKind);
        Assert.Equal(["run", "reads"], checks.GetProperty("test").EnumerateObject().Select(p => p.Name));
        Assert.DoesNotContain("ignores", written, StringComparison.OrdinalIgnoreCase);
    }
}
