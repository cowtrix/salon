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
    public void A_folder_in_no_repository_throws_as_it_always_has()
    {
        Assert.Throws<GitException>(() => Limit.Of(_world.Outside(), null, sourceControl: _world.Source));
    }
}
