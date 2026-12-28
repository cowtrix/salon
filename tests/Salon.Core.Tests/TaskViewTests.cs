using Salon.Core;

namespace Salon.Core.Tests;

public class TaskViewTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 25, 9, 0, 0, TimeSpan.Zero);

    private static readonly Workflow Workflow = Workflows.WithLoops();

    private static readonly TaskStarted Started = new()
    {
        TaskId = "r",
        WorkflowId = "test",
        BaseCommit = "c0",
        TaskBranch = "salon/r",
        Description = "do it",
        Budget = 1000,
        Models = new Dictionary<string, string> { ["strong"] = "model-s", ["verifier"] = "model-v" },
    };

    /// <summary>implement, a failed check, back to implement, a passed check, review, and the gate opened.</summary>
    internal static readonly TaskEvent[] ToTheGate =
    [
        Started,
        new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "model-s" },
        new AgentOutput { StepId = "implement", Attempt = 1, Kind = "text", Text = "reading" },
        new AgentOutput { StepId = "implement", Attempt = 1, Kind = "toolCall", Text = "Edit a.cs" },
        new FileChanged { StepId = "implement", Attempt = 1, Path = "src/a.cs" },
        new FileChanged { StepId = "implement", Attempt = 1, Path = "src/a.cs" },
        new SessionCompressed { StepId = "implement", Attempt = 1, Trigger = "auto", TokensBefore = 90 },
        new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 100, OutputTokens = 20 },
        new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Commit = "c1", Result = "first try" },
        new StepStarted { StepId = "check", Attempt = 1, BaseCommit = "c1" },
        new CheckResult { StepId = "check", Attempt = 1, Name = "build", ExitCode = 7, Output = "boom" },
        new StepFinished { StepId = "check", Attempt = 1, Succeeded = false, Result = "check failed: build" },
        new LoopIteration { From = "check", BackTo = "implement", Count = 1 },
        new StepStarted { StepId = "implement", Attempt = 2, BaseCommit = "c1", Model = "model-s" },
        new UsageReported { StepId = "implement", Attempt = 2, InputTokens = 50, OutputTokens = 10 },
        new StepFinished { StepId = "implement", Attempt = 2, Succeeded = true, Commit = "c2", Result = "second try" },
        new StepStarted { StepId = "check", Attempt = 2, BaseCommit = "c2" },
        new CheckResult { StepId = "check", Attempt = 2, Name = "build", ExitCode = 0 },
        new StepFinished { StepId = "check", Attempt = 2, Succeeded = true, Result = "checks passed" },
        new StepStarted { StepId = "review", Attempt = 1, BaseCommit = "c2", Model = "model-v" },
        new UsageReported { StepId = "review", Attempt = 1, InputTokens = 30, OutputTokens = 5 },
        new StepFinished { StepId = "review", Attempt = 1, Succeeded = true, Result = "fine" },
        new GateOpened { StepId = "approve" },
        new SummaryRecorded { Commit = "c3" },
    ];

    public static TheoryData<string> LogNames() => [.. Logs.Keys];

    private static Dictionary<string, TaskEvent[]> Logs { get; } = new()
    {
        ["mid-step"] = ToTheGate[..5],
        ["sent back"] = ToTheGate[..13],
        ["at the gate"] = ToTheGate,
        ["approved"] =
        [
            .. ToTheGate,
            new GateDecided { StepId = "approve", Approved = true, By = "sean", Reason = "good" },
            new TaskFinished { Outcome = TaskOutcome.Approved },
            new OutcomeRecorded { Commit = "c4" },
        ],
        ["rejected"] =
        [
            .. ToTheGate,
            new GateDecided { StepId = "approve", Approved = false, By = "sean", Reason = "not wanted" },
            new TaskFinished { Outcome = TaskOutcome.Rejected },
            new OutcomeRecorded(),
        ],
        ["escalated"] =
        [
            .. ToTheGate[..12],
            new Escalated { StepId = "check", Reason = "the loop limit is used up" },
            new TaskFinished { Outcome = TaskOutcome.Escalated },
            new SummaryRecorded(),
        ],
        ["over budget"] =
        [
            .. ToTheGate[..13],
            new BudgetExceeded { Used = 120, Budget = 100 },
            new TaskFinished { Outcome = TaskOutcome.BudgetExceeded },
        ],
        ["escalated, waiting"] =
        [
            .. ToTheGate[..12],
            new Escalated { StepId = "check", Reason = "the loop limit is used up" },
        ],
        ["over budget, waiting"] =
        [
            .. ToTheGate[..13],
            new BudgetExceeded { Used = 120, Budget = 100 },
        ],
        ["asking"] =
        [
            Started,
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "model-s" },
            new QuestionAsked { StepId = "implement", Attempt = 1, Question = "Who reads it?", Blocks = "Step b" },
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = false, Asking = true, Commit = "c1", Result = "a draft" },
        ],
        ["at the provider's limit"] =
        [
            Started,
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "model-s" },
            new ProviderLimitReached { StepId = "implement", Attempt = 1, Until = Start.AddHours(2), Said = "at the limit" },
        ],
        ["held by a pause"] =
        [
            Started,
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "model-s" },
            new StepHeld { StepId = "implement", Attempt = 1, Commit = "c1", Files = ["src/a.txt"] },
            new TaskPaused { Held = [] },
        ],
    };

    private static TaskEvent[] Stamped(string name) =>
        [.. Logs[name].Select((e, i) => e with { Seq = i + 1, At = Start.AddSeconds(i) })];

    internal static TaskView ViewOf(params TaskEvent[] events) =>
        TaskView.Build("r", Workflow, [.. events.Select((e, i) => e with { Seq = i + 1, At = Start.AddSeconds(i) })], weights: new SalonConfig());

    internal static TaskView View(string name) => TaskView.Build("r", Workflow, Stamped(name), weights: new SalonConfig());

    private static StepStatus[] Statuses(TaskView view) => [.. view.Steps.Select(s => s.Status)];

    // The task has used 120 tokens. A log from before expected costs records none.
    [Theory]
    [InlineData(null, null)]
    [InlineData(100L, 20L)]
    [InlineData(120L, null)]
    public void A_task_is_past_its_expected_cost_only_where_it_has_one_and_has_used_more(long? expected, long? past)
    {
        var view = ViewOf([Started with { ExpectedCost = expected }, .. ToTheGate[1..8]]);

        Assert.Equal((expected, past), (view.ExpectedCost, view.PastExpectedCost));
    }

    [Fact]
    public void A_task_stopped_mid_step_shows_that_step_running_with_what_it_has_said_and_done()
    {
        var view = View("mid-step");

        Assert.Equal([StepStatus.Running, StepStatus.Waiting, StepStatus.Waiting, StepStatus.Waiting], Statuses(view));
        Assert.Equal(TaskOutcome.Running, view.Outcome);
        Assert.False(view.Finished);
        Assert.Equal("implement", view.CurrentStep);
        Assert.Equal("do it", view.Description);
        Assert.Equal(Start, view.StartedAt);
        Assert.Equal(Start.AddSeconds(4), view.LastEventAt);
        Assert.Equal(5, view.EventCount);

        var attempt = Assert.Single(view.Steps[0].Attempts);
        Assert.Null(attempt.Succeeded);
        Assert.Null(attempt.FinishedAt);
        Assert.Equal("model-s", attempt.Model);
        Assert.Equal([("text", "reading"), ("toolCall", "Edit a.cs")], attempt.Transcript.Select(t => (t.Kind, t.Text)));
        Assert.Equal(["src/a.cs"], attempt.Files);
        Assert.Equal("model-s", view.Steps[0].Model);
        Assert.Equal("model-v", view.Steps[2].Model);
        Assert.Null(view.Steps[1].Model);
    }

    private static TaskEvent[] FilesLog(IReadOnlyList<string>? recorded) =>
    [
        Started,
        new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0" },
        new FileChanged { StepId = "implement", Attempt = 1, Path = "src/live.cs" },
        new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Commit = "c1", Files = recorded },
    ];

    [Fact]
    public void A_finished_attempt_with_recorded_files_gives_those_in_place_of_the_live_ones()
    {
        var attempt = ViewOf(FilesLog(["src/b.cs", "src/written-by-shell.cs"])).Steps[0].Attempts.Single();

        Assert.Equal(["src/b.cs", "src/written-by-shell.cs"], attempt.Files);
    }

    [Fact]
    public void An_empty_recorded_list_replaces_the_live_files_with_nothing()
    {
        Assert.Empty(ViewOf(FilesLog([])).Steps[0].Attempts.Single().Files);
    }

    [Fact]
    public void A_log_written_before_files_were_recorded_keeps_the_live_files_and_reads_as_before()
    {
        Assert.Equal(["src/live.cs"], ViewOf(FilesLog(null)).Steps[0].Attempts.Single().Files);

        var old = SalonJson.ParseEvent("""{"type":"stepFinished","stepId":"implement","attempt":1,"succeeded":true}""");
        Assert.Null(Assert.IsType<StepFinished>(old).Files);
    }

    [Fact]
    public void Files_not_yet_recorded_show_the_live_ones_while_the_attempt_runs()
    {
        Assert.Equal(["src/live.cs"], ViewOf(FilesLog(["x"])[..3]).Steps[0].Attempts.Single().Files);
    }

    [Fact]
    public void A_failed_check_sent_back_by_a_loop_leaves_both_steps_waiting_with_their_attempts_kept()
    {
        var view = View("sent back");

        Assert.Equal([StepStatus.Waiting, StepStatus.Waiting, StepStatus.Waiting, StepStatus.Waiting], Statuses(view));
        Assert.Equal([new LoopView("check", "implement", 2, 1), new LoopView("review", "implement", 2, 0)], view.Loops);

        var implement = Assert.Single(view.Steps[0].Attempts);
        Assert.True(implement.Succeeded);
        Assert.Equal("first try", implement.Result);
        Assert.Equal("c1", implement.Commit);
        Assert.Equal((100, 20), (implement.InputTokens, implement.OutputTokens));
        Assert.Equal(90, Assert.Single(implement.Compressions).TokensBefore);

        var check = Assert.Single(view.Steps[1].Attempts);
        Assert.False(check.Succeeded);
        Assert.Equal("check failed: build", check.Result);
        Assert.Equal(("build", 7, "boom"), Assert.Single(check.Checks) is var c ? (c.Name, c.ExitCode, c.Output) : default);
        Assert.Equal("c1", view.WorkHead);
    }

    [Fact]
    public void A_task_at_its_gate_shows_the_gate_awaiting_a_decision()
    {
        var view = View("at the gate");

        Assert.Equal([StepStatus.Passed, StepStatus.Passed, StepStatus.Passed, StepStatus.AwaitingDecision], Statuses(view));
        Assert.Equal(TaskOutcome.AwaitingGate, view.Outcome);
        Assert.Equal([2, 2, 1, 1], view.Steps.Select(s => s.Attempts.Count));
        Assert.Null(Assert.Single(view.Steps[3].Attempts).Decision);
        Assert.True(view.SummaryRecorded);
        Assert.Equal("c3", view.SummaryCommit);
        Assert.Equal("c3", view.Head);
        Assert.Equal("c2", view.WorkHead);
        Assert.False(view.OutcomeRecorded);
    }

    [Fact]
    public void An_approved_task_shows_who_decided_and_why()
    {
        var view = View("approved");

        Assert.Equal(StepStatus.Passed, view.Steps[3].Status);
        Assert.Equal(TaskOutcome.Approved, view.Outcome);
        Assert.True(view.Finished);
        var decision = Assert.Single(view.Steps[3].Attempts).Decision!;
        Assert.Equal((true, "sean", "good"), (decision.Approved, decision.By, decision.Reason));
        Assert.True(view.OutcomeRecorded);
        Assert.Equal("c4", view.OutcomeCommit);
        Assert.Equal("c2", view.WorkHead);
    }

    [Fact]
    public void A_rejected_task_shows_its_gate_failed_and_the_outcome_left_uncommitted()
    {
        var view = View("rejected");

        Assert.Equal(StepStatus.Failed, view.Steps[3].Status);
        Assert.Equal(TaskOutcome.Rejected, view.Outcome);
        Assert.False(Assert.Single(view.Steps[3].Attempts).Decision!.Approved);
        Assert.True(view.OutcomeRecorded);
        Assert.Null(view.OutcomeCommit);
    }

    [Fact]
    public void An_escalated_task_names_the_step_and_the_reason()
    {
        var view = View("escalated");

        Assert.Equal([StepStatus.Passed, StepStatus.Escalated, StepStatus.Waiting, StepStatus.Waiting], Statuses(view));
        Assert.Equal(TaskOutcome.Escalated, view.Outcome);
        Assert.Equal(("check", "the loop limit is used up"), (view.EscalatedStep, view.EscalationReason));
        Assert.True(view.SummaryRecorded);
        Assert.Null(view.SummaryCommit);
    }

    [Fact]
    public void A_task_stopped_for_budget_says_what_was_used()
    {
        var view = View("over budget");

        Assert.Equal(TaskOutcome.BudgetExceeded, view.Outcome);
        Assert.Equal(new BudgetStop(120, 100), view.BudgetStop);
        Assert.True(view.Finished);
    }

    [Fact]
    public void A_task_stopped_again_at_the_same_bound_carries_the_record_of_the_later_stop()
    {
        var view = ViewOf(
            Started, new BudgetExceeded { Used = 120, Budget = 100 }, new BudgetRaised { Tokens = 0 }, new BudgetExceeded { Used = 130, Budget = 100 });

        Assert.Equal(4, view.BudgetRecord);
    }

    [Fact]
    public void A_step_started_again_before_it_finished_marks_the_earlier_attempt_interrupted()
    {
        TaskEvent[] events =
        [
            Started,
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "model-s" },
            new AgentOutput { StepId = "implement", Attempt = 1, Kind = "text", Text = "before the crash" },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "model-s" },
            new AgentOutput { StepId = "implement", Attempt = 1, Kind = "text", Text = "after the resume" },
        ];

        var attempts = TaskView.Build("r", Workflow, events).Steps[0].Attempts;

        Assert.Equal([true, false], attempts.Select(a => a.Interrupted));
        Assert.Equal(["before the crash"], attempts[0].Transcript.Select(t => t.Text));
        Assert.Equal(["after the resume"], attempts[1].Transcript.Select(t => t.Text));
    }

    [Fact]
    public void An_empty_log_and_events_for_unknown_steps_give_a_view_and_no_error()
    {
        var empty = TaskView.Build("r", Workflow, []);
        var strange = TaskView.Build("r", Workflow, [Started, new StepStarted { StepId = "nowhere", Attempt = 1, BaseCommit = "c0" }, new StepFinished { StepId = "nowhere", Attempt = 1, Succeeded = true }]);

        Assert.Equal("r", empty.TaskId);
        Assert.Null(empty.StartedAt);
        Assert.All(empty.Steps, s => Assert.Equal(StepStatus.Waiting, s.Status));
        Assert.All(strange.Steps, s => Assert.Empty(s.Attempts));
    }

    [Fact]
    public void Token_counts_too_large_to_add_do_not_throw()
    {
        TaskEvent[] events =
        [
            Started,
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "model-s" },
            new UsageReported { StepId = "implement", Attempt = 1, InputTokens = long.MaxValue, OutputTokens = long.MaxValue },
            new StepStarted { StepId = "implement", Attempt = 2, BaseCommit = "c0", Model = "model-s" },
            new UsageReported { StepId = "implement", Attempt = 2, InputTokens = long.MaxValue, OutputTokens = long.MaxValue },
        ];

        var step = TaskView.Build("r", Workflow, events).Steps[0];

        Assert.Equal(-2, step.InputTokens);
        Assert.Equal(-2, step.OutputTokens);
        Assert.Equal(-4, step.Tokens);
    }

    [Fact]
    public void Tool_calls_sit_in_the_transcript_in_order_with_how_each_ended()
    {
        var at = new DateTimeOffset(2026, 11, 25, 9, 0, 0, TimeSpan.Zero);
        TaskEvent[] events =
        [
            Started,
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "model-s", Seq = 2 },
            new AgentOutput { StepId = "implement", Attempt = 1, Kind = "text", Text = "building", Seq = 3 },
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "build", Seq = 4, At = at },
            new ToolCallFinished { StepId = "implement", Attempt = 1, Call = 4, ExitCode = 1, Output = "error CS1002", DurationMs = 2500, ChangedPaths = ["a.txt"], Seq = 5 },
            new ToolCallRefused { StepId = "implement", Attempt = 1, Tool = "shell", Reason = "There is no tool called 'shell'.", Seq = 6 },
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "test", Select = ["A.B", "C"], Seq = 7 },
            new ToolCallFinished { StepId = "implement", Attempt = 1, Call = 7, ExitCode = -1, End = ToolCallFinished.TimedOut, DurationMs = 600_000, Seq = 8 },
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "test", Seq = 9 },
        ];

        var transcript = TaskView.Build("r", Workflow, events).Steps[0].Attempts[0].Transcript;

        Assert.Equal(["text", "salonTool", "salonTool", "salonTool", "salonTool"], transcript.Select(t => t.Kind));
        Assert.Equal(["building", "build", "shell", "test A.B, C", "test"], transcript.Select(t => t.Text));
        Assert.Equal(at, transcript[1].At);
        Assert.Equal(("completed", 1, 2500L, "error CS1002"), (transcript[1].Call!.State, transcript[1].Call!.ExitCode, transcript[1].Call!.DurationMs, transcript[1].Call!.Output));
        Assert.Equal(["a.txt"], transcript[1].Call!.ChangedPaths);
        Assert.Equal(("refused", "There is no tool called 'shell'."), (transcript[2].Call!.State, transcript[2].Call!.Output));
        Assert.Equal(("timedOut", (int?)null), (transcript[3].Call!.State, transcript[3].Call!.ExitCode));
        Assert.Equal(["A.B", "C"], transcript[3].Call!.Select);
        Assert.Equal("running", transcript[4].Call!.State);
    }

    [Fact]
    public void A_call_with_no_end_is_interrupted_once_its_attempt_is_over_or_started_again()
    {
        TaskEvent[] finished =
        [
            Started,
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "model-s", Seq = 2 },
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "test", Seq = 3 },
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Seq = 4 },
        ];
        TaskEvent[] startedAgain =
        [
            Started,
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "model-s", Seq = 2 },
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "test", Seq = 3 },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "model-s", Seq = 4 },
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "test", Seq = 5 },
            new ToolCallFinished { StepId = "implement", Attempt = 1, Call = 3, ExitCode = 0, Seq = 6 },
        ];

        var over = TaskView.Build("r", Workflow, finished).Steps[0].Attempts;
        var again = TaskView.Build("r", Workflow, startedAgain).Steps[0].Attempts;

        Assert.Equal("interrupted", over[0].Transcript[0].Call!.State);
        Assert.Equal("interrupted", again[0].Transcript[0].Call!.State);
        Assert.Equal("running", again[1].Transcript[0].Call!.State);
    }

    [Fact]
    public void A_workflow_that_names_a_step_twice_shows_it_once()
    {
        var twice = Workflow with { Steps = [.. Workflow.Steps, Workflow.Steps[1], Workflow.Steps[0]] };

        var view = TaskView.Build("r", twice, Stamped("sent back"));

        Assert.Equal(["implement", "check", "review", "approve"], view.Steps.Select(s => s.Step.Id));
        Assert.Equal([StepStatus.Waiting, StepStatus.Waiting, StepStatus.Waiting, StepStatus.Waiting], Statuses(view));
        Assert.Single(view.Steps[1].Attempts);
    }

    [Theory]
    [MemberData(nameof(LogNames))]
    public void Tokens_by_step_and_by_model_each_add_up_to_the_tasks_total(string name)
    {
        var events = Stamped(name);
        var view = TaskView.Build("r", Workflow, events, weights: new SalonConfig());
        var total = TaskState.Fold(events).TokensByModel.Values.Sum();

        Assert.Equal(total, view.WeightedTokens);
        Assert.Equal(total, view.Steps.Sum(s => s.Tokens));
        Assert.Equal(total, view.Steps.Sum(s => s.WeightedTokens));
        Assert.Equal(total, view.TokensByModel.Values.Sum());
        Assert.Equal(total, view.WeightedByModel!.Values.Sum());
    }

    [Fact]
    public void A_log_already_written_counts_weighted_for_the_task_each_model_and_each_step()
    {
        var weights = new SalonConfig
        {
            Models = new Dictionary<string, string> { ["strong"] = "model-s", ["verifier"] = "model-v" },
            Weights = new Dictionary<string, double> { ["strong"] = 0.05, ["verifier"] = 3 },
        };

        var view = TaskView.Build("r", Workflow, Stamped("at the gate"), weights: weights);

        Assert.Equal(114, view.WeightedTokens);
        Assert.Equal(9, view.WeightedByModel!["model-s"]);
        Assert.Equal(105, view.WeightedByModel["model-v"]);
        Assert.Equal([9L, 0, 105, 0], view.Steps.Select(s => s.WeightedTokens!.Value));
        Assert.Equal([180, 0, 35, 0], view.Steps.Select(s => s.Tokens));
        Assert.Equal(215, view.Steps.SelectMany(s => s.Attempts).Sum(a => a.InputTokens + a.OutputTokens));
    }

    [Fact]
    public void A_view_given_no_weights_gives_no_weighted_use()
    {
        var view = TaskView.Build("r", Workflow, Stamped("at the gate"));

        Assert.Null(view.WeightedTokens);
        Assert.Null(view.WeightedByModel);
        Assert.All(view.Steps, s => Assert.Null(s.WeightedTokens));
        Assert.Equal(215, view.TokensByModel.Values.Sum());
    }

    [Fact]
    public void Tokens_are_split_by_the_model_each_attempt_ran_on()
    {
        var view = View("at the gate");

        Assert.Equal(180, view.TokensByModel["model-s"]);
        Assert.Equal(35, view.TokensByModel["model-v"]);
        Assert.Equal([180, 0, 35, 0], view.Steps.Select(s => s.Tokens));
    }

    [Fact]
    public void A_task_at_the_providers_limit_shows_its_step_waiting_there_until_it_is_resumed()
    {
        var view = View("at the provider's limit");

        Assert.Equal(TaskOutcome.ProviderLimit, view.Outcome);
        Assert.Equal(StepStatus.AtLimit, view.Steps[0].Status);
        Assert.Equal(Start.AddHours(2), view.ProviderStop?.Until);

        var resumed = ViewOf([.. Logs["at the provider's limit"], new ProviderLimitResumed { By = "sean" }]);

        Assert.Equal(TaskOutcome.Running, resumed.Outcome);
        Assert.Null(resumed.ProviderStop);
    }

    [Fact]
    public void An_attempt_a_pause_stopped_is_neither_running_nor_judged()
    {
        var step = View("held by a pause").Steps[0];

        Assert.Equal(StepStatus.Paused, step.Status);
        var attempt = Assert.Single(step.Attempts);
        Assert.True(attempt.Held);
        Assert.Null(attempt.Succeeded);
        Assert.NotNull(attempt.FinishedAt);
    }

    [Fact]
    public void Every_status_is_covered_by_these_logs()
    {
        var seen = Logs.Keys.SelectMany(name => Statuses(View(name))).ToHashSet();

        Assert.Equal(Enum.GetValues<StepStatus>().ToHashSet(), seen);
    }
}
