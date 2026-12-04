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
    public void The_planner_is_told_what_a_plan_is_here_and_the_reviewer_what_to_hold_it_to()
    {
        var planner = StepLibrary.Find("plan")!;
        var reviewer = StepLibrary.Find("review-plan")!;

        Assert.Equal((StepKind.Author, StepKind.Verify), (planner.Kind, reviewer.Kind));
        Assert.Contains("`Territory: src/**, tests/**`", planner.Role, StringComparison.Ordinal);
        Assert.Contains("`- [ ] [[a]] {after b, SAL-PL-2c; gate} **Retry after a merge.** text`", planner.Role, StringComparison.Ordinal);
        Assert.Contains("\"Decided\"", planner.Role, StringComparison.Ordinal);
        Assert.Contains("\"Open\"", planner.Role, StringComparison.Ordinal);
        Assert.Contains("may change as much of the behaviour as the request needs", planner.Role, StringComparison.Ordinal);
        Assert.Contains("Do not fail it for departing from what the code or the design says now", reviewer.Role, StringComparison.Ordinal);
        Assert.Contains("Each step can be checked", reviewer.Role, StringComparison.Ordinal);
        Assert.Contains("recorded under \"Decided\"", reviewer.Role, StringComparison.Ordinal);
    }

    [Fact]
    public void The_planner_is_told_to_keep_a_describing_document_in_the_territory_and_the_reviewer_to_fail_a_plan_that_does_not()
    {
        var planner = StepLibrary.Find("plan")!.Role;
        var reviewer = StepLibrary.Find("review-plan")!.Role;

        Assert.Contains("Where a plan changes behaviour that a document describes, such as `docs/salon/design.md`, name each such document in the plan's `Territory:` line, and say in each step that changes the behaviour that it updates the document. The text then changes with the behaviour and is reviewed with it. Do not update those documents in this task: the steps do.", planner, StringComparison.Ordinal);
        Assert.DoesNotContain("brought in line once the plan is carried out", planner, StringComparison.Ordinal);
        Assert.Contains("A describing document that the plan's `Territory:` line leaves out is a finding, and so is a step not ticked that changes the behaviour and does not say that it updates the document.", reviewer, StringComparison.Ordinal);
    }

    [Fact]
    public void The_planner_is_told_to_ask_what_is_the_persons_and_the_reviewer_to_fail_a_choice_not_put_to_them()
    {
        var planner = StepLibrary.Find("plan")!.Role;
        var reviewer = StepLibrary.Find("review-plan")!.Role;

        Assert.Contains("\"Decided\": only what the person said or the request says", planner, StringComparison.Ordinal);
        Assert.Contains("\"The author's choices\": what you chose where the person would not mind which way", planner, StringComparison.Ordinal);
        Assert.Contains("Ask the person what only they can settle: a setting, command or file the plan adds, behaviour it takes away, and words they are to approve. How far the work reaches, and how it is split, checked and documented, are yours where the request and the code point one way: choose, and put each under \"The author's choices\" with what it rests on. Ask about them only where they point more than one way and a wrong choice would be costly to undo. Do not ask about the budget: salon works it out from the steps. A request that says what the plan is to settle asks you to settle with the person what is theirs. The approval takes the plan as written: it is not where a question is answered.", planner, StringComparison.Ordinal);
        Assert.DoesNotContain("do not decide for them", planner, StringComparison.Ordinal);
        Assert.DoesNotContain("what more or fewer tokens buy", planner, StringComparison.Ordinal);
        Assert.DoesNotContain("asks you to settle it with the person", planner, StringComparison.Ordinal);
        Assert.Contains("A choice of the author's there is a finding, and so is a choice that was the person's and was not put to them: a setting, command or file the plan adds, behaviour it takes away, or words they are to approve; or how far the work reaches, or how it is split, checked or documented, where the request and the code point more than one way and a wrong choice would be costly to undo.", reviewer, StringComparison.Ordinal);
        Assert.DoesNotContain("where the request leaves it open", reviewer, StringComparison.Ordinal);
        Assert.DoesNotContain("what more or fewer tokens buy", reviewer, StringComparison.Ordinal);
        Assert.Contains("A question the person withdrew is not to be answered: decide it yourself under \"The author's choices\", or put it under \"Open\".", Texts.Template("answers"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_planner_is_told_the_form_of_a_questions_entry_and_the_reviewer_that_salon_may_have_written_one()
    {
        var planner = StepLibrary.Find("plan")!.Role;
        var reviewer = StepLibrary.Find("review-plan")!.Role;

        Assert.Contains("A question or choice you put to the person has an entry headed `**Choice N of <task>: <title>.**` or `**Question N of <task>: <title>.**`: under \"Open\" while unanswered, saying `Written on option a.` where you wrote the plan on it, and under \"Decided\" once answered. Salon moves an entry itself where the person takes that option and adds nothing.", planner, StringComparison.Ordinal);
        Assert.Contains("Leave what salon has already put under \"Decided\". Write each other answer there under its heading, quoting the person's words and giving the date, and take its entry out of \"Open\". Where the person took an option, record the option and any words they added.", Texts.Template("answers"), StringComparison.Ordinal);
        Assert.Contains("Salon may itself have put an answered question under \"Decided\", from the log.", Texts.Template("asked"), StringComparison.Ordinal);
        Assert.Contains("Salon may itself have put an answered question under \"Decided\", from the log", reviewer, StringComparison.Ordinal);
        Assert.Contains("Hold such an entry to the log, whose record of the question and of what the person said is given further on, and do not fail it for quoting no words of the person's.", reviewer, StringComparison.Ordinal);
    }

    [Fact]
    public void The_planner_is_told_to_size_its_steps_and_write_no_budget_and_the_reviewer_to_hold_each_size_to_its_text()
    {
        var planner = StepLibrary.Find("plan")!.Role;
        var reviewer = StepLibrary.Find("review-plan")!.Role;

        Assert.Contains("Size each step a task does against the plan's other steps: mark it `small` or `large` in its braces, as `{after b; small}`, and leave a step of the size between unmarked.", planner, StringComparison.Ordinal);
        Assert.Contains("A gate, a `human`, `plan` or `dropped` step and a part take no size, and no step takes both.", planner, StringComparison.Ordinal);
        Assert.Contains("Salon works the plan's budget out from the sizes: write no budget.", planner, StringComparison.Ordinal);
        Assert.DoesNotContain("Budget:", planner, StringComparison.Ordinal);
        Assert.DoesNotContain("reckon", planner, StringComparison.Ordinal);
        Assert.Contains("Of the steps a task does that are not ticked, one marked `small` or `large`, or left unmarked as the size between, whose text does not bear that out against the plan's other steps is a finding.", reviewer, StringComparison.Ordinal);
        Assert.DoesNotContain("budget", reviewer, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void The_planner_is_told_to_order_steps_that_change_the_same_files_and_the_reviewer_to_fail_two_that_are_not()
    {
        var planner = StepLibrary.Find("plan")!.Role;
        var reviewer = StepLibrary.Find("review-plan")!.Role;

        Assert.Contains("Steps with nothing between them start at once, each on a branch of its own, and neither sees the other's work until it is merged. Where two steps change the same files, put one after the other. Name in each step the files or folders it changes.", planner, StringComparison.Ordinal);
        Assert.Contains("Two steps with nothing between them that change the same file are a finding. Read the code to tell which files a step changes.", reviewer, StringComparison.Ordinal);
    }

    [Fact]
    public void The_planner_is_told_to_write_each_step_in_whole_sentences_and_the_reviewer_to_fail_one_that_is_not()
    {
        var planner = StepLibrary.Find("plan")!.Role;
        var reviewer = StepLibrary.Find("review-plan")!.Role;

        Assert.Contains("Write each step in whole sentences, each of which stands alone. Name what a sentence is about: never \"it\", \"this\", \"that\" or \"the above\" for something another sentence said. Name another step only by its full address, such as `SAL-PL-2c`, and a part of the plan by its heading.", planner, StringComparison.Ordinal);
        Assert.Contains("A step with a sentence that is not whole, or that names its subject only by \"it\", \"this\", \"that\" or \"the above\", is a finding; so is a step named other than by its full address.", reviewer, StringComparison.Ordinal);
    }

    [Fact]
    public void A_step_that_may_ask_is_told_to_ask_only_what_is_worth_asking()
    {
        var questions = Texts.Template("questions");

        Assert.Contains("Read the request and the code first, and ask only what neither tells you. Ask only where the answer changes the plan and a wrong guess would be costly to undo.", questions, StringComparison.Ordinal);
        Assert.Contains("Where you elevate an option, set `meanwhile`, unless a plan written on it would be wasted were the person to choose otherwise.", questions, StringComparison.Ordinal);
        Assert.DoesNotContain("before the person answers", questions, StringComparison.Ordinal);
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
        Assert.Contains("leave the planner to settle it with the user: do not tell the user how few questions there will be, and do not leave a decision to the approval", standing, StringComparison.Ordinal);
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
