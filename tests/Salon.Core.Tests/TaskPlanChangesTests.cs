namespace Salon.Core.Tests;

public class TaskPlanChangesTests
{
    private static readonly Address One = new("SAL", "PL", 1);
    private static readonly Address Task = new("SAL", "TK", 7);

    private static readonly string Before = """
        # A plan

        Territory: src/**

        - [x] [[a]] First.
        - [ ] [[b]] {after a} Second,
              running on.
        - [ ] [[c]] Third.
          - [x] [[c.1]] {by SAL-TK-3} One.
          - [ ] [[c.2]] Two.
        - [ ] [[d]] {gate} Land.
        """.Replace("\r\n", "\n");

    private static IReadOnlyList<string> Refusals(string after, string[] steps, Address? task = null) =>
        TaskPlanChanges.Refusals(One, Before, after, steps, task ?? Task);

    private static string Changed(string from, string to)
    {
        Assert.Contains(from, Before);
        return Before.Replace(from, to);
    }

    [Fact]
    public void A_document_left_as_it_was_is_kept_by_any_task() =>
        Assert.Empty(TaskPlanChanges.Refusals(One, Before, Before, [], null));

    public static TheoryData<string, string[]> Kept => new()
    {
        { Changed("- [ ] [[b]] {after a}", "- [x] [[b]] {after a; by SAL-TK-7}"), ["b"] },
        { Changed("      running on.\n", "      running on.\n  - [x] [[b.1]] {by SAL-TK-7} The half built.\n  - [ ] [[b.2]] {after SAL-PL-2a} The half left.\n"), ["b"] },
        { Changed("  - [ ] [[c.2]] Two.", "  - [x] [[c.2]] {by SAL-TK-7} Two."), ["c.2"] },
        { Changed("- [ ] [[c]] Third.\n  - [x] [[c.1]] {by SAL-TK-3} One.\n  - [ ] [[c.2]] Two.", "- [x] [[c]] Third.\n  - [x] [[c.1]] {by SAL-TK-3} One.\n  - [x] [[c.2]] {by SAL-TK-7} Two."), ["c.2"] },
        { Changed("  - [ ] [[c.2]] Two.", "  - [x] [[c.2]] {by SAL-TK-7} Two, its first half.\n  - [ ] [[c.3]] {after b} Two, its second half."), ["c.2"] },
        { Changed("  - [ ] [[c.2]] Two.", "  - [x] [[c.2]] {by SAL-TK-7} Two.\n  - [ ] [[c.3]] More of three."), ["c"] },
    };

    [Theory]
    [MemberData(nameof(Kept))]
    public void A_task_keeps_ticks_and_parts_of_its_own_steps(string after, string[] steps) =>
        Assert.Empty(Refusals(after, steps));

    public static TheoryData<string, string[], string> Refused => new()
    {
        { Changed("  - [ ] [[c.2]] Two.", "  - [x] [[c.2]] {by SAL-TK-7} Two."), ["b"], "changed outside step b" },
        { Changed("- [x] [[a]] First.", "- [ ] [[a]] First."), ["b"], "changed outside step b" },
        { Changed("- [ ] [[d]] {gate}", "- [ ] [[e]] A step of its own.\n- [ ] [[d]] {gate}"), ["b"], "changed outside step b" },
        { Changed("Territory: src/**", "Territory: src/**, docs/**"), ["b"], "changed outside step b" },
        { Changed("  - [ ] [[c.2]] Two.", "  - [x] [[c.2]] {by SAL-TK-7} Two.\n\nBuilt 2026-12-02 as SAL-TK-7."), ["c.2"], "changed outside step c" },
        { Changed("      running on.\n", "      running on.\n\nA note between.\n\n  - [ ] [[b.1]] The half left.\n"), ["b"], "changed outside step b" },
        { Changed("      running on.", "      running on, and on."), ["b"], "Step b's line is changed" },
        { Changed("- [ ] [[b]] {after a}", "- [ ] [[b]]"), ["b"], "Step b's line is changed" },
        { Changed("- [ ] [[b]] {after a}", "- [x] [[b]] {after a}"), ["b"], "ticked without naming the task. It is written `[[b]] {by SAL-TK-7}`" },
        { Changed("- [ ] [[b]] {after a}", "- [x] [[b]] {after a; by SAL-TK-9}"), ["b"], "ticked without naming the task" },
        { Changed("      running on.\n", "      running on.\n  - [x] [[b.1]] The half built.\n"), ["b"], "Part b.1 is ticked without naming the task" },
        { Changed("      running on.\n", "      running on.\n  - [ ] [[b.1]] {human} The half left.\n"), ["b"], "Part b.1 is marked human or spends" },
        { Changed("      running on.\n", "      running on.\n  - [ ] [[b.1]] {gate} The half left.\n"), ["b"], "Part b.1 is marked gate, plan or dropped" },
        { Changed("- [ ] [[b]] {after a} Second,\n      running on.\n", ""), ["b"], "Step b is missing" },
        { Changed("[[c.1]] {by SAL-TK-3} One.", "[[c.1]] {by SAL-TK-3} One, reworded."), ["c.2"], "Part c.1 is changed or taken away" },
        { Changed("  - [x] [[c.1]] {by SAL-TK-3} One.", "  - [ ] [[c.1]] One."), ["c"], "Part c.1 is changed or taken away" },
        { Changed("  - [ ] [[c.2]] Two.\n", ""), ["c.2"], "Part c.2 is taken away with no part in its place" },
        { Changed("- [ ] [[c]] Third.\n  - [x] [[c.1]] {by SAL-TK-3} One.\n  - [ ] [[c.2]] Two.", "- [x] [[c]] {by SAL-TK-7} Third.\n  - [x] [[c.1]] {by SAL-TK-3} One.\n  - [x] [[c.2]] {by SAL-TK-7} Two."), ["c.2"], "Step c is split, and its line is marked `by`" },
        { Changed("- [ ] [[b]] {after a}", "- [x] [[b]] {after a; by SAL-TK-7}"), [], "builds no step of SAL-PL-1" },
        { Changed("  - [x] [[c.1]] {by SAL-TK-3} One.\n  - [ ] [[c.2]] Two.\n", ""), ["c"], "Step c's parts are taken away" },
        { Changed("- [x] [[a]] First.", "- [ ] [[a]] First."), ["a"], "Step a is unticked" },
        { Changed("  - [x] [[c.1]] {by SAL-TK-3} One.", "  - [ ] [[c.1]] One."), ["c.1"], "Part c.1 is unticked" },
        { Changed("      running on.\n", "      running on.\n  - [ ] [[b.1]] {spends} The half left.\n"), ["b"], "Part b.1 is marked human or spends" },
    };

    [Theory]
    [MemberData(nameof(Refused))]
    public void Any_other_change_to_the_document_is_refused_and_said(string after, string[] steps, string said) =>
        Assert.Contains(Refusals(after, steps), refusal => refusal.Contains(said, StringComparison.Ordinal));

    [Fact]
    public void A_task_with_no_address_changes_nothing_in_the_document() =>
        Assert.NotEmpty(TaskPlanChanges.Refusals(One, Before, Changed("- [ ] [[b]] {after a}", "- [x] [[b]] {after a}"), ["b"], null));

    [Fact]
    public void Parts_of_the_tasks_taken_away_together_are_named_together()
    {
        const string before = "- [ ] [[c]] Third.\n  - [x] [[c.1]] {by SAL-TK-3} One.\n  - [ ] [[c.2]] Two.\n  - [ ] [[c.3]] Three.\n- [ ] [[d]] {gate} Land.";
        const string after = "- [ ] [[c]] Third.\n  - [x] [[c.1]] {by SAL-TK-3} One.\n- [ ] [[d]] {gate} Land.";

        Assert.Equal(["Parts c.2 and c.3 are taken away with no part in their place. A part of the task's is ticked, or written again as parts."],
            TaskPlanChanges.Refusals(One, before, after, ["c.2", "c.3"], Task));
    }

    [Fact]
    public void A_line_runs_to_its_last_indented_line()
    {
        var plan = PlanReadingTests.Plan(Before);

        Assert.Equal((6, 7), (plan.Find("b")!.Line, plan.Find("b")!.Last));
        Assert.Equal((10, 10), (plan.Find("c.2")!.Line, plan.Find("c.2")!.Last));
    }
}
