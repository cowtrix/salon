using Salon.Core;

namespace Salon.Core.Tests;

/// <summary>A gate may say who it goes to: the user, or the Desk. The last gate of a workflow is always the user's.</summary>
public class GateGoesToTests
{
    private static string Json(string? first, string? last = null) => $$"""
        {
          "id": "w",
          "steps": [
            { "id": "implement", "kind": "Author", "model": "strong", "writeScope": ["src/**"] },
            { "id": "check", "kind": "Check", "checks": ["build"] },
            { "id": "review", "kind": "Verify", "model": "verifier", "verifies": ["implement"] },
            { "id": "look", "kind": "HumanGate"{{(first is null ? "" : $", \"goesTo\": \"{first}\"")}} },
            { "id": "approve", "kind": "HumanGate"{{(last is null ? "" : $", \"goesTo\": \"{last}\"")}} }
          ]
        }
        """;

    [Fact]
    public void A_gate_that_names_nobody_goes_to_the_user_and_is_written_back_without_the_field()
    {
        var workflow = SalonJson.ParseWorkflow(Json(null));

        Assert.Null(workflow.FindStep("look")!.GoesTo);
        Assert.False(workflow.FindStep("look")!.GoesToDesk);
        Assert.Empty(TestProviders.Validate(workflow));
        Assert.DoesNotContain("goesTo", SalonJson.Serialize(workflow));
    }

    [Theory]
    [InlineData("desk")]
    [InlineData("user")]
    public void Who_a_gate_goes_to_is_read_and_written_back_as_given(string who)
    {
        var workflow = SalonJson.ParseWorkflow(Json(who));

        Assert.Equal(who, workflow.FindStep("look")!.GoesTo);
        Assert.Equal(who == "desk", workflow.FindStep("look")!.GoesToDesk);
        Assert.Empty(TestProviders.Validate(workflow));
        var again = SalonJson.ParseWorkflow(SalonJson.Serialize(workflow));
        Assert.Equal(who, again.FindStep("look")!.GoesTo);
        Assert.Null(again.FindStep("approve")!.GoesTo);
    }

    [Fact]
    public void A_value_that_is_neither_the_user_nor_the_desk_is_refused()
    {
        var violations = TestProviders.Validate(SalonJson.ParseWorkflow(Json("robot")));

        var violation = Assert.Single(violations);
        Assert.Equal(Validator.Structure, violation.Code);
        Assert.Equal("look", violation.StepId);
        Assert.Contains("'robot'", violation.Message);
    }

    [Fact]
    public void The_last_gate_going_to_the_desk_is_refused_and_the_error_says_it_is_the_users()
    {
        var violation = Assert.Single(TestProviders.Validate(SalonJson.ParseWorkflow(Json(null, "desk"))));

        Assert.Equal(Validator.LastGateNotTheUsers, violation.Code);
        Assert.Equal("approve", violation.StepId);
        Assert.Contains("last gate of every workflow is the user's", violation.Message);
    }

    [Fact]
    public void Only_a_gate_may_name_who_it_goes_to()
    {
        var json = Json(null).Replace("\"kind\": \"Check\"", "\"kind\": \"Check\", \"goesTo\": \"desk\"");

        var violation = Assert.Single(TestProviders.Validate(SalonJson.ParseWorkflow(json)));

        Assert.Equal(Validator.Structure, violation.Code);
        Assert.Equal("check", violation.StepId);
    }
}
