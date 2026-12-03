using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

/// <summary>A clock that is moved by hand and keeps UTC as its local zone.</summary>
internal sealed class TestClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

public sealed class SpendingLimitTests : IDisposable
{
    private static readonly DateTimeOffset Noon = new(2020, 6, 15, 10, 30, 0, TimeSpan.Zero);

    private readonly string _root = Path.Combine(Path.GetTempPath(), "salon-tests", Guid.NewGuid().ToString("N")[..12]);

    private readonly TestClock _clock = new(Noon);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private string Repository => Path.Combine(_root, "repository");

    private string Desk => Path.Combine(_root, "desk");

    private string AllowedFile => Path.Combine(_root, "data", SpendingLimit.AllowedFileName);

    private static SalonConfig Config(long tokens = 1000, int hours = 8, Dictionary<string, double>? weights = null) => new()
    {
        Models = new Dictionary<string, string> { ["cheap"] = "model-a", ["strong"] = "model-b" },
        Weights = weights ?? [],
        Limit = new LimitConfig { Tokens = tokens, Hours = hours },
    };

    private SpendingLimit Limit(bool desk = false, bool allowed = true, string? repository = null) =>
        new(repository ?? Repository, _clock, desk ? Desk : null, allowed ? AllowedFile : null);

    private static void Write(string log, params TaskEvent[] events)
    {
        var store = new EventStore(log);
        var seq = 0;
        foreach (var e in events)
        {
            store.Append(e with { Seq = ++seq, At = e.At == default ? Noon : e.At });
        }
    }

    private void TaskLog(string id, string model, long input, long output, DateTimeOffset at, string repository = "")
    {
        var log = Path.Combine(Driver.TasksDirectory(repository.Length == 0 ? Repository : repository), id, "events.jsonl");
        Write(log,
            new TaskStarted { TaskId = id, WorkflowId = "w", BaseCommit = "c", TaskBranch = "b", Provider = "fake" },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c", Model = model },
            new UsageReported { StepId = "implement", Attempt = 1, InputTokens = input, OutputTokens = output, At = at });
    }

    private void DeskTurn(string model, long input, long output, DateTimeOffset at) =>
        Write(Path.Combine(Desk, ConversationHost.LogFile),
            new TurnStarted { Turn = 1, SessionId = "s", Provider = "fake", Model = model },
            new TurnUsage { Turn = 1, InputTokens = input, OutputTokens = output, At = at });

    [Fact]
    public void Each_task_of_a_plan_is_counted_as_the_plan_is_and_one_with_no_usage_to_be_had_is_left_out()
    {
        TaskLog("one", "model-a", 100, 50, Noon);
        Directory.CreateDirectory(Path.Combine(Driver.TasksDirectory(Repository), "idle"));
        File.WriteAllText(Path.Combine(Driver.TasksDirectory(Repository), "idle", "events.jsonl"), "");
        Directory.CreateDirectory(Path.Combine(Driver.TasksDirectory(Repository), "broken"));
        File.WriteAllText(Path.Combine(Driver.TasksDirectory(Repository), "broken", "events.jsonl"), "not a log\n");
        var state = Tasks("one", "idle", "broken", "gone", "one");
        WriteConfig(Config());
        var limit = Limit();

        var each = limit.EachTask(state);

        Assert.Equal([("idle", 0L), ("one", 150L)], each.OrderBy(task => task.Key, StringComparer.Ordinal).Select(task => (task.Key, task.Value)));
        Assert.Equal(150, limit.Plan(One, state).Tasks);
    }

    private static readonly Address One = new("TST", "PL", 1);

    private static PlanState Tasks(params string[] ids) => PlanState.Initial with { Tasks = [.. ids.Select(id => new PlanTask(id, "", ["a"]))] };

    private void WriteConfig(SalonConfig config) => WriteConfig(SalonJson.Serialize(config));

    private void WriteConfig(string text)
    {
        var path = Path.Combine(Repository, SalonConfig.RelativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    [Fact]
    public void A_plan_and_each_of_its_tasks_are_counted_in_weighted_tokens()
    {
        WriteConfig(Config(weights: new() { ["cheap"] = 0.05, ["strong"] = 2 }));
        TaskLog("light", "model-a", 60, 40, Noon);
        TaskLog("heavy", "model-b", 100, 0, Noon);
        var state = Tasks("light", "heavy");

        Assert.Equal(205, Limit().Plan(One, state).Tasks);
        Assert.Equal([5L, 200L], new[] { "light", "heavy" }.Select(id => Limit().EachTask(state)[id]));
    }

    [Fact]
    public void What_a_plan_used_is_rounded_up_once_from_its_tasks_and_its_owner_together()
    {
        WriteConfig(Config(weights: new() { ["cheap"] = 0.05 }));
        TaskLog("one", "model-a", 5, 0, Noon);
        TaskLog("two", "model-a", 5, 0, Noon);
        var plans = Path.Combine(_root, "plans");
        Write(Path.Combine(plans, One.ToString(), ConversationHost.LogFile),
            new TurnStarted { Turn = 1, SessionId = "s", Provider = "fake", Model = "model-a" },
            new TurnUsage { Turn = 1, InputTokens = 10, OutputTokens = 0, At = Noon });

        var spent = new SpendingLimit(Repository, _clock, plansFolder: plans).Plan(One, Tasks("one", "two"));

        Assert.Equal((1L, 0L, 1L), (spent.Tasks, spent.Owner, spent.Used));
    }

    [Fact]
    public void A_plan_counted_before_is_weighted_as_the_configuration_says_now()
    {
        WriteConfig(Config());
        TaskLog("one", "model-a", 100, 0, Noon);
        var limit = new SpendingLimit(Repository, _clock) { Remembers = true };
        Assert.Equal(100, limit.Plan(One, Tasks("one")).Used);

        WriteConfig(Config(weights: new() { ["cheap"] = 3 }));

        Assert.Equal(300, limit.Plan(One, Tasks("one")).Used);
    }

    [Fact]
    public void A_plan_is_not_counted_while_the_configuration_cannot_be_read()
    {
        TaskLog("one", "model-a", 100, 0, Noon);
        var limit = Limit();

        var missing = Assert.Throws<SalonSetupException>(() => limit.Plan(One, Tasks("one")));
        Assert.Equal(SetupError.ConfigMissing, missing.Error);
        WriteConfig("{ not json");

        Assert.Equal(SetupError.ConfigInvalid, Assert.Throws<SalonSetupException>(() => limit.Plan(One, Tasks("one"))).Error);
        Assert.Throws<SalonSetupException>(() => limit.EachTask(Tasks("one")));
        Assert.Null(limit.TryPlan(One, Tasks("one")));
    }

    [Fact]
    public void With_no_limit_in_the_configuration_there_is_no_state_and_no_refusal()
    {
        TaskLog("t", "model-a", 100_000, 0, Noon);
        var config = new SalonConfig();

        Assert.Null(Limit().Read(config));
        Assert.Null(Limit().Refusal(config));
        Assert.Equal(0, Limit().Allowed(config));
    }

    [Fact]
    public void It_counts_the_weighted_tokens_of_task_logs_in_the_period()
    {
        TaskLog("one", "model-a", 100, 50, Noon);
        TaskLog("two", "model-b", 10, 5, Noon);

        var state = Limit().Read(Config(weights: new() { ["strong"] = 4 }))!;

        Assert.Equal(150 + 15 * 4, state.Spent);
        Assert.Equal((1000L, 0L), (state.Limit, state.Allowed));
        Assert.Equal(new DateTimeOffset(2020, 6, 15, 8, 0, 0, TimeSpan.Zero), state.Period.From);
        Assert.Equal(new DateTimeOffset(2020, 6, 15, 16, 0, 0, TimeSpan.Zero), state.Period.To);
    }

    [Fact]
    public void A_model_the_configuration_does_not_name_counts_for_one()
    {
        TaskLog("one", "unknown-model", 100, 0, Noon);

        Assert.Equal(100, Limit().Read(Config(weights: new() { ["strong"] = 9 }))!.Spent);
    }

    [Fact]
    public void Spending_before_the_period_began_is_not_counted()
    {
        TaskLog("before", "model-a", 400, 0, new DateTimeOffset(2020, 6, 15, 7, 59, 0, TimeSpan.Zero));
        TaskLog("at-start", "model-a", 7, 0, new DateTimeOffset(2020, 6, 15, 8, 0, 0, TimeSpan.Zero));
        TaskLog("yesterday", "model-a", 400, 0, Noon.AddDays(-1));

        Assert.Equal(7, Limit().Read(Config())!.Spent);
    }

    [Fact]
    public void A_later_period_does_not_carry_what_an_earlier_one_spent()
    {
        TaskLog("one", "model-a", 900, 0, Noon);
        var limit = Limit();
        Assert.Equal(900, limit.Read(Config())!.Spent);

        _clock.Now = new DateTimeOffset(2020, 6, 15, 16, 0, 0, TimeSpan.Zero);

        Assert.Equal(0, limit.Read(Config())!.Spent);
    }

    [Fact]
    public void The_desk_log_is_counted_when_given_a_desk_folder_and_not_otherwise()
    {
        TaskLog("one", "model-a", 100, 0, Noon);
        DeskTurn("model-b", 20, 10, Noon);
        var config = Config(weights: new() { ["strong"] = 2 });

        Assert.Equal(100 + 30 * 2, Limit(desk: true).Read(config)!.Spent);
        Assert.Equal(100, Limit(desk: false).Read(config)!.Spent);
    }

    [Fact]
    public void Desk_spending_before_the_period_is_not_counted()
    {
        DeskTurn("model-a", 500, 0, new DateTimeOffset(2020, 6, 15, 7, 0, 0, TimeSpan.Zero));

        Assert.Equal(0, Limit(desk: true).Read(Config())!.Spent);
    }

    [Fact]
    public void A_repository_with_no_tasks_has_spent_nothing()
    {
        var state = Limit().Read(Config())!;

        Assert.Equal(0, state.Spent);
        Assert.False(state.Reached);
    }

    [Theory]
    [InlineData(999, false)]
    [InlineData(1000, true)]
    [InlineData(1001, true)]
    public void The_limit_is_reached_when_spending_is_at_or_over_it(long spent, bool reached)
    {
        TaskLog("one", "model-a", spent, 0, Noon);
        var limit = Limit();

        Assert.Equal(reached, limit.Read(Config())!.Reached);
        Assert.Equal(reached, limit.Refusal(Config()) is not null);
    }

    [Fact]
    public void A_refusal_says_what_was_spent_and_when_the_period_ends_and_how_to_allow_more()
    {
        TaskLog("one", "model-a", 1200, 0, Noon);

        var refusal = Limit().Refusal(Config())!;

        Assert.Contains("1,200", refusal);
        Assert.Contains("1,000", refusal);
        Assert.Contains("16:00", refusal);
        Assert.Contains("salon allow", refusal);
    }

    [Fact]
    public void Allowing_more_raises_what_may_be_spent_in_the_period_and_lifts_the_limit_reached()
    {
        TaskLog("one", "model-a", 1000, 0, Noon);
        var limit = Limit();
        Assert.True(limit.Read(Config())!.Reached);

        var state = limit.Allow(Config(), 500);

        Assert.Equal(500, state.Allowed);
        Assert.False(state.Reached);
        Assert.Equal(500, limit.Allowed(Config()));
        Assert.Null(limit.Refusal(Config()));
    }

    [Fact]
    public void Allowances_add_up_and_are_remembered_by_another_instance()
    {
        var limit = Limit();
        limit.Allow(Config(), 100);
        limit.Allow(Config(), 250);

        Assert.Equal(350, Limit().Read(Config())!.Allowed);
    }

    [Fact]
    public void What_was_allowed_is_for_the_current_period_only()
    {
        var limit = Limit();
        limit.Allow(Config(), 500);
        Assert.Equal(500, limit.Allowed(Config()));

        _clock.Now = new DateTimeOffset(2020, 6, 15, 16, 0, 0, TimeSpan.Zero);

        Assert.Equal(0, limit.Allowed(Config()));
        Assert.Equal(0, limit.Read(Config())!.Allowed);
        _clock.Now = Noon;
        Assert.Equal(500, limit.Allowed(Config()));
    }

    [Fact]
    public void What_was_allowed_for_one_repository_does_not_count_for_another()
    {
        var other = Path.Combine(_root, "other");
        Limit().Allow(Config(), 500);

        Assert.Equal(0, Limit(repository: other).Allowed(Config()));
        Assert.Equal(500, Limit().Allowed(Config()));
    }

    [Fact]
    public void Allowing_a_number_of_tokens_that_is_not_positive_is_refused()
    {
        var limit = Limit();

        Assert.Throws<SalonSetupException>(() => limit.Allow(Config(), 0));
        Assert.Throws<SalonSetupException>(() => limit.Allow(Config(), -5));
        Assert.False(File.Exists(AllowedFile));
    }

    [Fact]
    public void Allowing_more_where_no_limit_is_set_is_refused()
    {
        Assert.Throws<SalonSetupException>(() => Limit().Allow(new SalonConfig(), 100));
        Assert.False(File.Exists(AllowedFile));
    }

    [Fact]
    public void Allowing_more_where_the_machine_keeps_no_record_is_refused()
    {
        Assert.Throws<SalonSetupException>(() => Limit(allowed: false).Allow(Config(), 100));
    }

    [Fact]
    public void An_unreadable_record_of_allowances_counts_as_none()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(AllowedFile)!);
        File.WriteAllText(AllowedFile, "this is not json");

        Assert.Equal(0, Limit().Allowed(Config()));
    }

    [Fact]
    public void A_log_that_cannot_be_read_counts_as_nothing_spent()
    {
        TaskLog("good", "model-a", 10, 0, Noon);
        var broken = Path.Combine(Driver.TasksDirectory(Repository), "broken", "events.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(broken)!);
        File.WriteAllText(broken, "{ not an event\n");

        Assert.Equal(10, Limit().Read(Config())!.Spent);
    }
}
