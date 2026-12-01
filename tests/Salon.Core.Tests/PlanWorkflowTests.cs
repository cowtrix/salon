using System.Text.Json;
using Salon.Core;

namespace Salon.Core.Tests;

public class PlanWorkflowTests
{
    private static readonly Address One = Addresses.Parse("TST-PL-1")!.Value;

    private static readonly Address Two = Addresses.Parse("TST-PL-2")!.Value;

    private const string Good = "# A plan\n\nTerritory: src/**\n\n## Steps\n\n- [ ] **a** Do a thing.\n- [ ] **b** (after a; gate) It lands.\n";

    private const string NoGate = "# A plan\n\nTerritory: src/**\n\n## Steps\n\n- [ ] **a** Do a thing.\n";

    private const string NoTerritory = "# A plan\n\n## Steps\n\n- [ ] **a** (gate) It lands.\n";

    [Fact]
    public void The_check_of_a_task_that_writes_a_plan_holds_that_plan_alone()
    {
        Assert.Equal((true, "2 plans read, nothing refused."), Plans.Report([Plans.Read(One, Good), Plans.Read(Two, NoGate)], One));

        var (passed, output) = Plans.Report([Plans.Read(One, NoGate), Plans.Read(Two, NoGate)], One);
        Assert.False(passed);
        Assert.Equal("TST-PL-1: The last step of the plan that is not the person's must be a gate, so that everything in it lands.\n2 plans read, 1 refused.", output);
    }

    [Fact]
    public void The_plan_a_task_writes_is_refused_where_it_has_no_document_or_names_no_territory()
    {
        var (missing, said) = Plans.Report([Plans.Read(Two, Good)], One);
        Assert.False(missing);
        Assert.Contains("TST-PL-1 has no document. Write it as docs/salon/plans/TST-PL-1-<a few words>.md.", said, StringComparison.Ordinal);

        var (bare, told) = Plans.Report([Plans.Read(One, NoTerritory)], One);
        Assert.False(bare);
        Assert.StartsWith("TST-PL-1 names no territory", told, StringComparison.Ordinal);
        Assert.EndsWith("1 plan read, 1 refused.", told, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_a_plan_of_its_own_the_check_holds_every_plan_as_salon_plan_check_does()
    {
        Assert.False(Plans.Report([Plans.Read(One, Good), Plans.Read(Two, NoGate)], null).Passed);
        Assert.Equal((true, "1 plan read, nothing refused."), Plans.Report([Plans.Read(One, NoTerritory)], null));
        Assert.Equal((true, "0 plans read, nothing refused."), Plans.Report([], null));
    }

    [Fact]
    public void The_check_of_the_plans_is_salons_own_and_a_repository_may_not_define_one_of_that_name()
    {
        var config = new SalonConfig { Models = new Dictionary<string, string> { ["strong"] = "a", ["verifier"] = "b" } };
        var workflow = new Workflow
        {
            Id = "w",
            Steps = [new Step { Id = "c", Kind = StepKind.Check, Checks = [Plans.CheckName] }, new Step { Id = "approve", Kind = StepKind.HumanGate }],
        };

        Assert.Empty(Preflight.Check(workflow, config));
        Assert.Contains("may not define 'plans'",
            Assert.Throws<JsonException>(() => SalonJson.ParseConfig("""{ "models": { "strong": "a" }, "checks": { "plans": "echo" } }""")).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("plan")]
    [InlineData("review-plan")]
    public void An_assembled_workflow_may_not_name_the_plan_workflows_own_steps(string step)
    {
        var json = $$"""{ "id": "w", "steps": [ { "id": "do", "step": "{{step}}", "model": "strong" }, { "id": "approve", "step": "approve" } ] }""";

        Assert.Contains($"'{step}', which is not a step of the library", Assert.Throws<JsonException>(() => SalonJson.ParseAssembled(json)).Message, StringComparison.Ordinal);
        Assert.Equal(StepLibrary.Find(step)!.Role, SalonJson.ParseWorkflow(json).Steps[0].Role);
    }

    [Fact]
    public void The_planner_is_told_what_a_plan_is_here_and_the_reviewer_what_to_hold_it_to()
    {
        var planner = StepLibrary.Find("plan")!;
        var reviewer = StepLibrary.Find("review-plan")!;

        Assert.Equal((StepKind.Author, StepKind.Verify), (planner.Kind, reviewer.Kind));
        Assert.Contains("`Territory: src/**, tests/**`", planner.Role, StringComparison.Ordinal);
        Assert.Contains("`- [ ] **a** (after b, SAL-PL-2c; gate) text`", planner.Role, StringComparison.Ordinal);
        Assert.Contains("\"Decided\"", planner.Role, StringComparison.Ordinal);
        Assert.Contains("\"Open\"", planner.Role, StringComparison.Ordinal);
        Assert.Contains("Do not change `docs/salon/design.md`", planner.Role, StringComparison.Ordinal);
        Assert.Contains("may change as much of the behaviour as the request needs", planner.Role, StringComparison.Ordinal);
        Assert.Contains("Do not fail it for departing from what the code or the design says now", reviewer.Role, StringComparison.Ordinal);
        Assert.Contains("Each step can be checked", reviewer.Role, StringComparison.Ordinal);
        Assert.Contains("recorded under \"Decided\"", reviewer.Role, StringComparison.Ordinal);
    }

    [Fact]
    public void A_desk_with_the_plan_workflow_is_told_to_propose_a_plan_first_and_when_not_to()
    {
        string Standing(params string[] workflows) => System.Text.RegularExpressions.Regex.Replace(Desk.Standing("atlas", "f", workflows), @"\s+", " ");

        var standing = Standing("direct", "docs", Plans.Workflow);

        Assert.Contains("or whose shape is not yet decided, is planned before it is built. Propose a `plan` task for it first, and say in `why` what makes it so.", standing, StringComparison.Ordinal);
        Assert.Contains("Where the user asks for a plan, propose one. Where they say none is needed, propose the work as tasks.", standing, StringComparison.Ordinal);
        Assert.Contains("Ask the user only what you need to shape the `plan` task", standing, StringComparison.Ordinal);
        Assert.Contains("the planner, which asks once it has read the code", standing, StringComparison.Ordinal);
        Assert.True(standing.IndexOf("Put larger work to the user as several tasks", StringComparison.Ordinal) < standing.IndexOf("is planned before it is built", StringComparison.Ordinal));
        Assert.DoesNotContain("planned before it is built", Standing("direct", "docs"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_reviewer_of_a_task_that_asked_is_given_each_question_with_what_the_person_said()
    {
        var at = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        var review = new Step { Id = "review", Kind = StepKind.Verify, Role = StepLibrary.Find("review-plan")!.Role, Verifies = ["plan"] };
        var started = new TaskStarted { TaskId = "t", WorkflowId = Plans.Workflow, BaseCommit = "c", TaskBranch = "sal/tk-1", Seq = 1 };
        var asked = TaskState.Fold([
            started,
            new ChoicesOffered { Seq = 2, At = at, StepId = "plan", Attempt = 1, Fork = "Which tables?", Options = [new("a", "One", "here", "little"), new("b", "Two", "there", "much")], Elevated = "a", Why = "smaller" },
            new QuestionReplied { Seq = 3, At = at, Question = 2, Option = "b", By = "sean" },
        ]);

        var prompt = PromptBuilder.Build(review, 1, asked, [], diffPath: "change.diff");

        Assert.Contains("## What the planner asked, and what the person said", prompt, StringComparison.Ordinal);
        Assert.Contains("- a: One. Leads to: here. To undo: little. The planner elevated it.", prompt, StringComparison.Ordinal);
        Assert.Contains("sean, 2026-12-01, took option b, Two.", prompt, StringComparison.Ordinal);
        Assert.True(prompt.IndexOf("## What the planner asked", StringComparison.Ordinal) < prompt.IndexOf("## Your verdict", StringComparison.Ordinal));
        Assert.DoesNotContain("What the planner asked", PromptBuilder.Build(review, 1, TaskState.Fold([started]), [], diffPath: "change.diff"), StringComparison.Ordinal);
    }
}
