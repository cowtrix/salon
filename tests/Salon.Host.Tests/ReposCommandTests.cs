using Salon.Cli;
using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

public sealed class ReposCommandTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), "salon-tests", "home-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly string _outside = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "salon-outside-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    private readonly SimulatedTestRepo _first = new();
    private readonly List<SimulatedTestRepo> _others = [];

    private SimulatedTestRepo Repo()
    {
        var repo = new SimulatedTestRepo(beside: _first);
        _others.Add(repo);
        return repo;
    }

    private Task<(int ExitCode, string Output)> Salon(string directory, params string[] arguments) =>
        InProcessSalon.RunAsync(directory, _home, _first.Source, arguments);

    public void Dispose()
    {
        foreach (var repo in _others)
        {
            repo.Dispose();
        }

        _first.Dispose();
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
    public async Task With_nothing_listed_repos_prints_nothing_from_any_folder()
    {
        Assert.Equal((Program.Ok, ""), await Salon(_outside, "repos"));
    }

    [Fact]
    public async Task Add_takes_the_current_folder_or_a_path_from_it_and_repos_shows_both()
    {
        var (here, there) = (Repo(), Repo());

        var first = await Salon(Path.Combine(here.Root, "src"), "repos", "add");
        var second = await Salon(_outside, "repos", "add", Path.GetRelativePath(_outside, there.Root));

        Assert.Equal((Program.Ok, $"{Key(here)}  {here.Root}"), (first.ExitCode, first.Output.Trim()));
        Assert.Equal((Program.Ok, $"{Key(there)}  {there.Root}"), (second.ExitCode, second.Output.Trim()));
        var (exitCode, listed) = await Salon(_outside, "repos");
        Assert.Equal(Program.Ok, exitCode);
        Assert.Equal([$"{Key(here)}  {here.Root}", $"{Key(there)}  {there.Root}"], Lines(listed));
    }

    [Fact]
    public async Task Add_outside_a_repository_fails_and_lists_nothing()
    {
        var (exitCode, output) = await Salon(_outside, "repos", "add");

        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains("is not inside a git repository", output);
        Assert.Empty(new RepositoryList(_home, _first.Source).Read());
    }

    [Fact]
    public async Task A_repository_that_has_gone_is_marked_missing()
    {
        var (kept, gone) = (Repo(), Repo());
        await Salon(_outside, "repos", "add", kept.Root);
        await Salon(_outside, "repos", "add", gone.Root);
        gone.Dispose();

        var (_, listed) = await Salon(_outside, "repos");

        Assert.Equal([$"{Key(kept)}  {kept.Root}", $"{Key(gone)}  {gone.Root}  (missing)"], Lines(listed));
    }

    [Fact]
    public async Task Remove_takes_a_key_or_a_path_and_touches_nothing_in_the_repository()
    {
        var (one, two) = (Repo(), Repo());
        await Salon(_outside, "repos", "add", one.Root);
        await Salon(_outside, "repos", "add", two.Root);

        var byKey = await Salon(_outside, "repos", "remove", Key(one));
        var byPath = await Salon(_outside, "repos", "remove", Path.GetRelativePath(_outside, two.Root));

        Assert.Equal((Program.Ok, $"removed {Key(one)}  {one.Root}"), (byKey.ExitCode, byKey.Output.Trim()));
        Assert.Equal(Program.Ok, byPath.ExitCode);
        Assert.Equal("", (await Salon(_outside, "repos")).Output);
        Assert.True(File.Exists(Path.Combine(one.Root, "README.md")));
    }

    [Fact]
    public async Task Removing_what_is_not_listed_fails()
    {
        var (exitCode, output) = await Salon(_outside, "repos", "remove", "nothing");

        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains("is not on the list", output);
    }

    [Fact]
    public async Task A_list_that_cannot_be_read_fails_the_command_naming_the_file()
    {
        Directory.CreateDirectory(_home);
        File.WriteAllText(Path.Combine(_home, RepositoryList.FileName), "not json");

        var (exitCode, output) = await Salon(_outside, "repos");

        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains(Path.Combine(_home, RepositoryList.FileName), output);
    }

    [Fact]
    public async Task Adds_started_together_are_all_listed()
    {
        var repos = Enumerable.Range(0, 5).Select(_ => Repo()).ToArray();

        var results = await Task.WhenAll(repos.Select(repo => Task.Run(() => Salon(repo.Root, "repos", "add"))));

        Assert.All(results, r => Assert.Equal(Program.Ok, r.ExitCode));
        Assert.Equal(repos.Select(r => r.Root).Order(), new RepositoryList(_home, _first.Source).Read().Select(r => r.Path).Order());
    }

    private static string Key(SimulatedTestRepo repo) => RepositoryList.KeyFor(Path.GetFileName(repo.Root), []);

    private static string[] Lines(string output) => output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
