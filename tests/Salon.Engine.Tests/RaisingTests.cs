using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>Adding to a task's budget when it has not stopped at it, or while a process holds it.</summary>
public sealed class RaisingTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    /// <summary>The author uses 100 weighted tokens.</summary>
    private static (Driver Driver, FakeProvider Provider) Made(SimulatedTestRepo repo)
    {
        repo.ConfigureUserName("test");
        var provider = new FakeProvider(Script(Passing with { InputTokens = 100 }));
        return (repo.DriverWithChecks(provider), provider);
    }

    private static Task<TaskResult> Start(Driver driver, long budget) => driver.StartAsync(Direct, new TaskOptions { TaskId = "r", Budget = budget });

    private static TaskState State(SimulatedTestRepo repo) => TaskState.Fold(repo.Events("r"));

    private static int Count<T>(SimulatedTestRepo repo) => repo.Events("r").OfType<T>().Count();

    /// <summary>A raise a process kept and did not live to record.</summary>
    private static void LeftKept(TaskResult task, long tokens) => new KeptReplies(task.TaskDirectory)
        .Keep(new BudgetAdded { Tokens = tokens, By = "test", At = DateTimeOffset.UnixEpoch, KeptAs = "kept" });

    [Theory]
    [InlineData(DriverPoint.AfterStepStarted, 50, 0, 0, 1)]
    [InlineData(DriverPoint.AfterProvider, 50, 0, 0, 1)]
    // The task has stopped at the old bound by now: it goes on.
    [InlineData(DriverPoint.BeforeLetGo, 50, 1, 1, 0)]
    // At its gate by now: only the bound changes.
    [InlineData(DriverPoint.BeforeLetGo, 1000, 0, 0, 1)]
    internal async Task A_raise_made_while_a_task_is_held_is_kept_and_recorded_once(DriverPoint at, long budget, int stops, int resumes, int additions)
    {
        using var repo = new SimulatedTestRepo();
        var (driver, provider) = Made(repo);
        TaskResult? kept = null;
        driver.Probe = (point, _, _) =>
        {
            if (point == at && kept is null)
            {
                kept = repo.DriverWithChecks(provider).RaiseBudgetAsync("r", 100).GetAwaiter().GetResult();
            }

            return false;
        };

        var result = await Start(driver, budget);

        Assert.NotNull(kept?.KeptFor);
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal((stops, resumes, additions), (Count<BudgetExceeded>(repo), Count<BudgetRaised>(repo), Count<BudgetAdded>(repo)));
        Assert.Equal(budget + 100, State(repo).Budget);
        Assert.Equal(["implement", "review"], provider.Requests.Select(r => r.StepId));
        Assert.Empty(State(repo).NotRecordedOf(new KeptReplies(result.TaskDirectory).Raises()));
    }

    [Fact]
    public async Task A_raise_kept_by_a_process_that_is_gone_is_recorded_once_by_the_next_to_hold_the_task()
    {
        using var repo = new SimulatedTestRepo();
        var (driver, provider) = Made(repo);
        var made = false;
        driver.Probe = (point, _, _) =>
        {
            if (point != DriverPoint.AfterProvider || made)
            {
                return false;
            }

            made = true;
            // Enough for the step to be run over again.
            repo.DriverWithChecks(provider).RaiseBudgetAsync("r", 1000).GetAwaiter().GetResult();
            return true;
        };
        await Assert.ThrowsAsync<DriverInterruptedException>(() => Start(driver, 50));
        Assert.Empty(repo.Events("r").OfType<BudgetAdded>());

        var result = await repo.DriverWithChecks(provider).ResumeAsync("r");

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Single(repo.Events("r").OfType<BudgetAdded>());
        Assert.Equal(1050, State(repo).Budget);
        Assert.Empty(repo.Events("r").OfType<BudgetExceeded>());
    }

    [Fact]
    public async Task A_raise_left_unrecorded_on_a_task_that_stopped_at_its_budget_has_it_go_on()
    {
        using var repo = new SimulatedTestRepo();
        var (driver, provider) = Made(repo);
        LeftKept(await Start(driver, 50), 100);

        var result = await repo.DriverWithChecks(provider).ResumeAsync("r");

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Single(repo.Events("r").OfType<BudgetRaised>());
        Assert.Equal(150, State(repo).Budget);
    }

    [Fact]
    public async Task A_raise_kept_while_a_task_is_declined_is_recorded_once_and_runs_no_step()
    {
        using var repo = new SimulatedTestRepo();
        var (driver, provider) = Made(repo);
        await Start(driver, 50);
        var asked = provider.Requests.Count;
        TaskResult? kept = null;
        driver.Probe = (point, _, _) =>
        {
            if (point == DriverPoint.BeforeMoveRecorded)
            {
                kept = repo.DriverWithChecks(provider).RaiseBudgetAsync("r", 100).GetAwaiter().GetResult();
            }

            return false;
        };

        await driver.GiveUpAsync("r");

        Assert.NotNull(kept?.KeptFor);
        Assert.Equal(asked, provider.Requests.Count);
        Assert.Equal((true, true), (State(repo).GivenUp, State(repo).Finished));
        Assert.Single(repo.Events("r").OfType<BudgetRaised>());
        Assert.Equal(150, State(repo).Budget);
    }

    [Fact]
    public async Task A_raise_at_a_gate_changes_the_bound_and_nothing_else_and_starts_nothing()
    {
        using var repo = new SimulatedTestRepo();
        var (driver, provider) = Made(repo);
        await Start(driver, 1000);
        var before = repo.Events("r").Count;
        var asked = provider.Requests.Count;

        var result = await driver.RaiseBudgetAsync("r", 500);

        Assert.Equal((TaskOutcome.AwaitingGate, (long?)1500, (string?)null), (result.Outcome, result.BoundNow, result.KeptFor));
        var added = Assert.IsType<BudgetAdded>(Assert.Single(repo.Events("r").Skip(before)));
        Assert.Equal((500L, "test", false), (added.Tokens, added.By, added.Step));
        Assert.Equal(asked, provider.Requests.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_gate_is_decided_past_a_raise_left_unrecorded_and_records_it(bool approve)
    {
        using var repo = new SimulatedTestRepo();
        var (driver, _) = Made(repo);
        LeftKept(await Start(driver, 1000), 500);

        var result = approve ? await driver.DecideAsync("r", approve: true) : await driver.SendBackAsync("r", "again");

        Assert.Equal(approve ? TaskOutcome.Approved : TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Single(repo.Events("r").OfType<BudgetAdded>());
        Assert.Equal(1500, State(repo).Budget);
    }

    [Theory]
    [InlineData("at its gate", 0L, "Raise it by more than 0")]
    [InlineData("at its gate", -5L, "Raise it by more than 0")]
    [InlineData("at its gate", long.MaxValue, "Raise it by more than 0")]
    [InlineData("approved", 500L, "has ended")]
    [InlineData("declined", 500L, "was given up")]
    public async Task A_raise_that_cannot_be_made_is_refused_with_the_reason_and_appends_nothing(string situation, long tokens, string reason)
    {
        using var repo = new SimulatedTestRepo();
        var (driver, _) = Made(repo);
        await Start(driver, 1000);
        if (situation == "approved")
        {
            await driver.DecideAsync("r", approve: true);
        }
        else if (situation == "declined")
        {
            await driver.GiveUpAsync("r");
        }

        var before = repo.Events("r").Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.RaiseBudgetAsync("r", tokens));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Contains(reason, refused.Message);
        Assert.Equal(before, repo.Events("r").Count);
    }

    [Fact]
    public async Task A_raise_already_kept_counts_towards_the_bound_the_next_is_held_to()
    {
        using var repo = new SimulatedTestRepo();
        var (driver, _) = Made(repo);
        var task = await Start(driver, 50);
        using (TaskLock.Take(task.TaskDirectory, "r"))
        {
            await Assert.ThrowsAsync<SalonSetupException>(() => driver.RaiseBudgetAsync("r", 10));
            Assert.NotNull((await driver.RaiseBudgetAsync("r", 60)).KeptFor);
            // Refused alone, as 51 does not cover the 100 used.
            Assert.NotNull((await driver.RaiseBudgetAsync("r", 1)).KeptFor);
        }

        Assert.Equal(2, new KeptReplies(task.TaskDirectory).Raises().Count);
    }
}
