namespace Salon.Engine.Tests;

/// <summary>The list of repositories, and the one repository a server is given, over the in-memory source control.</summary>
public sealed class RepositoryListSimulatedTests : IDisposable
{
    private readonly SimulatedWorld _world = new(name: "My Repo");

    public void Dispose() => _world.Dispose();

    [Fact]
    public void A_folder_inside_a_repository_lists_the_repository_by_its_root()
    {
        var inside = Path.Combine(_world.Root, "src");
        Directory.CreateDirectory(inside);
        var list = new RepositoryList(_world.Data, _world.Source);

        var added = list.Add(inside);

        Assert.Equal(_world.Root, added.Path);
        Assert.Equal("my-repo", added.Key);
        Assert.Equal(added, list.Add(_world.Root));
        Assert.Equal([added], new RepositoryList(_world.Data, _world.Source).Read());
    }

    [Fact]
    public void A_working_copy_is_refused_and_names_the_main_checkout()
    {
        var repository = _world.Open();
        var copy = repository.AddWorkingCopy(Path.Combine(_world.Data, "copy"), repository.Head());

        var thrown = Assert.Throws<RepositoryListException>(() => new RepositoryList(_world.Data, _world.Source).Add(copy.Folder));

        Assert.Contains("is a worktree of the repository at", thrown.Message);
        Assert.Contains(_world.Root, thrown.Message);
    }

    [Fact]
    public void A_folder_in_no_repository_is_refused()
    {
        var thrown = Assert.Throws<RepositoryListException>(() => new RepositoryList(_world.Data, _world.Source).Add(_world.Outside()));

        Assert.Contains("is not inside a git repository", thrown.Message);
        Assert.Empty(new RepositoryList(_world.Data, _world.Source).Read());
    }

    [Fact]
    public void A_repository_is_present_only_as_the_root_of_one()
    {
        var inside = Path.Combine(_world.Root, "src");
        Directory.CreateDirectory(inside);
        var list = new RepositoryList(_world.Data, _world.Source);

        Assert.True(list.Present(_world.Root));
        Assert.False(list.Present(inside));
        Assert.False(list.Present(_world.Outside()));
        Assert.False(list.Present(Path.Combine(_world.Root, "gone")));
    }

    [Fact]
    public void One_fixed_repository_is_the_root_of_the_folder_given()
    {
        var inside = Path.Combine(_world.Root, "src");
        Directory.CreateDirectory(inside);

        var fixedList = FixedRepositories.Of(inside, _world.Source).Read();

        Assert.Equal([new ListedRepository("my-repo", _world.Root)], fixedList);
    }

    [Fact]
    public void A_fixed_repository_of_a_folder_in_none_throws_as_it_always_has()
    {
        Assert.Throws<GitException>(() => FixedRepositories.Of(_world.Outside(), _world.Source));
    }
}
