using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class SpecialistSpendingTests : IDisposable
{
    private const string Key = "atlas";

    private static readonly Workflow Direct = Templates.Load("direct");

    private static readonly DateTimeOffset Noon = new(2020, 6, 15, 10, 30, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset PeriodEnd = new(2020, 6, 15, 16, 0, 0, TimeSpan.Zero);

    private readonly TestClock _clock = new(Noon);

    private readonly TempFolder _data = new();

    private readonly List<SimulatedTestRepo> _repos = [];

    public void Dispose()
    {
        _repos.ForEach(repo => repo.Dispose());
        _data.Dispose();
    }

    private static SalonConfig Config(long? limit) => DefaultConfig with
    {
        Limit = limit is { } tokens ? new LimitConfig { Tokens = tokens } : null,
        Scopes = new Dictionary<string, ScopeConfig>(DefaultConfig.Scopes) { ["code"] = new() { Paths = ["src/**"] } },
    };

    private SimulatedTestRepo Repo(long? limit = 10_000, int migration = 150)
    {
        var repo = new SimulatedTestRepo(Config(limit));
        _repos.Add(repo);
        // A definition whose cap is above the repository's limit does not hold.
        Define(repo, "migration", migration);
        Define(repo, "audit", (int)Math.Min(800, limit ?? 800));
        return repo;
    }

    private void Define(SimulatedTestRepo repo, string name, int cap)
    {
        repo.Write($"docs/salon/specialists/{name}.json", $$"""
            { "name": "{{name}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "code",
              "workflows": ["direct"], "cap": {{cap}} }
            """);
        repo.Commit($"define {name}");
        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        var standing = activations.Look(repository, name);
        // A lowered cap leaves nothing to accept: it holds as soon as it is committed.
        if (!standing.Active)
        {
            Assert.Null(activations.Activate(repository, name, standing.Difference!).Refusal);
        }
    }

    private SpendingLimit Limit(SimulatedTestRepo repo) => new(
        repo.Root, repo.Source, _clock, null, Path.Combine(_data.Path, SpendingLimit.AllowedFileName), plansFolder: null,
        new SpecialistFolders(_data.Path, Key));

    private Driver DriverOn(SimulatedTestRepo repo, long tokens = 100)
    {
        var driver = repo.Driver(new FakeProvider(Script(Passing with { InputTokens = tokens })), _clock);
        driver.Commands = new SimulatedChecks();
        driver.Limit = Limit(repo);
        return driver;
    }

    private Task<TaskResult> Delegated(SimulatedTestRepo repo, string id, string specialist = "migration", long tokens = 100, long? budget = null) =>
        DriverOn(repo, tokens).StartAsync(Direct, new TaskOptions { TaskId = id, Specialist = specialist, Budget = budget });

    private void Turn(string specialist, long tokens)
    {
        var log = new EventStore(Path.Combine(SpecialistRoom.Folder(_data.Path, Key, specialist), ConversationHost.LogFile));
        log.Append(new TurnStarted { Seq = 1, At = _clock.Now, Turn = 1, SessionId = "s", Provider = "fake", Model = "model-a" });
        log.Append(new TurnUsage { Seq = 2, At = _clock.Now, Turn = 1, InputTokens = tokens, OutputTokens = 0 });
    }

    [Fact]
    public async Task A_specialists_turns_and_tasks_count_once_against_its_cap_and_once_against_the_limit()
    {
        var repo = Repo(migration: 1000);
        Turn("migration", 30);
        await Task.WhenAll(Delegated(repo, "one"), Delegated(repo, "two"));
        await Delegated(repo, "theirs", "audit");
        await DriverOn(repo).StartAsync(Direct, new TaskOptions { TaskId = "plain" });
        var limit = Limit(repo);

        Assert.Equal(230, limit.Cap(Config(10_000), "Migration").Spent);
        Assert.Equal(100, limit.Cap(Config(10_000), "audit").Spent);
        Assert.Equal(430, limit.Read(Config(10_000))!.Spent);
    }

    [Fact]
    public async Task One_who_counts_a_cap_over_and_over_reads_only_the_log_that_moved()
    {
        var repo = Repo(migration: 1000);
        Turn("migration", 30);
        await Delegated(repo, "one");
        await Delegated(repo, "theirs", "audit");
        var limit = new SpendingLimitFactory(repo.Source, _clock).ListedRemembering(_data.Path, Key, repo.Root);
        Assert.Equal(130, limit.Cap(Config(10_000), "migration").Spent);
        var read = limit.LogsRead;

        Assert.Equal(130, limit.Cap(Config(10_000), "migration").Spent);
        Assert.Equal(100, limit.Cap(Config(10_000), "audit").Spent);
        Assert.Equal(230, limit.Read(Config(10_000))!.Spent);
        Assert.Equal(read, limit.LogsRead);

        Turn("migration", 5);
        Assert.Equal(135, limit.Cap(Config(10_000), "migration").Spent);
        Assert.Equal(read + 1, limit.LogsRead);
    }

    [Fact]
    public void An_idle_specialists_cap_sets_nothing_aside()
    {
        var repo = Repo(limit: 500, migration: 400);
        Turn("audit", 499);
        var limit = Limit(repo);

        Assert.Null(limit.NewWorkRefusal(Config(500), "audit"));
        Assert.Null(limit.Refusal(Config(500)));
    }

    [Fact]
    public async Task A_task_stops_at_its_specialists_cap_and_stays_the_specialists_through_a_resume_in_the_next_period()
    {
        var repo = Repo(migration: 100);

        var result = await Delegated(repo, "r");

        Assert.Equal(TaskOutcome.BudgetExceeded, result.Outcome);
        var stop = Assert.Single(repo.Events("r").OfType<BudgetExceeded>());
        Assert.Equal(("migration", 100L, 100L, (DateTimeOffset?)PeriodEnd), (stop.Specialist, stop.Used, stop.Budget, stop.Until));
        Limit(repo).Allow(Config(10_000), 100_000);
        var held = await Assert.ThrowsAsync<SalonSetupException>(() => DriverOn(repo).ResumeAsync("r"));
        Assert.Equal(SetupError.LimitReached, held.Error);
        Assert.Contains("of its cap of 100", held.Message);
        Assert.Null(Limit(repo).Refusal(Config(10_000), "audit"));

        _clock.Now = PeriodEnd;
        var script = Script(Passing);
        script.Steps["review"] = [new FakeAttempt { InputTokens = 7 }];
        var later = repo.Driver(new FakeProvider(script), _clock);
        later.Commands = new SimulatedChecks();
        later.Limit = Limit(repo);
        var resumed = await later.ResumeAsync("r");

        Assert.Equal(TaskOutcome.AwaitingGate, resumed.Outcome);
        Assert.Equal(7, Limit(repo).Cap(Config(10_000), "migration").Spent);
    }

    [Fact]
    public async Task At_the_repositorys_limit_a_specialists_task_is_held_by_the_repository_and_not_by_its_cap()
    {
        var repo = Repo(limit: 100, migration: 100);

        await Delegated(repo, "r");

        var stop = Assert.Single(repo.Events("r").OfType<BudgetExceeded>());
        Assert.Null(stop.Specialist);
        Assert.Contains("This repository has spent", Limit(repo).Refusal(Config(100), "migration"));
    }

    [Fact]
    public async Task A_lowered_cap_holds_at_once_and_keeps_what_was_counted()
    {
        var repo = Repo(migration: 500);
        await Delegated(repo, "r");
        Assert.Null(Limit(repo).Refusal(Config(10_000), "migration"));

        Define(repo, "migration", 90);
        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Delegated(repo, "s"));

        Assert.Equal(SetupError.LimitReached, refused.Error);
        Assert.Contains("has spent 100 weighted tokens of its cap of 90", refused.Message);
    }

    [Fact]
    public async Task With_no_limit_a_cap_is_for_the_default_hours_and_a_new_period_leaves_a_tasks_budget_as_it_was()
    {
        var repo = Repo(limit: null, migration: 1000);
        await Delegated(repo, "r", budget: 50);
        Assert.Equal(PeriodEnd, Limit(repo).Cap(Config(null), "migration").Period.To);

        _clock.Now = PeriodEnd;
        var resumed = await DriverOn(repo).ResumeAsync("r");

        Assert.Equal(0, Limit(repo).Cap(Config(null), "migration").Spent);
        Assert.Equal(TaskOutcome.BudgetExceeded, resumed.Outcome);
        Assert.Null(TaskState.Fold(repo.Events("r")).LimitUntil);
    }

    [Fact]
    public async Task A_paused_specialist_dispatches_nothing_while_its_task_goes_on()
    {
        var repo = Repo(limit: 100, migration: 100);
        await Delegated(repo, "r");
        var file = Path.Combine(_data.Path, "specialists.json");
        var kept = File.ReadAllText(file);
        File.WriteAllText(file, kept.Replace("\"paused\": false", "\"paused\": true", StringComparison.Ordinal));
        _clock.Now = PeriodEnd;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Delegated(repo, "s"));
        var resumed = await DriverOn(repo).ResumeAsync("r");

        Assert.Contains("is paused", refused.Message);
        Assert.Contains("is paused", Limit(repo).NewWorkRefusal(Config(100), "migration"));
        Assert.Equal(TaskOutcome.AwaitingGate, resumed.Outcome);
    }
}
