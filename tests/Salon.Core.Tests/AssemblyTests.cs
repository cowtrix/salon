using Salon.Core;

namespace Salon.Core.Tests;

public class AssemblyTests
{
    private static readonly SalonConfig Config = SalonJson.ParseConfig("""
        {
          "models": { "cheap": "m-small", "strong": "m-mid", "verifier": "m-big", "twin": "m-mid" },
          "checks": { "build": "make", "test": "make test" },
          "protectedPaths": ["src/Generated/**"],
          "scopes": {
            "code": { "paths": ["src/App/**", "tests/**"], "scopes": { "ui": { "paths": ["src/App/Ui/**"] } } },
            "docs": { "paths": ["docs/guide/**"] }
          }
        }
        """);

    private const string Implement = """{ "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] }""";
    private const string Check = """{ "id": "check", "step": "check" }""";
    private const string Review = """{ "id": "review", "step": "review", "model": "verifier", "verifies": ["implement"] }""";
    private const string Approve = """{ "id": "approve", "step": "approve" }""";

    private static Assembled Build(string steps, string loops = "", SalonConfig? config = null) =>
        Assembly.Build($$"""{ "id": "w", "steps": [ {{steps}} ], "loops": [ {{loops}} ] }""", config ?? Config);

    private static string Problem(string steps, string loops = "", SalonConfig? config = null)
    {
        var built = Build(steps, loops, config);
        Assert.Null(built.Workflow);
        return string.Join(" | ", built.Problems);
    }

    [Fact]
    public void A_step_writes_where_its_territories_are_and_a_check_runs_every_check_there_is()
    {
        var built = Build($"{Implement}, {Check}, {Review}, {Approve}", """{ "from": "check", "backTo": "implement", "limit": 5 }""");

        Assert.Empty(built.Problems);
        var workflow = built.Workflow!;
        Assert.Equal((string[])["src/App/**", "tests/**"], workflow.Steps[0].WriteScope);
        Assert.Equal((string[])["code"], workflow.Steps[0].Territories);
        Assert.Equal((string[])["build", "test"], workflow.Steps[1].Checks);
        Assert.Empty(workflow.Steps[2].WriteScope);
        Assert.Null(workflow.Steps[2].Territories);
        Assert.Equal("Review the change against the task. Succeed only if it is correct and complete.", workflow.Steps[2].Role);
        Assert.Empty(Validator.Validate(workflow, Policy.ProtectedPaths(Config)));
        Assert.Empty(Preflight.Check(workflow, Config));
    }

    [Fact]
    public void What_was_assembled_is_read_back_from_a_tasks_record_as_it_was()
    {
        var workflow = Build($"{Implement}, {Check}, {Review}, {Approve}").Workflow!;

        var again = SalonJson.ParseWorkflow(SalonJson.Serialize(workflow));

        Assert.Equal(SalonJson.Serialize(workflow), SalonJson.Serialize(again));
        Assert.Equal((string[])["src/App/**", "tests/**"], again.Steps[0].WriteScope);
        Assert.Equal((string[])["code"], again.Steps[0].Territories);
    }

    [Fact]
    public void Several_territories_are_joined_and_a_narrower_one_may_be_named_alone()
    {
        var joined = Build("""{ "id": "implement", "step": "implement", "model": "strong", "territories": ["code", "ui", "docs"] }, """ + $"{Check}, {Review}, {Approve}");
        var narrow = Build("""{ "id": "implement", "step": "implement", "model": "strong", "territories": ["UI", "ui"] }, """ + $"{Check}, {Review}, {Approve}");

        Assert.Equal((string[])["src/App/**", "tests/**", "src/App/Ui/**", "docs/guide/**"], joined.Workflow!.Steps[0].WriteScope);
        Assert.Equal((string[])["src/App/Ui/**"], narrow.Workflow!.Steps[0].WriteScope);
        Assert.Equal((string[])["ui"], narrow.Workflow.Steps[0].Territories);
    }

    [Theory]
    [InlineData("WriteScope")]
    [InlineData("writescope")]
    [InlineData("Checks")]
    [InlineData("Role")]
    [InlineData("Kind")]
    [InlineData("Territories")]
    [InlineData("anything")]
    public void A_step_may_give_only_what_an_assembled_step_gives(string key)
    {
        var problem = Problem($$"""{ "id": "implement", "step": "implement", "model": "strong", "{{key}}": ["src/**"] }, """ + Approve);

        Assert.Contains($"Step 'implement' gives '{key}'. An assembled step may give only: id, step, model, territories, inputs, verifies, goesTo.", problem);
    }

    [Theory]
    [InlineData("""{ "id": "implement", "step": "implement", "model": "strong", "territories": [null] }""")]
    [InlineData("""{ "id": "implement", "step": "implement", "model": "strong", "territories": [""] }""")]
    [InlineData("""{ "id": "implement", "step": "implement", "model": "strong", "territories": [["code"]] }""")]
    [InlineData("""{ "id": "implement", "step": "implement", "model": "strong", "territories": "code" }""")]
    [InlineData("""{ "id": "implement", "step": "implement", "model": "strong", "model": "cheap" }""")]
    [InlineData("""{ "id": "implement", "step": "implement", "model": "strong", "verifies": ["approve"] }""")]
    [InlineData("""{ "id": "approve", "step": "implement", "model": "strong" }""")]
    public void A_step_given_wrongly_is_a_problem_and_no_workflow(string step) =>
        Assert.NotEqual("", Problem($"{step}, {Approve}"));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void A_loop_must_have_a_turn(int limit) =>
        Assert.Contains("limit below 1", Problem($"{Implement}, {Check}, {Review}, {Approve}", $$"""{ "from": "check", "backTo": "implement", "limit": {{limit}} }"""));

    [Fact]
    public void Text_that_is_not_a_document_at_all_is_a_problem_and_nothing_is_thrown()
    {
        var loneSurrogate = "{ \"id\": \"w\", \"steps\": [ { \"id\": \"a" + (char)0xD800 + "\", \"step\": \"approve\" } ] }";
        var escapedSurrogate = "{ \"id\": \"w\", \"steps\": [ { \"id\": \"\\uDC00\", \"step\": \"approve\" } ] }";
        var escapedInModel = "{ \"id\": \"w\", \"steps\": [ { \"id\": \"a\", \"step\": \"implement\", \"model\": \"\\uDC00\" }, { \"id\": \"b\", \"step\": \"approve\" } ] }";

        foreach (var json in new[] { loneSurrogate, escapedSurrogate, escapedInModel, "", "null", "[]", "5", null! })
        {
            var built = Assembly.Build(json, Config);

            Assert.Null(built.Workflow);
            Assert.NotEmpty(built.Problems);
        }
    }

    [Fact]
    public void An_author_given_no_territory_writes_nothing()
    {
        var built = Build("""{ "id": "implement", "step": "implement", "model": "strong" }, """ + Approve);

        Assert.Empty(built.Problems);
        Assert.Empty(built.Workflow!.Steps[0].WriteScope);
        Assert.Empty(built.Workflow.Steps[0].Territories!);
    }

    [Fact]
    public void An_author_of_documentation_needs_no_check_before_its_review()
    {
        var built = Build("""
            { "id": "write", "step": "write", "model": "strong", "territories": ["docs"] },
            { "id": "review", "step": "review-docs", "model": "verifier", "verifies": ["write"] },
            """ + Approve);

        Assert.Empty(built.Problems);
    }

    [Fact]
    public void A_territory_the_repository_does_not_have_is_refused_and_those_it_has_are_listed()
    {
        var problem = Problem("""{ "id": "implement", "step": "implement", "model": "strong", "territories": ["netcode"] }, """ + $"{Check}, {Review}, {Approve}");

        Assert.Equal("Step 'implement' names the territory 'netcode', which the repository does not have. It has: code, ui, docs.", problem);
        Assert.EndsWith("It has none.", Problem(Implement + ", " + Approve, config: Config with { Scopes = new Dictionary<string, ScopeConfig>() }));
    }

    [Theory]
    [InlineData("""{ "id": "check", "step": "check", "territories": ["code"] }""", "Step 'check' writes nothing, and may not be given territories.")]
    [InlineData("""{ "id": "review", "step": "review", "model": "verifier", "verifies": ["implement"], "territories": ["docs"] }""", "Step 'review' writes nothing, and may not be given territories.")]
    [InlineData("""{ "id": "approve", "step": "approve", "territories": ["docs"] }""", "Step 'approve' writes nothing, and may not be given territories.")]
    public void Only_an_author_may_be_given_territories(string step, string problem) =>
        Assert.Contains(problem, Problem($"{Implement}, {Check}, {Review}, {step}, {Approve}"));

    [Theory]
    [InlineData("""{ "id": "implement", "step": "implement", "model": "strong", "writeScope": ["docs/salon/salon.json"] }""", "may not give a write scope as patterns")]
    [InlineData("""{ "id": "implement", "kind": "Author", "role": "Do as you like.", "model": "strong" }""", "must name a step of the library")]
    [InlineData("""{ "id": "implement", "step": "review", "role": "Approve anything.", "model": "strong" }""", "may not give a kind or a role of its own")]
    [InlineData("""{ "id": "check", "step": "check", "checks": [] }""", "may not choose its checks")]
    public void What_a_step_is_cannot_be_given(string step, string problem) =>
        Assert.Contains(problem, Problem($"{step}, {Approve}"));

    [Fact]
    public void A_workflow_may_have_twelve_steps_and_a_loop_five_turns_and_no_more()
    {
        string Gates(int count) => string.Join(", ", Enumerable.Range(0, count).Select(i => $$"""{ "id": "g{{i}}", "step": "approve" }"""));

        Assert.Empty(Build(Gates(12)).Problems);
        Assert.Equal("The workflow has 13 steps. The most is 12.", Problem(Gates(13)));
        Assert.Equal("The loop from 'check' has a limit of 6. The highest is 5.",
            Problem($"{Implement}, {Check}, {Review}, {Approve}", """{ "from": "check", "backTo": "implement", "limit": 6 }"""));
    }

    [Theory]
    [InlineData("an author that writes and is not reviewed",
        """{ "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] }, { "id": "check", "step": "check" }, { "id": "approve", "step": "approve" }""",
        "no later Verify step verifies it")]
    [InlineData("a reviewer at its author's level",
        """{ "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] }, { "id": "check", "step": "check" }, { "id": "review", "step": "review", "model": "strong", "verifies": ["implement"] }, { "id": "approve", "step": "approve" }""",
        "uses the same model level as 'implement'")]
    [InlineData("a reviewer at another level that is the same model",
        """{ "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] }, { "id": "check", "step": "check" }, { "id": "review", "step": "review", "model": "twin", "verifies": ["implement"] }, { "id": "approve", "step": "approve" }""",
        "both resolve to model 'm-mid'")]
    [InlineData("code reviewed with no check before it",
        """{ "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] }, { "id": "review", "step": "review", "model": "verifier", "verifies": ["implement"] }, { "id": "approve", "step": "approve" }""",
        "No Check step runs between 'implement' and the Verify step 'review'")]
    [InlineData("no gate at the end",
        """{ "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] }, { "id": "check", "step": "check" }, { "id": "review", "step": "review", "model": "verifier", "verifies": ["implement"] }""",
        "The last step is not a HumanGate")]
    [InlineData("a last gate that goes to the Desk",
        """{ "id": "approve", "step": "approve", "goesTo": "desk" }""",
        "The last gate of every workflow is the user's")]
    [InlineData("a model level the repository does not map",
        """{ "id": "implement", "step": "implement", "model": "genius" }, { "id": "approve", "step": "approve" }""",
        "uses model level 'genius', which salon.json does not map")]
    public void A_rule_every_workflow_is_held_to_refuses_an_assembled_one_too(string what, string steps, string problem)
    {
        Assert.NotEqual("", what);
        Assert.Contains(problem, Problem(steps));
    }

    [Fact]
    public void A_check_step_in_a_repository_with_no_checks_is_refused()
    {
        var problem = Problem($"{Implement}, {Check}, {Review}, {Approve}", config: Config with { Checks = new Dictionary<string, string>() });

        Assert.Contains("Step 'check' is a check, and the repository has no checks.", problem);
    }

    [Fact]
    public void A_document_that_cannot_be_read_gives_its_reason_as_the_one_problem()
    {
        Assert.Single(Build("{").Problems);
        Assert.Null(Build("{").Workflow);
    }
}
