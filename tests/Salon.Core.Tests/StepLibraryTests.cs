using System.Text.Json;
using Salon.Core;

namespace Salon.Core.Tests;

public class StepLibraryTests
{
    private const string Assembled = """
        {
          "id": "w",
          "steps": [
            { "id": "do", "step": "implement", "model": "strong", "territories": ["code"] },
            { "id": "check", "step": "check" },
            { "id": "look", "step": "review", "model": "verifier", "verifies": ["do"] },
            { "id": "approve", "step": "approve" }
          ]
        }
        """;

    [Fact]
    public void Every_step_of_the_library_has_a_name_of_its_own_and_only_agents_have_a_role()
    {
        Assert.Equal(StepLibrary.Steps.Count, StepLibrary.Steps.Select(s => s.Name).Distinct().Count());
        Assert.All(StepLibrary.Steps, s => Assert.True(Validator.IsValidId(s.Name)));
        Assert.All(StepLibrary.Steps, s => Assert.Equal(s.Kind is StepKind.Author or StepKind.Verify, s.Role.Length > 0));
        Assert.All(StepLibrary.Steps, s => Assert.NotEqual("", s.What));
        Assert.Null(StepLibrary.Find("Implement"));
    }

    [Fact]
    public void A_step_that_names_the_library_takes_its_kind_and_role_and_keeps_its_own_id()
    {
        var workflow = SalonJson.ParseAssembled(Assembled);

        Assert.Equal((string[])["do", "check", "look", "approve"], workflow.Steps.Select(s => s.Id));
        Assert.Equal((string?[])["implement", "check", "review", "approve"], workflow.Steps.Select(s => s.Library));
        Assert.Equal([StepKind.Author, StepKind.Check, StepKind.Verify, StepKind.HumanGate], workflow.Steps.Select(s => s.Kind));
        Assert.Equal(StepLibrary.Find("implement")!.Role, workflow.Steps[0].Role);
        Assert.Equal(StepLibrary.Find("review")!.Role, workflow.Steps[2].Role);
        Assert.Equal(SalonJson.Serialize(workflow), SalonJson.Serialize(SalonJson.ParseWorkflow(Assembled)));
    }

    [Theory]
    [InlineData(""" "step": "implement", "role": "Do as you like." """, "may not give a kind or a role")]
    [InlineData(""" "step": "implement", "kind": "Author" """, "may not give a kind or a role")]
    [InlineData(""" "kind": "Author", "role": "Do as you like." """, "must name a step of the library")]
    [InlineData(""" "step": "Implement" """, "'Implement', which is not a step of the library")]
    [InlineData(""" "step": 3 """, "must name a step of the library")]
    [InlineData(""" "step": "implement", "writeScope": ["src/**"] """, "may not give a write scope as patterns")]
    [InlineData(""" "step": "implement", "writeScope": [] """, "may not give a write scope as patterns")]
    [InlineData(""" "step": "check", "checks": ["build"] """, "may not choose its checks")]
    public void An_assembled_workflow_may_only_name_steps_and_never_define_one(string step, string reason)
    {
        var json = $$"""{ "id": "w", "steps": [ { "id": "do", {{step}}, "model": "strong" }, { "id": "approve", "step": "approve" } ] }""";

        var e = Assert.Throws<JsonException>(() => SalonJson.ParseAssembled(json));

        Assert.Contains("Step 'do'", e.Message);
        Assert.Contains(reason, e.Message);
    }

    [Fact]
    public void A_refusal_lists_the_steps_there_are()
    {
        var e = Assert.Throws<JsonException>(() => SalonJson.ParseAssembled("""{ "id": "w", "steps": [ { "id": "do", "step": "nope" } ] }"""));

        Assert.EndsWith("The steps are: implement, implement-contained, write, check, review, review-docs, confirm, approve.", e.Message);
    }

    [Fact]
    public void A_workflow_written_out_and_read_again_is_the_same_and_keeps_what_it_was_taken_from()
    {
        var written = SalonJson.Serialize(SalonJson.ParseAssembled(Assembled));

        Assert.Contains(""""step": "implement"""", written);
        Assert.Equal(written, SalonJson.Serialize(SalonJson.ParseWorkflow(written)));
    }

    [Fact]
    public void A_record_keeps_the_kind_and_role_it_holds_whatever_the_library_says_now()
    {
        var workflow = SalonJson.ParseWorkflow("""
            {
              "id": "w",
              "steps": [
                { "id": "a", "step": "implement", "kind": "Author", "role": "An older wording.", "model": "strong" },
                { "id": "b", "step": "no-longer-a-step", "kind": "Verify", "role": "Gone.", "model": "verifier" },
                { "id": "c", "kind": "HumanGate" }
              ]
            }
            """);

        Assert.Equal((string[])["An older wording.", "Gone.", ""], workflow.Steps.Select(s => s.Role));
        Assert.Equal((string?[])["implement", "no-longer-a-step", null], workflow.Steps.Select(s => s.Library));
    }

    [Fact]
    public void A_workflow_file_may_name_the_library_and_one_that_names_a_step_there_is_not_is_refused()
    {
        Assert.Equal(StepKind.Verify, SalonJson.ParseWorkflow("""{ "id": "w", "steps": [ { "id": "r", "step": "review", "model": "verifier" } ] }""").Steps[0].Kind);
        Assert.Contains("not a step of the library",
            Assert.Throws<JsonException>(() => SalonJson.ParseWorkflow("""{ "id": "w", "steps": [ { "id": "r", "step": "nope", "model": "verifier" } ] }""")).Message);
    }

    [Theory]
    [InlineData("Lead writer")]
    [InlineData("Lead\\twriter")]
    public void A_title_of_more_than_one_word_is_refused_and_the_step_is_named(string title)
    {
        var workflow = SalonJson.ParseWorkflow($$"""{ "id": "w", "steps": [ { "id": "r", "step": "review", "title": "{{title}}", "model": "verifier" } ] }""");

        Assert.Contains(TestProviders.Validate(workflow), v => v.StepId == "r" && v.Message.Contains("Step 'r' has the title"));
    }

    [Fact]
    public void A_title_given_as_null_is_no_title_and_is_not_refused()
    {
        var workflow = SalonJson.ParseWorkflow("""{ "id": "w", "steps": [ { "id": "a", "step": "implement", "title": null, "model": "strong" }, { "id": "approve", "step": "approve" } ] }""");

        Assert.Null(workflow.Steps[0].Title);
        Assert.DoesNotContain(TestProviders.Validate(workflow), v => v.Code == Validator.Structure);
    }

    [Fact]
    public void A_workflow_that_names_no_library_step_reads_as_it_always_did()
    {
        var json = """{ "id": "w", "steps": [ { "id": "a", "kind": "Author", "role": "Mine.", "model": "strong" } ] }""";

        var step = SalonJson.ParseWorkflow(json).Steps[0];

        Assert.Equal(("Mine.", null), (step.Role, step.Library));
        Assert.DoesNotContain("\"step\"", SalonJson.Serialize(SalonJson.ParseWorkflow(json)));
    }
}
