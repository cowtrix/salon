using System.Text.Json;
using Salon.Core;

namespace Salon.Core.Tests;

public class CheckFormTests
{
    [Fact]
    public void A_check_may_be_a_string_or_an_object_with_a_reader()
    {
        var config = SalonJson.ParseConfig("""
            { "checks": { "build": "dotnet build", "test": { "run": "dotnet test", "reads": "dotnet-test" }, "lint": { "run": "lint" } } }
            """);

        Assert.Equal(new Dictionary<string, string> { ["build"] = "dotnet build", ["test"] = "dotnet test", ["lint"] = "lint" }, config.Checks);
        Assert.Equal(new Dictionary<string, string?> { ["test"] = "dotnet-test", ["lint"] = null }, config.CheckReaders);
        Assert.Null(config.ReaderOf("build"));
        Assert.Equal("dotnet-test", config.ReaderOf("test")?.Name);
        Assert.Null(config.ReaderOf("lint"));
    }

    [Fact]
    public void A_plain_string_has_no_reader()
    {
        var config = SalonJson.ParseConfig("""{ "checks": { "test": "dotnet test" } }""");

        Assert.Equal("dotnet test", config.Checks["test"]);
        Assert.Empty(config.CheckReaders);
    }

    [Fact]
    public void A_reader_that_is_not_known_is_refused_with_its_name()
    {
        var error = Assert.Throws<JsonException>(() =>
            SalonJson.ParseConfig("""{ "checks": { "test": { "run": "dotnet test", "reads": "pytest" } } }"""));

        Assert.Contains("pytest", error.Message);
        Assert.Contains("dotnet-test", error.Message);
    }

    [Theory]
    [InlineData("""{ "checks": { "test": { "reads": "dotnet-test" } } }""")]
    [InlineData("""{ "checks": { "test": { "run": "", "reads": "dotnet-test" } } }""")]
    [InlineData("""{ "checks": { "test": { "run": "x", "reads": 3 } } }""")]
    [InlineData("""{ "checks": { "test": { "run": "x", "other": "y" } } }""")]
    public void A_check_object_that_is_malformed_is_refused(string json) =>
        Assert.Throws<JsonException>(() => SalonJson.ParseConfig(json));

    [Fact]
    public void The_lookup_resolves_the_two_names_and_refuses_others()
    {
        Assert.Equal("dotnet-test", CommandReaders.Find("dotnet-test")?.Name);
        Assert.Equal("dotnet-build", CommandReaders.Find("dotnet-build")?.Name);
        Assert.Null(CommandReaders.Find("Dotnet-Test"));
        Assert.Null(CommandReaders.Find(null));
        Assert.Null(CommandReaders.Find(""));
    }
}
