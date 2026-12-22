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
    public void A_configuration_that_names_no_provider_loads_and_its_models_serve_no_one()
    {
        var config = SalonJson.ParseConfig("""{ "models": { "cheap": "a" }, "checks": { "build": "b" } }""");

        Assert.Null(config.Provider);
        Assert.Empty(config.ProviderOptions);
        Assert.Empty(config.SelectedModels);
        Assert.Null(ModelSelection.ConversationModel(config, "desk"));
    }

    [Fact]
    public void The_refusal_for_no_provider_says_what_to_add_and_lists_the_registered_names()
    {
        var refusal = SalonJson.ParseConfig("{}", TestProviders.Registered).NoProvider();

        Assert.Contains("\"provider\"", refusal);
        Assert.Contains("claude-code, codex, fake", refusal);
        Assert.Null(SalonJson.ParseConfig("""{ "provider": "fake" }""", TestProviders.Registered).NoProvider());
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
    [InlineData("  ")]
    public void A_blank_provider_is_refused(string provider)
    {
        Assert.Throws<JsonException>(() => SalonJson.ParseConfig(With(provider)));
    }
}
