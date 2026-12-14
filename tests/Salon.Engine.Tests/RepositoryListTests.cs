using Salon.Engine;

namespace Salon.Engine.Tests;

// On git: each is of how git lays a repository out on disk, a linked worktree, a bare repository or a git folder
// kept elsewhere. RepositoryListSimulatedTests holds the rest.
[Trait("Tier", "process")]
public sealed class RepositoryListTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), "salon-tests", "home-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly List<TestRepo> _repos = [];

    private static readonly Salon.SourceControl.GitSourceControl Source = new();

    private RepositoryList List => new(_home, Source);

    private TestRepo Repo()
    {
        var repo = new TestRepo();
        _repos.Add(repo);
        return repo;
    }

    public void Dispose()
    {
        foreach (var repo in _repos)
        {
            repo.Dispose();
        }

        GitTemplate.Remove(_home);
    }

    [Fact]
    public void A_linked_worktree_is_refused_naming_the_main_checkout()
    {
        var repo = Repo();
        var worktree = Path.Combine(_home, "linked");
        Directory.CreateDirectory(_home);
        GitTemplate.Run(repo.Root, "worktree", "add", "--quiet", "--detach", worktree);

        var refused = Assert.Throws<RepositoryListException>(() => List.Add(worktree));

        Assert.Contains(repo.Root, refused.Message);
        Assert.Empty(List.Read());
    }

    [Fact]
    public void A_worktree_of_a_bare_repository_is_refused_naming_the_bare_repository()
    {
        var repo = Repo();
        var bare = Path.Combine(_home, "bare.git");
        var worktree = Path.Combine(_home, "of-bare");
        Directory.CreateDirectory(_home);
        GitTemplate.Run(_home, "clone", "--quiet", "--bare", repo.Root, bare);
        GitTemplate.Run(bare, "worktree", "add", "--quiet", "--detach", worktree);

        var refused = Assert.Throws<RepositoryListException>(() => List.Add(worktree));

        Assert.Contains($"at {bare}.", refused.Message);
    }

    [Fact]
    public void A_repository_whose_git_folder_is_kept_elsewhere_is_present()
    {
        var folder = Path.Combine(_home, "work", "apart");
        Directory.CreateDirectory(folder);
        GitTemplate.Run(folder, "init", "--quiet", "--separate-git-dir", Path.Combine(_home, "apart.git"));

        Assert.True(File.Exists(Path.Combine(folder, ".git")));
        Assert.True(RepositoryList.IsPresent(List.Add(folder).Path, Source));
    }
}
