using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

/// <summary>The effort of a model entry and of a task's stepModels, as salon.json is read and written and as a launch binds it.</summary>
public class ModelEffortTests
{
    private static SalonConfig Config(string deep = """{ "id": "m-deep", "weight": 2, "effort": "low" }""") => SalonJson.ParseConfig($$"""
        {
          "provider": "fake",
          "models": { "deep": {{deep}}, "plain": "m-plain" }
        }
        """);

    private static Workflow Chosen(string value) =>
        Templates.Load("direct") with { StepModels = new Dictionary<string, string> { ["implement"] = value } };

    private static ModelChoice? Implement(Workflow chosen, SalonConfig config, out string? refusal) =>
        ModelSelection.Bind(chosen, config, out refusal).FindStep("implement")!.Assignment;

    [Fact]
    public void A_choice_for_the_task_gives_an_effort_that_beats_the_entrys()
    {
        var config = Config();

        Assert.Equal("high", Implement(Chosen("deep:high"), config, out var refusal)!.Effort);
        Assert.Null(refusal);
        Assert.Equal("low", Implement(Chosen("deep"), config, out _)!.Effort);
        Assert.Equal("high", Implement(Chosen("plain:high"), config, out _)!.Effort);
        Assert.Null(Implement(Chosen("plain"), config, out _)!.Effort);
    }

    [Fact]
    public void A_role_takes_the_effort_of_the_entry_it_names()
    {
        var config = SalonJson.ParseConfig("""
            {
              "provider": "fake",
              "models": { "deep": { "id": "m-deep", "effort": "xhigh" } },
              "roleModels": { "desk": "deep" }
            }
            """);

        Assert.Equal(new AgentModel("m-deep", ByDefault: false, "xhigh"), ModelSelection.ConversationModel(config, "desk"));
    }

    [Fact]
    public void An_entrys_effort_is_kept_when_salon_json_is_written_back_with_or_without_a_weight()
    {
        var config = SalonJson.ParseConfig("""
            {
              "provider": "fake",
              "models": { "deep": { "id": "m-deep", "weight": 2, "effort": "low" }, "only": { "id": "m-only", "effort": "max" }, "plain": "m-plain" },
              "providers": { "other": { "models": { "big": { "id": "m-big", "effort": "high" } } } }
            }
            """);

        var again = SalonJson.ParseConfig(SalonJson.Serialize(config));

        Assert.Equal(new Dictionary<string, string> { ["deep"] = "low", ["only"] = "max" }, again.Efforts);
        Assert.Equal(new Dictionary<string, double> { ["deep"] = 2 }, again.Weights);
        Assert.Equal("high", again.Providers["other"].Efforts["big"]);
        Assert.Equal("m-only", again.Models["only"]);
    }

    [Fact]
    public void An_effort_outside_the_list_is_refused_in_an_entry_and_in_a_choice()
    {
        Assert.ThrowsAny<Exception>(() => Config("""{ "id": "m-deep", "effort": "extreme" }"""));
        Assert.ThrowsAny<Exception>(() => Config("""{ "id": "m-deep", "effort": 3 }"""));

        Implement(Chosen("deep:extreme"), Config(), out var refusal);

        Assert.Contains("extreme", refusal);
    }

    [Fact]
    public void An_entrys_effort_changes_no_weight()
    {
        var plain = SalonJson.ParseConfig("""{ "models": { "a": { "id": "m", "weight": 3 }, "b": "m" } }""");
        var withEffort = SalonJson.ParseConfig("""{ "models": { "a": { "id": "m", "weight": 3 }, "b": { "id": "m", "effort": "max" } } }""");

        Assert.Equal(plain.WeightOf("m"), withEffort.WeightOf("m"));
        Assert.Equal(1, SalonJson.ParseConfig("""{ "models": { "b": { "id": "n", "effort": "max" } } }""").WeightOf("n"));
    }

    [Theory]
    [InlineData("""{ "models": { "a:b": "m" } }""")]
    [InlineData("""{ "providers": { "p": { "models": { "a:b": "m" } } } }""")]
    public void A_model_name_with_a_colon_is_refused(string json) =>
        Assert.ThrowsAny<Exception>(() => SalonJson.ParseConfig(json));

    [Fact]
    public void A_changed_effort_at_launch_needs_a_new_proposal()
    {
        var shown = ModelSelection.Bind(Chosen("deep"), Config(), out _);

        ModelSelection.Bind(shown, Config("""{ "id": "m-deep", "weight": 2, "effort": "high" }"""), out var refusal);

        Assert.Contains("effort", refusal);
    }
}
