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

    [Theory]
    [InlineData("specialist", "other/huge")]
    [InlineData("specialists", "strong")]
    public void A_specialists_model_is_of_the_default_provider_and_an_unknown_role_is_refused(string role, string model)
    {
        var refused = Assert.Throws<JsonException>(() => Config($$"""{ "{{role}}": "{{model}}" }"""));

        Assert.Contains($"'{role}'", refused.Message);
    }
}
