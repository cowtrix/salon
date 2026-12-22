namespace Salon.Core.Tests;

public class PlanStepToolTests
{
    private static readonly Address One = new("SAL", "PL", 1);
    private static readonly Address Task = new("SAL", "TK", 7);

    private static readonly string Text = """
        # A plan

        - [x] [[a]] First.
        - [ ] [[b]] {after a; spends} Second,
              running on.
        - [ ] [[c]] Third.
          - [x] [[c.1]] {by SAL-TK-3} One.
          - [ ] [[c.2]] {after a} Two.
        - [ ] [[d]] {gate} Land.
        """.Replace("\r\n", "\n");

    private static PlanStepWrite Tick(string given, params string[] steps) => PlanStepTool.Ticking(One, Text, given, steps, Task);

    private static PlanStepWrite Split(string given, string parts, params string[] steps) => PlanStepTool.Splitting(One, Text, given, parts, steps, Task);

    /// <summary>The write was made, and is what the task may keep.</summary>
    private static PlanDocument Kept(PlanStepWrite write, params string[] steps)
    {
        Assert.NotNull(write.Text);
        Assert.Empty(TaskPlanChanges.Refusals(One, Text, write.Text, steps, Task));
        return PlanReadingTests.Plan(write.Text);
    }

    [Fact]
    public void A_tick_names_the_task_and_leaves_the_rest_of_the_steps_lines_as_they_were()
    {
        var write = Tick("b", "b");

        var plan = Kept(write, "b");
        Assert.Equal(Text.Replace("- [ ] [[b]] {after a; spends} Second,", "- [x] [[b]] {after a; by SAL-TK-7; spends} Second,"), write.Text);
        Assert.Equal(Task, plan.Find("b")!.By);
        Assert.Equal("Step b is ticked, by SAL-TK-7.", write.Said);
    }

    [Fact]
    public void A_step_is_named_by_its_letter_or_its_address()
    {
        Assert.NotNull(Tick("sal-pl-1B", "b").Text);
        Assert.NotNull(Tick(" B ", "b").Text);
    }

    [Fact]
    public void Ticking_a_steps_last_part_ticks_the_step()
    {
        var write = Tick("c.2", "c.2");

        var plan = Kept(write, "c.2");
        Assert.True(plan.Find("c")!.Ticked);
        Assert.StartsWith("- [x] [[c]] Third.", write.Text!.Split('\n')[5]);
        Assert.Equal("Part c.2 is ticked, by SAL-TK-7, and with it step c, every part of which is ticked.", write.Said);
    }

    [Fact]
    public void A_task_that_ticks_its_own_tick_again_succeeds_and_changes_nothing_but_may_not_split_it()
    {
        var ticked = Tick("b", "b").Text!;

        var again = PlanStepTool.Ticking(One, ticked, "b", ["b"], Task);
        var split = PlanStepTool.Splitting(One, ticked, "b", """[{ "text": "One.", "built": true }, { "text": "Two." }]""", ["b"], Task);

        Assert.Equal((ticked, "Step b was ticked already, by SAL-TK-7."), (again.Text, again.Said));
        Assert.Null(split.Text);
        Assert.StartsWith("Step b is ticked already.", split.Said);
    }

    // c.1 is ticked by another task, a by hand.
    [Theory]
    [InlineData("c", new[] { "c" }, "Step c is split into parts. Tick the parts the task built")]
    [InlineData("c.1", new[] { "c" }, "Part c.1 is ticked already.")]
    [InlineData("a", new[] { "a" }, "Step a is ticked already.")]
    [InlineData("b", new[] { "c.2" }, "Step b is not this task's. This task builds SAL-PL-1c.2, and their parts.")]
    [InlineData("e", new[] { "b" }, "SAL-PL-1 has no step e.")]
    [InlineData("SAL-PL-2b", new[] { "b" }, "'SAL-PL-2b' is not a step of SAL-PL-1.")]
    [InlineData("b!", new[] { "b" }, "'b!' is not a step of SAL-PL-1.")]
    public void What_is_not_the_tasks_to_tick_is_refused_and_said(string given, string[] steps, string said)
    {
        var write = Tick(given, steps);

        Assert.Null(write.Text);
        Assert.StartsWith(said, write.Said);
    }

    [Fact]
    public void A_split_writes_parts_beneath_the_step_marked_as_it_is_with_what_is_built_ticked()
    {
        var write = Split("b", """[{ "text": "The half built.", "built": true }, { "text": "The half left.", "after": ["SAL-PL-2a", "c"] }]""", "b");

        var plan = Kept(write, "b");
        Assert.Contains("      running on.\n  - [x] [[b.1]] {by SAL-TK-7; spends} The half built.\n  - [ ] [[b.2]] {after SAL-PL-2a, c; spends} The half left.\n- [ ] [[c]]", write.Text);
        Assert.False(plan.Find("b")!.Ticked);
        Assert.Equal([new After(new("SAL", "PL", 2), "a"), new After(One, "c")], plan.Find("b.2")!.After);
        Assert.Equal($"Step b is written as parts: b.1 (ticked, by SAL-TK-7), b.2.", write.Said);
    }

    [Fact]
    public void A_part_split_again_keeps_its_letter_for_its_first_part_and_what_it_came_after_for_all()
    {
        var write = Split("c.2", """[{ "text": "Two, its first half.", "built": true }, { "text": "Two, its second half.", "after": "c.1" }]""", "c.2");

        var plan = Kept(write, "c.2");
        Assert.Equal(["c.1", "c.2", "c.3"], plan.PartsOf("c").Select(p => p.Letter));
        Assert.Equal([new After(One, "a")], plan.Find("c.2")!.After);
        Assert.Equal([new After(One, "a"), new After(One, "c.1")], plan.Find("c.3")!.After);
        Assert.Equal(Task, plan.Find("c.2")!.By);
    }

    [Fact]
    public void A_document_written_with_carriage_returns_keeps_them()
    {
        var crlf = Text.Replace("\n", "\r\n");

        var write = PlanStepTool.Splitting(One, crlf, "b", """[{ "text": "Built.", "built": true }, { "text": "Left." }]""", ["b"], Task);

        Assert.DoesNotContain(write.Text!.Replace("\r\n", ""), c => c == '\n');
        Assert.Empty(TaskPlanChanges.Refusals(One, crlf, write.Text!, ["b"], Task));
    }

    [Theory]
    [InlineData("b", "not json", "Give the parts as an array")]
    [InlineData("b", """{ "text": "One." }""", "Give the parts as an array")]
    [InlineData("b", """[{ "text": "One.", "after": 3 }, { "text": "Two." }]""", "Give the parts as an array")]
    [InlineData("b", """[{ "text": "One." }]""", "Give 2 to 9 parts.")]
    [InlineData("b", """[{ "text": "1" }, { "text": "2" }, { "text": "3" }, { "text": "4" }, { "text": "5" }, { "text": "6" }, { "text": "7" }, { "text": "8" }, { "text": "9" }, { "text": "10" }]""", "Give 2 to 9 parts.")]
    [InlineData("b", """[{ "text": "One.", "built": true }, { "text": "Two.", "built": true }]""", "Every part is built. Tick step b instead.")]
    [InlineData("b", """[{ "text": "" }, { "text": "Two." }]""", "Part 1 needs its text")]
    [InlineData("b", """[{ "text": "One." }, { "text": "{gate} Two." }]""", "Part 2 needs its text")]
    [InlineData("b", """[{ "text": "One.", "after": ["SAL-PL-1"] }, { "text": "Two." }]""", "A part comes after 'SAL-PL-1', which is not")]
    [InlineData("b", """[{ "text": "One.", "after": ["nothing here"] }, { "text": "Two." }]""", "A part comes after 'nothing here', which is not")]
    [InlineData("c", """[{ "text": "One." }, { "text": "Two." }]""", "Step c is split already. Tick or split one of its parts.")]
    [InlineData("c.1", """[{ "text": "One." }, { "text": "Two." }]""", "Part c.1 is ticked already.")]
    [InlineData("d", """[{ "text": "One." }, { "text": "Two." }]""", "Step d is not this task's.")]
    [InlineData("a", """[{ "text": "One." }, { "text": "Two." }]""", "Step a is ticked already.")]
    [InlineData("b", """[{ "text": "One.\u0007" }, { "text": "Two." }]""", "Part 1 needs its text")]
    public void A_split_that_cannot_be_made_is_refused_and_said(string given, string parts, string said)
    {
        var write = Split(given, parts, "a", "b", "c");

        Assert.Null(write.Text);
        Assert.StartsWith(said, write.Said);
    }

    [Fact]
    public void A_part_whose_text_plan_check_would_refuse_is_refused_with_what_the_check_says()
    {
        const string text = "- [ ] [[b]] Second.\n- [ ] [[d]] {gate} Land.";

        var write = PlanStepTool.Splitting(One, text, "b", """[{ "text": "One.", "built": true }, { "text": "Left. {human}" }]""", ["b"], Task);

        Assert.Null(write.Text);
        Assert.StartsWith("Step b.2 has its marks after its text, where they are not read.", write.Said);
    }

    [Fact]
    public void A_part_numbered_past_what_a_label_holds_is_refused_and_said()
    {
        const string text = "- [ ] [[c]] Third.\n  - [ ] [[c.99]] Late.\n- [ ] [[d]] {gate} Land.";

        var write = PlanStepTool.Splitting(One, text, "c.99", """[{ "text": "One.", "built": true }, { "text": "Two." }]""", ["c.99"], Task);

        Assert.Null(write.Text);
        Assert.Contains("has the letter 'c.100', which is not a step's", write.Said);
    }

    [Fact]
    public void A_tick_keeps_carriage_returns_and_a_step_whose_marks_are_beneath_its_label_is_written_again_whole()
    {
        var crlf = Text.Replace("\n", "\r\n");
        var ticked = PlanStepTool.Ticking(One, crlf, "b", ["b"], Task).Text!;
        Assert.Equal(crlf.Replace("- [ ] [[b]] {after a; spends}", "- [x] [[b]] {after a; by SAL-TK-7; spends}"), ticked);

        const string beneath = "- [ ] [[b]]\n      {after a} Second.\n- [ ] [[d]] {gate} Land.";
        var write = PlanStepTool.Ticking(One, beneath, "b", ["b"], Task);
        Assert.Equal("- [x] [[b]] {after a; by SAL-TK-7} Second.\n- [ ] [[d]] {gate} Land.", write.Text);
        Assert.Empty(TaskPlanChanges.Refusals(One, beneath, write.Text!, ["b"], Task));
    }

    [Fact]
    public void A_step_the_task_ticked_may_be_unticked_and_then_split_and_the_document_is_one_the_task_may_keep()
    {
        var ticked = Tick("b", "b").Text!;

        var untick = PlanStepTool.Unticking(One, ticked, "b", ["b"], Task);
        var split = PlanStepTool.Splitting(One, untick.Text!, "b", """[{ "text": "One.", "built": true }, { "text": "Two." }]""", ["b"], Task);

        Assert.Equal((Text, "Step b is unticked."), (untick.Text, untick.Said));
        Assert.Empty(TaskPlanChanges.Refusals(One, Text, split.Text!, ["b"], Task));
        Assert.Equal(Task, PlanReadingTests.Plan(split.Text!).Find("b.1")!.By);
    }

    [Fact]
    public void Unticking_the_last_ticked_part_unticks_the_step_it_ticked()
    {
        var ticked = Tick("c.2", "c.2").Text!;

        var untick = PlanStepTool.Unticking(One, ticked, "c.2", ["c.2"], Task);

        Assert.Equal((Text, "Part c.2 is unticked, and with it step c."), (untick.Text, untick.Said));
        Assert.Empty(TaskPlanChanges.Refusals(One, Text, untick.Text!, ["c.2"], Task));
    }

    // c.1 is ticked by another task, a by hand, b is not ticked.
    [Theory]
    [InlineData("c.1", new[] { "c" }, "Part c.1 is ticked, but not by SAL-TK-7.")]
    [InlineData("a", new[] { "a" }, "Step a is ticked, but not by SAL-TK-7.")]
    [InlineData("b", new[] { "c.2" }, "Step b is not this task's.")]
    [InlineData("c", new[] { "c" }, "Step c is split into parts.")]
    public void What_is_not_the_tasks_tick_to_take_back_is_refused_and_said(string given, string[] steps, string said)
    {
        var write = PlanStepTool.Unticking(One, Text, given, steps, Task);

        Assert.Null(write.Text);
        Assert.StartsWith(said, write.Said);
    }

    [Fact]
    public void Unticking_what_is_not_ticked_changes_nothing_and_says_so()
    {
        var write = PlanStepTool.Unticking(One, Text, "b", ["b"], Task);

        Assert.Equal((Text, "Step b is not ticked, so nothing is unticked."), (write.Text, write.Said));
    }

    [Fact]
    public void A_tick_that_was_in_the_document_when_the_task_began_may_not_be_taken_back_but_the_tasks_own_may()
    {
        var own = Tick("b", "b").Text!;

        Assert.Empty(TaskPlanChanges.Refusals(One, Text, Text, ["b"], Task));
        Assert.NotEmpty(TaskPlanChanges.Refusals(One, own, Text, ["b"], Task));
        Assert.NotEmpty(TaskPlanChanges.Refusals(One, Text, Text.Replace("- [x] [[c.1]] {by SAL-TK-3}", "- [ ] [[c.1]] {by SAL-TK-3}"), ["c.2"], Task));
    }

    [Fact]
    public void Ticking_by_a_task_names_it_on_each_step_and_part_and_leaves_one_split_ticked_or_not_a_step_alone()
    {
        var ticked = Plans.TickBy(One, Text, ["b", "c", "c.2", "a", "z"], Task);

        Assert.Equal(
            Text.Replace("- [ ] [[b]] {after a; spends}", "- [x] [[b]] {after a; by SAL-TK-7; spends}")
                .Replace("- [ ] [[c.2]] {after a}", "- [x] [[c.2]] {after a; by SAL-TK-7}")
                .Replace("- [ ] [[c]] Third.", "- [x] [[c]] Third."),
            ticked);
        Assert.Equal(Text, Plans.TickBy(One, Text, ["c", "a"], Task));

        const string beneath = "- [ ] [[a]]\r\n      {after b} One.\r\n- [ ] [[b]] Two.\r\n- [ ] [[d]] {gate} Land.";
        Assert.Equal("- [x] [[a]] {after b; by SAL-TK-7} One.\r\n- [x] [[b]] {by SAL-TK-7} Two.\r\n- [ ] [[d]] {gate} Land.", Plans.TickBy(One, beneath, ["a", "b"], Task));
    }

    [Fact]
    public void A_task_that_split_a_step_is_said_to_have_written_its_parts_and_one_that_only_ticked_is_not()
    {
        var split = Split("b", """[{ "text": "The half built.", "built": true }, { "text": "The half left." }]""", "b").Text!;
        var again = Split("c.2", """[{ "text": "Two, built.", "built": true }, { "text": "Two, left." }]""", "c.2").Text!;

        Assert.Equal(["  - [x] [[b.1]] {by SAL-TK-7; spends} The half built.", "  - [ ] [[b.2]] {spends} The half left."], TaskPlanChanges.Split(One, Text, split));
        Assert.Equal(["  - [x] [[c.1]] {by SAL-TK-3} One.", "  - [x] [[c.2]] {after a; by SAL-TK-7} Two, built.", "  - [ ] [[c.3]] {after a} Two, left."], TaskPlanChanges.Split(One, Text, again));
        Assert.Empty(TaskPlanChanges.Split(One, Text, Tick("c.2", "c.2").Text!));
        Assert.Empty(TaskPlanChanges.Split(One, Text, Text));
    }

    [Fact]
    public void The_tool_is_offered_to_an_author_that_writes_whose_task_builds_steps_of_a_plan()
    {
        var author = new Step { Id = "a", Kind = StepKind.Author, WriteScope = ["src/**"] };
        var reader = author with { WriteScope = [] };
        var reviewer = new Step { Id = "r", Kind = StepKind.Verify };

        Assert.Contains(PlanStepTool.Tool, Rights.ToolsOf(new SalonConfig(), author, checks: false, naming: false, planSteps: true));
        Assert.DoesNotContain(PlanStepTool.Tool, Rights.ToolsOf(new SalonConfig(), author, checks: false, naming: false));
        Assert.DoesNotContain(PlanStepTool.Tool, Rights.ToolsOf(new SalonConfig(), reader, checks: false, naming: false, planSteps: true));
        Assert.DoesNotContain(PlanStepTool.Tool, Rights.ToolsOf(new SalonConfig(), reviewer, checks: false, naming: false, planSteps: true));
    }
}
