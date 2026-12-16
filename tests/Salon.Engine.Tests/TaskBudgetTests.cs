using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class TaskBudgetTests
{
    private const string NotValid = "docs/salon/salon.json is not valid";

    private static readonly Workflow Direct = Templates.Load("direct");

    private static void Weigh(SimulatedTestRepo repo, double weight) =>
        repo.WriteConfig(DefaultConfig with { Weights = DefaultConfig.Models.Keys.ToDictionary(level => level, _ => weight) });

    private static void Break(SimulatedTestRepo repo) => repo.Write(SalonConfig.RelativePath, "{ not json");

    private static Driver Made(SimulatedTestRepo repo)
    {
        repo.ConfigureUserName("test");
        return repo.DriverWithChecks(new FakeProvider(Script(Passing with { InputTokens = 100 })));
    }

    private static Task<TaskResult> Start(Driver driver, long budget) => driver.StartAsync(Direct, new TaskOptions { TaskId = "r", Budget = budget });

    /// <summary>A main checkout whose salon.json cannot be read, beside the one the task is run from, which still can.</summary>
    private static SpendingLimit Unreadable(SimulatedTestRepo repo, TempFolder folder)
    {
        Directory.CreateDirectory(Path.Combine(folder.Path, "docs", "salon"));
        File.WriteAllText(Path.Combine(folder.Path, SalonConfig.RelativePath), "{ not json");
        return new SpendingLimit(repo.Root, repo.Source, TimeProvider.System, null, null, null, null) { MainRoot = folder.Path };
    }

    [Theory]
    [InlineData(2, 150, TaskOutcome.BudgetExceeded)]
    [InlineData(0.1, 50, TaskOutcome.AwaitingGate)]
    public async Task A_task_stops_at_its_budget_in_weighted_tokens(double weight, long budget, TaskOutcome outcome)
    {
        using var repo = new SimulatedTestRepo();
        Weigh(repo, weight);

        var task = await Start(Made(repo), budget);

        Assert.Equal(outcome, task.Outcome);
        Assert.Equal(outcome == TaskOutcome.BudgetExceeded ? [200L] : [], repo.Events("r").OfType<BudgetExceeded>().Select(stop => stop.Used));
    }

    [Fact]
    public async Task A_task_uses_its_providers_models_and_their_weights_even_when_the_repository_defaults_to_another()
    {
        var config = SalonJson.ParseConfig("""
            {
              "models": { "strong": "other" },
              "providers": { "fake": { "models": {
                "strong": { "id": "author", "weight": 2 }, "verifier": "reviewer"
              } } }
            }
            """);
        using var repo = new SimulatedTestRepo(config with { Checks = DefaultConfig.Checks });

        await Start(Made(repo), 150);

        Assert.Equal(200, Assert.Single(repo.Events("r").OfType<BudgetExceeded>()).Used);
    }

    [Fact]
    public async Task A_log_already_written_counts_under_the_weights_of_now_and_a_task_thereby_used_up_stops()
    {
        using var repo = new SimulatedTestRepo();
        var driver = Made(repo);
        Assert.Equal(TaskOutcome.AwaitingGate, (await Start(driver, 150)).Outcome);
        Weigh(repo, 2);

        var again = await driver.SendBackAsync("r", "once more");

        Assert.Equal(TaskOutcome.BudgetExceeded, again.Outcome);
        Assert.Equal(200, Assert.Single(repo.Events("r").OfType<BudgetExceeded>()).Used);
    }

    [Fact]
    public async Task A_raise_must_cover_what_the_task_has_used_when_it_is_asked_for_whatever_the_stop_recorded()
    {
        using var repo = new SimulatedTestRepo();
        var driver = Made(repo);
        await Start(driver, 50);
        Weigh(repo, 3);
        var before = repo.Events("r").Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.RaiseBudgetAsync("r", 250));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Contains("used 300 weighted tokens of a budget of 50", refused.Message);
        Assert.Contains("more than 250", refused.Message);
        Assert.Equal(before, repo.Events("r").Count);
        Assert.Equal(100, Assert.Single(repo.Events("r").OfType<BudgetExceeded>()).Used);

        Weigh(repo, 0.5);

        Assert.Equal(TaskOutcome.AwaitingGate, (await driver.RaiseBudgetAsync("r", 1)).Outcome);
    }

    [Fact]
    public async Task While_the_weights_cannot_be_read_no_task_is_stopped_for_its_budget()
    {
        using var repo = new SimulatedTestRepo();
        using var folder = new TempFolder();
        var driver = Made(repo);
        driver.Limit = Unreadable(repo, folder);

        var task = await Start(driver, 50);

        Assert.Equal(TaskOutcome.AwaitingGate, task.Outcome);
        Assert.Empty(repo.Events("r").OfType<BudgetExceeded>());
    }

    [Fact]
    public async Task While_the_weights_cannot_be_read_a_raise_fails_with_the_files_error_and_appends_nothing()
    {
        using var repo = new SimulatedTestRepo();
        using var folder = new TempFolder();
        var driver = Made(repo);
        await Start(driver, 50);
        var before = repo.Events("r").Count;
        driver.Limit = Unreadable(repo, folder);

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.RaiseBudgetAsync("r", 1_000_000));

        Assert.Contains(NotValid, refused.Message);
        Assert.Equal(before, repo.Events("r").Count);
    }

    [Fact]
    public async Task The_desks_task_status_gives_the_weighted_use_and_none_while_salon_json_cannot_be_read()
    {
        using var repo = new SimulatedTestRepo();
        using var data = new TempFolder();
        await Start(Made(repo), 1000);
        var room = TestEngine.DeskRoom(data.Path, "atlas", repo.Root, ["direct"], "model-a", sourceControl: repo.Source);
        var tools = room.Tools(TestEngine.Conversations());
        async Task<string> Status() => (await tools.CallAsync(Desk.TaskStatus, ["r"], CancellationToken.None)).Text;

        // The review's agent reports no tokens, so the figure is a lower bound.
        Assert.Contains("Used at least 100 weighted tokens of 1000.", await Status());

        Weigh(repo, 2);

        Assert.Contains("Used at least 200 weighted tokens of 1000.", await Status());

        Break(repo);

        var broken = await Status();
        Assert.StartsWith("Task `", broken);
        Assert.DoesNotContain("Used ", broken);
    }
}
