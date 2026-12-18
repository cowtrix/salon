namespace Salon.Core.Tests;

public class StepSelectionTests
{
    private static readonly Workflow Workflow = new()
    {
        Id = "w",
        Steps =
        [
            new Step { Id = "implement", Kind = StepKind.Author },
            new Step { Id = "check", Kind = StepKind.Check },
            new Step { Id = "gate", Kind = StepKind.HumanGate },
        ],
    };

    [Fact]
    public void Each_attempt_of_a_loop_holds_only_its_own_records()
    {
        var task = Task(
            Start("implement", 1),
            Call("implement", 1, "build"),
            Outcome("implement", 1, call: 2),
            Finish("implement", 1),
            Start("check", 1),
            Call("check", 1, "between"),
            Finish("check", 1),
            Start("implement", 2),
            Call("implement", 2, "test"),
            Outcome("implement", 2, call: 9),
            Finish("implement", 2));

        var first = Assert.Single(Attempt(task, "implement", 1).Starts);
        var last = Attempt(task, "implement", null);

        Assert.Equal([2L, 3L, 4L], first.Events.Select(e => e.Seq));
        Assert.Equal(2, last.Attempt);
        var second = Assert.Single(last.Starts);
        Assert.Equal([9L, 10L, 11L], second.Events.Select(e => e.Seq));
        var call = Assert.Single(second.Calls);
        Assert.Equal(("test", 10L), (call.Started.Tool, call.Outcome!.Seq));
    }

    [Fact]
    public void Every_start_under_one_number_is_shown_and_one_cut_off_stays_unfinished()
    {
        var task = Task(
            Start("implement", 1),
            Start("implement", 1),
            Call("implement", 1, "build"),
            Finish("implement", 1));

        var starts = Attempt(task, "implement", null).Starts;

        Assert.Equal([1L, 2L], starts.Select(s => s.Seq));
        Assert.Null(starts[0].Finished);
        Assert.Equal(Delivery.Unknown, starts[0].Delivery);
        Assert.Empty(starts[0].Calls);
        Assert.NotNull(starts[1].Finished);
        Assert.Equal(Delivery.Shown, starts[1].Delivery);
        Assert.Null(Assert.Single(starts[1].Calls).Outcome);
    }

    [Fact]
    public void A_gate_gives_its_openings_and_decisions_in_order_and_takes_no_attempt()
    {
        var task = Task(
            new GateOpened { StepId = "gate" },
            new GateDecided { StepId = "gate", Approved = false },
            Start("implement", 1),
            new GateOpened { StepId = "gate" },
            new GateDecided { StepId = "gate", Approved = true });

        var gate = Assert.IsType<GateRecord>(StepSelection.Select(task, "gate", null, out _)!.Record);

        Assert.Equal([1L, 2L, 4L, 5L], gate.Moves.Select(e => e.Seq));
        Assert.Null(StepSelection.Select(task, "gate", 1, out var refusal));
        Assert.Contains("gate", refusal);
    }

    [Fact]
    public void A_step_not_yet_run_differs_from_one_an_older_log_says_little_of()
    {
        var task = Task(Start("implement", 1), Finish("implement", 1));

        Assert.IsType<NotRun>(StepSelection.Select(task, "check", null, out _)!.Record);

        var old = Assert.Single(Attempt(task, "implement", null).Starts);
        Assert.Null(old.RoleMark);
        Assert.Null(old.TextsMark);
        Assert.Null(old.BuildVersion);
        Assert.Empty(old.Granted!);
        Assert.Null(old.Model);
        Assert.Null(old.Provider);
    }

    [Theory]
    [InlineData("nowhere", null, "'nowhere'")]
    [InlineData("implement", 0, "not 0")]
    [InlineData("implement", -1, "not -1")]
    [InlineData("implement", 2, "no attempt 2")]
    [InlineData("check", 1, "no attempt 1")]
    public void What_the_task_does_not_hold_is_refused_by_name(string step, int? attempt, string told)
    {
        var task = Task(Start("implement", 1));

        Assert.Null(StepSelection.Select(task, step, attempt, out var refusal));
        Assert.Contains(told, refusal);
    }

    private static AttemptRecord Attempt(SavedTask task, string step, int? attempt) =>
        Assert.IsType<AttemptRecord>(StepSelection.Select(task, step, attempt, out _)!.Record);

    /// <summary>The events numbered from 1 in the order given, as a log numbers them.</summary>
    private static SavedTask Task(params TaskEvent[] events) =>
        new("t", Workflow, null, [.. events.Select((e, i) => e with { Seq = i + 1 })]);

    private static StepStarted Start(string step, int attempt) => new() { StepId = step, Attempt = attempt, BaseCommit = "abc" };

    private static StepFinished Finish(string step, int attempt) => new() { StepId = step, Attempt = attempt, Succeeded = false };

    private static ToolCallStarted Call(string step, int attempt, string tool) => new() { StepId = step, Attempt = attempt, Tool = tool };

    private static ToolCallFinished Outcome(string step, int attempt, long call) =>
        new() { StepId = step, Attempt = attempt, Call = call, ExitCode = 0 };
}
