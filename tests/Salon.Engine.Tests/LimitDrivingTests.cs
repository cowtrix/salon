using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class LimitDrivingTests : IDisposable
{
    private static readonly Workflow Direct = Templates.Load("direct");

    private static readonly DateTimeOffset Noon = new(2020, 6, 15, 10, 30, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset PeriodEnd = new(2020, 6, 15, 16, 0, 0, TimeSpan.Zero);

    private readonly TestClock _clock = new(Noon);

    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", Guid.NewGuid().ToString("N")[..12]);

    private string AllowedFile => Path.Combine(_data, SpendingLimit.AllowedFileName);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_data, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private static SalonConfig WithLimit(long tokens, Dictionary<string, double>? weights = null) =>
        DefaultConfig with { Limit = new LimitConfig { Tokens = tokens }, Weights = weights ?? [] };

    private Driver DriverOn(SimulatedTestRepo repo, FakeProvider provider)
    {
        var driver = repo.Driver(provider, _clock);
        driver.Commands = new SimulatedChecks();
        driver.Limit = new SpendingLimit(repo.Root, repo.Source, _clock, null, AllowedFile, plansFolder: null, specialists: null);
        return driver;
    }

    private static FakeAttempt Spends(long tokens) => Passing with { InputTokens = tokens };

    private static async Task<TaskResult> StoppedAtLimit(SimulatedTestRepo repo,Driver driver, string id = "r") =>
        await driver.StartAsync(Direct, new TaskOptions { TaskId = id });

    [Fact]
    public async Task A_task_whose_repository_reaches_the_limit_stops_before_its_next_provider_step()
    {
        using var repo = new SimulatedTestRepo(WithLimit(100));
        var provider = new FakeProvider(Script(Spends(100)));

        var result = await StoppedAtLimit(repo, DriverOn(repo, provider));

        var events = repo.Events(result.TaskId);
        var stop = Assert.Single(events.OfType<BudgetExceeded>());
        Assert.Equal(TaskOutcome.BudgetExceeded, result.Outcome);
        Assert.Equal(PeriodEnd, stop.Until);
        Assert.Equal((100L, 100L), (stop.Used, stop.Budget));
        Assert.Empty(events.OfType<TaskFinished>());
        Assert.Equal(["implement"], provider.Requests.Select(r => r.StepId));
        // The check before the stopped step still runs.
        Assert.Equal(["implement", "check"], events.OfType<StepStarted>().Select(s => s.StepId));
        Assert.Equal(TaskOutcome.BudgetExceeded, TaskState.Fold(events).Outcome);
        Assert.Equal(PeriodEnd, TaskState.Fold(events).LimitUntil);
    }

    [Fact]
    public async Task A_raise_of_a_tasks_budget_does_not_lift_a_stop_at_the_repositorys_limit()
    {
        using var repo = new SimulatedTestRepo(WithLimit(100));
        var provider = new FakeProvider(Script(Spends(100)));
        var driver = DriverOn(repo, provider);
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "r", Budget = 1000 });

        var result = await driver.RaiseBudgetAsync("r", 500);

        Assert.Equal(TaskOutcome.BudgetExceeded, result.Outcome);
        var state = TaskState.Fold(repo.Events("r"));
        Assert.Equal((1500L, TaskOutcome.BudgetExceeded, PeriodEnd), (state.Budget, state.Outcome, state.LimitUntil));
        Assert.Equal(["implement"], provider.Requests.Select(r => r.StepId));
    }

    [Fact]
    public async Task A_resumed_task_is_stopped_at_a_limit_used_up_while_it_was_paused()
    {
        using var repo = new SimulatedTestRepo(WithLimit(100));
        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var pauses = new InMemoryPauses();
        var provider = new FakeProvider(Script(Spends(100)));
        var driver = DriverOn(repo, provider);
        driver.Pauses = pauses;
        driver.Probe = (point, step, _) =>
        {
            if (point == DriverPoint.AfterStepStarted && step == "implement")
            {
                pauses.Pause(repository, PauseNode.Repository);
            }

            return false;
        };
        Assert.Equal(TaskOutcome.Paused, (await StoppedAtLimit(repo, driver)).Outcome);
        pauses.Resume(repository, PauseNode.Repository);
        driver.Probe = null;

        var resumed = await driver.ResumeAsync("r");

        Assert.Equal(TaskOutcome.BudgetExceeded, resumed.Outcome);
        Assert.Equal(["implement"], provider.Requests.Select(r => r.StepId));
    }

    [Fact]
    public async Task Weights_count_toward_the_limit()
    {
        using var repo = new SimulatedTestRepo(WithLimit(100, new() { ["strong"] = 3 }));
        var provider = new FakeProvider(Script(Spends(40)));

        var result = await StoppedAtLimit(repo, DriverOn(repo, provider));

        var stop = Assert.Single(repo.Events(result.TaskId).OfType<BudgetExceeded>());
        Assert.Equal(120, stop.Used);
        Assert.Equal(["implement"], provider.Requests.Select(r => r.StepId));
    }

    [Fact]
    public async Task A_gate_is_not_stopped_by_the_limit()
    {
        using var repo = new SimulatedTestRepo(WithLimit(150));
        var script = Script(Spends(100));
        script.Steps["review"] = [new FakeAttempt { InputTokens = 100 }];
        var provider = new FakeProvider(script);

        var result = await StoppedAtLimit(repo, DriverOn(repo, provider));

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Empty(repo.Events(result.TaskId).OfType<BudgetExceeded>());
        Assert.Equal(["implement", "review"], provider.Requests.Select(r => r.StepId));
    }

    [Fact]
    public async Task A_task_cannot_start_while_the_repository_is_at_its_limit_and_leaves_nothing_behind()
    {
        using var repo = new SimulatedTestRepo(WithLimit(100));
        var driver = DriverOn(repo, new FakeProvider(Script(Spends(100))));
        await StoppedAtLimit(repo, driver);
        var folders = Directory.GetDirectories(repo.TasksDirectory).Length;
        var branches = repo.SalonBranches();
        var provider = new FakeProvider(Script(Passing));

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => DriverOn(repo, provider).StartAsync(Direct, new TaskOptions { TaskId = "second" }));

        Assert.Equal(SetupError.LimitReached, refused.Error);
        Assert.Equal(folders, Directory.GetDirectories(repo.TasksDirectory).Length);
        Assert.Equal(branches, repo.SalonBranches());
        Assert.False(Directory.Exists(Path.Combine(repo.TasksDirectory, "second")));
        Assert.Empty(provider.Requests);
    }

    [Fact]
    public async Task A_task_starts_again_once_more_is_allowed()
    {
        using var repo = new SimulatedTestRepo(WithLimit(100));
        var driver = DriverOn(repo, new FakeProvider(Script(Spends(100))));
        await StoppedAtLimit(repo, driver);
        driver.Limit.Allow(WithLimit(100), 1000);

        var result = await DriverOn(repo, new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "second" });

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Fact]
    public async Task Resuming_while_still_at_the_limit_is_refused_and_appends_nothing()
    {
        using var repo = new SimulatedTestRepo(WithLimit(100));
        var driver = DriverOn(repo, new FakeProvider(Script(Spends(100))));
        await StoppedAtLimit(repo, driver);
        var before = repo.Events("r").Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.ResumeAsync("r"));

        Assert.Equal(SetupError.LimitReached, refused.Error);
        Assert.Equal(before, repo.Events("r").Count);
    }

    [Fact]
    public async Task Resuming_after_more_was_allowed_raises_by_nothing_and_goes_on_to_the_gate()
    {
        using var repo = new SimulatedTestRepo(WithLimit(100));
        var provider = new FakeProvider(Script(Spends(100)));
        var driver = DriverOn(repo, provider);
        await StoppedAtLimit(repo, driver);
        driver.Limit.Allow(WithLimit(100), 1000);

        var result = await driver.ResumeAsync("r");

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var raised = Assert.Single(repo.Events("r").OfType<BudgetRaised>());
        Assert.Equal(0, raised.Tokens);
        Assert.Equal(["implement", "review"], provider.Requests.Select(r => r.StepId));
        Assert.Null(TaskState.Fold(repo.Events("r")).LimitUntil);
    }

    [Fact]
    public async Task Resuming_in_the_next_period_goes_on_with_no_allowance()
    {
        using var repo = new SimulatedTestRepo(WithLimit(100));
        var provider = new FakeProvider(Script(Spends(100)));
        var driver = DriverOn(repo, provider);
        await StoppedAtLimit(repo, driver);
        _clock.Now = PeriodEnd;

        var result = await driver.ResumeAsync("r");

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal(0, Assert.Single(repo.Events("r").OfType<BudgetRaised>()).Tokens);
        Assert.Equal(["implement", "review"], provider.Requests.Select(r => r.StepId));
    }

    [Fact]
    public async Task Raising_the_budget_of_a_task_stopped_at_the_limit_is_refused()
    {
        using var repo = new SimulatedTestRepo(WithLimit(100));
        var driver = DriverOn(repo, new FakeProvider(Script(Spends(100))));
        await StoppedAtLimit(repo, driver);
        var before = repo.Events("r").Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.RaiseBudgetAsync("r", 1_000_000));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Equal(before, repo.Events("r").Count);
    }

    [Fact]
    public async Task A_task_stopped_for_its_own_budget_has_no_until_and_only_raising_it_goes_on_with_a_limit_set()
    {
        using var repo = new SimulatedTestRepo(WithLimit(1_000_000));
        var driver = DriverOn(repo, new FakeProvider(Script(Spends(100))));

        var task = await driver.StartAsync(Direct, new TaskOptions { TaskId = "r", Budget = 50 });

        Assert.Equal(TaskOutcome.BudgetExceeded, task.Outcome);
        Assert.Null(Assert.Single(repo.Events("r").OfType<BudgetExceeded>()).Until);
        Assert.Equal(TaskOutcome.BudgetExceeded, (await driver.ResumeAsync("r")).Outcome);
        Assert.Empty(repo.Events("r").OfType<BudgetRaised>());

        var result = await driver.RaiseBudgetAsync("r", 51);

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal(51, Assert.Single(repo.Events("r").OfType<BudgetRaised>()).Tokens);
    }

    [Fact]
    public async Task With_no_limit_in_the_configuration_a_task_runs_whatever_it_spends()
    {
        using var repo = new SimulatedTestRepo();
        var driver = DriverOn(repo, new FakeProvider(Script(Spends(10_000_000))));

        var result = await driver.StartAsync(Direct, new TaskOptions { TaskId = "r" });
        var again = await DriverOn(repo, new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "s" });

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal(TaskOutcome.AwaitingGate, again.Outcome);
        Assert.Empty(repo.Events("r").OfType<BudgetExceeded>());
    }

    [Fact]
    public async Task A_task_records_the_provider_it_runs_on()
    {
        using var repo = new SimulatedTestRepo();

        var result = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "r" });

        Assert.Equal("fake", repo.Events(result.TaskId).OfType<TaskStarted>().Single().Provider);
    }
}
