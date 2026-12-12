using Salon.Core;

namespace Salon.Core.Tests;

public class ConflictResolutionTests
{
    private static readonly Address Plan = new("TST", "PL", 1);
    private static readonly Address Task = new("TST", "TK", 1);

    private const string Before = "# A plan\n\n- [ ] [[b]] Two.\n- [ ] [[c]] Three.\n";

    [Fact]
    public void A_tasks_split_is_made_again_on_the_document_the_branch_has()
    {
        var after = "# A plan\n\n- [ ] [[b]] Two.\n- [ ] [[c]] Three.\n  - [x] [[c.1]] {by TST-TK-1} Built.\n  - [ ] [[c.2]] Left.\n";
        var theirs = Before.Replace("- [ ] [[b]] Two.", "- [x] [[b]] {by TST-TK-9} Two.");

        var (text, why) = TaskPlanChanges.Redo(Plan, Before, after, theirs, ["c"], Task);

        Assert.Null(why);
        Assert.Equal(after.Replace("- [ ] [[b]] Two.", "- [x] [[b]] {by TST-TK-9} Two."), text);
    }

    [Fact]
    public void A_step_changed_on_both_sides_is_not_written()
    {
        var after = Before.Replace("- [ ] [[c]]", "- [x] [[c]] {by TST-TK-1}");
        var theirs = Before.Replace("Three.", "Three, and more.");

        var (text, why) = TaskPlanChanges.Redo(Plan, Before, after, theirs, ["c"], Task);

        Assert.Null(text);
        Assert.Equal("Step c was changed on both sides.", why);
    }

    private const string Split = "# A plan\n\n- [ ] [[c]] Three.\n  - [ ] [[c.1]] Left.\n  - [ ] [[c.2]] Right.\n- [ ] [[d]] Four.\n";

    [Fact]
    public void A_new_part_whose_number_is_taken_is_written_under_the_next_free_one_and_what_comes_after_it_follows()
    {
        // The task splits c.1 into itself and two more, one of which comes after the other.
        var after = Split.Replace(
            "  - [ ] [[c.1]] Left.\n",
            "  - [x] [[c.1]] {after c.3; by TST-TK-1} Left, built.\n  - [ ] [[c.3]] Mine.\n  - [ ] [[c.4]] {after c.3, c.2} More of mine.\n");
        // The branch's own c.3, and a part of its own that comes after it.
        var theirs = Split.Replace("  - [ ] [[c.2]] Right.\n", "  - [ ] [[c.2]] {after c.3} Right.\n  - [ ] [[c.3]] Theirs.\n");

        var (text, why) = TaskPlanChanges.Redo(Plan, Split, after, theirs, ["c.1"], Task);

        Assert.Null(why);
        Assert.Equal(
            "# A plan\n\n- [ ] [[c]] Three.\n  - [x] [[c.1]] {after c.5; by TST-TK-1} Left, built.\n  - [ ] [[c.5]] Mine.\n  - [ ] [[c.4]] {after c.5, c.2} More of mine.\n"
            + "  - [ ] [[c.2]] {after c.3} Right.\n  - [ ] [[c.3]] Theirs.\n- [ ] [[d]] Four.\n",
            text);
    }

    [Fact]
    public void A_new_part_the_branch_has_already_as_written_is_not_written_again()
    {
        var after = Split.Replace("  - [ ] [[c.2]] Right.\n", "  - [ ] [[c.2]] Right, less.\n  - [ ] [[c.3]] The rest.\n");

        var (text, why) = TaskPlanChanges.Redo(Plan, Split, after, after, ["c.2"], Task);

        Assert.Null(why);
        Assert.Equal(after, text);
    }

    [Theory]
    [InlineData("- [x] [[c.1]] {by TST-TK-9} Left.")]
    [InlineData("- [ ] [[c.1]] Left, and more.")]
    public void A_part_ticked_or_changed_on_both_sides_is_not_written(string there)
    {
        var after = Split.Replace("  - [ ] [[c.1]] Left.\n", "  - [x] [[c.1]] {by TST-TK-1} Left.\n");
        var theirs = Split.Replace("- [ ] [[c.1]] Left.", there);

        var (text, why) = TaskPlanChanges.Redo(Plan, Split, after, theirs, ["c.1"], Task);

        Assert.Null(text);
        Assert.Equal("Part c.1 was changed on both sides.", why);
    }

    [Fact]
    public void A_conflict_begun_makes_the_merged_commit_the_base_and_has_the_author_run_with_nobody_sending_it_back()
    {
        var state = TaskState.Initial
            .Apply(new LoopIteration { From = "review", BackTo = "implement", Count = 2 })
            .Apply(new ConflictBegun { StepId = "implement", With = "tst/pl-1", Base = "tip", Head = "merge", Files = ["a", "plan.md"], Marked = ["a"] });

        Assert.Equal(("tip", "merge", "implement", StepPhase.Ready), (state.BaseCommit, state.Head, state.CurrentStep, state.Phase));
        Assert.Null(state.SentBackBy);
        Assert.Empty(state.LoopCounts);
        Assert.Equal(1, state.ConflictsBegun);
        Assert.Equal(["a"], state.ConflictMarked);
    }
}
