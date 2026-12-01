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

    private static Workflow Good() => Build($"{Implement}, {Check}, {Review}, {Approve}", """{ "from": "check", "backTo": "implement", "limit": 5 }""").Workflow!;

    [Fact]
    public void Hold_passes_what_was_built_and_marks_it_assembled()
    {
        var workflow = Good();

        Assert.True(workflow.Assembled);
        Assert.Empty(Assembly.Hold(workflow, Config));
    }

    [Fact]
    public void Hold_refuses_too_many_steps()
    {
        var workflow = Good();
        var many = workflow with { Steps = [.. Enumerable.Range(0, 13).Select(i => workflow.Steps[1] with { Id = $"c{i}" })] };

        Assert.Contains("The most is 12", Assert.Single(Assembly.Hold(many, Config)));
    }

    [Fact]
    public void Hold_refuses_a_loop_limit_too_high()
    {
        var workflow = Good() with { Loops = [new Loop("check", "implement", 6)] };

        Assert.Contains("The highest is 5", Assert.Single(Assembly.Hold(workflow, Config)));
    }

    [Fact]
    public void Hold_refuses_an_author_with_no_territory_and_a_non_author_with_one()
    {
        var workflow = Good();
        var bare = workflow with { Steps = [workflow.Steps[0] with { Territories = null, WriteScope = [] }, .. workflow.Steps.Skip(1)] };
        var odd = workflow with { Steps = [.. workflow.Steps.Take(2), workflow.Steps[2] with { Territories = ["code"] }, workflow.Steps[3]] };

        Assert.Contains("names no territory", Assert.Single(Assembly.Hold(bare, Config)));
        Assert.Contains("may not be given territories", Assembly.Hold(odd, Config)[0]);
    }

    [Fact]
    public void Hold_refuses_a_territory_the_repository_does_not_have()
    {
        var workflow = Good();
        var gone = workflow with { Steps = [workflow.Steps[0] with { Territories = ["gone"] }, .. workflow.Steps.Skip(1)] };

        Assert.Contains("territory 'gone'", Assembly.Hold(gone, Config)[0]);
    }

    [Fact]
    public void Hold_refuses_a_check_step_where_the_repository_has_no_checks()
    {
        var none = Config with { Checks = new Dictionary<string, string>() };

        var problems = Assembly.Hold(Good(), none);

        Assert.Contains(problems, p => p.Contains("the repository has no checks"));
    }

    [Fact]
    public void Hold_refuses_a_write_scope_that_is_not_what_the_territories_say()
    {
        var workflow = Good();
        var wide = workflow with { Steps = [workflow.Steps[0] with { WriteScope = ["**"] }, .. workflow.Steps.Skip(1)] };
        var moved = Config with { Scopes = new Dictionary<string, ScopeConfig> { ["code"] = new() { Paths = ["src/**"] }, ["docs"] = new() { Paths = ["docs/guide/**"] } } };

        Assert.Contains("write scope", Assert.Single(Assembly.Hold(wide, Config)));
        Assert.Contains("write scope", Assert.Single(Assembly.Hold(workflow, moved)));
    }

    [Fact]
    public void Hold_refuses_checks_that_are_not_the_repositorys()
    {
        var workflow = Good();
        var fewer = workflow with { Steps = [workflow.Steps[0], workflow.Steps[1] with { Checks = ["build"] }, .. workflow.Steps.Skip(2)] };
        var writer = workflow with { Steps = [workflow.Steps[0] with { Checks = ["build"] }, .. workflow.Steps.Skip(1)] };

        Assert.Contains("not exactly the repository's", Assert.Single(Assembly.Hold(fewer, Config)));
        Assert.Contains("only a check step has any", Assert.Single(Assembly.Hold(writer, Config)));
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

        Assert.Contains($"Step 'implement' gives '{key}'. An assembled step may give only: id, step, model, territories, rights, inputs, verifies, goesTo.", problem);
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
    public void An_author_given_no_territory_is_refused()
    {
        Assert.Equal("Step 'implement' is an author and names no territory, so it could change nothing.", Problem("""{ "id": "implement", "step": "implement", "model": "strong" }, """ + Approve));
        Assert.Contains("names no territory", Problem("""{ "id": "implement", "step": "implement", "model": "strong", "territories": [] }, """ + $"{Check}, {Review}, {Approve}"));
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
        """{ "id": "implement", "step": "implement", "model": "genius", "territories": ["code"] }, { "id": "check", "step": "check" }, { "id": "review", "step": "review", "model": "verifier", "verifies": ["implement"] }, { "id": "approve", "step": "approve" }""",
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

    [Fact]
    public void A_check_step_runs_no_check_that_is_for_landings_only()
    {
        var config = SalonJson.ParseConfig("""
            {
              "models": { "strong": "m", "verifier": "v" },
              "checks": { "build": "make", "process": { "run": "make slow", "landing": true }, "test": "make test" },
              "landing": ["build", "process"],
              "scopes": { "code": { "paths": ["src/App/**"] } }
            }
            """);

        var built = Build($"{Implement}, {Check}, {Review}, {Approve}", config: config);

        Assert.NotNull(built.Workflow);
        Assert.Equal(["build", "test"], built.Workflow.Steps.Single(s => s.Id == "check").Checks);
        Assert.DoesNotContain("process", Desk.Standing("repo", "folder", ["direct"], config: config));
        Assert.Contains("`test`", Desk.Standing("repo", "folder", ["direct"], config: config));
    }
}

public class AssembledForATaskTests
{
    private static readonly SalonConfig Config = SalonJson.ParseConfig("""
        {
          "models": { "cheap": "m-small", "strong": "m-mid", "verifier": "m-big", "desk": "m-big" },
          "checks": { "build": "make", "test": "make test" },
          "scopes": {
            "code": { "paths": ["src/App/**", "tests/**"], "scopes": { "ui": { "paths": ["src/App/Ui/**"] } } },
            "docs": { "paths": ["docs/guide/**"] }
          }
        }
        """);

    private const string Steps = """
        "steps": [
          { "id": "implement", "step": "implement", "model": "strong", "territories": ["ui"] },
          { "id": "check", "step": "check" },
          { "id": "review", "step": "review", "model": "verifier", "verifies": ["implement"] },
          { "id": "approve", "step": "approve" }
        ]
        """;

    [Theory]
    [InlineData("{ ")]
    [InlineData("""{ "id": "reviewed", """)]
    [InlineData("""{ "id": 5, """)]
    [InlineData("""{ "id": null, """)]
    [InlineData("""{ "Id": "reviewed", """)]
    public void The_id_given_is_the_workflows_whatever_the_document_calls_itself(string start)
    {
        var built = Assembly.Build(start + Steps + " }", Config, "assembled");

        Assert.Empty(built.Problems);
        Assert.Equal("assembled", built.Workflow!.Id);
        Assert.Equal("assembled", Assembly.Id);
    }

    [Fact]
    public void Without_an_id_given_the_documents_own_is_kept_and_one_is_needed()
    {
        Assert.Equal("mine", Assembly.Build("""{ "id": "mine", """ + Steps + " }", Config).Workflow!.Id);
        Assert.Null(Assembly.Build("{ " + Steps + " }", Config).Workflow);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("5")]
    [InlineData("\"steps\"")]
    [InlineData("{")]
    [InlineData(null)]
    public void What_is_not_a_document_is_a_problem_with_an_id_given_too(string? json)
    {
        var built = Assembly.Build(json!, Config, "assembled");

        Assert.Null(built.Workflow);
        Assert.StartsWith("The workflow could not be read", Assert.Single(built.Problems));
    }

    [Fact]
    public void The_territories_are_listed_by_name_with_nested_ones_after_their_own() =>
        Assert.Equal(["code", "ui", "docs"], Assembly.Territories(Config));

    [Fact]
    public void A_proposal_keeps_the_workflow_assembled_for_it_through_the_log()
    {
        var workflow = Assembly.Build("{ " + Steps + " }", Config, Assembly.Id).Workflow!;
        var line = SalonJson.SerializeEvent(new TaskProposed { Id = "P1", Name = "n", Description = "d", Workflow = Assembly.Id, Assembled = workflow });

        var read = Assert.IsType<TaskProposed>(SalonJson.ParseEvent(line)).Assembled!;

        Assert.Equal(SalonJson.Serialize(workflow), SalonJson.Serialize(read));
        Assert.Equal((string[])["src/App/Ui/**"], read.Steps[0].WriteScope);
        Assert.Equal((string[])["ui"], read.Steps[0].Territories);
        Assert.Equal((string[])["build", "test"], read.Steps[1].Checks);
        Assert.Equal(("implement", StepKind.Author, StepLibrary.Find("implement")!.Role), (read.Steps[0].Library, read.Steps[0].Kind, read.Steps[0].Role));
    }

    [Fact]
    public void A_proposal_of_a_named_workflow_carries_none_and_an_old_line_reads_as_one()
    {
        var line = SalonJson.SerializeEvent(new TaskProposed { Id = "P1", Name = "n", Description = "d", Workflow = "direct" });

        Assert.DoesNotContain("assembled", line);
        Assert.Null(Assert.IsType<TaskProposed>(SalonJson.ParseEvent(line)).Assembled);
    }

    [Fact]
    public void A_desk_of_a_repository_with_territories_is_told_the_parts_and_to_prefer_a_workflow()
    {
        var standing = System.Text.RegularExpressions.Regex.Replace(Desk.Standing("atlas", "f", ["direct"], null, Config), @"\s+", " ");

        Assert.Contains("take one whenever it fits. When none does, and only then, assemble one for the task", standing);
        Assert.Contains("say in `why` what no workflow fitted", standing);
        Assert.Contains("what a step is and what its agent is told are salon's, and you cannot change them", standing);
        Assert.All(StepLibrary.ForAssembly, s => Assert.Contains($"- `{s.Name}`: {s.What}", standing));
        Assert.All(StepLibrary.Steps.Where(s => !s.Assembles), s => Assert.DoesNotContain($"`{s.Name}`: ", standing));
        Assert.Contains("`cheap` (m-small), `strong` (m-mid), `verifier` (m-big), `desk` (m-big). A reviewer's level must differ from its author's, and so must the model it stands for.", standing);
        Assert.Contains("the rule that you propose nothing then applies only when no territory reaches them either", standing);
        Assert.Contains("Every author names at least one, and no other step any.", standing);
        Assert.Contains("Every author must be reviewed by a later step.", standing);
        Assert.Contains("of at most 48 letters, digits, `-` and `_`, beginning with a letter or digit", standing);
        Assert.Contains("Leave out what a step does not take; do not give it as null.", standing);
        Assert.Contains("A step starts at most one loop, and `approve` none.", standing);
        Assert.Contains("\"goesTo\": ... }`", standing);
        Assert.Contains("`goesTo` is for an `approve` step that is not the last: `desk` gives you a turn", standing);
        Assert.Contains("`code` (`src/App/**`, `tests/**`), `ui` (`src/App/Ui/**`), `docs` (`docs/guide/**`)", standing);
        Assert.Contains("A `check` step runs every check of the repository (`build`, `test`); you do not choose among them.", standing);
        Assert.Contains("at most `limit` times, from 1 to 5.", standing);
        Assert.Contains("at most 12 steps", standing);
        Assert.Contains("The last step is `approve`", standing);
    }

    [Fact]
    public void A_desk_of_a_repository_with_no_territories_is_told_nothing_of_assembling()
    {
        var none = SalonJson.ParseConfig("""{ "models": { "strong": "m" }, "checks": { "build": "make" } }""");

        Assert.DoesNotContain("assemble", Desk.Standing("atlas", "f", ["direct"], null, none));
        Assert.DoesNotContain("assemble", Desk.Standing("atlas", "f", ["direct"]));
    }

    [Fact]
    public void A_desk_is_told_of_rights_only_where_the_repository_offers_some()
    {
        var plain = Desk.Standing("atlas", "f", ["direct"], null, Config);
        Assert.DoesNotContain("rights", plain);
        Assert.DoesNotContain("web-read", plain);
        Assert.Equal("", Desk.OfferedRights(Config));

        var offered = Config with { Rights = new RightsConfig { WebRead = new WebReadConfig { Hosts = ["github.com", "docs.example.org"], Fetches = 5 } } };
        var told = System.Text.RegularExpressions.Regex.Replace(Desk.Standing("atlas", "f", ["direct"], null, offered), @"\s+", " ");

        Assert.Contains("A step may also be given `rights`", told);
        Assert.Contains("`web-read` lets an author read pages of the web: the hosts `github.com`, `docs.example.org`", told);
        Assert.Contains("these hosts or fewer, never more", told);
        Assert.Contains("At most 5 fetches", told);
        Assert.DoesNotContain("whole web", told);
        Assert.DoesNotContain("`search`", told);
        // Nothing else changes: without the offered text, the standing text is as it was.
        Assert.Equal(plain, Desk.Standing("atlas", "f", ["direct"], null, offered).Replace(Desk.OfferedRights(offered), ""));

        var anyOffered = Config with { Rights = new RightsConfig { WebRead = new WebReadConfig { Hosts = ["github.com"], Any = true } } };
        Assert.Contains("the step could then read the whole web", Desk.OfferedRights(anyOffered));
    }

    [Fact]
    public void A_desk_of_a_repository_with_no_territories_is_told_no_rights_even_where_offered()
    {
        var config = SalonJson.ParseConfig("""{ "models": { "strong": "m" }, "rights": { "web-read": { "hosts": ["github.com"] } } }""");

        Assert.DoesNotContain("web-read", Desk.Standing("atlas", "f", ["direct"], null, config));
    }

    [Fact]
    public void A_repository_with_no_checks_is_told_no_check_step_can_be_used()
    {
        var bare = SalonJson.ParseConfig("""{ "models": { "strong": "m" }, "scopes": { "code": { "paths": ["src/**"] } } }""");

        Assert.Contains("The repository has no checks, so no `check` step can be used.", Desk.Standing("atlas", "f", [], null, bare));
    }
}
