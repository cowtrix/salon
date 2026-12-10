using System.Text.Json;

namespace Salon.Core.Tests;

public class ProviderConfigTests
{
    private static string With(string provider, params (string Name, string Value)[] options) =>
        SalonJson.Serialize(new SalonConfig
        {
            Models = new Dictionary<string, string> { ["cheap"] = "a" },
            Checks = new Dictionary<string, string> { ["build"] = "b" },
            Provider = provider,
            ProviderOptions = options.ToDictionary(o => o.Name, o => o.Value),
        });

    [Fact]
    public void A_configuration_that_names_no_provider_uses_claude_code_with_no_options()
    {
        var config = SalonJson.ParseConfig("""{ "models": { "cheap": "a" }, "checks": { "build": "b" } }""");

        // A salon.json that names no provider relies on this one running its tasks.
        Assert.Equal("claude-code", config.Provider);
        Assert.Empty(config.ProviderOptions);
    }

    [Fact]
    public void A_provider_and_its_options_are_read()
    {
        var config = SalonJson.ParseConfig(With("fake", ("script", "C:\\scripts\\one.json"), ("claude-path", "claude")));

        Assert.Equal("fake", config.Provider);
        Assert.Equal("C:\\scripts\\one.json", config.ProviderOptions["script"]);
        Assert.Equal("claude", config.ProviderOptions["claude-path"]);
    }

    [Theory]
    [InlineData("provider")]
    [InlineData("budget")]
    [InlineData("description")]
    [InlineData("description-file")]
    [InlineData("task-id")]
    [InlineData("steps")]
    public void An_option_salon_sets_itself_is_refused(string name)
    {
        var refused = Assert.Throws<JsonException>(() => SalonJson.ParseConfig(With("fake", (name, "x"))));

        Assert.Equal($"providerOptions names '{name}', which salon sets itself.", refused.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("-x")]
    [InlineData("two words")]
    [InlineData("a=b")]
    public void An_option_name_that_is_not_letters_digits_and_hyphens_is_refused(string name)
    {
        Assert.Throws<JsonException>(() => SalonJson.ParseConfig(With("fake", (name, "x"))));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void A_blank_provider_is_refused(string provider)
    {
        Assert.Throws<JsonException>(() => SalonJson.ParseConfig(With(provider)));
    }
}
