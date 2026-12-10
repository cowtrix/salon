using Salon.Core;

namespace Salon.Core.Tests;

public class DeclinedTests
{
    private static readonly TaskEvent[] Approved =
    [
        .. TaskViewTests.ToTheGate,
        new GateDecided { StepId = "approve", Approved = true },
        new TaskFinished { Outcome = TaskOutcome.Approved },
        new OutcomeRecorded { Commit = "c4" },
        new MergeHeld { Into = "main", Reason = "It conflicts with main in src/a.cs." },
    ];

    private static readonly BranchTagged Tagged = new() { Tag = "salon/declined/sal/tk-5", Commit = "c4" };

    private static TaskView ViewOf(params TaskEvent[] after) => TaskViewTests.ViewOf([.. Approved, .. after]);

    [Theory]
    [InlineData("SAL", "TK", 5, "sal/tk-5")]
    [InlineData("A1B", "CN", 120, "a1b/cn-120")]
    public void An_address_names_its_branch_in_lower_case(string prefix, string kind, long number, string branch) =>
        Assert.Equal(branch, new Address(prefix, kind, number).Branch);

    [Fact]
    public void A_branch_tag_survives_a_round_trip_under_its_own_type_name()
    {
        var e = Tagged with { Seq = 4, At = new DateTimeOffset(2026, 11, 27, 10, 0, 0, TimeSpan.Zero) };

        var line = SalonJson.SerializeEvent(e);
        var parsed = SalonJson.ParseEvent(line);

        Assert.Contains("\"type\":\"branchTagged\"", line);
        Assert.DoesNotContain('\n', line);
        Assert.Equal(e with { At = parsed.At }, parsed);
    }

    [Fact]
    public void The_tag_prefixes_are_the_ones_the_branch_is_tagged_under()
    {
        Assert.Equal("salon/rejected/", BranchTagged.Rejected);
        Assert.Equal("salon/declined/", BranchTagged.Declined);
    }

    [Fact]
    public void A_task_with_no_tag_event_has_no_tag()
    {
        Assert.Null(TaskState.Fold(Approved).Tag);
        Assert.Null(ViewOf().Tag);
    }

    [Fact]
    public void A_tag_event_folds_into_the_state_and_the_view()
    {
        Assert.Equal(Tagged.Tag, TaskState.Fold([.. Approved, Tagged]).Tag);
        Assert.Equal(Tagged.Tag, ViewOf(Tagged).Tag);
    }

    [Fact]
    public void A_held_merge_waits_until_the_task_is_declined()
    {
        Assert.True(ViewOf().MergeWaits);

        var declined = ViewOf(new GivenUp { By = "sean" });

        Assert.False(declined.MergeWaits);
        Assert.True(declined.GivenUp);
        Assert.Equal(TaskOutcome.Approved, declined.Outcome);
        Assert.True(declined.Finished);
    }

    [Fact]
    public void The_world_shows_an_approved_task_declined_after_its_merge_was_held_as_failed_and_waiting_on_nobody()
    {
        var view = ViewOf(new GivenUp { By = "sean" }) with { Repository = "demo" };

        var node = WorldView.Of([new("demo")], [view]).Find("demo/r")!;

        Assert.Equal(NodeState.Failed, node.State);
        Assert.False(node.WaitsOnHuman);
        Assert.False(node.Live);
        Assert.True(node.GivenUp);
    }

    [Fact]
    public void The_desk_tells_an_approved_task_declined_after_a_held_merge_is_not_to_be_merged()
    {
        // A conversation's log records which standing the Desk was told of in these words, and salon matches them.
        Assert.Equal("approved, then declined by the user: its branch is not to be merged", Desk.StandingOf(ViewOf(new GivenUp { By = "sean" })));
    }

    [Fact]
    public void The_desk_tells_a_task_declined_after_escalating_and_after_a_budget_stop()
    {
        var escalated = TaskViewTests.ViewOf([.. TaskViewTests.ToTheGate[..12], new Escalated { StepId = "check", Reason = "limit" }, new GivenUp { By = "sean" }, new TaskFinished { Outcome = TaskOutcome.Escalated }]);
        var budget = TaskViewTests.ViewOf([.. TaskViewTests.ToTheGate[..13], new BudgetExceeded { Used = 120, Budget = 100 }, new GivenUp { By = "sean" }, new TaskFinished { Outcome = TaskOutcome.BudgetExceeded }]);

        Assert.Equal("declined by the user after escalating", Desk.StandingOf(escalated));
        Assert.Equal("declined by the user after stopping for budget", Desk.StandingOf(budget));
    }

    [Fact]
    public void A_task_declined_at_its_gate_is_escalated_at_the_gate_step_and_given_up()
    {
        var view = TaskViewTests.ViewOf([
            .. TaskViewTests.ToTheGate,
            new Escalated { StepId = "approve", Reason = "Declined at the gate, by sean." },
            new GivenUp { By = "sean" },
            new TaskFinished { Outcome = TaskOutcome.Escalated },
        ]);

        Assert.True(view.GivenUp);
        Assert.True(view.Finished);
        Assert.Equal(TaskOutcome.Escalated, view.Outcome);
        Assert.Equal("approve", view.EscalatedStep);
        Assert.Equal("declined by the user after escalating", Desk.StandingOf(view));
    }
}
