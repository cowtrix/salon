using System.Text.Json;

namespace Salon.Core.Tests;

public class StepAddressTests
{
    private static readonly Address One = new("SAL", "PL", 1);

    [Theory]
    [InlineData("sal-pl-1a", "a")]
    [InlineData("SAL-PL-1A", "a")]
    [InlineData("SAL-PL-001z", "z")]
    [InlineData("SAL-PL-1i", "i")]
    [InlineData("SAL-PL-1f2c", "f2c")]
    public void A_step_is_read_in_either_case_and_written_one_way(string text, string letter)
    {
        var step = Addresses.ParseStep(text);

        Assert.Equal(new StepAddress(One, letter), step);
        Assert.Equal($"SAL-PL-1{letter}", step!.Value.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("SAL-PL-1")]
    [InlineData("SAL-TK-1a")]
    [InlineData("SAL-PL-a")]
    [InlineData("SAL-PL-1/a")]
    [InlineData("SAL-PL-1f2.c")]
    [InlineData("SAL-PL-1abcdefghj")]
    [InlineData("SAL-PL")]
    public void What_is_not_a_step_is_not_read_as_one(string? text) => Assert.Null(Addresses.ParseStep(text));

    [Theory]
    [InlineData("SAL-PL-1a")]
    [InlineData("sal-pl-1")]
    public void An_address_is_still_read_strictly_and_never_as_a_step(string text) => Assert.Null(Addresses.Parse(text));

    [Fact]
    public void What_a_step_may_come_after_is_a_task_a_plan_or_a_step()
    {
        Assert.Equal(new After(new("SAL", "TK", 7), null), Addresses.ParseAfter("sal-tk-7"));
        Assert.Equal(new After(new("SAL", "PL", 2), null), Addresses.ParseAfter("SAL-PL-2"));
        Assert.Equal(new After(new("SAL", "PL", 2), "c"), Addresses.ParseAfter("SAL-PL-2c"));
        Assert.Equal("SAL-PL-2c", Addresses.ParseAfter("sal-pl-2C")!.Value.ToString());
        Assert.Equal(new After(new("SAL", "PL", 25), "f2c"), Addresses.ParseAfter("SAL-PL-25f2c"));
        Assert.Null(Addresses.ParseAfter("SAL-TK-7a"));
        Assert.Null(Addresses.ParseAfter("SAL-TK-7f2c"));
        Assert.Null(Addresses.ParseAfter("b"));
        Assert.Null(Addresses.ParseAfter("SAL-TK-7/implement"));
    }

    [Fact]
    public void The_letters_leave_out_i_l_and_o_and_go_on_to_two()
    {
        Assert.Equal(23, StepLetters.Alphabet.Length);
        Assert.DoesNotContain(StepLetters.Alphabet, c => c is 'i' or 'l' or 'o');
        Assert.Equal("a", StepLetters.At(1));
        Assert.Equal("j", StepLetters.At(9));
        Assert.Equal("z", StepLetters.At(23));
        Assert.Equal("aa", StepLetters.At(24));
        Assert.Equal("ab", StepLetters.At(25));
        Assert.Equal("ba", StepLetters.At(47));
        for (var i = 1; i < 2000; i++)
        {
            Assert.Equal(i, StepLetters.Index(StepLetters.At(i)));
        }

        Assert.Equal(0, StepLetters.Index("i"));
        Assert.Equal(0, StepLetters.Index("A"));
        Assert.Equal(0, StepLetters.Index(""));
    }

    [Fact]
    public void The_next_letter_is_after_the_furthest_used_so_none_comes_back()
    {
        Assert.Equal("a", StepLetters.Next([]));
        Assert.Equal("d", StepLetters.Next(["a", "c"]));
        Assert.Equal("j", StepLetters.Next(["h"]));
        Assert.Equal("aa", StepLetters.Next(["z", "b"]));
    }
}

public class PlanReadingTests
{
    private static readonly Address One = new("SAL", "PL", 1);
    private static readonly Address Two = new("SAL", "PL", 2);

    internal static PlanDocument Plan(string text, int number = 1) => Plans.Read(new("SAL", "PL", number), text.Replace("\r\n", "\n"));

    [Fact]
    public void A_step_line_gives_its_letter_tick_text_what_it_comes_after_and_its_marks()
    {
        var plan = Plan("""
            # A plan

            Prose that mentions `- [ ] [[a]] text` is not a step.

            - [x] [[a]] Addresses are read.
            - [ ] [[b]] {after a} The check
              runs over every plan.
            - [ ] [[c]] {after a, SAL-PL-2c, sal-tk-7, SAL-PL-3; human, spends} Decide.
            - [ ] [[d]] {plan} Plan the rest.
            - [ ] [[e]] {dropped} Not wanted.
            - [ ] [[f]] {after b; gate} Land.
            """);

        Assert.Empty(plan.Problems);
        Assert.Equal(["a", "b", "c", "d", "e", "f"], plan.Steps.Select(s => s.Letter));
        Assert.True(plan.Find("a")!.Ticked);
        Assert.False(plan.Find("b")!.Ticked);
        Assert.Equal("The check runs over every plan.", plan.Find("b")!.Text);
        Assert.Equal([new After(One, "a")], plan.Find("b")!.After);
        var c = plan.Find("c")!;
        Assert.Equal([new After(One, "a"), new After(Two, "c"), new After(new("SAL", "TK", 7), null), new After(new("SAL", "PL", 3), null)], c.After);
        Assert.True(c.Human && c.Spends && !c.Gate && !c.Runs);
        Assert.True(plan.Find("d")!.Planning);
        Assert.True(plan.Find("e")!.Dropped);
        Assert.True(plan.Find("f")!.Gate);
        Assert.Equal(5, plan.Find("a")!.Line);
    }

    [Fact]
    public void A_steps_letter_may_carry_its_group()
    {
        var plan = Plan("""
            - [x] [[f1i]] Told.
            - [ ] [[f2c]] {after f1i, SAL-PL-2p10} Waits.
            - [ ] [[f2d]] {after f2c, SAL-PL-1f1i; gate} Land.
            """);

        Assert.Empty(plan.Problems);
        Assert.Equal(["f1i", "f2c", "f2d"], plan.Steps.Select(s => s.Letter));
        Assert.Equal([new After(One, "f1i"), new After(Two, "p10")], plan.Find("f2c")!.After);
        Assert.Equal(["f2c", "f1i"], plan.WaitsOn(plan.Find("f2d")!));
    }

    [Fact]
    public void A_step_of_its_own_plan_named_in_full_is_the_same_as_its_letter()
    {
        var plan = Plan("- [ ] [[a]] One.\n- [ ] [[b]] {after SAL-PL-1a; gate} Land.");

        Assert.Equal([new After(One, "a")], plan.Find("b")!.After);
        Assert.Empty(Plans.Check(plan));
    }

    [Fact]
    public void A_list_item_that_is_a_link_or_has_no_box_is_not_a_checkbox()
    {
        var plan = Plan("- [x](http://example.com) a link\n- [x][1] see the note\n- plain\n- [docs] bracketed\n~~~\n- [ ] fenced\n~~~\n- [ ] [[a]] {gate} Land.");

        Assert.Empty(plan.Problems);
        Assert.Equal(["a"], plan.Steps.Select(s => s.Letter));
    }

    [Theory]
    [InlineData("```\n~~~\n- [ ] [[a]] Inside.\n```")]
    [InlineData("````\n```\n- [ ] [[a]] Inside.\n```\n- [ ] [[b]] Still inside.\n````")]
    [InlineData("~~~\n```\n- [ ] [[a]] Inside.\n~~~")]
    [InlineData("```md\n- [ ] [[a]] Inside.\n``` not a close\n- [ ] [[b]] Inside.\n```")]
    public void A_fence_is_closed_only_by_its_own_mark_as_long_and_alone(string block)
    {
        var plan = Plan(block.Replace("\\n", "\n") + "\n- [ ] [[z]] {gate} Land.");

        Assert.Equal(["z"], plan.Steps.Select(s => s.Letter));
        Assert.Empty(plan.Problems);
    }

    [Fact]
    public void Marks_and_text_may_run_on_over_the_lines_beneath_a_step()
    {
        var plan = Plan("- [ ] [[a]] One.\n- [ ] [[c]] {after a, SAL-PL-3,\n  SAL-TK-5; human}\n  Ask the person\n  about it.\n\n  Not part of it.\n- [ ] [[d]] {gate} Land.");

        var c = plan.Find("c")!;
        Assert.Empty(plan.Problems);
        Assert.True(c.Human);
        Assert.Equal(["SAL-PL-1a", "SAL-PL-3", "SAL-TK-5"], c.After.Select(a => a.ToString()));
        Assert.Equal("Ask the person about it.", c.Text);
        Assert.Equal(2, c.Line);
    }

    [Fact]
    public void A_step_written_with_its_label_in_bold_is_refused_and_told_the_form()
    {
        var problem = Assert.Single(Plan("- [ ] **a** (gate) Land.").Problems);

        Assert.Equal(PlanProblemCode.NotAStep, problem.Code);
        Assert.Equal("Line 1 is a checkbox that is not a step: its label is in bold. A step is written `- [ ] [[a]] {after b; human} text`.", problem.Message);
    }

    [Fact]
    public void Marks_that_are_opened_and_never_closed_are_reported()
    {
        var problem = Assert.Single(Plan("- [ ] [[a]] {after b; human\n- [ ] [[b]] {gate} Land.").Problems);

        Assert.Equal((PlanProblemCode.UnknownMark, "a", 1), (problem.Code, problem.Letter, problem.Line));
    }

    [Theory]
    [InlineData("````\n- [ ] [[a]] Inside.\n```\n- [ ] [[b]] {gate} Land.", 1)]
    [InlineData("- [ ] [[a]] One.\n~~~\n- [ ] [[b]] {gate} Land.", 2)]
    public void A_block_that_is_never_closed_is_reported_with_the_line_it_opened_on(string text, int line)
    {
        var problem = Assert.Single(Plan(text).Problems);

        Assert.Equal((PlanProblemCode.OpenFence, line), (problem.Code, problem.Line));
    }

    [Fact]
    public void A_line_that_begins_with_a_span_of_code_opens_no_block()
    {
        var plan = Plan("```salon plan check``` prints what is refused.\n- [ ] [[a]] {gate} Land.");

        Assert.Empty(plan.Problems);
        Assert.Equal(["a"], plan.Steps.Select(s => s.Letter));
    }

    [Theory]
    [InlineData("- [ ] [[a]] Land it. {after b; gate}")]
    [InlineData("- [ ] [[a]] Ask them {human}.")]
    [InlineData("- [ ] [[a]] Land it {gate, spends}")]
    public void Marks_written_after_the_text_are_reported(string line)
    {
        var problem = Assert.Single(Plan(line).Problems);

        Assert.Equal((PlanProblemCode.UnknownMark, "a"), (problem.Code, problem.Letter));
    }

    [Fact]
    public void Text_that_ends_in_other_brackets_is_only_text() =>
        Assert.Empty(Plan("- [ ] [[a]] {gate} Land the plan (the whole of it).\n").Problems);

    [Theory]
    [InlineData("- [ ] **P1. A step** of the old kind.", PlanProblemCode.NotAStep)]
    [InlineData("- [ ] plain", PlanProblemCode.NotAStep)]
    [InlineData("+ [ ] [[a]] A plus.", PlanProblemCode.NotAStep)]
    [InlineData("1. [ ] [[a]] Numbered.", PlanProblemCode.NotAStep)]
    [InlineData("- [-] [[a]] Struck.", PlanProblemCode.NotAStep)]
    [InlineData("- [ ]", PlanProblemCode.NotAStep)]
    [InlineData("- [ x ] [[a]] A spaced tick.", PlanProblemCode.NotAStep)]
    [InlineData("> - [ ] [[a]] Quoted.", PlanProblemCode.NotAStep)]
    [InlineData("- [ ] [[2a]] A digit first.", PlanProblemCode.BadLetter)]
    [InlineData("- [ ] [[abcdefghj]] Too long.", PlanProblemCode.BadLetter)]
    [InlineData("- [ ] [[gate]] A mark.", PlanProblemCode.BadLetter)]
    [InlineData("- [ ] [[a]] {optional} Text.", PlanProblemCode.UnknownMark)]
    [InlineData("- [ ] [[a]] {after b, human} Text.", PlanProblemCode.BadAfter)]
    [InlineData("- [ ] [[a]] {after SAL-PL-1} Text.", PlanProblemCode.BadAfter)]
    [InlineData("- [ ] [[a]] {after SAL-TK-7/implement} Text.", PlanProblemCode.BadAfter)]
    public void What_cannot_be_read_is_reported_with_its_line(string line, PlanProblemCode code)
    {
        var plan = Plan("# Plan\n\n" + line);

        var problem = Assert.Single(plan.Problems);
        Assert.Equal(code, problem.Code);
        Assert.Equal(3, problem.Line);
        Assert.Equal(One, problem.Plan);
    }

    [Theory]
    [InlineData("SAL-PL-1-plan-execution.md", 1)]
    [InlineData("SAL-PL-3.md", 3)]
    public void A_plans_address_is_read_from_its_files_name(string name, long number) =>
        Assert.Equal(new Address("SAL", "PL", number), Plans.AddressOf(name));

    [Theory]
    [InlineData("SAL-PL-1x.md")]
    [InlineData("SAL-TK-1-x.md")]
    [InlineData("SAL-PL-1-x.txt")]
    [InlineData("SAL-PL-0-x.md")]
    [InlineData("sal-pl-1-x.md")]
    public void Another_file_holds_no_plan(string name) => Assert.Null(Plans.AddressOf(name));
}

public class PlanCheckTests
{
    private static PlanDocument Plan(string text, int number = 1) => PlanReadingTests.Plan(text, number);

    private static PlanProblemCode[] Codes(string text) => [.. Plans.Check(Plan(text)).Select(p => p.Code)];

    [Fact]
    public void A_plan_that_ends_at_a_gate_with_steps_in_order_is_not_refused() =>
        Assert.Empty(Codes("- [ ] [[a]] One.\n- [ ] [[b]] {after a} Two.\n- [ ] [[c]] {after b; gate} Land.\n- [ ] [[d]] {human} Try it."));

    [Fact]
    public void A_human_step_may_come_after_the_last_gate() =>
        Assert.Empty(Codes("- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] {after b; human} Look.\n  - Tell: It is blue."));

    [Theory]
    [InlineData("- [ ] [[a]] One.\n- [ ] [[a]] {gate} Land.", PlanProblemCode.LetterTwice)]
    [InlineData("- [ ] [[a]] {after c} One.\n- [ ] [[b]] {gate} Land.", PlanProblemCode.UnknownStep)]
    [InlineData("- [ ] [[a]] {dropped} One.\n- [ ] [[b]] {after a} Two.\n- [ ] [[c]] {gate} Land.", PlanProblemCode.DroppedStep)]
    [InlineData("- [x] [[a]] {dropped} One.\n- [ ] [[b]] {gate} Land.", PlanProblemCode.TickedAndDropped)]
    [InlineData("- [ ] [[a]] {gate, human} Land.\n- [ ] [[b]] {gate} Land.", PlanProblemCode.GateMarks)]
    [InlineData("- [ ] [[a]] {gate; plan} Land.\n- [ ] [[b]] {gate} Land.", PlanProblemCode.GateMarks)]
    [InlineData("- [ ] [[a]] One.", PlanProblemCode.NoLastGate)]
    [InlineData("", PlanProblemCode.NoLastGate)]
    [InlineData("- [ ] [[a]] {gate} Land.\n- [ ] [[b]] {dropped; gate} Land.\n- [ ] [[c]] More.", PlanProblemCode.NoLastGate)]
    public void A_plan_is_refused_for(string text, PlanProblemCode code) => Assert.Contains(code, Codes(text));

    [Theory]
    [InlineData("- [ ] [[a]] {gate; small} Land.", PlanProblemCode.BadSize)]
    [InlineData("- [ ] [[a]] {human; large} Ask.\n- [ ] [[b]] {gate} Land.", PlanProblemCode.BadSize)]
    [InlineData("- [ ] [[a]] {plan; small} Plan it.\n- [ ] [[b]] {gate} Land.", PlanProblemCode.BadSize)]
    [InlineData("- [ ] [[a]] {dropped; large} No.\n- [ ] [[b]] {gate} Land.", PlanProblemCode.BadSize)]
    [InlineData("- [ ] [[a]] One.\n  - [ ] [[a.1]] {small} Half.\n- [ ] [[b]] {gate} Land.", PlanProblemCode.BadSize)]
    [InlineData("- [ ] [[a]] {small, large} One.\n- [ ] [[b]] {gate} Land.", PlanProblemCode.TwoSizes)]
    [InlineData("- [ ] [[a]] {small; large} One.\n- [ ] [[b]] {gate} Land.", PlanProblemCode.TwoSizes)]
    public void A_size_is_refused_where_it_cannot_hold(string text, PlanProblemCode code) => Assert.Equal([code], Codes(text));

    [Fact]
    public void A_step_a_task_does_may_have_a_size_and_keeps_it_when_split() =>
        Assert.Empty(Codes("- [ ] [[a]] {small} One.\n- [ ] [[b]] {after a; spends; large} Two.\n  - [ ] [[b.1]] Half.\n- [ ] [[c]] {gate} Land."));

    [Fact]
    public void A_step_after_itself_is_refused_once() =>
        Assert.Equal([PlanProblemCode.Itself], Codes("- [ ] [[a]] {after a} One.\n- [ ] [[b]] {gate} Land."));

    [Fact]
    public void A_circle_is_reported_once_naming_its_steps()
    {
        var problems = Plans.Check(Plan("- [ ] [[a]] {after c} One.\n- [ ] [[b]] {after a} Two.\n- [ ] [[c]] {after b} Three.\n- [ ] [[d]] {gate} Land."));

        var circle = Assert.Single(problems);
        Assert.Equal(PlanProblemCode.Circle, circle.Code);
        Assert.Contains("a", circle.Message);
        Assert.Contains("b", circle.Message);
        Assert.Contains("c", circle.Message);
    }

    [Fact]
    public void A_step_written_after_the_last_gate_makes_a_circle_with_it_because_the_last_gate_waits_on_every_step()
    {
        var plan = Plan("- [ ] [[a]] One.\n- [ ] [[b]] {after c} Two.\n- [ ] [[c]] {gate} Land.");

        Assert.Equal(["a", "b"], plan.WaitsOn(plan.Find("c")!));
        Assert.Contains(PlanProblemCode.Circle, Plans.Check(plan).Select(p => p.Code));
    }

    [Fact]
    public void Only_the_last_gate_waits_on_what_it_does_not_name_and_never_on_the_persons_or_dropped_steps()
    {
        var plan = Plan("- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Two.\n- [ ] [[d]] {human} Ask.\n- [ ] [[e]] {dropped} No.\n- [ ] [[f]] {gate} Land.");

        Assert.Equal(["a"], plan.WaitsOn(plan.Find("b")!));
        Assert.Equal(["a", "b", "c"], plan.WaitsOn(plan.Find("f")!));
        Assert.Equal("b", plan.GateCarrying("a")!.Letter);
        Assert.Equal("f", plan.GateCarrying("c")!.Letter);
        Assert.Equal("f", plan.LastGate!.Letter);
        Assert.Empty(Plans.Check(plan));
    }

    private static PlanProblem[] Redundant(string text, int number = 1) =>
        [.. Plans.Check(Plan(text, number)).Where(p => p.Code == PlanProblemCode.RedundantWait)];

    [Fact]
    public void A_wait_on_a_step_that_the_step_reaches_through_another_is_refused_naming_the_path()
    {
        var problem = Assert.Single(Redundant("- [ ] [[a]] One.\n- [ ] [[b]] {after a} Two.\n- [ ] [[c]] {after a, b} Three.\n- [ ] [[d]] {gate} Land."));

        Assert.Equal("c", problem.Letter);
        Assert.Equal(3, problem.Line);
        Assert.Equal("Step c on line 3 comes after a, and also after b, which comes after a. Remove c's wait on a.", problem.Message);
    }

    [Fact]
    public void A_path_of_three_steps_is_named_whole_and_the_shortest_is_named()
    {
        var problem = Assert.Single(Redundant("- [ ] [[a]] One.\n- [ ] [[b]] {after a} Two.\n- [ ] [[c]] {after b} Three.\n- [ ] [[d]] {after a, c} Four.\n- [ ] [[e]] {gate} Land."));

        Assert.Contains("also after c, which comes after b, which comes after a.", problem.Message);
    }

    [Fact]
    public void A_wait_is_not_refused_where_a_gate_or_a_choice_is_between_or_the_waiting_step_is_one()
    {
        Assert.Empty(Redundant("- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] {after a, b} Three.\n- [ ] [[d]] {gate} Land."));
        Assert.Empty(Redundant("- [ ] [[a]] One.\n- [ ] [[b]] {choice; after a} Which?\n- [ ] [[c]] {after a, b} Three.\n- [ ] [[d]] {gate} Land."));
        Assert.Empty(Redundant("- [ ] [[a]] One.\n- [ ] [[b]] {after a} Two.\n- [ ] [[c]] {after a, b; gate} Land."));
    }

    [Fact]
    public void A_wait_on_a_dropped_step_is_not_examined()
    {
        Assert.Empty(Redundant("- [ ] [[a]] One.\n- [ ] [[b]] {after a; dropped} Two.\n- [ ] [[c]] {after a, b} Three.\n- [ ] [[d]] {gate} Land."));
    }

    [Fact]
    public void Waits_on_another_plan_and_the_steps_of_two_plans_are_not_examined()
    {
        Assert.Empty(Redundant("- [ ] [[a]] {after SAL-PL-2a} One.\n- [ ] [[b]] {after a, SAL-PL-2a} Two.\n- [ ] [[c]] {gate} Land."));
        Assert.Empty(Redundant("- [ ] [[a]] One.\n- [ ] [[b]] {after SAL-PL-3a} Two.\n- [ ] [[c]] {after SAL-PL-3a, b} Three.\n- [ ] [[d]] {gate} Land.", 2));
    }

    [Fact]
    public void A_wait_on_a_step_the_other_wait_does_not_reach_is_not_refused() =>
        Assert.Empty(Redundant("- [ ] [[a]] One.\n- [ ] [[b]] Two.\n- [ ] [[c]] {after b, a} Three.\n- [ ] [[d]] {gate} Land."));

    [Fact]
    public void A_parts_redundant_wait_is_refused_and_a_part_is_not_after_its_step()
    {
        var problem = Assert.Single(Redundant("- [ ] [[a]] One.\n- [ ] [[b]] {after a} Two.\n  - [ ] [[b.1]] {after a} Half.\n  - [ ] [[b.2]] {after a, b.1} Half.\n- [ ] [[c]] {gate} Land."));

        Assert.Equal("b.2", problem.Letter);
        Assert.StartsWith("Part b.2 comes after a,", problem.Message);
        Assert.Empty(Redundant("- [ ] [[a]] One.\n- [ ] [[b]] {after a} Two.\n  - [ ] [[b.1]] Half.\n- [ ] [[c]] {after b, b.1} Three.\n- [ ] [[d]] {gate} Land."));
    }

    [Fact]
    public void A_circle_is_left_to_its_own_refusal_and_is_not_looped_on()
    {
        var codes = Codes("- [ ] [[a]] {after c} One.\n- [ ] [[b]] {after a, c} Two.\n- [ ] [[c]] {after b} Three.\n- [ ] [[d]] {gate} Land.");

        Assert.Contains(PlanProblemCode.Circle, codes);
    }

    [Fact]
    public void What_could_not_be_read_is_among_what_a_plan_is_refused_for() =>
        Assert.Contains(PlanProblemCode.NotAStep, Codes("- [ ] loose\n- [ ] [[a]] {gate} Land."));

    private const string Other = "- [ ] [[a]] One.\n- [ ] [[b]] {gate} Land.\n- [ ] [[c]] {dropped} No.\n- [ ] [[d]] {human} Ask.";

    [Fact]
    public void Plans_whose_steps_come_after_one_anothers_are_counted_and_not_refused()
    {
        var one = Plan("- [ ] [[a]] {after SAL-PL-2a, SAL-PL-2} One.\n- [ ] [[b]] {after SAL-PL-2b; gate} Land.");

        var together = Plans.CheckTogether([one, Plan(Other, 2), Plan(Other, 3)]);

        Assert.Empty(together.Problems);
        Assert.Equal([new PlanEdges(new("SAL", "PL", 1), new("SAL", "PL", 2), 3)], together.Edges);
    }

    [Theory]
    [InlineData("SAL-PL-9a", PlanProblemCode.UnknownPlan)]
    [InlineData("SAL-PL-9", PlanProblemCode.UnknownPlan)]
    [InlineData("SAL-PL-2k", PlanProblemCode.UnknownStep)]
    [InlineData("SAL-PL-2c", PlanProblemCode.DroppedStep)]
    public void Together_a_plan_is_refused_for_coming_after(string after, PlanProblemCode code)
    {
        var one = Plan($"- [ ] [[a]] {{after {after}}} One.\n- [ ] [[b]] {{gate}} Land.");

        var together = Plans.CheckTogether([one, Plan(Other, 2), Plan("- [ ] [[a]] One.", 3)]);
        var problem = Assert.Single(together.Problems);
        Assert.Empty(together.Edges);

        Assert.Equal(code, problem.Code);
        Assert.Equal("a", problem.Letter);
        Assert.Equal(new Address("SAL", "PL", 1), problem.Plan);
    }

    [Fact]
    public void A_step_that_comes_after_a_declined_plan_is_refused_as_such_unless_it_is_ticked()
    {
        var declined = Plan(Other, 2) with { Declined = true };

        var refused = Assert.Single(Plans.CheckTogether([Plan("- [ ] [[a]] One.\n- [ ] [[b]] {after SAL-PL-2; gate} Land."), declined]).Problems);
        var ticked = Plans.CheckTogether([Plan("- [ ] [[a]] One.\n- [x] [[b]] {after SAL-PL-2; gate} Land."), declined]);

        Assert.Equal((PlanProblemCode.DeclinedPlan, "b", "Step b on line 2 comes after SAL-PL-2, which was declined."), (refused.Code, refused.Letter, refused.Message));
        Assert.Empty(ticked.Problems);
    }

    private static IReadOnlyList<PlanProblem> Unwritten(string one, string two = Other) =>
        [.. Plans.CheckTogether([Plan(one), Plan(two, 2)]).Problems.Where(p => p.Code == PlanProblemCode.UnwrittenWait)];

    [Fact]
    public void A_step_that_says_it_comes_after_a_step_of_another_plan_and_does_not_wait_on_it_is_refused()
    {
        var problem = Assert.Single(Unwritten("- [ ] [[a]] Start only after SAL-PL-2a.\n- [ ] [[b]] {gate} Land."));

        Assert.Equal(("a", new Address("SAL", "PL", 1)), (problem.Letter, problem.Plan));
        Assert.Contains("only after", problem.Message);
        Assert.Contains("SAL-PL-2a", problem.Message);
    }

    [Theory]
    [InlineData("- [ ] [[a]] {after SAL-PL-2a} Start only after SAL-PL-2a.\n- [ ] [[b]] {gate} Land.")]
    [InlineData("- [ ] [[a]] {after SAL-PL-2} Start only after SAL-PL-2a.\n- [ ] [[b]] {gate} Land.")]
    [InlineData("- [ ] [[a]] {after SAL-PL-2a} One.\n- [ ] [[b]] {after a} Start only after SAL-PL-2a.\n- [ ] [[c]] {gate} Land.")]
    [InlineData("- [ ] [[a]] SAL-PL-2a waits for this step.\n- [ ] [[b]] {after a; gate} Land.", "- [ ] [[a]] {after SAL-PL-1a} One.\n- [ ] [[b]] {gate} Land.")]
    [InlineData("- [ ] [[a]] Add a flag. SAL-PL-2a must not change it.\n- [ ] [[b]] {gate} Land.")]
    [InlineData("- [ ] [[a]] Read what SAL-PL-2a does. Then only after that, write.\n- [ ] [[b]] {gate} Land.")]
    [InlineData("- [x] [[a]] Start only after SAL-PL-2a.\n- [ ] [[b]] {gate} Land.")]
    public void A_step_is_not_refused_for_words_of_order_where_the_order_is_written_or_not_said(string one, string two = Other) =>
        Assert.Empty(Unwritten(one, two));

    [Fact]
    public void An_approved_plans_step_is_not_refused_for_an_order_written_only_in_words() =>
        Assert.Empty(Plans.CheckTogether([Plan("- [ ] [[a]] Start only after SAL-PL-2a.\n- [ ] [[b]] {gate} Land.") with { Approved = true }, Plan(Other, 2)]).Problems);

    private static string Following(string beneath, string more = "") =>
        $"- [ ] [[a]] Build.\n- [ ] [[g]] {{after a; gate}} Land.\n- [ ] [[h]] {{after g; human}} Try it.\n{beneath}{more}";

    [Theory]
    [InlineData("", PlanProblemCode.NoTell)]
    [InlineData("  - Tell:\n", PlanProblemCode.NoTell)]
    [InlineData("  - [ ] [[h.1]] {human} Half.\n", PlanProblemCode.NoTell)]
    [InlineData("  - Due: 1\n  - [ ] [[h.1]] {human} Half.\n    - Tell: It starts.\n", PlanProblemCode.BadTell)]
    [InlineData("  - Tell: It starts.\n  - Due: 3651\n", PlanProblemCode.BadDue)]
    [InlineData("  - Tell: It starts.\n  - Due: soon\n", PlanProblemCode.BadDue)]
    public void A_follow_up_is_refused_for_its_items(string beneath, PlanProblemCode code) =>
        Assert.Equal([code], Codes(Following(beneath)));

    [Fact]
    public void A_follow_up_that_says_how_to_tell_and_when_it_is_due_passes() =>
        Assert.Empty(Codes(Following("  - Tell: It starts.\n  - Due: 3650\n")));

    [Theory]
    [InlineData("- [ ] [[a]] Build.\n  - Tell: It starts.\n- [ ] [[g]] {after a; gate} Land.\n")]
    [InlineData("- [ ] [[a]] {human} Ask.\n  - Due: 1\n- [ ] [[g]] {after a; gate} Land.\n")]
    [InlineData("- [ ] [[a]] Build.\n- [ ] [[g]] {after a; gate} Land.\n- [ ] [[h]] {after g; human} Try it.\n  - Tell: It starts.\n- [ ] [[i]] {after h; human} Say.\n  - Tell: Yes.\n")]
    public void Tell_or_due_on_a_step_that_is_no_follow_up_is_refused(string text) =>
        Assert.Equal([PlanProblemCode.BadTell], Codes(text));

    [Fact]
    public void A_wait_on_another_plans_follow_up_is_refused_once_on_the_plan_that_waits()
    {
        var waiter = Plan("- [ ] [[a]] {after SAL-PL-2h} Start.\n- [ ] [[g]] {after a; gate} Land.\n");
        var waited = Plan(Following("  - Tell: It starts.\n"), 2);

        var problem = Assert.Single(Plans.CheckTogether([waiter, waited]).Problems);

        Assert.Equal((PlanProblemCode.WaitOnTell, waiter.Address, "a"), (problem.Code, problem.Plan, problem.Letter));
    }

    private const string Gate = "- [ ] [[g]] {after a, b; gate} Land.\n";

    private static string Listing(string files) => $"- [ ] [[a]] One.\n  - Files: {files}\n";

    private static IReadOnlyList<PlanProblem> Shared(params PlanDocument[] plans) =>
        [.. Plans.CheckTogether(plans).Problems.Where(p => p.Code == PlanProblemCode.SharedFile)];

    [Fact]
    public void Two_steps_listing_one_path_in_no_order_are_refused_on_the_later_step()
    {
        var problem = Assert.Single(Shared(Plan(Listing("`src/x.cs`") + "- [ ] [[b]] Two.\n  - Files: src/x.cs\n" + Gate)));

        Assert.Equal("b", problem.Letter);
        Assert.Contains("step SAL-PL-1a", problem.Message);
        Assert.Contains("`src/x.cs`", problem.Message);
        Assert.Contains("Same file", problem.Message);
    }

    [Fact]
    public void Steps_of_two_plans_listing_one_path_are_refused_on_the_plan_of_the_higher_number()
    {
        var one = Plan(Listing("src/x.cs") + Gate.Replace("after a, b", "after a"));
        var two = Plan(Listing("src/x.cs") + Gate.Replace("after a, b", "after a"), 2);

        var problem = Assert.Single(Shared(one, two));

        Assert.Equal(new Address("SAL", "PL", 2), problem.Plan);
    }

    [Theory]
    [InlineData("- [ ] [[b]] {after a} Two.\n  - Files: src/x.cs\n")]
    [InlineData("- [ ] [[c]] {after a} Mid.\n- [ ] [[b]] {after c} Two.\n  - Files: src/x.cs\n")]
    [InlineData("- [ ] [[b]] Two.\n  - Files: src/x.cs\n  - Same file: the two edit different methods\n")]
    [InlineData("- [ ] [[b]] Two.\n  - Files: src/y.cs\n")]
    [InlineData("- [ ] [[b]] Two.\n")]
    [InlineData("- [x] [[b]] Two.\n  - Files: src/x.cs\n")]
    [InlineData("- [ ] [[b]] {dropped} Two.\n  - Files: src/x.cs\n")]
    public void Steps_listing_one_path_are_not_refused_where_ordered_excused_or_not_compared(string second)
    {
        var plan = Plan(Listing("src/x.cs") + second + "- [ ] [[g]] {after a; gate} Land.\n");

        Assert.Empty(Shared(plan));
    }

    [Fact]
    public void Steps_are_ordered_through_another_plans_gate()
    {
        var one = Plan(Listing("src/x.cs") + "- [ ] [[g]] {after a; gate} Land.\n");
        var two = Plan("- [ ] [[a]] {after SAL-PL-1} Two.\n  - Files: src/x.cs\n- [ ] [[g]] {after a; gate} Land.\n", 2);

        Assert.Empty(Shared(one, two));
    }

    [Fact]
    public void An_approved_plans_step_is_compared_with_and_never_refused()
    {
        var later = Plan(Listing("src/x.cs") + Gate.Replace("after a, b", "after a"), 2);
        var earlier = Plan(Listing("src/x.cs") + Gate.Replace("after a, b", "after a")) with { Approved = true };

        Assert.Equal("a", Assert.Single(Shared(earlier, later)).Letter);
        Assert.Equal(earlier.Address, Assert.Single(Shared(earlier with { Approved = false }, later with { Approved = true })).Plan);
        Assert.Empty(Shared(earlier, later with { Approved = true }));
    }

    [Fact]
    public void A_plan_not_approved_is_refused_for_a_file_a_running_plan_of_a_higher_number_lists()
    {
        var gate = Gate.Replace("after a, b", "after a");
        var excused = Listing("src/x.cs") + "  - Same file: the two edit different methods\n" + gate;
        var draft = Plan(Listing("src/x.cs") + gate);
        var running = Plan(Listing("src/x.cs") + gate, 2) with { Approved = true };

        var problem = Assert.Single(Shared(draft, running));

        Assert.Equal((draft.Address, "a"), (problem.Plan, problem.Letter));
        Assert.StartsWith("Step SAL-PL-1a ", problem.Message);
        Assert.Contains("`after SAL-PL-2a`", problem.Message);
        Assert.Contains(problem.Message, PlanRuns.Refusals(draft.Address, [draft, running], 1, ["src/**"], []));
        Assert.Empty(Shared(Plan(excused), running));
        Assert.Single(Shared(draft, Plan(excused, 2) with { Approved = true }));
    }

    [Fact]
    public void A_change_to_an_approved_plan_is_not_refused_for_a_file_a_plan_not_approved_lists()
    {
        var gate = Gate.Replace("after a, b", "after a");
        var was = Plan(Listing("src/y.cs") + gate, 2) with { Approved = true };
        var now = Plan(Listing("src/x.cs") + gate, 2) with { Approved = true };

        Assert.Empty(Plans.TogetherAdded(was, now, [Plan(Listing("src/x.cs") + gate)]));
    }

    private static IReadOnlyList<PlanProblem> Added(string was, string now, params PlanDocument[] others) =>
        Plans.TogetherAdded(Plan(was) with { Approved = true }, Plan(now) with { Approved = true }, others);

    [Fact]
    public void A_change_to_an_approved_plan_holds_the_steps_it_adds_or_rewrites_to_the_rule_on_shared_files()
    {
        const string was = "- [ ] [[a]] One.\n  - Files: src/x.cs\n- [ ] [[b]] Two.\n  - Files: src/x.cs\n- [ ] [[g]] {after a, b; gate} Land.\n";

        Assert.Empty(Added(was, was));
        var added = Added(was, was.Replace("- [ ] [[g]]", "- [ ] [[c]] Three.\n  - Files: src/x.cs\n- [ ] [[g]]").Replace("after a, b", "after a, b, c"));
        Assert.NotEmpty(added);
        Assert.All(added, problem => Assert.Equal("c", problem.Letter));
        Assert.Equal("b", Assert.Single(Added(was, was.Replace("Two.", "Two, changed."))).Letter);
    }

    [Fact]
    public void A_change_that_rewrites_an_earlier_step_to_share_a_files_item_with_a_later_one_is_refused_on_the_earlier_step()
    {
        const string was = "- [ ] [[a]] One.\n  - Files: src/y.cs\n- [ ] [[b]] Two.\n  - Files: src/x.cs\n- [ ] [[g]] {after a, b; gate} Land.\n";

        var problem = Assert.Single(Added(was, was.Replace("src/y.cs", "src/x.cs")));

        Assert.Equal(("a", PlanProblemCode.SharedFile), (problem.Letter, problem.Code));
    }

    [Fact]
    public void A_rewritten_earlier_step_with_a_same_file_item_is_not_refused_for_sharing()
    {
        const string was = "- [ ] [[a]] One.\n  - Files: src/y.cs\n- [ ] [[b]] Two.\n  - Files: src/x.cs\n- [ ] [[g]] {after a, b; gate} Land.\n";

        Assert.Empty(Added(was, was.Replace("  - Files: src/y.cs\n", "  - Files: src/x.cs\n  - Same file: the two edit different methods\n")));
    }

    [Fact]
    public void A_change_to_an_approved_plan_holds_the_steps_it_adds_to_the_rule_on_unwritten_waits()
    {
        const string was = "- [ ] [[a]] One.\n- [ ] [[g]] {after a; gate} Land.\n";
        var now = was.Replace("- [ ] [[g]]", "- [ ] [[b]] {after a} Start only after SAL-PL-2a.\n- [ ] [[g]]");

        var problem = Assert.Single(Added(was, now, Plan(Other, 2)));

        Assert.Equal(("b", PlanProblemCode.UnwrittenWait), (problem.Letter, problem.Code));
        Assert.Empty(Added(now, now, Plan(Other, 2)));
    }

    [Theory]
    [InlineData("src/x/**", "src/x/y.cs", true)]
    [InlineData("src/x/y.cs", "src/x/**", true)]
    [InlineData("src/x/**", "src/x/z/y.cs", true)]
    [InlineData("src/x/**", "src/xy/y.cs", false)]
    [InlineData("src/*.cs", "src/y.cs", false)]
    public void A_folder_path_meets_a_file_inside_it_and_no_other_pattern_is_read(string one, string two, bool shared)
    {
        var plan = Plan(Listing(one) + $"- [ ] [[b]] Two.\n  - Files: {two}\n" + Gate);

        Assert.Equal(shared, Shared(plan).Count == 1);
    }

    [Theory]
    [InlineData("- [ ] [[a]] {gate} Land.\n  - Files: src/x.cs\n")]
    [InlineData("- [ ] [[a]] {human} Ask.\n  - Files: src/x.cs\n- [ ] [[g]] {after a; gate} Land.\n")]
    [InlineData("- [ ] [[a]] {dropped} Gone.\n  - Files: src/x.cs\n- [ ] [[g]] {gate} Land.\n")]
    [InlineData("- [ ] [[a]] One.\n- [ ] [[m]] {after a; choice} Which?\n  - Files: src/x.cs\n- [ ] [[g]] {after m; gate} Land.\n")]
    [InlineData("- [ ] [[a]] One.\n  - Files:\n- [ ] [[g]] {after a; gate} Land.\n")]
    [InlineData("- [ ] [[a]] One.\n  - Files: /src/x.cs\n- [ ] [[g]] {after a; gate} Land.\n")]
    [InlineData("- [ ] [[a]] One.\n  - Files: src/../x.cs\n- [ ] [[g]] {after a; gate} Land.\n")]
    public void A_files_item_is_refused_where_it_is_not_a_steps_to_list_or_is_not_a_path_of_the_repository(string text) =>
        Assert.Contains(PlanProblemCode.BadFiles, Plans.Check(Plan(text)).Select(p => p.Code));

    [Fact]
    public void A_files_item_beneath_a_step_is_read_apart_from_its_text()
    {
        var step = Plan(Listing("`src/x.cs`, tests/**") + Gate.Replace("after a, b", "after a")).Find("a")!;

        Assert.Equal(["src/x.cs", "tests/**"], step.Files);
        Assert.DoesNotContain("Files", step.Text);
    }

    [Fact]
    public void An_approved_plan_that_waits_on_a_plan_with_no_document_is_still_refused_as_unknown()
    {
        var approved = Plan("- [ ] [[a]] {after SAL-PL-9} One.\n- [ ] [[b]] {gate} Land.") with { Approved = true };

        var problem = Assert.Single(Plans.CheckTogether([approved]).Problems);

        Assert.Equal(PlanProblemCode.UnknownPlan, problem.Code);
    }

    [Theory]
    [InlineData("SAL-PL-2d", 2, "d")]
    [InlineData("SAL-PL-3", 3, null)]
    public void A_plan_another_comes_after_is_refused_where_no_gate_of_its_own_lands_what_is_waited_on(string after, int refused, string? letter)
    {
        var one = Plan($"- [ ] [[a]] {{after {after}}} One.\n- [ ] [[b]] {{gate}} Land.");

        var together = Plans.CheckTogether([one, Plan(Other, 2), Plan("- [ ] [[a]] One.", 3)]);

        var problem = Assert.Single(together.Problems);
        Assert.Equal((PlanProblemCode.NoGateAfter, new Address("SAL", "PL", refused), letter), (problem.Code, problem.Plan, problem.Letter));
        Assert.Contains("SAL-PL-1a", problem.Message);
        Assert.Empty(together.Edges);
    }

    [Fact]
    public void The_gate_that_carries_a_step_is_one_that_waits_on_it_and_not_one_merely_written_after_it()
    {
        var plan = Plan("- [ ] [[a]] One.\n- [ ] [[c]] Two.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[d]] {after c} Three.\n- [ ] [[e]] {human} Ask.\n- [ ] [[f]] {after d; gate} Land.");

        Assert.Equal("b", plan.GateCarrying("a")!.Letter);
        Assert.Equal("b", plan.GateCarrying("b")!.Letter);
        Assert.Equal("f", plan.GateCarrying("c")!.Letter);
        Assert.Equal("f", plan.GateCarrying("d")!.Letter);
        Assert.Null(plan.GateCarrying("e"));
        Assert.Null(plan.GateCarrying("k"));
    }

    [Fact]
    public void A_circle_through_a_landing_that_a_middle_gate_does_not_carry_is_found()
    {
        // 2c lands at 2f, not at 2b; 2f waits on 2d, which waits on plan 1's landing, which waits on 1a.
        var two = Plan("- [ ] [[a]] One.\n- [ ] [[c]] Two.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[d]] {after SAL-PL-1a} Three.\n- [ ] [[f]] {gate} Land.", 2);
        var one = Plan("- [ ] [[a]] {after SAL-PL-2c} One.\n- [ ] [[g]] {gate} Land.");

        Assert.Contains(PlanProblemCode.Circle, Plans.CheckTogether([one, two]).Problems.Select(p => p.Code));

        var clear = Plan("- [ ] [[a]] {after SAL-PL-2a} One.\n- [ ] [[g]] {gate} Land.");
        Assert.Empty(Plans.CheckTogether([clear, two]).Problems);
    }

    [Fact]
    public void Steps_of_two_plans_that_come_after_each_others_are_counted_together()
    {
        var one = Plan("- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] {after SAL-PL-2a} Two.\n- [ ] [[d]] {gate} Land.");
        var two = Plan("- [ ] [[a]] {after SAL-PL-1a} One.\n- [ ] [[b]] {gate} Land.", 2);

        var together = Plans.CheckTogether([one, two]);

        Assert.Empty(together.Problems);
        Assert.Equal([new PlanEdges(new("SAL", "PL", 1), new("SAL", "PL", 2), 2)], together.Edges);
    }

    [Theory]
    [InlineData("- [ ] [[a]] One.\n- [ ] [[b]] {gate} Land.\n- [ ] [[c]] {dropped} No.")]
    [InlineData("- [ ] [[a]] One.\n- [ ] [[b]] {gate; dropped} No.\n- [ ] [[c]] {gate} Land.")]
    [InlineData("- [ ] [[a]] {plan; dropped} No.\n- [ ] [[b]] {gate} Land.")]
    public void Dropped_steps_stand_in_no_ones_way(string text) => Assert.Empty(Codes(text));

    [Fact]
    public void A_plan_of_nothing_but_dropped_steps_has_no_last_gate() =>
        Assert.Equal([PlanProblemCode.NoLastGate], Codes("- [ ] [[a]] {dropped} No.\n- [ ] [[b]] {gate; dropped} No."));

    [Fact]
    public void A_circle_through_two_plans_is_refused_and_one_within_a_plan_is_left_to_that_plans_own_check()
    {
        var one = Plan("- [ ] [[a]] {after SAL-PL-2a} One.\n- [ ] [[b]] {gate} Land.");
        var two = Plan("- [ ] [[a]] {after SAL-PL-1a} One.\n- [ ] [[b]] {gate} Land.", 2);
        var alone = Plan("- [ ] [[a]] {after b} One.\n- [ ] [[b]] {after a} Two.\n- [ ] [[c]] {gate} Land.", 3);

        var problems = Plans.CheckTogether([one, two, alone]).Problems;

        Assert.NotEmpty(problems);
        Assert.All(problems, p => Assert.Equal(PlanProblemCode.Circle, p.Code));
        Assert.All(problems, p => Assert.DoesNotContain("SAL-PL-3", p.Message));
    }

    [Fact]
    public void A_step_that_waits_on_a_landing_its_own_plan_must_land_first_for_is_a_circle()
    {
        // 2a is carried by 2b, the last gate, which waits on 2a; 1a is needed by 2a and waits on that landing.
        var one = Plan("- [ ] [[a]] {after SAL-PL-2} One.\n- [ ] [[b]] {gate} Land.");
        var two = Plan("- [ ] [[a]] {after SAL-PL-1a} One.\n- [ ] [[b]] {gate} Land.", 2);

        Assert.Contains(PlanProblemCode.Circle, Plans.CheckTogether([one, two]).Problems.Select(p => p.Code));
    }

    [Fact]
    public void A_task_a_step_comes_after_is_checked_only_when_the_tasks_are_given()
    {
        var one = Plan("- [ ] [[a]] {after SAL-TK-7} One.\n- [ ] [[b]] {gate} Land.");

        Assert.Empty(Plans.CheckTogether([one]).Problems);
        Assert.Empty(Plans.CheckTogether([one], new HashSet<Address> { new("SAL", "TK", 7) }).Problems);
        Assert.Equal(PlanProblemCode.UnknownTask, Assert.Single(Plans.CheckTogether([one], new HashSet<Address>()).Problems).Code);
    }

    [Theory]
    [InlineData("SAL-PL-2")]
    [InlineData("SAL-PL-2c")]
    public void A_wait_on_a_drafted_plan_passes_with_a_note_that_it_is_a_draft(string after)
    {
        var one = Plan($"- [ ] [[a]] {{after {after}}} One.\n- [ ] [[b]] {{gate}} Land.");
        var drafted = new HashSet<Address> { new("SAL", "PL", 2) };

        var together = Plans.CheckTogether([one], drafted: drafted);

        Assert.Empty(together.Problems);
        Assert.Contains("a draft", Assert.Single(together.Notes));
        Assert.Equal(PlanProblemCode.UnknownPlan, Assert.Single(Plans.CheckTogether([one], drafted: new HashSet<Address>()).Problems).Code);
    }

    [Fact]
    public void A_wait_on_a_plan_neither_drafted_nor_written_is_still_refused()
    {
        var one = Plan("- [ ] [[a]] {after SAL-PL-3} One.\n- [ ] [[b]] {gate} Land.");

        var together = Plans.CheckTogether([one], drafted: new HashSet<Address> { new("SAL", "PL", 2) });

        Assert.Equal(PlanProblemCode.UnknownPlan, Assert.Single(together.Problems).Code);
        Assert.Empty(together.Notes);
    }

    [Fact]
    public void Two_documents_for_one_plan_are_refused() =>
        Assert.Contains(PlanProblemCode.PlanTwice, Plans.CheckTogether([Plan(Other), Plan(Other)]).Problems.Select(p => p.Code));
}

public class PlanSettingsTests
{
    [Fact]
    public void Three_tasks_run_at_once_unless_the_settings_say()
    {
        Assert.Equal(3, SalonJson.ParseConfig("{}").RunningOrDefault);
        Assert.Equal(1, SalonJson.ParseConfig("""{ "running": 1 }""").RunningOrDefault);
        Assert.Contains("running", Assert.Throws<JsonException>(() => SalonJson.ParseConfig("""{ "running": 0 }""")).Message);
    }

    [Fact]
    public void The_checks_before_a_landing_are_those_named_or_else_all()
    {
        const string Checks = "\"checks\": { \"build\": \"b\", \"test\": \"t\", \"process\": \"p\" }";

        Assert.Equal(["build", "test", "process"], SalonJson.ParseConfig("{ " + Checks + " }").LandingChecks);
        Assert.Equal(["process", "build"], SalonJson.ParseConfig("{ " + Checks + ", \"landing\": [\"process\", \"build\"] }").LandingChecks);
        Assert.Contains("landing", Assert.Throws<JsonException>(() => SalonJson.ParseConfig("{ " + Checks + ", \"landing\": [\"lint\"] }")).Message);
        Assert.Contains("landing", Assert.Throws<JsonException>(() => SalonJson.ParseConfig("{ " + Checks + ", \"landing\": [] }")).Message);
        Assert.Contains("landing", Assert.Throws<JsonException>(() => SalonJson.ParseConfig("{ " + Checks + ", \"landing\": [null] }")).Message);
    }

    [Fact]
    public void An_agent_acts_once_and_a_desk_adds_a_quarter_unless_the_settings_say()
    {
        var plain = SalonJson.ParseConfig("{}");
        var given = SalonJson.ParseConfig("""{ "escalation": { "acts": 2, "topUp": 0.5 } }""");

        Assert.Equal(1, plain.EscalationActs);
        Assert.Equal(0.25, plain.EscalationTopUp);
        Assert.Equal(2, given.EscalationActs);
        Assert.Equal(0.5, given.EscalationTopUp);
        Assert.Equal(1, SalonJson.ParseConfig("""{ "escalation": { "topUp": 1 } }""").EscalationActs);
        Assert.Equal(0, SalonJson.ParseConfig("""{ "escalation": { "acts": 0 } }""").EscalationActs);
    }

    [Theory]
    [InlineData("""{ "escalation": { "acts": -1 } }""")]
    [InlineData("""{ "escalation": { "topUp": 0 } }""")]
    [InlineData("""{ "escalation": { "topUp": 1.5 } }""")]
    public void Escalation_settings_out_of_range_are_refused(string json) =>
        Assert.Contains("escalation", Assert.Throws<JsonException>(() => SalonJson.ParseConfig(json)).Message);
}

public class WaitingToStartTests
{
    private static readonly DateTimeOffset At = new(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);

    private static TaskEvent[] Log(params TaskEvent[] more) =>
    [
        new TaskStarted { TaskId = "r", WorkflowId = "test", BaseCommit = "c0", TaskBranch = "sal/tk-1", Description = "write it", Address = "SAL-TK-1", Seq = 1, At = At },
        .. more.Select((e, i) => e with { Seq = i + 2, At = At.AddSeconds(i + 1) }),
    ];

    private static TaskView View(params TaskEvent[] more) => TaskView.Build("r", Workflows.WithLoops(), Log(more)) with { Repository = "demo" };

    [Fact]
    public void A_task_waits_to_start_from_when_it_was_queued_until_it_is_admitted_or_a_step_starts()
    {
        Assert.Null(TaskState.Fold(Log()).QueuedSince);
        Assert.Equal(At.AddSeconds(1), TaskState.Fold(Log(new StartQueued { Running = 3, Limit = 3 })).QueuedSince);
        Assert.Equal(At.AddSeconds(1), TaskState.Fold(Log(new StartQueued(), new StartQueued())).QueuedSince);
        Assert.Null(TaskState.Fold(Log(new StartQueued(), new StartAdmitted { WaitedMs = 5 })).QueuedSince);
        Assert.Null(TaskState.Fold(Log(new StartQueued(), new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0" })).QueuedSince);
        // Other builds read the log by this name.
        Assert.Contains("\"type\":\"startQueued\"", SalonJson.SerializeEvent(new StartQueued()));
    }

    [Fact]
    public void The_world_and_the_desk_say_a_queued_task_waits_to_start_and_that_it_waits_on_no_one()
    {
        var waiting = View(new StartQueued { Running = 3, Limit = 3 }) with { DrivenBy = 7 };
        var node = WorldView.Of([new("demo")], [waiting]).Find("demo/r")!;

        Assert.True(waiting.WaitsToStart);
        Assert.Equal(WorldNode.WaitingToStart, node.WaitingFor);
        Assert.Equal((NodeState.Quiet, WaitCause.PlaceToStart), (node.State, node.Cause));
        Assert.False(node.WaitsOnHuman);
        Assert.Contains("waiting to start", Desk.Line(waiting));
        Assert.DoesNotContain("waiting to start", Desk.Line(waiting with { DrivenBy = null }));

        var undriven = WorldView.Of([new("demo")], [waiting with { DrivenBy = null }]).Find("demo/r")!;
        Assert.Null(undriven.WaitingFor);
        Assert.True(undriven.Stalled);

        var admitted = View(new StartQueued(), new StartAdmitted()) with { DrivenBy = 7 };
        Assert.False(admitted.WaitsToStart);
        Assert.Null(WorldView.Of([new("demo")], [admitted]).Find("demo/r")!.WaitingFor);
        Assert.DoesNotContain("waiting to start", Desk.Line(admitted));
    }

    [Fact]
    public void A_check_for_landings_only_is_run_by_no_task_and_must_be_named_by_landing()
    {
        const string Checks = "\"checks\": { \"build\": \"b\", \"process\": { \"run\": \"p\", \"landing\": true }, \"test\": { \"run\": \"t\", \"landing\": false } }";
        var config = SalonJson.ParseConfig("{ " + Checks + ", \"landing\": [\"build\", \"test\", \"process\"] }");

        Assert.Equal(["build", "test"], config.OrdinaryChecks);
        Assert.Equal(["build", "test", "process"], config.LandingChecks);
        Assert.Equal("p", config.Checks["process"]);
        Assert.Equal(["b", "t"], SalonJson.ParseConfig("{ \"checks\": { \"b\": \"x\", \"t\": \"y\" } }").LandingChecks);

        Assert.Contains("'process' is for landings only", Assert.Throws<JsonException>(() => SalonJson.ParseConfig("{ " + Checks + " }")).Message);
        Assert.Contains("'process' is for landings only", Assert.Throws<JsonException>(() => SalonJson.ParseConfig("{ " + Checks + ", \"landing\": [\"build\"] }")).Message);
        Assert.Contains("not true or false", Assert.Throws<JsonException>(() =>
            SalonJson.ParseConfig("{ \"checks\": { \"process\": { \"run\": \"p\", \"landing\": \"yes\" } } }")).Message);

        var names = new Workflow { Id = "w", Steps = [new Step { Id = "check", Kind = StepKind.Check, Checks = ["build", "process"] }] };
        Assert.Contains("'process', which salon.json keeps for landings only", Assert.Single(Preflight.Check(names, config)).Message);
    }

    [Fact]
    public void An_advisory_check_is_read_with_its_minutes_and_keeps_them_when_written_back()
    {
        const string Json = """{ "checks": { "process": { "run": "p", "landing": true, "advisory": 20 } }, "landing": ["process"] }""";
        var config = SalonJson.ParseConfig(Json);
        var written = SalonJson.ParseConfig(SalonJson.Serialize(config));

        Assert.Equal(20, config.Advisory["process"]);
        Assert.Equal(20, written.Advisory["process"]);
        Assert.Contains("process", written.LandingOnly);
        Assert.Equal("p", written.Checks["process"]);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("\"20\"")]
    [InlineData("true")]
    [InlineData("null")]
    [InlineData("2147483648")]
    public void An_advisory_that_is_not_a_positive_whole_number_of_minutes_is_refused(string minutes)
    {
        var refused = Assert.Throws<JsonException>(() => SalonJson.ParseConfig(
            "{ \"checks\": { \"process\": { \"run\": \"p\", \"landing\": true, \"advisory\": " + minutes + " } }, \"landing\": [\"process\"] }"));

        Assert.Contains("'process' has an advisory that is not a whole number of minutes", refused.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData(", \"landing\": false")]
    public void An_advisory_on_a_check_that_is_not_for_landings_only_is_refused(string landing)
    {
        var refused = Assert.Throws<JsonException>(() => SalonJson.ParseConfig(
            "{ \"checks\": { \"process\": { \"run\": \"p\", \"advisory\": 20" + landing + " } } }"));

        Assert.Contains("'process' has an advisory and no \"landing\": true", refused.Message);
    }
}
