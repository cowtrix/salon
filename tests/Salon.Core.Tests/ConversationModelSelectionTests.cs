using System.Text.Json;

namespace Salon.Core.Tests;

public class ConversationModelSelectionTests
{
    /// <summary>The heaviest model is listed neither first nor last, and others are named as the roles are.</summary>
    private static SalonConfig Config(string roleModels = "{}") => SalonJson.ParseConfig($$"""
        {
          "provider": "claude-code",
          "models": {
            "desk": { "id": "m-light", "weight": 0.05 },
            "big": { "id": "m-heavy", "weight": 4 },
            "strong": { "id": "m-mid", "weight": 1 }
          },
          "providers": { "other": { "models": { "huge": { "id": "m-other", "weight": 9 } } } },
          "roleModels": {{roleModels}}
        }
        """);

    [Theory]
    [InlineData("desk")]
    [InlineData("owner")]
    [InlineData("specialist")]
    public void A_lasting_agent_runs_on_the_model_set_for_its_role_and_otherwise_on_the_default_providers_heaviest(string role)
    {
        Assert.Equal(new AgentModel("m-mid", ByDefault: false), ModelSelection.ConversationModel(Config($$"""{ "{{role}}": "strong" }"""), role));
        Assert.Equal(new AgentModel("m-heavy", ByDefault: true), ModelSelection.ConversationModel(Config(), role));
    }

    [Fact]
    public void An_unknown_role_is_refused()
    {
        var refused = Assert.Throws<JsonException>(() => Config("""{ "specialists": "strong" }"""));

        Assert.Contains("'specialists'", refused.Message);
    }

    [Theory]
    [InlineData("desk")]
    [InlineData("owner")]
    [InlineData("specialist")]
    public void A_lasting_agent_runs_on_the_provider_of_the_model_set_for_its_role_and_otherwise_on_the_default_one(string role)
    {
        var config = Config($$"""{ "{{role}}": "other/huge" }""");

        Assert.Equal("other", ModelSelection.ConversationProvider(config, role));
        Assert.Equal("m-other", ModelSelection.ConversationModel(config, role)?.Id);
        Assert.Equal("claude-code", ModelSelection.ConversationProvider(Config(), role));
        Assert.Equal("claude-code", ModelSelection.ConversationProvider(Config($$"""{ "{{role}}": "strong" }"""), role));
    }

    [Fact]
    public void A_repository_that_names_no_provider_is_refused_a_model_for_a_lasting_agent()
    {
        var refused = Assert.Throws<JsonException>(() => SalonJson.ParseConfig("""
            {
              "models": { "strong": { "id": "m-mid", "weight": 1 } },
              "providers": { "other": { "models": { "huge": { "id": "m-other", "weight": 9 } } } },
              "roleModels": { "desk": "other/huge" }
            }
            """));

        Assert.Contains("'desk'", refused.Message);
    }
}
