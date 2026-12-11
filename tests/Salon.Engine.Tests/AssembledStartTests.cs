using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class AssembledStartTests
{
    private static SalonConfig WithTerritory() => DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["code"] = new() { Paths = ["src/**"] } },
    };

    private const string Document = """
        {
          "id": "w",
          "steps": [
            { "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] },
            { "id": "check", "step": "check" },
            { "id": "review", "step": "review", "model": "verifier", "verifies": ["implement"] },
            { "id": "approve", "step": "approve" }
          ]
        }
        """;

    private static Workflow Assemble(SalonConfig config) =>
        Assembly.Build(Document, config, Assembly.Id).Workflow ?? throw new InvalidOperationException("The workflow was not built.");

    private static void NothingLeft(SimulatedTestRepo repo,string taskId)
    {
        Assert.False(Directory.Exists(Path.Combine(repo.TasksDirectory, taskId)));
        Assert.Empty(repo.SalonBranches());
    }

    [Fact]
    public async Task An_assembled_task_starts_when_nothing_changed()
    {
        using var repo = new SimulatedTestRepo(WithTerritory());
        var workflow = Assemble(WithTerritory());

        Assert.True(workflow.Assembled);
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(workflow, new TaskOptions { TaskId = "t" });

        Assert.Single(repo.Events("t").OfType<TaskStarted>());
    }

    [Fact]
    public async Task A_territory_removed_after_the_proposal_refuses_the_start_and_leaves_nothing()
    {
        using var repo = new SimulatedTestRepo(WithTerritory());
        var workflow = Assemble(WithTerritory());
        repo.WriteConfig(DefaultConfig);

        var e = await Assert.ThrowsAsync<SalonSetupException>(() =>
            repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(workflow, new TaskOptions { TaskId = "t" }));

        Assert.Equal(SetupError.WorkflowInvalid, e.Error);
        Assert.Contains("territory 'code'", e.Message);
        NothingLeft(repo, "t");
    }

    [Fact]
    public async Task A_write_scope_that_is_not_what_the_territories_say_refuses_the_start()
    {
        using var repo = new SimulatedTestRepo(WithTerritory());
        var built = Assemble(WithTerritory());
        var altered = built with { Steps = [built.Steps[0] with { WriteScope = ["**"] }, .. built.Steps.Skip(1)] };

        var e = await Assert.ThrowsAsync<SalonSetupException>(() =>
            repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(altered, new TaskOptions { TaskId = "t" }));

        Assert.Contains("write scope", e.Message);
        NothingLeft(repo, "t");
    }

    [Fact]
    public async Task A_territory_whose_paths_changed_refuses_the_start()
    {
        using var repo = new SimulatedTestRepo(WithTerritory());
        var workflow = Assemble(WithTerritory());
        repo.WriteConfig(DefaultConfig with { Scopes = new Dictionary<string, ScopeConfig> { ["code"] = new() { Paths = ["src/**", "tests/**"] } } });

        var e = await Assert.ThrowsAsync<SalonSetupException>(() =>
            repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(workflow, new TaskOptions { TaskId = "t" }));

        Assert.Contains("write scope", e.Message);
        NothingLeft(repo, "t");
    }

    [Fact]
    public async Task Checks_that_are_not_the_repositorys_too_many_steps_and_too_high_a_limit_each_refuse()
    {
        using var repo = new SimulatedTestRepo(WithTerritory());
        var built = Assemble(WithTerritory());
        var check = built.Steps[1];
        var wrongChecks = built with { Steps = [built.Steps[0], check with { Checks = ["build"] }, built.Steps[2]] };
        var tooMany = built with { Steps = [.. Enumerable.Range(0, 13).Select(i => built.Steps[0] with { Id = $"s{i}" }), built.Steps[2]] };
        var tooHigh = built with { Loops = [new Loop("check", "implement", 6)] };

        foreach (var (workflow, text) in new[] { (wrongChecks, "checks"), (tooMany, "steps"), (tooHigh, "limit") })
        {
            var e = await Assert.ThrowsAsync<SalonSetupException>(() =>
                repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(workflow, new TaskOptions { TaskId = "t" }));
            Assert.Contains(text, e.Message);
        }

        NothingLeft(repo, "t");
    }

    [Fact]
    public async Task A_built_in_or_the_repositorys_own_workflow_is_not_held_to_the_rules()
    {
        using var repo = new SimulatedTestRepo(WithTerritory());
        var own = Assemble(WithTerritory()) with { Id = "own", Assembled = false };
        var stale = own with { Steps = [own.Steps[0] with { Territories = ["gone"] }, .. own.Steps.Skip(1)] };

        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "a" });
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(stale, new TaskOptions { TaskId = "b" });

        Assert.Single(repo.Events("a").OfType<TaskStarted>());
        Assert.Single(repo.Events("b").OfType<TaskStarted>());
    }

    [Fact]
    public async Task A_task_that_has_started_is_not_held_again_when_it_is_continued()
    {
        using var repo = new SimulatedTestRepo(WithTerritory());
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Assemble(WithTerritory()), new TaskOptions { TaskId = "t" });
        repo.WriteConfig(DefaultConfig);

        var result = await driver.DecideAsync("t", approve: false);

        Assert.NotNull(result);
    }
}
