using Salon.Core;

namespace Salon.Core.Tests;

public class MergeStandingTests
{
    private static readonly TaskEvent[] Approved =
    [
        .. TaskViewTests.ToTheGate,
        new GateDecided { StepId = "approve", Approved = true },
        new TaskFinished { Outcome = TaskOutcome.Approved },
        new OutcomeRecorded { Commit = "c4" },
    ];

    private static readonly Merged MergedIntoMain = new() { Into = "main", Commit = "m1" };

    private static readonly MergeHeld Held = new() { Into = "main", Reason = "It conflicts with main in src/a.cs." };

    private static TaskView ViewOf(params TaskEvent[] after) => TaskViewTests.ViewOf([.. Approved, .. after]);

    private static WorldNode TaskNode(TaskView view) =>
        WorldView.Of([new("demo")], [view with { Repository = "demo" }]).Find("demo/r")!;

    public static TheoryData<TaskEvent> Samples() =>
    [
        new Merged { Into = "feature/x", Commit = "abc123" },
        new MergeHeld { Into = "main", Reason = "It conflicts with main in a b.cs, c.cs." },
        new MergeHeld { Reason = "The repository is on no branch." },
    ];

    [Theory]
    [MemberData(nameof(Samples))]
    public void A_merge_event_is_one_line_and_survives_a_round_trip(TaskEvent e)
    {
        var line = SalonJson.SerializeEvent(e with { Seq = 3, At = new DateTimeOffset(2026, 11, 27, 10, 0, 0, TimeSpan.Zero) });

        var parsed = SalonJson.ParseEvent(line);

        Assert.DoesNotContain('\n', line);
        Assert.Equal(e with { Seq = 3, At = parsed.At }, parsed);
        Assert.Equal(line, SalonJson.SerializeEvent(parsed));
    }

    [Fact]
    public void Merged_and_held_events_carry_their_own_type_names()
    {
        Assert.Contains("\"type\":\"merged\"", SalonJson.SerializeEvent(MergedIntoMain));
        Assert.Contains("\"type\":\"mergeHeld\"", SalonJson.SerializeEvent(Held));
    }

    [Fact]
    public void A_task_no_merge_was_tried_for_has_no_merge_standing()
    {
        var view = ViewOf();

        Assert.Null(TaskState.Fold(Approved).Merge);
        Assert.Null(view.Merge);
        Assert.False(view.MergeWaits);
    }

    [Fact]
    public void A_merged_event_gives_a_standing_that_is_done()
    {
        var state = TaskState.Fold([.. Approved, MergedIntoMain]);
        var view = ViewOf(MergedIntoMain);

        Assert.Equal(new MergeStanding("main", "m1", null), state.Merge);
        Assert.Equal(state.Merge, view.Merge);
        Assert.True(view.Merge!.Done);
        Assert.False(view.MergeWaits);
    }

    [Fact]
    public void A_held_event_gives_a_standing_with_the_problem_that_waits()
    {
        var view = ViewOf(Held);

        Assert.Equal(new MergeStanding("main", null, "It conflicts with main in src/a.cs."), view.Merge);
        Assert.False(view.Merge!.Done);
        Assert.True(view.MergeWaits);
    }

    [Fact]
    public void A_hold_on_no_branch_has_no_branch_to_name()
    {
        var view = ViewOf(new MergeHeld { Reason = "The repository is on no branch." });

        Assert.Null(view.Merge!.Into);
        Assert.True(view.MergeWaits);
    }

    [Fact]
    public void A_merge_after_a_hold_replaces_it_and_stops_the_wait()
    {
        var view = ViewOf(Held, MergedIntoMain);

        Assert.Equal(new MergeStanding("main", "m1", null), view.Merge);
        Assert.False(view.MergeWaits);
    }

    [Fact]
    public void A_task_that_was_not_approved_never_waits_on_a_merge()
    {
        var view = TaskViewTests.ViewOf([
            .. TaskViewTests.ToTheGate,
            new GateDecided { StepId = "approve", Approved = false },
            new TaskFinished { Outcome = TaskOutcome.Rejected },
            Held,
        ]);

        Assert.False(view.MergeWaits);
    }

    [Fact]
    public void The_world_counts_a_held_merge_as_waiting_on_the_person()
    {
        var node = TaskNode(ViewOf(Held));

        Assert.Equal(NodeState.AwaitingHuman, node.State);
        Assert.True(node.WaitsOnHuman);
        Assert.True(node.Live);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_world_shows_a_merged_or_untried_approved_task_as_passed_and_not_waiting(bool merged)
    {
        var node = TaskNode(merged ? ViewOf(MergedIntoMain) : ViewOf());

        Assert.Equal(NodeState.Passed, node.State);
        Assert.False(node.WaitsOnHuman);
        Assert.False(node.Live);
    }

    [Fact]
    public void A_held_merge_later_merged_stops_waiting_in_the_world()
    {
        var node = TaskNode(ViewOf(Held, MergedIntoMain));

        Assert.Equal(NodeState.Passed, node.State);
        Assert.False(node.WaitsOnHuman);
    }

    [Fact]
    public void The_desk_tells_how_an_approved_task_stands_in_its_branch()
    {
        // A conversation's log records which standing the Desk was told of in these words, and salon matches them.
        Assert.Equal("approved, and merged into `main`", Desk.StandingOf(ViewOf(MergedIntoMain)));
        Assert.Equal("approved, but not merged: its branch waits on the user", Desk.StandingOf(ViewOf(Held)));
        Assert.Equal("approved", Desk.StandingOf(ViewOf()));
    }

    [Fact]
    public void The_desk_names_the_branch_a_task_was_merged_into()
    {
        Assert.Equal("approved, and merged into `feature/x`", Desk.StandingOf(ViewOf(new Merged { Into = "feature/x", Commit = "m2" })));
    }
}
