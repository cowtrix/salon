namespace Salon.Core.Tests;

public class PlanSizeTests
{
    private static readonly Address One = new("SAL", "PL", 1);
    private static readonly Address Task = new("SAL", "TK", 7);

    private const string Sized = "- [ ] [[a]] {small} One.\n- [ ] [[b]] {after a; spends, large} Two.\n- [ ] [[c]] Three.\n- [ ] [[d]] {gate} Land.";

    private static PlanDocument Plan(string text) => PlanReadingTests.Plan(text);

    private static (bool, bool)[] Sizes(PlanDocument plan) => [.. plan.Steps.Select(s => (s.Small, s.Large))];

    [Fact]
    public void A_steps_size_is_read_from_its_marks_and_a_step_with_none_has_neither()
    {
        var plan = Plan(Sized);

        Assert.Empty(Plans.Check(plan));
        Assert.Equal([(true, false), (false, true), (false, false), (false, false)], Sizes(plan));
    }

    [Fact]
    public void A_size_written_back_reads_as_it_was()
    {
        var plan = Plan(Sized);

        var written = string.Join('\n', plan.Steps.Select(step => Plans.Render(One, step)));

        Assert.Equal(Sized, written);
        Assert.Equal("- [ ] [[a]] {small, large} One.", Plans.Render(One, plan.Find("a")! with { Large = true }));
    }

    [Theory]
    [InlineData("- [ ] [[a]] One. {small}")]
    [InlineData("- [ ] [[a]] One {spends, large}.")]
    public void A_size_written_after_the_text_is_reported(string line) =>
        Assert.Equal(PlanProblemCode.UnknownMark, Assert.Single(Plan(line).Problems).Code);

    [Theory]
    [InlineData("- [ ] [[a]] {small} One.", "- [x] [[a]] {by SAL-TK-7; small} One.")]
    [InlineData("- [ ] [[a]]\n  {large} One.", "- [x] [[a]] {by SAL-TK-7; large} One.")]
    public void A_ticked_step_keeps_its_size(string text, string ticked) => Assert.Equal(ticked, Plans.TickBy(One, text, ["a"], Task));

    [Fact]
    public void A_proposed_change_of_size_is_written_and_shown()
    {
        var changed = Plans.Change(One, Sized, "- [ ] [[c]] {large} Three.", new Dictionary<string, string>());

        Assert.Equal(["c"], changed.Touched);
        Assert.Equal(Sized.Replace("[[c]] Three.", "[[c]] {large} Three."), changed.Text);
        Assert.Equal(
            ["Changed c, which was: - [ ] [[c]] Three.", "  and would be: - [ ] [[c]] {large} Three."],
            Plans.Difference(Plan(Sized), Plan(changed.Text!)));
    }

    [Fact]
    public void The_record_of_an_approval_keeps_each_steps_size()
    {
        var approved = Plans.AsApproved(One, [.. Plan(Sized).Steps.Select(ApprovedStep.Of)]);

        Assert.Equal(Sizes(Plan(Sized)), Sizes(approved));
        Assert.Empty(Plans.Difference(approved, Plan(Sized)));
    }

    [Fact]
    public void The_page_is_given_each_steps_size_among_its_marks()
    {
        var view = PlanView.Of(Plan(Sized), PlanState.Initial, "Title");
        var world = WorldView.Of([new("demo")], [], [new RepositoryPlan("demo", view)]);

        Assert.Equal(
            ["small", "spends large", "", "gate"],
            world.Nodes.Where(n => n.Kind == NodeKind.PlanStep).Select(n => string.Join(' ', n.Marks)));
    }

    [Fact]
    public void An_approval_logged_with_no_sizes_still_reads()
    {
        var read = (PlanApproved)SalonJson.ParsePlanEvent(
            """{"type":"planApproved","seq":1,"at":"2026-12-02T10:00:00+00:00","plan":"SAL-PL-1","branch":"sal/pl-1","document":"d.md","base":"abc","into":"main","steps":[{"letter":"a","text":"One."}],"budget":1000,"territory":["src/**"]}""");

        var step = Assert.Single(read.Steps);
        Assert.False(step.Small || step.Large);
    }

    [Theory]
    [InlineData("{by SAL-TK-7; large}")]
    [InlineData("{by SAL-TK-7}")]
    public void A_task_may_not_change_the_size_on_its_steps_line(string marks) =>
        Assert.Contains(
            TaskPlanChanges.Refusals(One, Sized, Sized.Replace("- [ ] [[a]] {small}", $"- [x] [[a]] {marks}"), ["a"], Task),
            refusal => refusal.Contains("Step a's line is changed", StringComparison.Ordinal));

    [Fact]
    public void A_rewrite_may_not_change_the_size_of_a_ticked_step()
    {
        var was = Plan("- [x] [[a]] {small} One.\n- [ ] [[b]] {gate} Land.");

        var refusal = Assert.Single(TaskPlanChanges.Unkept(was, Plan("- [x] [[a]] {large} One.\n- [ ] [[b]] {gate} Land.")));

        Assert.StartsWith("Ticked step a is changed.", refusal);
    }

    [Fact]
    public void The_parts_of_a_sized_step_have_no_size_and_its_line_keeps_it()
    {
        const string text = "- [ ] [[a]] {spends, large} Both.\n- [ ] [[b]] {gate} Land.";

        var write = PlanStepTool.Splitting(One, text, "a", """[{ "text": "One.", "built": true }, { "text": "Two." }]""", ["a"], Task);

        Assert.Equal("- [ ] [[a]] {spends, large} Both.\n  - [x] [[a.1]] {by SAL-TK-7; spends} One.\n  - [ ] [[a.2]] {spends} Two.\n- [ ] [[b]] {gate} Land.", write.Text);
        Assert.Empty(Plans.Check(Plan(write.Text!)));
    }
}
