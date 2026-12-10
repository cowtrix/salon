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

    [Fact]
    public void A_check_marked_alone_or_for_landings_takes_turns()
    {
        var config = SalonJson.ParseConfig("""{ "checks": { "build": "cb", "test": { "run": "ct", "alone": true }, "slow": { "run": "cs", "landing": true } }, "landing": ["build", "test", "slow"] }""");

        Assert.Equal(["test"], config.Alone);
        Assert.Equal((false, true, true), (config.TakesTurns("build"), config.TakesTurns("test"), config.TakesTurns("slow")));
    }
}
