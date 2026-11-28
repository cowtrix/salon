using System.Text.Json;
using Salon.Core;

namespace Salon.Core.Tests;

public class ClaimsConfigTests
{
    private static string Check(string claims) =>
        $$"""{ "checks": { "test": { "run": "dotnet test", "claims": {{claims}} } } }""";

    private static string Tool(string claims) =>
        $$"""{ "tools": { "build": { "command": "b", "claims": {{claims}} } } }""";

    [Fact]
    public void A_check_may_claim_memory_and_processors()
    {
        var config = SalonJson.ParseConfig("""
            { "checks": { "test": { "run": "dotnet test", "reads": "dotnet-test", "claims": { "memoryMb": 4096, "cpus": 4 } }, "lint": "lint" } }
            """);

        Assert.Equal(new Dictionary<string, int> { ["memoryMb"] = 4096, ["cpus"] = 4 }, config.CheckClaims["test"]);
        Assert.Equal("dotnet-test", config.CheckReaders["test"]);
        Assert.False(config.CheckClaims.ContainsKey("lint"));
        Assert.Equal("dotnet test", config.Checks["test"]);
    }

    [Fact]
    public void An_empty_map_and_zero_are_allowed()
    {
        Assert.Empty(SalonJson.ParseConfig(Check("{}")).CheckClaims["test"]);
        Assert.Equal(0, SalonJson.ParseConfig(Check("""{ "cpus": 0 }""")).CheckClaims["test"]["cpus"]);
    }

    [Fact]
    public void A_plain_string_claims_nothing()
    {
        var config = SalonJson.ParseConfig("""{ "checks": { "test": "dotnet test" } }""");

        Assert.Empty(config.CheckClaims);
    }

    [Theory]
    [InlineData("""{ "disk": 5 }""", "disk")]
    [InlineData("""{ "cpus": -1 }""", "cpus")]
    [InlineData("""{ "cpus": 1.5 }""", "cpus")]
    [InlineData("""{ "memoryMb": "4096" }""", "memoryMb")]
    [InlineData("""{ "memoryMb": null }""", "memoryMb")]
    [InlineData("""{ "memoryMb": true }""", "memoryMb")]
    [InlineData("""{ "memoryMb": 99999999999 }""", "memoryMb")]
    [InlineData("""[1]""", "claims")]
    [InlineData("""5""", "claims")]
    public void A_check_claim_that_is_wrong_is_refused_naming_the_check_and_the_key(string claims, string key)
    {
        var error = Assert.Throws<JsonException>(() => SalonJson.ParseConfig(Check(claims)));

        Assert.Contains("'test'", error.Message);
        Assert.Contains(key, error.Message);
    }

    [Fact]
    public void A_check_object_still_refuses_other_keys()
    {
        Assert.Throws<JsonException>(() =>
            SalonJson.ParseConfig("""{ "checks": { "test": { "run": "x", "claim": {} } } }"""));
    }

    [Theory]
    [InlineData("""{ "disk": 5 }""", "disk")]
    [InlineData("""{ "cpus": -1 }""", "cpus")]
    [InlineData("""{ "cpus": 1.5 }""", "cpus")]
    [InlineData("""{ "memoryMb": "4096" }""", "memoryMb")]
    [InlineData("""3""", "claims")]
    public void A_tool_claim_that_is_wrong_is_refused_naming_the_tool_and_the_key(string claims, string key)
    {
        var error = Assert.Throws<JsonException>(() => SalonJson.ParseConfig(Tool(claims)));

        Assert.Contains("tools.build", error.Message);
        Assert.Contains(key, error.Message);
    }

    [Fact]
    public void A_tool_reads_its_claims()
    {
        var config = SalonJson.ParseConfig(Tool("""{ "memoryMb": 2048 }"""));

        Assert.Equal(new Dictionary<string, int> { ["memoryMb"] = 2048 }, config.Tools.Build.Claims);
        Assert.Null(config.Tools.Test.Claims);
    }

    [Fact]
    public void A_tool_with_claims_uses_them_over_the_checks()
    {
        var config = SalonJson.ParseConfig("""
            { "checks": { "build": { "run": "cb", "claims": { "cpus": 2 } } },
              "tools": { "build": { "claims": { "cpus": 8 } } } }
            """);

        Assert.Equal(new Dictionary<string, int> { ["cpus"] = 8 }, ToolCommands.Claims(config, "build"));
    }

    [Fact]
    public void A_tool_without_claims_uses_those_of_the_check_of_its_name()
    {
        var config = SalonJson.ParseConfig("""
            { "checks": { "test": { "run": "ct", "claims": { "memoryMb": 512 } } } }
            """);

        Assert.Equal(new Dictionary<string, int> { ["memoryMb"] = 512 }, ToolCommands.Claims(config, "test"));
        Assert.Equal("ct", ToolCommands.Plan(config, "test", [], windowsShell: false).CommandLine);
    }

    [Fact]
    public void A_tool_with_no_claims_anywhere_claims_nothing()
    {
        var config = SalonJson.ParseConfig("""{ "checks": { "build": "cb" } }""");

        Assert.Empty(ToolCommands.Claims(config, "build"));
        Assert.Empty(ToolCommands.Claims(config, "test"));
        Assert.Empty(ToolCommands.Claims(config, "report"));
    }

    [Fact]
    public void Claims_are_kept_when_the_configuration_is_written_back()
    {
        var config = SalonJson.ParseConfig("""
            { "checks": { "build": "cb", "lint": { "run": "l" }, "test": { "run": "ct", "reads": "dotnet-test", "claims": { "memoryMb": 4096, "cpus": 4 } }, "none": { "run": "n", "claims": {} } },
              "tools": { "build": { "claims": { "cpus": 2 } } } }
            """);

        var text = SalonJson.Serialize(config);
        var written = JsonDocument.Parse(text).RootElement.GetProperty("checks");

        Assert.Equal(JsonValueKind.String, written.GetProperty("build").ValueKind);
        Assert.False(written.GetProperty("lint").TryGetProperty("claims", out _));
        Assert.Equal(4096, written.GetProperty("test").GetProperty("claims").GetProperty("memoryMb").GetInt32());
        Assert.Equal("dotnet-test", written.GetProperty("test").GetProperty("reads").GetString());
        Assert.Equal(JsonValueKind.Object, written.GetProperty("none").GetProperty("claims").ValueKind);

        var again = SalonJson.ParseConfig(text);
        Assert.Equal(config.CheckClaims.Keys.Order(), again.CheckClaims.Keys.Order());
        Assert.Equal(config.CheckClaims["test"], again.CheckClaims["test"]);
        Assert.Empty(again.CheckClaims["none"]);
        Assert.Equal(config.Tools.Build.Claims, again.Tools.Build.Claims);
        Assert.Equal(text, SalonJson.Serialize(again));
    }

    [Fact]
    public void A_config_with_no_claims_is_written_as_it_was_before_claims_existed()
    {
        var config = SalonJson.ParseConfig("""
            { "checks": { "build": "cb", "test": { "run": "ct", "reads": "dotnet-test" } }, "tools": { "build": { "command": "b" } } }
            """);

        var text = SalonJson.Serialize(config);

        Assert.DoesNotContain("claims", text);
        Assert.Equal(text, SalonJson.Serialize(SalonJson.ParseConfig(text)));

        var plain = new SalonConfig();
        Assert.Equal(JsonSerializer.Serialize(plain, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
            NewLine = "\n",
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
        }), SalonJson.Serialize(plain));
    }
}
