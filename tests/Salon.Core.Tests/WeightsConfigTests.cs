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
    public void Spending_across_providers_counts_each_models_tokens_at_its_own_rate()
    {
        var config = SalonJson.ParseConfig("""
            {
              "providers": {
                "first": { "models": { "strong": { "id": "a", "weight": 0.05 } } },
                "second": { "models": { "strong": { "id": "b", "weight": 4 } } }
              }
            }
            """);

        Assert.Equal(45, Spending.Weighted(new Dictionary<string, long> { ["a"] = 100, ["b"] = 10 }, config));
    }

    [Theory]
    [InlineData("""null""")]
    [InlineData("""{ "other": { "models": {} } }""")]
    [InlineData("""{ "other": { "models": { "strong": " " } } }""")]
    [InlineData("""{ "other": { "models": { "strong": { "id": "m", "weight": -1 } } } }""")]
    public void A_bad_provider_map_is_refused_even_when_it_is_not_the_default(string providers)
    {
        Assert.Throws<JsonException>(() => SalonJson.ParseConfig($$"""{ "providers": {{providers}} }"""));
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
    [InlineData("""{ "id": "m", "weight": "3" }""")]
    [InlineData("""{ "id": "m", "weight": {} }""")]
    [InlineData("""{ "weight": 2 }""")]
    [InlineData("""{ "id": 4, "weight": 2 }""")]
    [InlineData("""{ "id": "m", "weight": 2, "cost": 1 }""")]
    public void A_model_object_that_is_not_an_id_and_a_positive_number_weight_is_refused(string model)
    {
        var json = $$"""{ "models": { "cheap": {{model}} } }""";

        Assert.Throws<JsonException>(() => SalonJson.ParseConfig(json));
    }

    [Fact]
    public void A_limit_has_tokens_and_hours_and_hours_default_to_eight()
    {
        var config = SalonJson.ParseConfig("""{ "limit": { "tokens": 1000 } }""");

        // A limit written with tokens alone relies on this period.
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
    [InlineData("""{ "hours": 8 }""")]
    [InlineData("""{ "tokens": 10, "hours": 0 }""")]
    [InlineData("""{ "tokens": 10, "hours": 25 }""")]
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
}
