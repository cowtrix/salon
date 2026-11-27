using System.Text.Json;
using Salon.Core;

namespace Salon.Core.Tests;

public class WeightsConfigTests
{
    [Fact]
    public void A_model_may_be_a_string_or_an_object_with_an_id_and_a_weight()
    {
        var config = SalonJson.ParseConfig("""
            { "models": { "cheap": "model-a", "strong": { "id": "model-b", "weight": 5 }, "verifier": { "id": "model-c" } } }
            """);

        Assert.Equal(new Dictionary<string, string> { ["cheap"] = "model-a", ["strong"] = "model-b", ["verifier"] = "model-c" }, config.Models);
        Assert.Equal(new Dictionary<string, double> { ["strong"] = 5 }, config.Weights);
    }

    [Fact]
    public void A_model_with_no_weight_counts_for_one()
    {
        var config = SalonJson.ParseConfig("""{ "models": { "cheap": "model-a", "strong": { "id": "model-b" } } }""");

        Assert.Equal(1, config.WeightOf("model-a"));
        Assert.Equal(1, config.WeightOf("model-b"));
        Assert.Equal(1, config.WeightOf("not-a-model"));
    }

    [Fact]
    public void A_fractional_weight_is_kept()
    {
        var config = SalonJson.ParseConfig("""{ "models": { "cheap": { "id": "model-a", "weight": 0.25 } } }""");

        Assert.Equal(0.25, config.WeightOf("model-a"));
    }

    [Fact]
    public void A_model_named_by_several_levels_weighs_the_heaviest_of_them()
    {
        var config = SalonJson.ParseConfig("""
            { "models": { "cheap": { "id": "m", "weight": 2 }, "strong": { "id": "m", "weight": 7 }, "verifier": "m" } }
            """);

        Assert.Equal(7, config.WeightOf("m"));
    }

    [Theory]
    [InlineData("""{ "id": "m", "weight": 0 }""")]
    [InlineData("""{ "id": "m", "weight": -1 }""")]
    [InlineData("""{ "id": "m", "weight": "3" }""")]
    [InlineData("""{ "id": "m", "weight": true }""")]
    [InlineData("""{ "id": "m", "weight": {} }""")]
    [InlineData("""{ "weight": 2 }""")]
    [InlineData("""{ "id": 4, "weight": 2 }""")]
    [InlineData("""{ "id": null }""")]
    [InlineData("""{ "id": "m", "weight": 2, "cost": 1 }""")]
    [InlineData("""{ "id": "m", "extra": 1 }""")]
    [InlineData("{}")]
    public void A_model_object_that_is_not_an_id_and_a_positive_number_weight_is_refused(string model)
    {
        var json = $$"""{ "models": { "cheap": {{model}} } }""";

        Assert.Throws<JsonException>(() => SalonJson.ParseConfig(json));
    }

    [Fact]
    public void Weights_survive_serializing_and_parsing_in_the_object_form()
    {
        var config = new SalonConfig
        {
            Models = new Dictionary<string, string> { ["cheap"] = "model-a", ["strong"] = "model-b" },
            Weights = new Dictionary<string, double> { ["strong"] = 4.5 },
        };

        var json = SalonJson.Serialize(config);
        var back = SalonJson.ParseConfig(json);

        Assert.Contains("\"weight\"", json);
        Assert.Equal(config.Models, back.Models);
        Assert.Equal(config.Weights, back.Weights);
        Assert.Equal(4.5, back.WeightOf("model-b"));
        Assert.Equal(1, back.WeightOf("model-a"));
    }

    [Fact]
    public void A_configuration_with_no_weights_is_written_with_plain_model_strings()
    {
        var json = SalonJson.Serialize(new SalonConfig { Models = new Dictionary<string, string> { ["cheap"] = "model-a" } });

        Assert.DoesNotContain("weight", json);
        Assert.Equal("model-a", JsonDocument.Parse(json).RootElement.GetProperty("models").GetProperty("cheap").GetString());
    }

    [Fact]
    public void A_limit_has_tokens_and_hours_and_hours_default_to_eight()
    {
        var config = SalonJson.ParseConfig("""{ "limit": { "tokens": 1000 } }""");

        Assert.Equal((1000L, 8), (config.Limit!.Tokens, config.Limit.Hours));
        Assert.Equal(5, SalonJson.ParseConfig("""{ "limit": { "tokens": 1, "hours": 5 } }""").Limit!.Hours);
    }

    [Fact]
    public void No_limit_is_null()
    {
        Assert.Null(SalonJson.ParseConfig("{}").Limit);
        Assert.Null(SalonJson.ParseConfig("""{ "limit": null }""").Limit);
    }

    [Theory]
    [InlineData("""{ "tokens": 0 }""")]
    [InlineData("""{ "tokens": -5 }""")]
    [InlineData("""{ "hours": 8 }""")]
    [InlineData("""{ "tokens": 10, "hours": 0 }""")]
    [InlineData("""{ "tokens": 10, "hours": 25 }""")]
    [InlineData("""{ "tokens": 10, "hours": -1 }""")]
    public void A_limit_with_no_tokens_or_hours_outside_one_to_twenty_four_is_refused(string limit)
    {
        Assert.Throws<JsonException>(() => SalonJson.ParseConfig($$"""{ "limit": {{limit}} }"""));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(24)]
    public void The_ends_of_the_allowed_hours_are_accepted(int hours)
    {
        Assert.Equal(hours, SalonJson.ParseConfig($$"""{ "limit": { "tokens": 10, "hours": {{hours}} } }""").Limit!.Hours);
    }

    [Fact]
    public void A_limit_survives_serializing_and_parsing()
    {
        var config = new SalonConfig { Limit = new LimitConfig { Tokens = 123_456, Hours = 6 } };

        var back = SalonJson.ParseConfig(SalonJson.Serialize(config));

        Assert.Equal(config.Limit, back.Limit);
    }
}
