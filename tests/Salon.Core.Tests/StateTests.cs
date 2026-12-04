using Salon.Core;

namespace Salon.Core.Tests;

public class EventJsonTests
{
    public static TheoryData<TaskEvent> Samples() =>
    [
        new TaskStarted { TaskId = "r", WorkflowId = "w", BaseCommit = "abc", TaskBranch = "salon/r", Models = new Dictionary<string, string> { ["strong"] = "m" }, Budget = 9 },
        new StepStarted { StepId = "s", Attempt = 2, BaseCommit = "abc", Model = "m" },
        new AgentOutput { StepId = "s", Attempt = 1, Kind = "text", Text = "line one\nline two" },
        new FileChanged { StepId = "s", Attempt = 1, Path = "src/a b.cs" },
        new UsageReported { StepId = "s", Attempt = 1, InputTokens = 3, OutputTokens = 4 },
        new ScopeViolation { StepId = "s", Attempt = 1, Paths = ["x", "y"] },
        new FilesPutBack { StepId = "s", Attempt = 1, Paths = ["x", "y"] },
        new SessionCompressed { StepId = "s", Attempt = 1, Trigger = "auto", TokensBefore = 150000 },
        new CheckResult { StepId = "c", Attempt = 1, Name = "build", ExitCode = 1, Output = "boom" },
        new StepFinished { StepId = "s", Attempt = 1, Succeeded = true, Commit = "def", Result = "ok" },
        new LoopIteration { From = "c", BackTo = "s", Count = 1 },
        new Escalated { StepId = "c", Reason = "limit" },
        new GateOpened { StepId = "g" },
        new GateDecided { StepId = "g", Approved = true },
        new BudgetExceeded { Used = 10, Budget = 5 },
        new TaskFinished { Outcome = TaskOutcome.Approved },
    ];

    [Theory]
    [MemberData(nameof(Samples))]
    public void Each_event_is_one_line_and_survives_a_round_trip(TaskEvent e)
    {
        var stamped = e with { Seq = 7, At = new DateTimeOffset(2026, 11, 24, 10, 0, 0, TimeSpan.Zero) };

        var line = SalonJson.SerializeEvent(stamped);
        var parsed = SalonJson.ParseEvent(line);

        Assert.DoesNotContain('\n', line);
        Assert.IsType(e.GetType(), parsed);
        Assert.Equal(7, parsed.Seq);
        Assert.Equal(line, SalonJson.SerializeEvent(parsed));
    }
}

public class TaskStateTests
{
    [Fact]
    public void Folding_a_recorded_task_gives_its_state()
    {
        TaskEvent[] events =
        [
            new TaskStarted { TaskId = "r", WorkflowId = "w", BaseCommit = "c0", TaskBranch = "salon/r", Budget = 100 },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0" },
            new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 10, OutputTokens = 5 },
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Commit = "c1", Result = "first" },
            new StepStarted { StepId = "check", Attempt = 1, BaseCommit = "c1" },
            new StepFinished { StepId = "check", Attempt = 1, Succeeded = false, Result = "check failed: test" },
            new LoopIteration { From = "check", BackTo = "implement", Count = 1 },
            new StepStarted { StepId = "implement", Attempt = 2, BaseCommit = "c1" },
            new UsageReported { StepId = "implement", Attempt = 2, InputTokens = 7, OutputTokens = 3 },
        ];

        var state = TaskState.Fold(events.Select((e, i) => e with { Seq = i + 1 }));

        Assert.Equal("r", state.TaskId);
        Assert.Equal("salon/r", state.TaskBranch);
        Assert.Equal("implement", state.CurrentStep);
        Assert.Equal(StepPhase.InProgress, state.Phase);
        Assert.Equal(2, state.CurrentAttempt);
        Assert.Equal("c1", state.CurrentBaseCommit);
        Assert.Equal("c1", state.Head);
        Assert.Equal(1, state.FinishedAttempts["implement"]);
        Assert.Equal(1, state.FinishedAttempts["check"]);
        Assert.Equal(1, state.LoopCounts["check"]);
        Assert.Equal("first", state.Results["implement"]);
        Assert.Equal(25, state.TokensByModel.Values.Sum());
        Assert.Equal(TaskOutcome.Running, state.Outcome);
        Assert.False(state.Finished);
        Assert.Equal(9, state.LastSeq);
    }

    [Fact]
    public void Terminal_events_set_the_outcome()
    {
        var open = TaskState.Initial.Apply(new GateOpened { StepId = "g" });
        Assert.Equal(TaskOutcome.AwaitingGate, open.Outcome);
        Assert.Equal(TaskOutcome.Rejected, open.Apply(new GateDecided { StepId = "g", Approved = false }).Outcome);
        Assert.Equal(TaskOutcome.Running, open.Apply(new GateDecided { StepId = "g", Approved = true }).Outcome);
        Assert.Equal(TaskOutcome.Escalated, TaskState.Initial.Apply(new Escalated { StepId = "s", Reason = "r" }).Outcome);
        Assert.Equal(TaskOutcome.BudgetExceeded, TaskState.Initial.Apply(new BudgetExceeded { Used = 2, Budget = 1 }).Outcome);

        var finished = TaskState.Initial.Apply(new TaskFinished { Outcome = TaskOutcome.Approved });
        Assert.True(finished.Finished);
        Assert.Equal(TaskOutcome.Approved, finished.Outcome);
    }
}

public class PlannerTests
{
    private static readonly Workflow Workflow = Workflows.WithLoops();

    private static TaskState After(params TaskEvent[] events) =>
        TaskState.Fold(events.Prepend(new TaskStarted { TaskId = "r", WorkflowId = "w", BaseCommit = "c0", TaskBranch = "b", Budget = 100 }));

    private static StepFinished Finished(string step, int attempt, bool ok) =>
        new() { StepId = step, Attempt = attempt, Succeeded = ok, Result = "" };

    [Fact]
    public void A_new_task_starts_at_the_first_step()
    {
        var action = Assert.IsType<RunStep>(Planner.Next(After(), Workflow));

        Assert.Equal("implement", action.Step.Id);
        Assert.Equal(1, action.Attempt);
        Assert.Null(action.RewindTo);
    }

    [Fact]
    public void A_step_that_succeeds_is_followed_by_the_next_step()
    {
        var action = Assert.IsType<RunStep>(Planner.Next(After(Finished("implement", 1, true)), Workflow));

        Assert.Equal("check", action.Step.Id);
        Assert.Equal(1, action.Attempt);
    }

    [Fact]
    public void A_failed_step_with_loop_budget_left_goes_back()
    {
        var failed = After(Finished("implement", 1, true), Finished("check", 1, false));

        var back = Assert.IsType<LoopBack>(Planner.Next(failed, Workflow));
        Assert.Equal(("check", "implement", 1), (back.Loop.From, back.Loop.BackTo, back.Count));

        var looped = failed.Apply(new LoopIteration { From = "check", BackTo = "implement", Count = 1 });
        var retry = Assert.IsType<RunStep>(Planner.Next(looped, Workflow));
        Assert.Equal("implement", retry.Step.Id);
        Assert.Equal(2, retry.Attempt);
    }

    [Fact]
    public void A_failed_step_at_its_loop_limit_escalates()
    {
        var state = After(
            Finished("check", 1, false), new LoopIteration { From = "check", BackTo = "implement", Count = 1 },
            Finished("check", 2, false), new LoopIteration { From = "check", BackTo = "implement", Count = 2 },
            Finished("check", 3, false));

        Assert.Equal("check", Assert.IsType<Escalate>(Planner.Next(state, Workflow)).StepId);
    }

    [Fact]
    public void Each_loop_keeps_its_own_count()
    {
        var state = After(
            new LoopIteration { From = "check", BackTo = "implement", Count = 2 },
            Finished("review", 1, false));

        Assert.Equal(1, Assert.IsType<LoopBack>(Planner.Next(state, Workflow)).Count);
    }

    [Fact]
    public void A_failed_step_with_no_loop_escalates()
    {
        Assert.IsType<Escalate>(Planner.Next(After(Finished("implement", 1, false)), Workflow));
    }

    [Fact]
    public void An_interrupted_attempt_is_run_again_with_its_number_and_base()
    {
        var state = After(Finished("implement", 1, true), Finished("check", 1, false),
            new LoopIteration { From = "check", BackTo = "implement", Count = 1 },
            new StepStarted { StepId = "implement", Attempt = 2, BaseCommit = "c1" });

        var action = Assert.IsType<RunStep>(Planner.Next(state, Workflow));

        Assert.Equal(("implement", 2, "c1"), (action.Step.Id, action.Attempt, action.RewindTo));
    }

    [Fact]
    public void A_gate_is_opened_then_waited_on()
    {
        var beforeGate = After(Finished("review", 1, true));
        Assert.Equal("approve", Assert.IsType<OpenGate>(Planner.Next(beforeGate, Workflow)).Step.Id);

        var open = beforeGate.Apply(new GateOpened { StepId = "approve" });
        Assert.IsType<WaitForGate>(Planner.Next(open, Workflow));

        var approved = open.Apply(new GateDecided { StepId = "approve", Approved = true });
        Assert.Equal(TaskOutcome.Approved, Assert.IsType<Finish>(Planner.Next(approved, Workflow)).Outcome);

        var rejected = open.Apply(new GateDecided { StepId = "approve", Approved = false });
        Assert.Equal(TaskOutcome.Rejected, Assert.IsType<Finish>(Planner.Next(rejected, Workflow)).Outcome);
    }

    [Fact]
    public void A_spent_budget_stops_before_the_next_provider_step()
    {
        var spent = After(
            new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 80, OutputTokens = 20 },
            Finished("implement", 1, true));

        Assert.IsType<RunStep>(Planner.Next(spent, Workflow, Unweighted));

        var afterCheck = spent.Apply(Finished("check", 1, true));
        var stop = Assert.IsType<StopForBudget>(Planner.Next(afterCheck, Workflow, Unweighted));
        Assert.Equal((100, 100), (stop.Used, stop.Budget));
    }

    [Fact]
    public void A_task_stops_at_its_budget_in_weighted_tokens_each_model_at_its_weight()
    {
        var weights = Weighing(("model-a", 0.5), ("model-b", 3));
        var state = After(
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "model-a" },
            new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 70, OutputTokens = 10, CachedInputTokens = 20 },
            Finished("implement", 1, true),
            new StepStarted { StepId = "check", Attempt = 1, BaseCommit = "c1" },
            Finished("check", 1, true),
            new StepStarted { StepId = "review", Attempt = 1, BaseCommit = "c1", Model = "model-b" },
            new UsageReported { StepId = "review", Attempt = 1, InputTokens = 23 },
            Finished("review", 1, false));

        Assert.Equal(99, state.WeightedTokens(weights));
        Assert.IsType<LoopBack>(Planner.Next(state, Workflow, weights));

        var more = state.Apply(new UsageReported { StepId = "review", Attempt = 1, InputTokens = 1 })
            .Apply(new LoopIteration { From = "review", BackTo = "implement", Count = 1 });

        Assert.Equal(102, more.WeightedTokens(weights));
        Assert.Equal(new StopForBudget(102, 100), Planner.Next(more, Workflow, weights));
        Assert.IsType<RunStep>(Planner.Next(more, Workflow, Unweighted));
    }

    [Fact]
    public void No_task_is_stopped_for_its_budget_where_there_are_no_weights()
    {
        var spent = After(new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 500 }, Finished("implement", 1, true), Finished("check", 1, true));
        var interrupted = After(new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0" }, new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 500 });

        Assert.IsType<RunStep>(Planner.Next(spent, Workflow));
        Assert.IsType<RunStep>(Planner.Next(interrupted, Workflow));
    }

    private static readonly SalonConfig Unweighted = new();

    private static SalonConfig Weighing(params (string Model, double Weight)[] models) => new()
    {
        Models = models.ToDictionary(m => $"level-{m.Model}", m => m.Model),
        Weights = models.ToDictionary(m => $"level-{m.Model}", m => m.Weight),
    };

    [Fact]
    public void An_interrupted_provider_attempt_is_not_rerun_once_the_budget_is_spent()
    {
        var state = After(
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0" },
            new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 100 });

        Assert.IsType<StopForBudget>(Planner.Next(state, Workflow, Unweighted));
    }

    [Fact]
    public void Terminal_states_finish_once_and_then_stop()
    {
        var escalated = After(new Escalated { StepId = "check", Reason = "r" });
        Assert.IsType<WaitForHuman>(Planner.Next(escalated, Workflow));

        var givenUp = escalated.Apply(new GivenUp());
        Assert.Equal(TaskOutcome.Escalated, Assert.IsType<Finish>(Planner.Next(givenUp, Workflow)).Outcome);

        var finished = givenUp.Apply(new TaskFinished { Outcome = TaskOutcome.Escalated });
        Assert.IsType<Done>(Planner.Next(finished, Workflow));
    }
}
