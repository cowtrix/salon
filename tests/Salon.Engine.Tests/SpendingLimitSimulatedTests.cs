using Salon.Core;
using Limit = Salon.Engine.SpendingLimit;

namespace Salon.Engine.Tests;

/// <summary>Where a spending limit finds its repository, over the in-memory source control.</summary>
public sealed class SpendingLimitSimulatedTests : IDisposable
{
    private readonly SimulatedWorld _world = new();

    public void Dispose() => _world.Dispose();

    private string Inside()
    {
        var inside = Path.Combine(_world.Root, "src");
        Directory.CreateDirectory(inside);
        return inside;
    }

    [Fact]
    public void Its_root_is_the_root_of_the_repository_the_folder_is_in()
    {
        Assert.Equal(_world.Root, Limit.Of(Inside(), null, sourceControl: _world.Source).Root);
    }

    [Fact]
    public void With_a_data_folder_it_still_finds_the_root_and_a_list_that_cannot_be_read_does_not_stop_it()
    {
        Directory.CreateDirectory(_world.Data);
        File.WriteAllText(Path.Combine(_world.Data, RepositoryList.FileName), "not json");

        Assert.Equal(_world.Root, Limit.Of(Inside(), _world.Data, sourceControl: _world.Source).Root);
    }

    [Fact]
    public void A_listed_repository_is_found_by_the_list_given_the_same_source_control()
    {
        new RepositoryList(_world.Data, _world.Source).Add(_world.Root);

        Assert.Equal(_world.Root, Limit.Of(Inside(), _world.Data, sourceControl: _world.Source).Root);
    }

    [Fact]
    public void From_a_worktree_a_plan_is_weighted_as_the_main_checkouts_configuration_says()
    {
        using var repo = new SimulatedTestRepo();
        var main = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var worktree = main.AddWorkingCopy(Path.Combine(_world.Data, "worktree"), repo.Head()).Folder;
        repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { Weights = new Dictionary<string, double> { ["cheap"] = 2 } });
        File.WriteAllText(Path.Combine(worktree, SalonConfig.RelativePath),
            SalonJson.Serialize(SimulatedTestRepo.DefaultConfig with { Weights = new Dictionary<string, double> { ["cheap"] = 7 } }));
        var log = Path.Combine(Driver.TasksDirectory(worktree), "t", "events.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(log)!);
        var store = new EventStore(log);
        store.Append(new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c", Model = "model-a", Seq = 1 });
        store.Append(new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 100, Seq = 2 });

        var spent = Limit.Of(worktree, null, sourceControl: repo.Source).Plan(new Address("TST", "PL", 1), PlanState.Initial with { Tasks = [new PlanTask("t", "", ["a"])] });

        Assert.Equal(200, spent.Tasks);
    }

    [Fact]
    public void A_folder_in_no_repository_throws_as_it_always_has()
    {
        Assert.Throws<GitException>(() => Limit.Of(_world.Outside(), null, sourceControl: _world.Source));
    }
}
