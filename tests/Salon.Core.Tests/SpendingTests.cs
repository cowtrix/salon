using Salon.Core;

namespace Salon.Core.Tests;

public class SpendingTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

    private static TaskStarted Started(string provider = "fake") => new()
    {
        TaskId = "r",
        WorkflowId = "test",
        BaseCommit = "c0",
        TaskBranch = "salon/r",
        Budget = 1000,
        Provider = provider,
        Models = new Dictionary<string, string> { ["strong"] = "model-s", ["verifier"] = "model-v" },
    };

    private static TaskEvent[] Stamp(params TaskEvent[] events) =>
        [.. events.Select((e, i) => e with { Seq = i + 1, At = Start.AddMinutes(i) })];

    private static TaskEvent[] TaskLog() => Stamp(
        Started(),
        new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "model-s" },
        new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 100, OutputTokens = 20, CachedInputTokens = 60 },
        new StepStarted { StepId = "implement", Attempt = 2, BaseCommit = "c0", Model = "model-s2" },
        new UsageReported { StepId = "implement", Attempt = 2, InputTokens = 50, OutputTokens = 10 },
        new StepStarted { StepId = "review", Attempt = 1, BaseCommit = "c0", Model = "model-v" },
        new UsageReported { StepId = "review", Attempt = 1, InputTokens = 30, OutputTokens = 5 });

    private static TaskView View(params TaskEvent[] events) => TaskView.Build("r", Workflows.WithLoops(), events);

    [Fact]
    public void A_weighted_count_takes_each_report_at_its_models_weight_cached_tokens_for_nothing_and_rounds_up_once()
    {
        var config = new SalonConfig
        {
            Models = new Dictionary<string, string> { ["cheap"] = "model-a", ["strong"] = "model-b", ["verifier"] = "model-c" },
            Weights = new Dictionary<string, double> { ["cheap"] = 0.05, ["verifier"] = 2 },
        };
        Spent Of(string model, long input, long cached = 0) => new(Start, "fake", model, input, 0, cached);

        Assert.Equal(200, Spending.Weighted([Of("model-c", 100)], config));
        Assert.Equal(5, Spending.Weighted([Of("model-a", 100)], config));
        Assert.Equal(100, Spending.Weighted([Of("model-b", 100)], config));
        Assert.Equal(100, Spending.Weighted([Of("", 100)], config));
        Assert.Equal(200, Spending.Weighted([Of("model-c", 1_100, cached: 1_000)], config));
        Assert.Equal(1, Spending.Weighted([Of("model-a", 10), Of("model-a", 10)], config));
        Assert.Equal(2, Spending.Weighted([Of("model-a", 21)], config));
        Assert.Equal(0, Spending.Weighted(Array.Empty<Spent>(), config));
    }

    [Fact]
    public void Each_report_of_tokens_in_a_task_log_is_a_spend_with_the_tasks_provider_and_the_steps_model()
    {
        var spent = Spending.Of(TaskLog());

        Assert.Equal(3, spent.Count);
        Assert.Equal(("fake", "model-s", 100L, 20L, 60L), (spent[0].Provider, spent[0].Model, spent[0].Input, spent[0].Output, spent[0].Cached));
        Assert.Equal(("fake", "model-s2"), (spent[1].Provider, spent[1].Model));
        Assert.Equal(("fake", "model-v"), (spent[2].Provider, spent[2].Model));
        Assert.Equal(Start.AddMinutes(2), spent[0].At);
    }

    [Fact]
    public void The_model_is_found_by_step_and_attempt_not_by_the_latest_step_started()
    {
        var spent = Spending.Of([.. TaskLog(), new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 1, OutputTokens = 2, Seq = 9 }]);

        Assert.Equal("model-s", spent[3].Model);
        Assert.Equal((1L, 2L), (spent[3].Input, spent[3].Output));
    }

    [Fact]
    public void Tokens_are_input_plus_output_leaving_out_cached_input()
    {
        var spent = new Spent(Start, "p", "m", 100, 20, 60);

        Assert.Equal((40L, 60L), (spent.Uncached, spent.Tokens));
    }

    [Fact]
    public void A_log_from_before_provider_and_model_were_recorded_gives_empty_strings()
    {
        var log = Stamp(
            new TaskStarted { TaskId = "r", WorkflowId = "test", BaseCommit = "c0", TaskBranch = "salon/r" },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0" },
            new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 5, OutputTokens = 5 });

        var spent = Assert.Single(Spending.Of(log));

        Assert.Equal(("", ""), (spent.Provider, spent.Model));
        Assert.Equal(10, spent.Tokens);
    }

    [Fact]
    public void A_report_with_no_step_started_for_it_has_no_model()
    {
        var log = Stamp(Started(), new UsageReported { StepId = "ghost", Attempt = 1, InputTokens = 5, OutputTokens = 5 });

        var spent = Assert.Single(Spending.Of(log));

        Assert.Equal(("fake", ""), (spent.Provider, spent.Model));
    }

    [Fact]
    public void A_log_with_no_reports_spends_nothing()
    {
        Assert.Empty(Spending.Of(Stamp(Started())));
        Assert.Empty(Spending.Of([]));
    }

    [Fact]
    public void Each_turn_usage_takes_provider_and_model_from_the_turn_started_for_the_same_turn()
    {
        var log = Stamp(
            new TurnStarted { Turn = 1, SessionId = "s", Provider = "fake", Model = "model-a" },
            new TurnUsage { Turn = 1, InputTokens = 10, OutputTokens = 3, CachedInputTokens = 4 },
            new TurnStarted { Turn = 2, SessionId = "s", Provider = "other", Model = "model-b" },
            new TurnUsage { Turn = 2, InputTokens = 7, OutputTokens = 1 });

        var spent = Spending.Of(log);

        Assert.Equal(2, spent.Count);
        Assert.Equal(("fake", "model-a", 10L, 3L, 4L), (spent[0].Provider, spent[0].Model, spent[0].Input, spent[0].Output, spent[0].Cached));
        Assert.Equal(("other", "model-b"), (spent[1].Provider, spent[1].Model));
    }

    [Fact]
    public void A_turn_usage_for_a_turn_other_than_the_last_started_has_empty_provider_and_model()
    {
        var log = Stamp(
            new TurnUsage { Turn = 1, InputTokens = 10, OutputTokens = 3 },
            new TurnStarted { Turn = 2, SessionId = "s", Provider = "fake", Model = "model-a" },
            new TurnUsage { Turn = 5, InputTokens = 7, OutputTokens = 1 });

        var spent = Spending.Of(log);

        Assert.All(spent, s => Assert.Equal(("", ""), (s.Provider, s.Model)));
    }

    [Fact]
    public void A_turn_from_an_old_log_with_no_provider_or_model_gives_empty_strings()
    {
        var log = Stamp(
            new TurnStarted { Turn = 1, SessionId = "s" },
            new TurnUsage { Turn = 1, InputTokens = 10, OutputTokens = 3 });

        var spent = Assert.Single(Spending.Of(log));

        Assert.Equal(("", ""), (spent.Provider, spent.Model));
    }

    [Fact]
    public void A_task_views_spending_is_what_spending_of_gives_for_its_log()
    {
        var log = TaskLog();

        Assert.Equal(Spending.Of(log), View(log).Spending);
    }

    [Fact]
    public void A_conversation_states_spending_is_what_spending_of_gives_for_its_log()
    {
        var log = Stamp(
            new TurnStarted { Turn = 1, SessionId = "s", Provider = "fake", Model = "model-a" },
            new TurnUsage { Turn = 1, InputTokens = 10, OutputTokens = 3, CachedInputTokens = 4 },
            new TurnStarted { Turn = 2, SessionId = "s", Provider = "fake", Model = "model-b" },
            new TurnUsage { Turn = 2, InputTokens = 7, OutputTokens = 1 },
            new TurnUsage { Turn = 9, InputTokens = 1, OutputTokens = 1 });

        var state = ConversationState.Fold(log);

        Assert.Equal(Spending.Of(log), state.Spending);
        Assert.Equal(19, state.TokensUsed);
    }
}

public class TurnRefusedTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

    private static ConversationState Fold(params TaskEvent[] events) =>
        ConversationState.Fold(events.Select((e, i) => e with { Seq = i + 1, At = Start.AddSeconds(i) }));

    private static Said Human(string text) => new() { From = ConversationState.Human, Text = text };

    [Fact]
    public void A_refused_turn_sets_the_last_problem_and_opens_no_turn()
    {
        var state = Fold(Human("hello"), new TurnRefused { Problem = "at the limit" });

        Assert.Equal("at the limit", state.LastProblem);
        Assert.Null(state.OpenTurn);
        Assert.Equal(0, state.Turns);
    }

    [Fact]
    public void A_refused_turn_leaves_what_was_said_unanswered()
    {
        var state = Fold(Human("hello"), new TurnRefused { Problem = "at the limit" });

        Assert.True(state.Asked);
        Assert.Equal(["hello"], state.Pending.Select(l => l.Text));
        Assert.Equal((0L, 0L), (state.AnsweredUpTo, state.ToldUpTo));
    }

    [Fact]
    public void A_refused_turn_does_not_change_the_session_or_what_the_standing_text_was()
    {
        const string session = "11111111-1111-4111-8111-111111111111";
        TaskEvent[] told =
        [
            Human("one"),
            new TurnStarted { Turn = 1, SessionId = session, Fresh = true, UpTo = 1, Standing = "mark" },
            new TurnFinished { Turn = 1, Succeeded = true },
            Human("two"),
        ];
        var before = Fold(told);
        var after = Fold([.. told, new TurnRefused { Problem = "no" }]);

        Assert.Equal((before.SessionId, before.StandingMark, before.AnsweredUpTo, before.ToldUpTo, before.Turns, before.OpenTurn),
            (after.SessionId, after.StandingMark, after.AnsweredUpTo, after.ToldUpTo, after.Turns, after.OpenTurn));
        Assert.Equal(session, after.SessionId);
        Assert.Equal("mark", after.StandingMark);
        Assert.Equal(["two"], after.Pending.Select(l => l.Text));
        Assert.Equal("no", after.LastProblem);
    }

    [Fact]
    public void A_refused_turn_comes_back_whole_through_the_log_format()
    {
        var line = SalonJson.SerializeEvent(new TurnRefused { Problem = "limit\nreached", Seq = 3, At = Start });

        var parsed = Assert.IsType<TurnRefused>(SalonJson.ParseEvent(line));

        Assert.Contains("\"turnRefused\"", line);
        Assert.Equal("limit\nreached", parsed.Problem);
        Assert.Equal((3L, Start), (parsed.Seq, parsed.At));
    }

    [Fact]
    public void A_turn_started_and_a_task_started_keep_their_provider_and_model_through_the_log_format()
    {
        var turn = Assert.IsType<TurnStarted>(SalonJson.ParseEvent(SalonJson.SerializeEvent(
            new TurnStarted { Turn = 1, SessionId = "s", Provider = "fake", Model = "model-a" })));
        var task = Assert.IsType<TaskStarted>(SalonJson.ParseEvent(SalonJson.SerializeEvent(
            new TaskStarted { TaskId = "r", WorkflowId = "w", BaseCommit = "c", TaskBranch = "b", Provider = "fake" })));

        Assert.Equal(("fake", "model-a"), (turn.Provider, turn.Model));
        Assert.Equal("fake", task.Provider);
    }
}

public class LimitStopTests
{
    private static readonly DateTimeOffset Until = new(2026, 11, 26, 16, 0, 0, TimeSpan.Zero);

    private static readonly TaskStarted Started = new()
    {
        TaskId = "r",
        WorkflowId = "test",
        BaseCommit = "c0",
        TaskBranch = "salon/r",
        Models = new Dictionary<string, string> { ["strong"] = "model-s" },
    };

    [Fact]
    public void A_budget_exceeded_event_keeps_until_through_the_log_format()
    {
        var parsed = Assert.IsType<BudgetExceeded>(SalonJson.ParseEvent(SalonJson.SerializeEvent(
            new BudgetExceeded { Used = 90, Budget = 80, Until = Until })));
        var own = Assert.IsType<BudgetExceeded>(SalonJson.ParseEvent(SalonJson.SerializeEvent(new BudgetExceeded { Used = 90, Budget = 80 })));

        Assert.Equal(Until, parsed.Until);
        Assert.Null(own.Until);
    }

    [Fact]
    public void Until_flows_to_the_state_and_the_view_and_a_raise_clears_it()
    {
        TaskEvent[] stopped = [Started, new BudgetExceeded { Used = 90, Budget = 80, Until = Until }];

        var state = TaskState.Fold(stopped);
        var view = TaskView.Build("r", Workflows.WithLoops(), stopped);

        Assert.Equal(Until, state.LimitUntil);
        Assert.Equal(TaskOutcome.BudgetExceeded, state.Outcome);
        Assert.Equal(new BudgetStop(90, 80, Until), view.BudgetStop);

        TaskEvent[] raised = [.. stopped, new BudgetRaised { Tokens = 0 }];
        var after = TaskState.Fold(raised);

        Assert.Null(after.LimitUntil);
        Assert.Equal(TaskOutcome.Running, after.Outcome);
        Assert.Null(TaskView.Build("r", Workflows.WithLoops(), raised).BudgetStop);
    }

    [Fact]
    public void A_stop_for_the_tasks_own_budget_has_no_until()
    {
        TaskEvent[] stopped = [Started, new BudgetExceeded { Used = 90, Budget = 80 }];

        Assert.Null(TaskState.Fold(stopped).LimitUntil);
        Assert.Equal(new BudgetStop(90, 80), TaskView.Build("r", Workflows.WithLoops(), stopped).BudgetStop);
    }

    [Fact]
    public void A_raise_of_a_budget_stop_adds_its_tokens_to_the_budget_and_clears_until()
    {
        TaskEvent[] log = [Started with { Budget = 100 }, new BudgetExceeded { Used = 120, Budget = 100, Until = Until }, new BudgetRaised { Tokens = 50 }];

        var state = TaskState.Fold(log);

        Assert.Equal(150, state.Budget);
        Assert.Null(state.LimitUntil);
    }
}
