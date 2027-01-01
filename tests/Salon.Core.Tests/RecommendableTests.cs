using Salon.Core;

namespace Salon.Core.Tests;

public class RecommendableTests
{
    private static RecommendationStanding Standing(string? then, string? now) => Recommendable.Standing(then!, now);

    private static string? Task(long opened = 5, string head = "aaaa", bool goesToDesk = false, bool summary = true, TaskOutcome outcome = TaskOutcome.AwaitingGate) =>
        Recommendable.Task(outcome, "gate", goesToDesk, opened, head, finalGate: true, summary);

    [Fact]
    public void A_tasks_recommendation_is_stale_once_its_gate_opened_again_or_its_branch_moved_and_over_once_it_is_decided()
    {
        var then = Task();

        Assert.Equal(RecommendationStanding.Current, Standing(then, Task()));
        Assert.Equal(RecommendationStanding.Stale, Standing(then, Task(opened: 9)));
        Assert.Equal(RecommendationStanding.Stale, Standing(then, Task(head: "bbbb")));
        Assert.Equal(RecommendationStanding.Over, Standing(then, Task(outcome: TaskOutcome.Approved)));
    }

    [Fact]
    public void A_task_does_not_wait_at_a_gate_of_the_desks_nor_before_salon_has_recorded_its_summary()
    {
        Assert.Null(Task(goesToDesk: true));
        Assert.Null(Task(summary: false));
    }

    [Fact]
    public void A_landings_recommendation_is_stale_on_a_new_commit_and_over_once_approved_or_gone()
    {
        var then = Recommendable.Landing(new PlanLanding("b", "aaaa"), null);

        Assert.Equal(RecommendationStanding.Current, Standing(then, Recommendable.Landing(new PlanLanding("b", "aaaa"), null)));
        Assert.Equal(RecommendationStanding.Stale, Standing(then, Recommendable.Landing(new PlanLanding("b", "bbbb"), null)));
        Assert.Equal(RecommendationStanding.Over, Standing(then, Recommendable.Landing(new PlanLanding("b", "aaaa"), new PlanLanding("b", "aaaa"))));
        Assert.Equal(RecommendationStanding.Over, Standing(then, Recommendable.Landing(null, null)));
    }

    [Fact]
    public void A_proposals_recommendation_is_over_once_the_proposal_is_being_approved_or_withdrawn()
    {
        var open = new Proposal(new TaskProposed { Id = "TST-PR-1", Name = "n", Description = "d", Workflow = "direct" }, null);
        var then = Recommendable.Proposal(open);

        Assert.Equal(RecommendationStanding.Current, Standing(then, Recommendable.Proposal(open)));
        Assert.Equal(RecommendationStanding.Over, Standing(then, Recommendable.Proposal(open with { Claim = new ProposalClaimed { Id = "TST-PR-1" } })));
        Assert.Equal(RecommendationStanding.Over, Standing(then, Recommendable.Proposal(open with { Withdrawn = true })));
    }

    [Fact]
    public void A_plans_recommendation_is_stale_once_its_document_changed_though_not_for_its_line_ends_and_over_once_approved()
    {
        string? Plan(string text, bool approved = false) => Recommendable.Plan(approved, declined: false, finished: false, text);
        var then = Plan("# A plan\n\nOne.\n");

        Assert.Equal(RecommendationStanding.Current, Standing(then, Plan("\uFEFF# A plan\r\n\r\nOne.\r\n")));
        Assert.Equal(RecommendationStanding.Stale, Standing(then, Plan("# A plan\n\nTwo.\n")));
        Assert.Equal(RecommendationStanding.Over, Standing(then, Plan("# A plan\n\nOne.\n", approved: true)));
    }

    [Fact]
    public void A_changes_recommendation_is_stale_once_the_change_is_replaced_and_over_once_none_waits_or_the_plan_is_finished()
    {
        var then = Recommendable.Change(approved: true, declined: false, finished: false, change: 1);

        Assert.Equal(RecommendationStanding.Current, Standing(then, Recommendable.Change(true, false, false, 1)));
        Assert.Equal(RecommendationStanding.Stale, Standing(then, Recommendable.Change(true, false, false, 2)));
        Assert.Equal(RecommendationStanding.Over, Standing(then, Recommendable.Change(true, false, false, null)));
        Assert.Equal(RecommendationStanding.Over, Standing(then, Recommendable.Change(true, false, finished: true, 1)));
    }

    [Fact]
    public void An_agents_later_recommendation_replaces_its_earlier_one_and_a_withdrawal_takes_it_back()
    {
        RecommendationMade Made(long seq, string reason) =>
            new() { Seq = seq, Target = "TST-TK-1", HoldsFor = "x", Reason = reason, Checkout = "here" };

        var state = new ConversationState().Apply(Made(1, "first")).Apply(Made(2, "second"));

        Assert.Equal("second", Assert.Single(state.Recommendations).Reason);
        Assert.Empty(state.Apply(new RecommendationWithdrawn { Seq = 3, Target = "TST-TK-1", Checkout = "here" }).Recommendations);
        Assert.Single(state.Apply(new RecommendationWithdrawn { Seq = 3, Target = "TST-TK-1", Checkout = "elsewhere" }).Recommendations);
    }

    [Fact]
    public void The_agent_of_a_plan_is_not_offered_the_tools()
    {
        Assert.Empty(Owner.Tools.Intersect(Recommendable.Tools));
    }
}
