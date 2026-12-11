using System.Text.Json;
using Salon.Core;

namespace Salon.Core.Tests;

public class PlanWorkflowTests
{
    private static readonly Address One = Addresses.Parse("TST-PL-1")!.Value;

    private static readonly Address Two = Addresses.Parse("TST-PL-2")!.Value;

    private const string Good = "# A plan\n\nTerritory: src/**\n\n## Steps\n\n- [ ] [[a]] Do a thing.\n- [ ] [[b]] {after a; gate} It lands.\n";

    private const string NoGate = "# A plan\n\nTerritory: src/**\n\n## Steps\n\n- [ ] [[a]] Do a thing.\n";

    private const string NoTerritory = "# A plan\n\n## Steps\n\n- [ ] [[a]] {gate} It lands.\n";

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

    private const string Ticked = "# A plan\n\nTerritory: src/**\n\n## Steps\n\n- [x] [[a]] Done.\n- [ ] [[b]] Two.\n  - [x] [[b.1]] Half.\n  - [ ] [[b.2]] The rest.\n- [ ] [[d]] {gate} It lands.\n";

    private static (bool Passed, string Output) Rewritten(string now) =>
        Plans.Report([Plans.Read(One, now)], One, new RewrittenPlan("docs/salon/plans/TST-PL-1-a-plan.md", Ticked));

    [Theory]
    [InlineData("[x] [[a]] Done.", "[x] [[a]] Done over.", "Ticked step a is changed.")]
    [InlineData("[x] [[a]] Done.", "[ ] [[a]] Done.", "Ticked step a is changed.")]
    [InlineData("- [x] [[a]] Done.\n", "", "Ticked step a is removed.")]
    [InlineData("[[a]] Done.", "[[c]] Done.", "Ticked step a is re-lettered c.")]
    [InlineData("Half.", "Most.", "Ticked part b.1 is changed.")]
    [InlineData("[[b.1]]", "[[b.3]]", "Ticked part b.1 is re-lettered b.3.")]
    public void A_rewrite_that_does_not_keep_what_is_ticked_is_refused(string was, string now, string said)
    {
        var (passed, output) = Rewritten(Ticked.Replace(was, now));

        Assert.False(passed);
        Assert.Contains($"TST-PL-1: {said}", output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_rewrite_that_keeps_what_is_ticked_may_change_the_rest()
    {
        var now = "# Another name\n\nTerritory: src/**, tests/**\n\n## Steps\n\n- [ ] [[b]] Two, otherwise.\n  - [x] [[b.1]] Half.\n  - [ ] [[b.2]] What is left.\n- [x] [[a]] Done.\n- [ ] [[e]] New.\n- [ ] [[d]] {after e; gate} It lands.\n";

        Assert.Equal((true, "1 plan read, nothing refused."), Rewritten(now));
    }

    [Fact]
    public void A_rewrite_whose_earlier_document_cannot_be_had_is_refused()
    {
        var (passed, output) = Plans.Report([Plans.Read(One, Good)], One, new RewrittenPlan("docs/salon/plans/TST-PL-1-gone.md", null));

        Assert.False(passed);
        Assert.Contains("TST-PL-1-gone.md is not at the task's base commit", output, StringComparison.Ordinal);
    }

    [Fact]
    public void The_check_of_a_planning_task_that_leaves_an_answered_question_under_Open_is_refused()
    {
        var at = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        var task = Addresses.Parse("TST-TK-1")!.Value;
        QuestionThread[] threads = [new(new QuestionAsked { Seq = 4, At = at, StepId = "plan", Attempt = 1, Question = "Who?", Blocks = "step a" }, [new QuestionReplied { Seq = 5, At = at, Question = 4, Text = "Us.", By = "sean" }], null)];
        (bool Passed, string Output) Report(string section)
        {
            var text = $"{Good}\n## {section}\n\n- **Question 4 of TST-TK-1: Who reads it.** Us.\n";
            return Plans.Report([Plans.Read(One, text)], One, asked: new AskedOfPlan(text, task, threads));
        }

        var (passed, output) = Report("Open");

        Assert.False(passed);
        Assert.Contains("TST-PL-1: Question 4 of TST-TK-1 is answered and has an entry under \"Open\".", output, StringComparison.Ordinal);
        Assert.Equal((true, "1 plan read, nothing refused."), Report("Decided"));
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
    public void A_desk_is_told_to_plan_first_only_where_it_has_the_plan_workflow()
    {
<<<<<<< c0b7520c09f9242fa6829f139fe50e18d43b2d7a
        // The Desk gives `rewrites` to the propose_task tool.
        Assert.Contains("`rewrites`", Desk.Standing("atlas", "f", ["direct", Plans.Workflow]), StringComparison.Ordinal);
        Assert.DoesNotContain("`rewrites`", Desk.Standing("atlas", "f", ["direct"]), StringComparison.Ordinal);
=======
        var planner = StepLibrary.Find("plan")!;
        var reviewer = StepLibrary.Find("review-plan")!;

        Assert.Equal((StepKind.Author, StepKind.Verify), (planner.Kind, reviewer.Kind));
        Assert.Contains("`Territory: src/**, tests/**`", planner.Role, StringComparison.Ordinal);
        Assert.Contains("`- [ ] [[a]] {after b, SAL-PL-2c; gate} **Retry after a merge.** text`", planner.Role, StringComparison.Ordinal);
        Assert.Contains("\"Decided\"", planner.Role, StringComparison.Ordinal);
        Assert.Contains("\"The author's choices\"", planner.Role, StringComparison.Ordinal);
        Assert.Contains("\"Open\"", planner.Role, StringComparison.Ordinal);
    }

    // Salon reads the size marks from a step's braces, and works out a budget only where the plan gives none.
    [Fact]
    public void The_planner_is_told_the_marks_for_a_steps_size_and_no_budget_line()
    {
        var planner = StepLibrary.Find("plan")!.Role;

        Assert.Contains("`small`", planner, StringComparison.Ordinal);
        Assert.Contains("`large`", planner, StringComparison.Ordinal);
        Assert.DoesNotContain("Budget:", planner, StringComparison.Ordinal);
    }

    [Fact]
    public void A_desk_with_the_plan_workflow_is_told_to_propose_a_plan_first_and_when_not_to()
    {
        string Standing(params string[] workflows) => System.Text.RegularExpressions.Regex.Replace(Desk.Standing("atlas", "f", workflows), @"\s+", " ");

        var planFirst = Texts.Fill("plan-first", new Dictionary<string, string> { ["plan"] = Plans.Workflow });

        Assert.Contains(planFirst, Standing("direct", "docs", Plans.Workflow), StringComparison.Ordinal);
        Assert.DoesNotContain(planFirst, Standing("direct", "docs"), StringComparison.Ordinal);
>>>>>>> da11826de4bef06257d4efbd3ec230dfbe02f37e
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
        Assert.Contains("- a: One. Leads to: here. To undo: little.", prompt, StringComparison.Ordinal);
        Assert.Contains("sean, 2026-12-01", prompt, StringComparison.Ordinal);
        Assert.Contains("option b, Two", prompt, StringComparison.Ordinal);
        Assert.True(prompt.IndexOf("## What the planner asked", StringComparison.Ordinal) < prompt.IndexOf("## Your verdict", StringComparison.Ordinal));
        Assert.DoesNotContain("What the planner asked", PromptBuilder.Build(review, 1, TaskState.Fold([started]), [], diffPath: "change.diff"), StringComparison.Ordinal);
    }
}
