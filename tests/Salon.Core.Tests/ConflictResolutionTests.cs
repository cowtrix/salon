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
