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
        Assert.Equal((true, "2 plans read, nothing refused."), Plans.Report([Plans.Read(One, Good), Plans.Read(Two, NoGate)], [One]));

        var (passed, output) = Plans.Report([Plans.Read(One, NoGate), Plans.Read(Two, NoGate)], [One]);
        Assert.False(passed);
        Assert.Equal("TST-PL-1: The last step of the plan that is not the person's must be a gate, so that everything in it lands.\n2 plans read, 1 refused.", output);
    }

    private const string Head = "Territory: src/**\n\n";

    private const string Gate = "- [ ] [[b]] {after a; gate} Land.\n";

    private const string Plain = Head + "- [ ] [[a]] Do.\n" + Gate;

    private const string Choice = "- [ ] [[c]] {at b; choice, unawaited} Which way?\n  - a) Files | Each is a file | A day\n  - b) Rows | Each is a row | A week\n";

    /// <summary>In each, the task writes the plan the refusal does not open with.</summary>
    [Theory]
    // A circle, written by the plan with the higher number.
    [InlineData(Head + "- [ ] [[a]] {after TST-PL-2} One.\n" + Gate, Head + "- [ ] [[a]] {after TST-PL-1} Two.\n" + Gate, 2,
        "TST-PL-1: These steps come after one another in a circle through more than one plan")]
    // A wait on a step no gate of its plan lands.
    [InlineData(Head + "- [ ] [[a]] Do.\n", Head + "- [ ] [[a]] {after TST-PL-1a} Two.\n" + Gate, 2,
        "TST-PL-1: TST-PL-2a comes after TST-PL-1a, and TST-PL-1 has no gate")]
    [InlineData(Plain, Head + "- [ ] [[a]] {after TST-PL-1c} Two.\n" + Gate, 1, "TST-PL-2: Step a on line 3 comes after TST-PL-1c, which is not a step")]
    [InlineData(Plain + "- [ ] [[c]] {dropped} No.\n", Head + "- [ ] [[a]] {after TST-PL-1c} Two.\n" + Gate, 1,
        "TST-PL-2: Step a on line 3 comes after TST-PL-1c, which is dropped")]
    [InlineData(Plain + Choice, Head + "- [ ] [[a]] Do as TST-PL-1c says.\n" + Gate, 1, "TST-PL-2: Step a on line 3 names choice TST-PL-1c")]
    [InlineData(Plain, Head + "- [ ] [[a]] This waits for TST-PL-1a.\n" + Gate, 1, "TST-PL-2: Step a on line 3 names TST-PL-1a beside the words")]
    // The earlier of two steps that list one file.
    [InlineData(Head + "- [ ] [[a]] Do.\n  - Files: src/x.cs\n" + Gate, Head + "- [ ] [[a]] Two.\n  - Files: src/x.cs\n" + Gate, 1,
        "TST-PL-2: Step TST-PL-2a on line 3 and step TST-PL-1a both list")]
    // A choice marked unawaited, waited on from another plan.
    [InlineData(Plain + Choice, Head + "- [ ] [[a]] {after TST-PL-1c} Two.\n" + Gate, 2, "TST-PL-1: Choice c on line 5 is marked `unawaited`")]
    // A `Does:` line that names no step of the plan it names.
    [InlineData(Plain, Head + "- [ ] [[a]] Do.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] {at b; choice, unawaited} Which?\n  - Does: TST-PL-1c\n", 1,
        "TST-PL-2: Choice c on line 5 names TST-PL-1c in a `Does:` line, which does not exist.")]
    // A step that waits on what a choice's `Does:` line names.
    [InlineData(Plain, Head + "- [ ] [[a]] {after TST-PL-1a} Two.\n- [ ] [[b]] {gate} Land.\n- [ ] [[c]] {at b; choice, unawaited} Which?\n  - Does: TST-PL-1a\n", 1,
        "TST-PL-2: Step a on line 3 waits on TST-PL-1a")]
    public void A_task_is_refused_for_what_is_between_its_plan_and_another(string one, string two, int writes, string said)
    {
        var (passed, output) = Plans.Report([Plans.Read(One, one), Plans.Read(Two, two)], [writes == 1 ? One : Two]);

        Assert.False(passed);
        Assert.StartsWith(said, output, StringComparison.Ordinal);
        Assert.EndsWith("2 plans read, 1 refused.", output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("- [ ] [[a]] This waits for TST-PL-1a.\n" + Gate)]
    [InlineData("- [ ] [[a]] Do.\n" + Gate + "- [ ] [[c]] {at b; choice, unawaited} Which?\n  - Does: TST-PL-1a\n")]
    public void A_task_is_not_refused_for_another_plans_wording_about_a_ticked_step(string two)
    {
        var ticked = Head + "- [x] [[a]] Done.\n" + Gate;

        Assert.Equal((true, "2 plans read, nothing refused."), Plans.Report([Plans.Read(One, ticked), Plans.Read(Two, Head + two)], [One]));
    }

    [Fact]
    public void A_task_is_not_refused_for_a_circle_between_two_other_plans()
    {
        var three = Addresses.Parse("TST-PL-3")!.Value;
        PlanDocument[] plans =
        [
            Plans.Read(One, Head + "- [ ] [[a]] {after TST-PL-2a} One.\n" + Gate),
            Plans.Read(Two, Head + "- [ ] [[a]] {after TST-PL-1a} Two.\n" + Gate),
            Plans.Read(three, Plain),
        ];

        Assert.Equal((true, "3 plans read, nothing refused."), Plans.Report(plans, [three]));
    }

    [Fact]
    public void The_plan_a_task_writes_is_refused_where_it_has_no_document_or_names_no_territory()
    {
        var (missing, said) = Plans.Report([Plans.Read(Two, Good)], [One]);
        Assert.False(missing);
        Assert.Contains("TST-PL-1 has no document. Write it as docs/salon/plans/TST-PL-1-<a few words>.md.", said, StringComparison.Ordinal);

        var (bare, told) = Plans.Report([Plans.Read(One, NoTerritory)], [One]);
        Assert.False(bare);
        Assert.StartsWith("TST-PL-1 names no territory", told, StringComparison.Ordinal);
        Assert.EndsWith("1 plan read, 1 refused.", told, StringComparison.Ordinal);
    }

    private const string Ticked = "# A plan\n\nTerritory: src/**\n\n## Steps\n\n- [x] [[a]] Done.\n- [ ] [[b]] Two.\n  - [x] [[b.1]] Half.\n  - [ ] [[b.2]] The rest.\n- [ ] [[d]] {gate} It lands.\n";

    private static (bool Passed, string Output) Rewritten(string now) =>
        Plans.Report([Plans.Read(One, now)], [One], [new RewrittenPlan(One, "docs/salon/plans/TST-PL-1-a-plan.md", Ticked)]);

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
        var (passed, output) = Plans.Report([Plans.Read(One, Good)], [One], [new RewrittenPlan(One, "docs/salon/plans/TST-PL-1-gone.md", null)]);

        Assert.False(passed);
        Assert.Contains("TST-PL-1-gone.md is not at the task's base commit", output, StringComparison.Ordinal);
    }

    /// <summary>A plan of this many steps, lettered as salon gives letters, the last a gate.</summary>
    private static string Long(int steps) => "# A plan\n\nTerritory: src/**\n\n## Steps\n\n"
        + string.Concat(Enumerable.Range(1, steps).Select(i => $"- [ ] [[{StepLetters.At(i)}]] {(i == steps ? "{gate} " : "")}Do a thing.\n"));

    [Fact]
    public void A_new_plan_or_a_rewrite_past_the_limit_is_refused()
    {
        Assert.True(Plans.Report([Plans.Read(One, Long(23))], [One]).Passed);

        var (passed, output) = Plans.Report([Plans.Read(One, Long(24))], [One]);
        Assert.False(passed);
        Assert.Contains("TST-PL-1: The plan has 24 steps and choices, and the most is 23.", output, StringComparison.Ordinal);
        Assert.Contains("propose several plans, each with its own address", output, StringComparison.Ordinal);

        var rewritten = new RewrittenPlan(One, "docs/salon/plans/TST-PL-1-a-plan.md", Long(23));
        Assert.Contains("and the most is 23.", Plans.Report([Plans.Read(One, Long(24))], [One], [rewritten]).Output, StringComparison.Ordinal);

        Assert.Single(Plans.Oversize(null, Plans.Read(One, "- [ ] [[i]] {gate} It lands.\n")));
    }

    [Theory]
    [InlineData(23, "aa", null)]
    [InlineData(30, "ah", null)]
    [InlineData(31, "aj", "The plan has 32 steps and choices, and the most for an approved plan is 31. Further work is a new plan.")]
    [InlineData(22, "aa", "'aa' is not a letter")]
    [InlineData(23, "ab", "'ab' is not a letter")]
    [InlineData(24, "f2c", "'f2c' is not a letter")]
    public void A_change_takes_an_approved_plan_past_z_in_order_and_up_to_the_cap(int steps, string added, string? refusal)
    {
        var was = Plans.Read(One, Long(steps)) with { Approved = true };
        var now = Plans.Read(One, Long(steps) + $"- [ ] [[{added}]] Do more.\n") with { Approved = true };

        var refused = Plans.Oversize(was, now);

        if (refusal is null)
        {
            Assert.Empty(refused);
        }
        else
        {
            Assert.Contains(refusal, Assert.Single(refused), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void A_plan_with_a_label_salon_does_not_give_takes_another()
    {
        var text = "- [ ] [[f2c]] {gate} It lands.\n";

        Assert.Empty(Plans.Oversize(Plans.Read(One, text), Plans.Read(One, text + "- [ ] [[g2d]] Do more.\n") with { Approved = true }));
    }

    [Fact]
    public void A_plan_already_past_the_limit_is_read_ticked_and_rewritten()
    {
        var text = Long(30);
        var plan = Plans.Read(One, text);

        Assert.Empty(Plans.Check(plan));
        Assert.Empty(Plans.Oversize(plan, plan));
        Assert.True(Plans.Read(One, Plans.Tick(One, text, ["ag"])).Find("ag")!.Ticked);
        Assert.True(Plans.Report([plan], [One], [new RewrittenPlan(One, "docs/salon/plans/TST-PL-1-a-plan.md", text)]).Passed);
    }

    [Fact]
    public void A_plan_that_is_not_approved_is_lettered_in_order_unless_a_letter_cannot_move()
    {
        var shuffled = Plans.Read(One, "# A plan\n\nTerritory: src/**\n\n## Steps\n\n- [ ] [[b]] Do a thing.\n- [ ] [[a]] {after b; gate} It lands.\n");
        var (passed, output) = Plans.Report([shuffled], [One]);
        Assert.False(passed);
        Assert.Contains("TST-PL-1: Step b is written where step a belongs.", output, StringComparison.Ordinal);

        var waiting = Plans.Read(Two, "- [ ] [[a]] {after TST-PL-1b; gate} It lands.\n");
        Assert.True(Plans.Report([shuffled, waiting], [One]).Passed);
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
            return Plans.Report([Plans.Read(One, text)], [One], asked: new AskedOfPlan(text, task, threads));
        }

        var (passed, output) = Report("Open");

        Assert.False(passed);
        Assert.Contains("TST-PL-1: Question 4 of TST-TK-1 is answered and has an entry under \"Open\".", output, StringComparison.Ordinal);
        Assert.Equal((true, "1 plan read, nothing refused."), Report("Decided"));
    }

    private static readonly Address Three = Addresses.Parse("TST-PL-3")!.Value;

    private static RewrittenPlan[] Before(params Address[] plans) =>
        [.. plans.Select(p => new RewrittenPlan(p, $"docs/salon/plans/{p}-a-plan.md", Ticked))];

    [Fact]
    public void A_ticked_step_changed_in_the_second_of_two_rewritten_plans_is_refused_by_that_plans_address()
    {
        var (passed, output) = Plans.Report(
            [Plans.Read(One, Ticked), Plans.Read(Two, Ticked.Replace("[x] [[a]] Done.", "[x] [[a]] Done over."))], [One, Two], Before(One, Two));

        Assert.False(passed);
        Assert.StartsWith("TST-PL-2: Ticked step a is changed.", output, StringComparison.Ordinal);
        Assert.EndsWith("2 plans read, 1 refused.", output, StringComparison.Ordinal);
    }

    [Fact]
    public void The_second_of_two_rewritten_plans_is_refused_where_it_names_no_territory()
    {
        var (passed, output) = Plans.Report([Plans.Read(One, Ticked), Plans.Read(Two, NoTerritory)], [One, Two], null);

        Assert.False(passed);
        Assert.StartsWith("TST-PL-2 names no territory", output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_plan_the_task_does_not_write_is_not_held_to_a_rewritten_plans_rules()
    {
        Assert.Equal((true, "3 plans read, nothing refused."),
            Plans.Report([Plans.Read(One, Ticked), Plans.Read(Two, Ticked), Plans.Read(Three, NoGate)], [One, Two], Before(One, Two)));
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
        // The Desk gives `rewrites` to the propose_task tool.
        Assert.Contains("`rewrites`", Desk.Standing("atlas", "f", ["direct", Plans.Workflow]), StringComparison.Ordinal);
        Assert.DoesNotContain("`rewrites`", Desk.Standing("atlas", "f", ["direct"]), StringComparison.Ordinal);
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

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_reviewer_is_excused_an_open_entry_only_for_a_choice_an_earlier_salon_went_on_past(bool wentOnPast)
    {
        var review = new Step { Id = "review", Kind = StepKind.Verify, Role = StepLibrary.Find("review-plan")!.Role, Verifies = ["plan"] };
        var state = TaskState.Fold([
            new TaskStarted { TaskId = "t", WorkflowId = Plans.Workflow, BaseCommit = "c", TaskBranch = "sal/tk-1", Seq = 1 },
            new ChoicesOffered { Seq = 2, StepId = "plan", Attempt = 1, Fork = "Which tables?", Options = [new("a", "One", "here", "little"), new("b", "Two", "there", "much")], Elevated = "a", Why = "smaller", ProceedsMeanwhile = wentOnPast },
        ]);

        var prompt = PromptBuilder.Build(review, 1, state, [], diffPath: "change.diff");

        Assert.Equal(wentOnPast, prompt.Contains("## Choices that salon went on past", StringComparison.Ordinal));
    }
}
