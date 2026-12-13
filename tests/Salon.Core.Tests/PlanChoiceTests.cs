using Salon.Core;

namespace Salon.Core.Tests;

public class PlanChoiceTests
{
    private static readonly Address One = new("TST", Addresses.Plan, 1);
    private static readonly Address Two = new("TST", Addresses.Plan, 2);

    private const string Options = """
          - a) Files | Each is a file | A day
          - b) Rows | Each is a row | A week
        """;

    private const string Whole = $$"""
        - [ ] [[a]] Look.
        - [ ] [[m]] {after a; choice} Where are they kept?
          - a) (recommended) Files | Each is a file | A day
          - b) Rows | Each is a row | A week
          - Why: Files can be read.
        - [ ] [[b]] {after m} Keep them as [[m]] says.
        - [ ] [[n]] {at k; choice} Is it good?
        {{Options}}
        - [ ] [[k]] {after b; gate} Land, as TST-PL-1m chose.
          - Read: `docs/a.md`, "What it is"
          - Read: `docs/a.md`, R9
          - Read: account of TST-PL-1b
          - Read: added lines holding `TODO`
        - [ ] [[c]] {after n} After it.
        - [ ] [[z]] {after c; gate} Land.
        """;

    private static PlanDocument Read(string text, Address? plan = null) => Plans.Read(plan ?? One, text);

    private static IReadOnlyList<PlanProblem> Refused(params PlanDocument[] plans) =>
        [.. plans.SelectMany(Plans.Check).Concat(Plans.CheckTogether(plans).Problems)];

    [Fact]
    public void A_plan_with_a_choice_of_its_own_and_a_choice_at_a_gate_passes()
    {
        var plan = Read(Whole);

        Assert.Empty(Refused(plan));
        Assert.Equal(["a) Files", "b) Rows"], plan.Find("m")!.Options.Select(o => $"{o.Letter}) {o.Label}"));
        Assert.Equal("Files can be read.", plan.Find("m")!.Why);
        Assert.Equal(4, plan.Find("k")!.Reads.Count);
        Assert.Equal("Land, as TST-PL-1m chose.", plan.Find("k")!.Text);
        Assert.Equal("k", plan.GateCarrying("n")!.Letter);
        Assert.Contains("k", plan.WaitsOn(plan.Find("c")!));
        Assert.False(plan.Find("m")!.Runs);
    }

    [Theory]
    [InlineData("{after m}", "{after m, y}", "comes after y, which is not a step of this plan")]
    [InlineData("{after a; choice}", "{after a; choice, dropped}", "a choice on line 2, which is dropped")]
    [InlineData("{after a; choice}", "{after b; choice}", "m (a choice on line 2)")]
    [InlineData("{after a; choice}", "{choice}", "Choice m on line 2 has no `after` and no `at`")]
    [InlineData("{after a; choice}", "{after a; choice, unawaited}", "Choice m on line 2 is marked `unawaited` and is not written `at` a gate")]
    [InlineData("{at k; choice}", "{at k; choice, unawaited}", "is marked `unawaited`, and c waits on it")]
    [InlineData("{at k; choice}", "{at b; choice}", "Choice n on line 7 is written at b, which is not a gate")]
    [InlineData("{after a; choice}", "{after a; choice, small}", "A choice is never run and takes no size")]
    [InlineData("{after b; gate}", "{after a; gate}", "names choice m")]
    [InlineData("[[b]] {after m}", "[[b]] {after a}", "Step b on line 6 names choice m in its words, and does not wait on it")]
    [InlineData("(recommended) Files | Each is a file | A day", "(recommended) Files | Each is a file", "Choice m on line 2: Option a needs")]
    [InlineData("b) Rows", "b) Files", "Two options have the same label")]
    [InlineData("  - Why: Files can be read.\n", "", "Say why")]
    [InlineData("[[a]] Look.", "[[a]] Look.\n  - Read: account of TST-PL-1b", "Step a on line 1 has a `Read:` line beneath it, and is not a gate")]
    public void A_plan_is_refused_for(string was, string now, string why)
    {
        var problems = Refused(Read(Whole.ReplaceLineEndings("\n").Replace(was, now)));

        Assert.Contains(problems, p => p.Message.Contains(why, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("TST-PL-2y", "Step a on line 1 comes after TST-PL-2y, which is not a step of TST-PL-2")]
    [InlineData("TST-PL-2m", "Step a on line 1 comes after TST-PL-2m, a choice on line 1 of TST-PL-2, which is dropped")]
    public void A_wait_on_another_plans_missing_or_dropped_choice_is_refused(string after, string why)
    {
        var plan = Read($"- [ ] [[a]] {{after {after}}} Do.\n- [ ] [[k]] {{after a; gate}} Land.");
        var other = Read("- [ ] [[m]] {choice, dropped} Which?\n- [ ] [[k]] {gate} Land.", Two);

        Assert.Contains(Plans.CheckTogether([plan, other]).Problems, p => p.Message.StartsWith(why, StringComparison.Ordinal));
    }

    [Fact]
    public void A_choice_that_nothing_waits_on_is_refused_unless_another_plan_waits_on_it()
    {
        var plan = Read($$"""
            - [ ] [[a]] Look.
            - [ ] [[m]] {after a; choice} Which?
            {{Options}}
            - [ ] [[k]] {after a; gate} Land.
            """);

        var messages = Refused(plan).Select(p => p.Message).ToList();
        Assert.Contains(messages, m => m.StartsWith("Nothing waits on choice m on line 2", StringComparison.Ordinal));
        Assert.Contains(messages, m => m.StartsWith("Choice m on line 2 is landed by no gate", StringComparison.Ordinal));
        var landed = Read($$"""
            - [ ] [[a]] Look.
            - [ ] [[m]] {after a; choice} Which?
            {{Options}}
            - [ ] [[k]] {after m; gate} Land.
            """);
        var other = Read("- [ ] [[a]] {after TST-PL-1m} Do as TST-PL-1m says.\n- [ ] [[k]] {after a; gate} Land.", Two);
        Assert.Empty(Refused(landed, other));
    }

    [Theory]
    [InlineData("- [x] [[a]] Look.", "{after a; choice}")]
    [InlineData("- [ ] [[a]] Look.", "{after q; choice}")]
    public void A_choice_with_nothing_left_to_wait_for_is_refused_until_the_plan_is_approved(string first, string marks)
    {
        var plan = Read($$"""
            {{first}}
            - [x] [[b]] Built.
            - [ ] [[q]] {after b; choice} First?
            {{Options}}
            - [ ] [[m]] {{marks}} Then?
            {{Options}}
            - [ ] [[k]] {after a, m, q; gate} Land.
            """);

        Assert.Contains(Refused(plan), p => p.Code == PlanProblemCode.SettledChoice && p.Letter == "m");
        Assert.Empty(Refused(plan with { Approved = true }));
        Assert.Empty(Refused(plan with { Finished = true }));
    }

    [Theory]
    [InlineData("- [ ] [[a]] Do.", false, null)]
    [InlineData("- [x] [[a]] Do.", false, "which is ticked")]
    [InlineData("- [ ] [[b]] Do.", false, "which does not exist")]
    [InlineData("- [ ] [[a]] Do.", true, "which is of an approved plan")]
    public void A_Does_line_names_an_unticked_step_of_a_plan_not_approved(string step, bool approved, string? why)
    {
        var chooser = Read("- [ ] [[a]] Look.\n- [ ] [[m]] {after a; choice} Do them?\n  - Does: TST-PL-2a\n- [ ] [[k]] {after m; gate} Land.");
        var other = Read($"{step}\n- [ ] [[k]] {{gate}} Land.", Two) with { Approved = approved };

        var problems = Plans.CheckTogether([chooser, other]).Problems;

        Assert.Equal(why is null ? 0 : 1, problems.Count);
        Assert.All(problems, p => Assert.Contains(why!, p.Message, StringComparison.Ordinal));
        Assert.Empty(Plans.CheckTogether([chooser with { Approved = true }, other]).Problems);
    }

    [Theory]
    [InlineData("- [ ] R9. Do.\n- [ ] **A1** Do.", null)]
    [InlineData("- [ ] R9. Do.\n- [x] **A1.** Do.", "A1 of `old.md`, which is ticked")]
    [InlineData("- [ ] R9. Do.", "A1 of `old.md`, which does not exist")]
    [InlineData(null, "there is no such file")]
    public void A_Does_line_names_steps_of_a_plan_with_no_address_by_their_ids(string? file, string? why)
    {
        var plan = Plans.WithNamed(
            Read("- [ ] [[a]] Look.\n- [ ] [[m]] {after a; choice} Do them?\n  - Does: R9, A1 of `old.md`\n- [ ] [[k]] {after m; gate} Land."),
            _ => file);

        var problems = Plans.Check(plan);

        Assert.Equal(why is null ? 0 : 1, problems.Count);
        Assert.All(problems, p => Assert.Contains(why!, p.Message, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("{after a}", null)]
    [InlineData("{after TST-PL-2a}", "b")]
    [InlineData("{after TST-PL-2b}", "b")]
    [InlineData("{after TST-PL-2k}", "b")]
    [InlineData("{after TST-PL-2}", "b")]
    public void A_step_of_the_choices_plan_that_waits_on_a_step_a_Does_line_names_is_refused(string marks, string? refused)
    {
        var chooser = Read($"- [ ] [[a]] Look.\n- [ ] [[m]] {{after a; choice}} Do it?\n  - Does: TST-PL-2a\n- [ ] [[b]] {marks} Then.\n- [ ] [[k]] {{after m, b; gate}} Land.");
        var other = Read("- [ ] [[a]] Do.\n- [ ] [[b]] {after a} Then.\n- [ ] [[k]] {after b; gate} Land.", Two);

        var problems = Plans.CheckTogether([chooser, other]).Problems.Where(p => p.Code == PlanProblemCode.WaitsOnDoes).ToList();

        // The gate waits on b, so it is held with it.
        Assert.Equal(refused is null ? [] : [(One, "b"), (One, "k")], problems.Select(p => (p.Plan, p.Letter!)));
        Assert.All(problems, p => Assert.Contains("choice m on line 2", p.Message, StringComparison.Ordinal));
        var done = Read("- [x] [[a]] Do.\n- [ ] [[b]] {after a} Then.\n- [ ] [[k]] {after b; gate} Land.", Two);
        Assert.Empty(Plans.CheckTogether([chooser with { Approved = true }, done]).Problems);
    }

    // A step of another plan is had only once the gate carrying it lands, so what that gate waits on is waited on.
    [Fact]
    public void A_step_that_shares_a_gate_with_a_step_a_Does_line_names_is_refused()
    {
        var chooser = Read("- [ ] [[a]] Look.\n- [ ] [[m]] {after a; choice} Do it?\n  - Does: TST-PL-2a\n- [ ] [[b]] {after TST-PL-2c} Then.\n- [ ] [[k]] {after m, b; gate} Land.");
        var other = Read("- [ ] [[a]] Do.\n- [ ] [[c]] Do more.\n- [ ] [[k]] {after a, c; gate} Land.", Two);

        Assert.Contains(Plans.CheckTogether([chooser, other]).Problems, p => p.Code == PlanProblemCode.WaitsOnDoes && p.Letter == "b");
    }

    // What a Does line or a wait names may not be there, and the walk between them must pass it over.
    [Theory]
    [InlineData("TST-PL-9a", "TST-PL-2a", "there is no plan TST-PL-9")]
    [InlineData("TST-PL-9", "TST-PL-1b", "there is no plan TST-PL-9")]
    [InlineData("TST-PL-2y", "TST-PL-1b", "which is not a step of TST-PL-2")]
    [InlineData("TST-PL-2m", "TST-PL-1b", "which is dropped")]
    [InlineData("TST-PL-3a", "TST-PL-1b", "has no gate that waits on it")]
    [InlineData("TST-PL-3", "TST-PL-1b", "has no gate that waits on it")]
    [InlineData("y", "TST-PL-1b", "comes after y, which is not a step")]
    [InlineData("a", "TST-PL-9a", "TST-PL-9a in a `Does:` line, which does not exist")]
    [InlineData("a", "TST-PL-2y", "TST-PL-2y in a `Does:` line, which does not exist")]
    [InlineData("a", "TST-PL-1y", "TST-PL-1y in a `Does:` line, which does not exist")]
    public void A_plan_naming_what_is_not_there_is_refused_beside_a_Does_line(string after, string does, string why)
    {
        var chooser = Read($"- [ ] [[a]] Look.\n- [ ] [[m]] {{after a; choice}} Do it?\n  - Does: {does}\n- [ ] [[b]] Build.\n- [ ] [[c]] {{after {after}}} Then.\n- [ ] [[k]] {{after m, c; gate}} Land.");
        var other = Read("- [ ] [[a]] Do.\n- [ ] [[m]] {choice, dropped} Which?\n- [ ] [[k]] {after a; gate} Land.", Two);
        var ungated = Read("- [ ] [[a]] Do.", new Address("TST", Addresses.Plan, 3));

        Assert.Contains(Refused(chooser, other, ungated), p => p.Message.Contains(why, StringComparison.Ordinal));
    }

    // Check is given one plan, so the other plan a step waits on is not there for it.
    [Fact]
    public void A_plan_with_a_Does_line_on_its_own_step_and_a_wait_on_another_plan_passes_alone()
    {
        var plan = Read("- [ ] [[a]] Look.\n- [ ] [[m]] {after a; choice} Do it?\n  - Does: TST-PL-1b\n- [ ] [[b]] Build.\n- [ ] [[c]] {after TST-PL-2a} Then.\n- [ ] [[k]] {after m, c; gate} Land.");

        Assert.Empty(Plans.Check(plan));
    }

    [Fact]
    public void A_step_waits_on_a_choice_the_gate_landing_another_plans_step_waits_on()
    {
        var plan = Read($$"""
            - [ ] [[a]] Look.
            - [ ] [[m]] {after a; choice} Which?
            {{Options}}
            - [ ] [[x]] {after a} Build.
            - [ ] [[k]] {after m, x; gate} Land.
            """);
        var other = Read("- [ ] [[b]] {after TST-PL-1x} Do as TST-PL-1m says.\n- [ ] [[k]] {after b; gate} Land.", Two);

        Assert.Empty(Refused(plan, other));
    }

    [Theory]
    [InlineData("- [ ] [[b]] {after a} Keep them as [[m]] says.\n  - [ ] [[b.1]] Do.", true)]
    [InlineData("- [ ] [[b]] {after m} Build.\n  - [ ] [[b.1]] Keep them as [[m]] says.", false)]
    [InlineData("- [ ] [[b]] Build.\n  - [ ] [[b.1]] {after m} Do.\n- [ ] [[c]] {after b} Keep them as [[m]] says.", false)]
    public void A_part_waits_on_what_its_step_does_and_a_split_step_on_what_its_parts_do(string steps, bool refused)
    {
        var plan = Read($$"""
            - [ ] [[a]] Look.
            - [ ] [[m]] {after a; choice} Which?
            {{Options}}
            {{steps}}
            - [ ] [[k]] {after m; gate} Land.
            """);

        Assert.Equal(refused, Refused(plan).Any(p => p.Code == PlanProblemCode.NotWaitedOn));
    }

    [Theory]
    [InlineData("{after a; choice}")]
    [InlineData("{at g; choice}")]
    public void A_task_ticks_the_last_step_a_choice_waits_on(string marks)
    {
        var text = $"- [ ] [[a]] Look.\n- [ ] [[g]] {{after a; gate}} Show.\n- [ ] [[m]] {marks} Which?\n  - a) Files | Each is a file | A day\n  - b) Rows | Each is a row | A week\n- [ ] [[k]] {{after m; gate}} Land.";

        var write = PlanStepTool.Ticking(One, text, "a", ["a"], new Address("TST", Addresses.Task, 1));

        Assert.NotNull(write.Text);
    }

    [Theory]
    [InlineData("- [ ] [[c]] Do.", "which does not exist")]
    [InlineData("- [x] [[a]] Do.", "which is ticked")]
    [InlineData("- [ ] [[a]] Do.", null)]
    public void A_change_is_held_to_each_Does_line_it_adds(string step, string? why)
    {
        const string Before = "- [ ] [[a]] Look.\n- [ ] [[k]] {after a; gate} Land.";
        var added = Read("- [ ] [[a]] Look.\n- [ ] [[m]] {after a; choice} Do them?\n  - Does: TST-PL-2a\n- [ ] [[k]] {after m; gate} Land.") with { Approved = true };
        var other = Read($"{step}\n- [ ] [[k]] {{gate}} Land.", Two);

        var problems = Plans.DoesAdded(Read(Before), added, [other]);

        Assert.Equal(why is null ? 0 : 1, problems.Count);
        Assert.All(problems, p => Assert.Contains(why!, p.Message, StringComparison.Ordinal));
        Assert.Empty(Plans.DoesAdded(added, added, [other]));
    }

    [Fact]
    public void A_change_keeps_a_choice_s_lines_and_a_change_to_them_alone_counts()
    {
        var text = Whole.ReplaceLineEndings("\n");
        const string Changed = "- [ ] [[n]] {at k; choice} Is it good?\n  - a) Yes | It lands | A day\n  - b) No | It waits | A week";

        var changed = Plans.Change(One, text, Changed, new Dictionary<string, string>());

        Assert.Equal(["n"], changed.Touched);
        Assert.Contains($"{Changed}\n- [ ] [[k]]", changed.Text, StringComparison.Ordinal);
        var approved = Plans.AsApproved(One, [.. Read(text).Steps.Select(ApprovedStep.Of)]);
        Assert.Empty(Plans.Difference(approved, Read(text)));
        Assert.Equal(2, Plans.Difference(approved, Read(changed.Text!)).Count);
    }
}
