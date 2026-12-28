using Salon.Core;

namespace Salon.Core.Tests;

public class FrictionTests
{
    private static readonly Workflow Reviewed = new()
    {
        Id = "reviewed",
        Steps =
        [
            new Step { Id = "implement", Kind = StepKind.Author, WriteScope = ["src/**"] },
            new Step { Id = "check", Kind = StepKind.Check, Checks = ["build", "test"] },
            new Step { Id = "review", Kind = StepKind.Verify },
        ],
    };

    private static readonly DateTimeOffset Began = new(2026, 12, 4, 9, 0, 0, TimeSpan.Zero);

    /// <summary>The log of a task, a minute between one event and the next.</summary>
    private static IReadOnlyList<TaskEvent> Log(params TaskEvent[] events)
    {
        TaskEvent[] all = [new TaskStarted { TaskId = "t", WorkflowId = "reviewed", BaseCommit = "c0", TaskBranch = "salon/t" }, .. events];
        return [.. all.Select((e, i) => e with { Seq = i + 1, At = Began.AddMinutes(i) })];
    }

    private static IReadOnlyList<FrictionItem> Of(params TaskEvent[] events) => Friction.Of(Log(events), Reviewed);

    private static IReadOnlyList<FrictionItem> Of(FrictionKind kind, params TaskEvent[] events) => [.. Of(events).Where(i => i.Kind == kind)];

    private static StepStarted Started(string step, int attempt = 1) => new() { StepId = step, Attempt = attempt, BaseCommit = "c", Model = "m" };

    private static StepFinished Finished(string step, int attempt = 1, bool succeeded = true, string? commit = null, string result = "pass", params string[] files) =>
        new() { StepId = step, Attempt = attempt, Succeeded = succeeded, Commit = commit, Result = result, Files = files };

    private static UsageReported Used(int attempt, long tokens) => new() { StepId = "implement", Attempt = attempt, InputTokens = tokens };

    private static ToolCallRefused Refusal(string reason, params string[] select) => new() { StepId = "implement", Attempt = 1, Tool = "test", Select = select, Reason = reason };

    private static AgentOutput Called(string text) => new() { StepId = "implement", Attempt = 1, Kind = "toolCall", Text = text };

    private static CheckResult Checked(int exit, int attempt = 1, string output = "") => new() { StepId = "check", Attempt = attempt, Name = "test", ExitCode = exit, Output = output };

    private static LoopIteration Loop => new() { From = "review", BackTo = "implement", Count = 1 };

    private static SessionCompressed Squeezed(int attempt, long before = 0) => new() { StepId = "implement", Attempt = attempt, Trigger = "auto", TokensBefore = before };

    [Fact]
    public void A_session_compressed_twice_in_one_attempt_is_one_item_at_the_second_with_the_sizes()
    {
        var item = Assert.Single(Of(FrictionKind.Compressed, Squeezed(1, 90000), Squeezed(1, 120000), Squeezed(1, 150000)));

        Assert.Equal(("implement", 1, 3, Began.AddMinutes(2)), (item.StepId, item.Attempt!.Value, item.Count!.Value, item.At));
        Assert.Contains("90000, 120000, 150000", item.What);
    }

    [Fact]
    public void A_session_compressed_once_in_each_of_two_attempts_is_not_friction()
    {
        Assert.Empty(Of(FrictionKind.Compressed, Squeezed(1, 90000), Started("implement", 2), Squeezed(2, 90000)));
        Assert.Empty(Of(FrictionKind.Compressed));
    }

    [Fact]
    public void A_size_the_record_does_not_give_is_said_unknown()
    {
        var item = Assert.Single(Of(FrictionKind.Compressed, Squeezed(1), Squeezed(1, 100000)));

        Assert.Contains("unknown, 100000", item.What);
    }

    [Fact]
    public void A_resumed_attempt_counts_its_compressions_before_and_after_the_resume_together()
    {
        var item = Assert.Single(Of(FrictionKind.Compressed, Started("implement"), Squeezed(1, 90000), Started("implement"), Squeezed(1, 100000)));

        Assert.Equal((1, 2), (item.Attempt!.Value, item.Count!.Value));
    }

    [Fact]
    public void Refused_calls_are_one_item_for_each_attempt_and_tool_with_the_count_and_first_reason()
    {
        var item = Assert.Single(Of(Refusal("first"), Refusal("second")));

        Assert.Equal((FrictionKind.Refused, "t", "implement", 1, "test", 2, "first"), (item.Kind, item.TaskId, item.StepId, item.Attempt!.Value, item.Tool, item.Count!.Value, item.Quote));
        Assert.Equal(Began.AddMinutes(1), item.At);
    }

    [Theory]
    [InlineData(ToolCallFinished.TimedOut, 1)]
    [InlineData(ToolCallFinished.Failed, 1)]
    [InlineData(ToolCallFinished.Completed, 0)]
    public void A_call_broke_off_where_it_timed_out_or_failed(string end, int items)
    {
        var found = Of(
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "build" },
            new ToolCallFinished { StepId = "implement", Attempt = 1, Call = 2, ExitCode = -1, End = end });

        Assert.Equal(items, found.Count);
        Assert.All(found, i => Assert.Equal((FrictionKind.BrokeOff, "build"), (i.Kind, i.Tool)));
    }

    [Fact]
    public void A_call_made_three_times_with_no_file_changed_between_is_repeated()
    {
        var item = Assert.Single(Of(Called("Read {}"), Called("Read {}"), Called("Grep {}"), Called("Read {}")));

        Assert.Equal((FrictionKind.Repeated, "Read", 3, "Read {}"), (item.Kind, item.Tool, item.Count!.Value, item.Quote));
    }

    [Fact]
    public void A_call_made_twice_or_with_a_file_changed_between_is_not_repeated()
    {
        Assert.Empty(Of(Called("Read {}"), Called("Read {}")));
        Assert.Empty(Of(Called("Read {}"), Called("Read {}"), new FileChanged { StepId = "implement", Attempt = 1, Path = "a" }, Called("Read {}")));
    }

    [Fact]
    public void A_salon_tool_among_the_harnesss_calls_is_counted_from_salons_records_alone()
    {
        Assert.Empty(Of(Called("mcp__salon__test {}"), Called("mcp__salon__test {}"), Called("mcp__salon__test {}")));

        var items = Of(FrictionKind.Repeated, Called("mcp__salon__test {}"), Refusal("no"), Called("mcp__salon__test {}"), Refusal("no"), Called("mcp__salon__test {}"), Refusal("no"));

        Assert.Equal("test", Assert.Single(items).Tool);
    }

    [Fact]
    public void A_salon_tool_and_selection_refused_or_broken_off_three_times_is_repeated()
    {
        var item = Assert.Single(Of(FrictionKind.Repeated,
            Refusal("no", "A"), Refusal("no", "A"),
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "test", Select = ["A"] },
            new ToolCallFinished { StepId = "implement", Attempt = 1, Call = 4, ExitCode = -1, End = ToolCallFinished.TimedOut }));

        Assert.Equal((3, "A"), (item.Count!.Value, item.Quote));
        Assert.Empty(Of(FrictionKind.Repeated, Refusal("no", "A"), Refusal("no", "A"), Refusal("no", "B")));
    }

    private static TaskEvent[] Rounds(int attempts, Func<TaskEvent> between) =>
        [.. Enumerable.Range(1, attempts).SelectMany(n => (TaskEvent[])
            [.. n > 1 ? [between()] : Array.Empty<TaskEvent>(), Started("implement", n), Used(n, 10 * n), Finished("implement", n, commit: $"c{n}", files: $"f{n}")])];

    [Fact]
    public void A_step_that_reaches_a_fourth_attempt_has_gone_round_with_the_tokens_from_there()
    {
        var moves = new Queue<TaskEvent>(
        [
            Loop,
            new GateSentBack { StepId = "gate", BackTo = "implement" },
            new Retried { StepId = "implement", From = "review" },
            Loop,
        ]);

        var item = Assert.Single(Of(FrictionKind.WentRound, Rounds(5, moves.Dequeue)));

        Assert.Equal(((string?)null, (int?)null, 5), (item.StepId, item.Attempt, item.Count!.Value));
        Assert.Equal(90, item.TokensByModel!["m"]);
    }

    [Fact]
    public void Steps_that_go_round_together_are_one_item_with_the_tokens_of_all()
    {
        TaskEvent[] events =
        [
            .. Enumerable.Range(1, 4).SelectMany(n => (TaskEvent[])
            [
                .. n > 1 ? [Loop] : Array.Empty<TaskEvent>(),
                Started("implement", n), Used(n, 10 * n), Finished("implement", n, commit: $"c{n}", files: $"f{n}"),
                Started("check", n), Finished("check", n),
                Started("review", n), Used(n, 100 * n) with { StepId = "review" }, Finished("review", n),
            ]),
            Loop, Started("implement", 5), Used(5, 50),
        ];

        var item = Assert.Single(Of(FrictionKind.WentRound, events));

        Assert.Equal(5, item.Count);
        Assert.Matches("`implement` 5.*`check` 4.*`review` 4", item.What);
        Assert.Equal(40 + 50 + 400, item.TokensByModel!["m"]);
        // The log opens with the task's start, a minute before the first of these.
        Assert.Equal(Began.AddMinutes(1 + Array.FindIndex(events, e => e is StepStarted { StepId: "implement", Attempt: 4 })), item.At);
    }

    [Fact]
    public void A_third_attempt_or_one_run_for_another_cause_has_not_gone_round()
    {
        Assert.Empty(Of(FrictionKind.WentRound, Rounds(3, () => Loop)));
        Assert.Empty(Of(FrictionKind.WentRound, Rounds(5, () => new QuestionReplied { Question = 1 })));
    }

    [Fact]
    public void A_resumed_attempt_is_counted_once()
    {
        Assert.Empty(Of(FrictionKind.WentRound, [.. Rounds(3, () => Loop), Loop, Started("implement", 3)]));
    }

    [Fact]
    public void A_later_attempt_that_succeeds_with_no_commit_has_nothing_new()
    {
        var item = Assert.Single(Of(FrictionKind.NothingNew,
            Started("implement"), Finished("implement", commit: "a", files: "x"),
            Started("implement", 2), Used(2, 7), Finished("implement", 2),
            Started("implement", 3), Finished("implement", 3, commit: "b", files: "x")));

        Assert.Equal((2, 7L), (item.Attempt!.Value, item.TokensByModel!["m"]));
    }

    [Fact]
    public void A_first_attempt_a_failed_one_or_a_check_with_no_commit_is_not_listed_as_nothing_new()
    {
        Assert.Empty(Of(FrictionKind.NothingNew, Finished("implement")));
        Assert.Empty(Of(FrictionKind.NothingNew, Finished("implement", commit: "a", files: "x"), Finished("implement", 2, succeeded: false)));
        Assert.Empty(Of(FrictionKind.NothingNew, Finished("check"), Finished("check", 2)));
    }

    [Fact]
    public void A_check_that_fails_and_then_passes_on_the_same_work_passed_unchanged()
    {
        var item = Assert.Single(Of(FrictionKind.PassedUnchanged, Checked(1, output: "boom"), new Retried { StepId = "check", From = "check" }, Checked(0, 2)));

        Assert.Equal(("check", 1, "test", "boom"), (item.StepId, item.Attempt!.Value, item.Check, item.Output));
    }

    [Fact]
    public void A_check_that_passes_after_the_work_moved_did_not_pass_unchanged()
    {
        TaskEvent[] moves =
        [
            Finished("implement", 2, commit: "b"),
            Finished("implement", 2, succeeded: false, commit: "b") with { TimedOut = true },
            new StepHeld { StepId = "implement", Attempt = 2, Commit = "b" },
            new BroughtUpToDate { Base = "b", Head = "h" },
            new ConflictBegun { StepId = "implement", With = "p", Base = "b", Head = "h", Files = [], Marked = [] },
        ];

        Assert.All(moves, move => Assert.Empty(Of(FrictionKind.PassedUnchanged, Checked(1), move, Checked(0, 2))));
    }

    [Fact]
    public void Five_minutes_waited_to_start_and_for_resources_are_summed()
    {
        var item = Assert.Single(Of(new StartAdmitted { WaitedMs = 240_000 }, new ResourceGranted { StepId = "check", Attempt = 1, WaitedMs = 60_000 }));

        Assert.Equal((FrictionKind.Waited, TimeSpan.FromMinutes(5), (string?)null), (item.Kind, item.Waited!.Value, item.StepId));
        Assert.Empty(Of(new StartAdmitted { WaitedMs = 240_000 }, new ResourceGranted { StepId = "check", Attempt = 1, WaitedMs = 59_999 }));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_stop_is_listed_with_how_long_it_stood_until_it_was_acted_on(bool budget)
    {
        TaskEvent stop = budget ? new BudgetExceeded { Used = 2, Budget = 1 } : new Escalated { StepId = "implement", Reason = "why" };

        TaskEvent action = budget ? new BudgetRaised { Tokens = 1 } : new Retried { StepId = "implement", From = "implement" };

        var acted = Of(stop, new StartAdmitted(), action);
        var standing = Of(stop);

        Assert.Equal([FrictionKind.Stopped, FrictionKind.Waited], acted.Select(i => i.Kind));
        Assert.Equal(TimeSpan.FromMinutes(2), acted[1].Waited);
        Assert.Null(standing[1].Waited);
    }

    [Fact]
    public void An_escalation_is_acted_on_once_a_retry_is_set_to_wait_for_another_task()
    {
        var items = Of(new Escalated { StepId = "implement", Reason = "why" }, new WaitSet { Address = "X" }, new Retried { StepId = "implement", From = "implement" });

        Assert.Equal(TimeSpan.FromMinutes(1), items.Single(i => i.Kind == FrictionKind.Waited).Waited);
    }

    [Fact]
    public void A_step_or_check_stopped_at_its_time_and_a_write_outside_the_scope_are_stops()
    {
        var items = Of(
            Finished("implement", succeeded: false, commit: "a") with { TimedOut = true },
            Finished("review", succeeded: false) with { StoppedAtTime = true },
            Checked(-1, output: $"out\n{CheckStop.Note(TimeSpan.FromMinutes(1.5))}"),
            new ScopeViolation { StepId = "implement", Attempt = 2, Paths = ["notes.txt"] },
            Checked(-1, output: "could not start"));

        Assert.Equal(["implement", "review", "check", "implement"], items.Select(i => i.StepId));
        Assert.All(items, i => Assert.Equal(FrictionKind.Stopped, i.Kind));
        Assert.Contains("`notes.txt`", items[3].What);
    }

    [Fact]
    public void A_put_back_says_of_each_file_whether_it_was_outside_the_scope_or_a_command_left_it()
    {
        var item = Assert.Single(Of(new FilesPutBack { StepId = "implement", Attempt = 1, Paths = ["notes.txt", "src/made.log"], ByCommand = ["src/made.log"] }));

        Assert.Equal(FrictionKind.Stopped, item.Kind);
        Assert.Equal("wrote outside the write scope, and salon put back: `notes.txt`; a command left files, and salon put them back: `src/made.log`", item.What);
    }

    [Fact]
    public void The_findings_of_a_review_that_passed_are_kept_whole()
    {
        var item = Assert.Single(Of(Finished("review", result: "- one\n- two")));

        Assert.Equal((FrictionKind.ReviewFinding, "- one\n- two"), (item.Kind, item.Quote));
        Assert.Empty(Of(Finished("review"), Finished("review", succeeded: false, result: "- bad"), Finished("implement", result: "done", commit: "a", files: "x")));
    }
}
