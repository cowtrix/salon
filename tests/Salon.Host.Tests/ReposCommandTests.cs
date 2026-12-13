using Salon.Cli;
using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

// On git: these start `salon repos`, which finds repositories with git.
[Trait("Tier", "process")]
public sealed class ReposCommandTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), "salon-tests", "home-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly string _outside = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "salon-outside-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    private readonly List<TestRepo> _repos = [];

    private TestRepo Repo()
    {
        var repo = new TestRepo();
        _repos.Add(repo);
        return repo;
    }

    private (int ExitCode, string Output) Salon(string directory, params string[] arguments) =>
        Commands.Run("dotnet", directory, [("SALON_HOME", _home)], [HeldTask.Cli, .. arguments]);

    public void Dispose()
    {
        foreach (var repo in _repos)
        {
            repo.Dispose();
        }

        foreach (var folder in new[] { _home, _outside })
        {
            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or DirectoryNotFoundException)
            {
            }
        }
    }

    [Fact]
    public void With_nothing_listed_repos_prints_nothing_from_any_folder()
    {
        Assert.Equal((Program.Ok, ""), Salon(_outside, "repos"));
    }

    [Fact]
    public void Add_takes_the_current_folder_or_a_path_and_repos_shows_both()
    {
        var (here, there) = (Repo(), Repo());

        var first = Salon(Path.Combine(here.Root, "src"), "repos", "add");
        var second = Salon(_outside, "repos", "add", there.Root);

        Assert.Equal((Program.Ok, $"{Key(here)}  {here.Root}"), (first.ExitCode, first.Output.Trim()));
        Assert.Equal((Program.Ok, $"{Key(there)}  {there.Root}"), (second.ExitCode, second.Output.Trim()));
        var (exitCode, listed) = Salon(_outside, "repos");
        Assert.Equal(Program.Ok, exitCode);
        Assert.Equal([$"{Key(here)}  {here.Root}", $"{Key(there)}  {there.Root}"], Lines(listed));
    }

    [Fact]
    public void Add_outside_a_repository_fails_and_lists_nothing()
    {
        var (exitCode, output) = Salon(_outside, "repos", "add");

        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains("is not inside a git repository", output);
        Assert.Empty(new RepositoryList(_home, RealGit.Source).Read());
    }

    [Fact]
    public void A_repository_that_has_gone_is_marked_missing()
    {
        var (kept, gone) = (Repo(), Repo());
        Salon(_outside, "repos", "add", kept.Root);
        Salon(_outside, "repos", "add", gone.Root);
        gone.Dispose();

        var (_, listed) = Salon(_outside, "repos");

        Assert.Equal([$"{Key(kept)}  {kept.Root}", $"{Key(gone)}  {gone.Root}  (missing)"], Lines(listed));
    }

    [Fact]
    public void Remove_takes_a_key_or_a_path_and_touches_nothing_in_the_repository()
    {
        var (one, two) = (Repo(), Repo());
        Salon(_outside, "repos", "add", one.Root);
        Salon(_outside, "repos", "add", two.Root);

        var byKey = Salon(_outside, "repos", "remove", Key(one));
        var byPath = Salon(_outside, "repos", "remove", two.Root);

        Assert.Equal((Program.Ok, $"removed {Key(one)}  {one.Root}"), (byKey.ExitCode, byKey.Output.Trim()));
        Assert.Equal(Program.Ok, byPath.ExitCode);
        Assert.Equal("", Salon(_outside, "repos").Output);
        Assert.True(File.Exists(Path.Combine(one.Root, "README.md")));
    }

    [Fact]
    public void Removing_what_is_not_listed_fails()
    {
        var (exitCode, output) = Salon(_outside, "repos", "remove", "nothing");

        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains("is not on the list", output);
    }

    [Fact]
    public void A_list_that_cannot_be_read_fails_the_command_naming_the_file()
    {
        Directory.CreateDirectory(_home);
        File.WriteAllText(Path.Combine(_home, RepositoryList.FileName), "not json");

        var (exitCode, output) = Salon(_outside, "repos");

        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains(Path.Combine(_home, RepositoryList.FileName), output);
    }

    [Fact]
    public async Task Adds_from_processes_started_together_are_all_listed()
    {
        var repos = Enumerable.Range(0, 5).Select(_ => Repo()).ToArray();

        var results = await Task.WhenAll(repos.Select(repo => Task.Run(() => Salon(repo.Root, "repos", "add"))));

        Assert.All(results, r => Assert.Equal(Program.Ok, r.ExitCode));
        Assert.Equal(repos.Select(r => r.Root).Order(), new RepositoryList(_home, RealGit.Source).Read().Select(r => r.Path).Order());
    }

    private static string Key(TestRepo repo) => RepositoryList.KeyFor(Path.GetFileName(repo.Root), []);

    private static string[] Lines(string output) => output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
