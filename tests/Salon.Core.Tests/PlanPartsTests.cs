namespace Salon.Core.Tests;

public class PlanPartsTests
{
    private static readonly Address One = new("SAL", "PL", 1);

    private static PlanDocument Plan(string text) => PlanReadingTests.Plan(text);

    private static PlanProblemCode[] Codes(string text) => [.. Plans.Check(Plan(text)).Select(p => p.Code)];

    private const string Split = """
        - [ ] [[f2c]] {after a} `salon retry --after` takes a task or a proposal.
          - [x] [[f2c.1]] {by SAL-TK-104} A task's address.
          - [ ] [[f2c.2]] {after SAL-PL-2b} A proposal's address.
        - [ ] [[f2d]] {after f2c; gate} Land.
        """;

    [Fact]
    public void A_step_may_be_split_into_parts_written_beneath_it()
    {
        var plan = Plan("- [x] [[a]] First.\n" + Split);

        Assert.Empty(Plans.Check(plan));
        Assert.Equal(["a", "f2c", "f2c.1", "f2c.2", "f2d"], plan.Steps.Select(s => s.Letter));
        Assert.Equal(["f2c.1", "f2c.2"], plan.PartsOf("f2c").Select(p => p.Letter));
        Assert.Empty(plan.PartsOf("a"));

        var built = plan.Find("f2c.1")!;
        Assert.Equal("f2c", built.Of);
        Assert.True(built.Ticked);
        Assert.Equal(new Address("SAL", "TK", 104), built.By);
        Assert.Equal("A task's address.", built.Text);

        var left = plan.Find("f2c.2")!;
        Assert.False(left.Ticked);
        Assert.Null(left.By);
        Assert.Equal([new After(new("SAL", "PL", 2), "b")], left.After);

        Assert.Null(plan.Find("f2c")!.Of);
        Assert.False(plan.Find("f2c")!.Ticked);
    }

    [Fact]
    public void A_step_with_parts_is_ticked_when_every_part_is()
    {
        var plan = Plan("- [ ] [[c]] Both.\n  - [x] [[c.1]] One.\n  - [x] [[c.2]] Two.\n- [ ] [[d]] {gate} Land.");

        Assert.True(plan.Find("c")!.Ticked);
        Assert.Empty(Plans.Check(plan));
    }

    [Fact]
    public void A_part_is_addressed_after_its_steps_letter()
    {
        Assert.Equal(new StepAddress(One, "f2c.1"), Addresses.ParseStep("sal-pl-1F2C.1"));
        Assert.Equal("SAL-PL-1c.12", Addresses.ParseStep("SAL-PL-1c.12")!.Value.ToString());
        Assert.Equal(new After(One, "c.2"), Addresses.ParseAfter("SAL-PL-1c.2"));
        Assert.Equal([new After(One, "c.1")], Plan("- [ ] [[c]] Both.\n  - [ ] [[c.1]] One.\n- [ ] [[d]] {after c.1; gate} Land.").Find("d")!.After);
    }

    [Theory]
    [InlineData("SAL-PL-1c.")]
    [InlineData("SAL-PL-1c.0")]
    [InlineData("SAL-PL-1c.01")]
    [InlineData("SAL-PL-1c.123")]
    [InlineData("SAL-PL-1c.1.1")]
    [InlineData("SAL-PL-1c.a")]
    [InlineData("SAL-PL-1.1")]
    public void What_is_not_a_part_is_not_read_as_one(string text) => Assert.Null(Addresses.ParseStep(text));

    [Theory]
    [InlineData("- [ ] [[c.1]] Under nothing.\n- [ ] [[d]] {gate} Land.", PlanProblemCode.BadPart)]
    [InlineData("- [ ] [[c]] One.\n- [ ] [[d]] Two.\n  - [ ] [[c.1]] Under d.\n- [ ] [[e]] {gate} Land.", PlanProblemCode.BadPart)]
    [InlineData("- [ ] [[c]] One.\n  - [ ] [[c.1]] {gate} A gate.\n- [ ] [[e]] {gate} Land.", PlanProblemCode.BadPart)]
    [InlineData("- [ ] [[c]] One.\n  - [ ] [[c.1]] {dropped} Dropped.\n- [ ] [[e]] {gate} Land.", PlanProblemCode.BadPart)]
    [InlineData("- [ ] [[c]] {gate} A gate.\n  - [ ] [[c.1]] One.\n- [ ] [[e]] {gate} Land.", PlanProblemCode.BadPart)]
    [InlineData("- [ ] [[c]] {plan} A plan.\n  - [ ] [[c.1]] One.\n- [ ] [[e]] {gate} Land.", PlanProblemCode.BadPart)]
    [InlineData("- [ ] [[c]] One.\n  - [ ] [[c.1.1]] Too deep.\n- [ ] [[e]] {gate} Land.", PlanProblemCode.BadLetter)]
    [InlineData("- [ ] [[c]] One.\n  - [ ] [[c.0]] Nought.\n- [ ] [[e]] {gate} Land.", PlanProblemCode.BadLetter)]
    [InlineData("- [ ] [[c]] One.\n  - [ ] [[c.1]] One.\n  - [ ] [[c.1]] Again.\n- [ ] [[e]] {gate} Land.", PlanProblemCode.LetterTwice)]
    [InlineData("- [ ] [[c]] One.\n  - [ ] [[c.1]] {after c} Its own step.\n- [ ] [[e]] {gate} Land.", PlanProblemCode.Itself)]
    [InlineData("- [x] [[c]] Ticked.\n  - [x] [[c.1]] One.\n  - [ ] [[c.2]] Two.\n- [ ] [[e]] {gate} Land.", PlanProblemCode.PartsUnticked)]
    [InlineData("- [x] [[c]] {by SAL-PL-2} A plan.\n- [ ] [[e]] {gate} Land.", PlanProblemCode.BadBy)]
    [InlineData("- [x] [[c]] {by SAL-TK-1; by SAL-TK-2} Twice.\n- [ ] [[e]] {gate} Land.", PlanProblemCode.BadBy)]
    [InlineData("- [x] [[c]] {by sal-tk-1} Not written one way.\n- [ ] [[e]] {gate} Land.", PlanProblemCode.BadBy)]
    [InlineData("- [ ] [[c]] {by SAL-TK-1} Not ticked.\n- [ ] [[e]] {gate} Land.", PlanProblemCode.BadBy)]
    public void What_cannot_hold_of_parts_and_by_is_refused(string text, PlanProblemCode code) => Assert.Equal([code], Codes(text));

    [Fact]
    public void Ticking_a_steps_last_part_ticks_the_step_and_a_step_with_parts_is_ticked_by_nothing_else()
    {
        const string text = "- [ ] [[c]] Both, with [ ] in it.\n  - [x] [[c.1]] One.\n  - [ ] [[c.2]] Two.\n- [ ] [[d]] {gate} Land.";

        Assert.Equal(text, Plans.Tick(One, text, ["c"]));

        var ticked = Plans.Tick(One, text, ["c.2"]);
        Assert.Equal("- [x] [[c]] Both, with [ ] in it.\n  - [x] [[c.1]] One.\n  - [x] [[c.2]] Two.\n- [ ] [[d]] {gate} Land.", ticked);
        Assert.Empty(Plans.Check(Plan(ticked)));
    }

    [Fact]
    public void A_part_is_written_back_indented_beneath_its_step_and_by_only_with_its_tick()
    {
        var plan = Plan(Split);

        Assert.Equal("  - [x] [[f2c.1]] {by SAL-TK-104} A task's address.", Plans.Render(One, plan.Find("f2c.1")!));
        Assert.Equal("  - [ ] [[f2c.1]] A task's address.", Plans.Render(One, plan.Find("f2c.1")! with { Ticked = false }));
        Assert.Equal("  - [ ] [[f2c.2]] {after SAL-PL-2b} A proposal's address.", Plans.Render(One, plan.Find("f2c.2")!));
        Assert.Equal("f2c", Plans.AsApproved(One, [.. plan.Steps.Select(ApprovedStep.Of)]).Find("f2c.2")!.Of);
    }

    [Fact]
    public void What_is_written_back_reads_as_the_same_steps()
    {
        var plan = Plan("- [x] [[a]] First.\n- [ ] [[b]] {after a, SAL-PL-2b; human, spends} Second.\n" + Split);

        var read = Plan(string.Join('\n', plan.Steps.Select(step => Plans.Render(One, step))));
        Assert.Empty(read.Problems);
        Assert.Equal(plan.Steps.Select(Plain), read.Steps.Select(Plain));

        static object Plain(PlanStep s) => (s.Letter, s.Of, s.Ticked, s.By, string.Join(",", s.After), s.Human, s.Spends, s.Gate, s.Text);
    }

    [Theory]
    [InlineData("- [ ] [[a]]{gate} Land.", null)]
    [InlineData("- [ ] [[]] One.\n- [ ] [[e]] {gate} Land.", PlanProblemCode.BadLetter)]
    [InlineData("- [ ] [[a b]] One.\n- [ ] [[e]] {gate} Land.", PlanProblemCode.BadLetter)]
    public void A_steps_label_is_what_its_brackets_hold_and_its_marks_need_no_space_before_them(string text, PlanProblemCode? code) =>
        Assert.Equal(code is { } refused ? [refused] : [], Codes(text));

    [Fact]
    public void A_by_must_name_a_task_of_the_repository_where_its_tasks_are_known()
    {
        PlanDocument[] plans = [Plan(Split)];

        Assert.Equal([PlanProblemCode.UnknownTask], Plans.CheckTogether(plans, new HashSet<Address> { new("SAL", "TK", 7) }).Problems.Where(p => p.Letter == "f2c.1").Select(p => p.Code));
        Assert.DoesNotContain(Plans.CheckTogether(plans, new HashSet<Address> { new("SAL", "TK", 104) }).Problems, p => p.Letter == "f2c.1");
    }

    [Fact]
    public void A_task_is_for_a_part_and_not_for_a_step_that_is_split()
    {
        PlanDocument[] plans = [Plan(Split)];

        var (steps, refusal) = Plans.ForTask(["sal-pl-1F2C.2"], "SAL", plans);
        Assert.Null(refusal);
        Assert.Equal(["SAL-PL-1f2c.2"], steps);
        Assert.Contains("split into parts", Plans.ForTask(["SAL-PL-1f2c"], "SAL", plans).Refusal);
        Assert.Contains("done already", Plans.ForTask(["SAL-PL-1f2c.1"], "SAL", plans).Refusal);
    }
}
