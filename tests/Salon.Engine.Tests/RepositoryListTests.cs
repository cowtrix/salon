using System.Diagnostics;
using Salon.Engine;

namespace Salon.Engine.Tests;

// Real repositories in real folders, found with git; RepositoryListSimulatedTests holds the rest.
[Trait("Tier", "process")]
public sealed class RepositoryListTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), "salon-tests", "home-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly List<TestRepo> _repos = [];

    private RepositoryList List => new(_home);

    private TestRepo Repo()
    {
        var repo = new TestRepo();
        _repos.Add(repo);
        return repo;
    }

    /// <summary>A repository in a folder of the given name.</summary>
    private string Named(string name)
    {
        var folder = Path.Combine(_home, "repos-" + Guid.NewGuid().ToString("N")[..8], name);
        Directory.CreateDirectory(folder);
        Git(folder, "init", "--quiet");
        return folder;
    }

    private static void Git(string folder, params string[] arguments)
    {
        var info = new ProcessStartInfo("git") { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        using var process = Process.Start(info)!;
        process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        Assert.True(process.ExitCode == 0, error);
    }

    public void Dispose()
    {
        foreach (var repo in _repos)
        {
            repo.Dispose();
        }

        try
        {
            Directory.Delete(_home, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    [Fact]
    public void With_no_file_the_list_is_empty()
    {
        Assert.Empty(List.Read());
        Assert.False(Directory.Exists(_home));
    }

    [Fact]
    public void An_added_repository_is_read_back_by_another_instance()
    {
        var repo = Repo();

        var added = List.Add(repo.Root);

        Assert.Equal(repo.Root, added.Path);
        Assert.Equal([added], List.Read());
    }

    [Fact]
    public void Adding_from_a_folder_inside_stores_the_root()
    {
        var repo = Repo();

        var added = List.Add(Path.Combine(repo.Root, "src"));

        Assert.Equal(repo.Root, added.Path);
    }

    [Fact]
    public void Adding_one_already_listed_under_another_spelling_changes_nothing()
    {
        var repo = Repo();
        var first = List.Add(repo.Root);
        var written = File.GetLastWriteTimeUtc(List.FilePath);
        var spelled = repo.Root.Replace('\\', '/') + "/";

        var again = List.Add(OperatingSystem.IsWindows() ? spelled.ToUpperInvariant() : spelled);

        Assert.Equal(first, again);
        Assert.Single(List.Read());
        Assert.Equal(written, File.GetLastWriteTimeUtc(List.FilePath));
    }

    [Fact]
    public void A_folder_outside_any_repository_is_refused()
    {
        var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "salon-plain-" + Guid.NewGuid().ToString("N")[..8])).FullName;
        try
        {
            var refused = Assert.Throws<RepositoryListException>(() => List.Add(folder));

            Assert.Contains("is not inside a git repository", refused.Message);
            Assert.Empty(List.Read());
        }
        finally
        {
            Directory.Delete(folder);
        }
    }

    [Fact]
    public void A_folder_that_does_not_exist_is_refused()
    {
        var refused = Assert.Throws<RepositoryListException>(() => List.Add(Path.Combine(_home, "nowhere")));

        Assert.Contains("is not a folder", refused.Message);
    }

    [Fact]
    public void A_linked_worktree_is_refused_naming_the_main_checkout()
    {
        var repo = Repo();
        var worktree = Path.Combine(_home, "linked");
        Directory.CreateDirectory(_home);
        Git(repo.Root, "worktree", "add", "--quiet", "--detach", worktree);

        var refused = Assert.Throws<RepositoryListException>(() => List.Add(worktree));

        Assert.Contains(repo.Root, refused.Message);
        Assert.Empty(List.Read());
    }

    [Theory]
    [InlineData("Salon", "salon")]
    [InlineData("My Project#1", "my-project-1")]
    [InlineData("a.b_c", "a-b-c")]
    [InlineData("日本", "repo")]
    [InlineData("--x--", "x")]
    public void A_key_is_the_folder_name_in_lower_case_letters_digits_and_hyphens(string folder, string key)
    {
        Assert.Equal(key, RepositoryList.KeyFor(folder, []));
        Assert.True(RepositoryList.IsKey(key));
    }

    [Fact]
    public void A_key_that_is_taken_gets_the_first_free_number()
    {
        Assert.Equal("salon-2", RepositoryList.KeyFor("salon", ["salon"]));
        Assert.Equal("salon-3", RepositoryList.KeyFor("Salon", ["salon", "salon-2"]));
        Assert.Equal("salon-2-2", RepositoryList.KeyFor("salon-2", ["salon", "salon-2"]));
    }

    [Fact]
    public void Folders_of_one_name_get_keys_of_their_own_which_stay_when_others_come_and_go()
    {
        var (first, second, third) = (Named("Thing"), Named("thing"), Named("THING"));
        Assert.Equal("thing", List.Add(first).Key);
        Assert.Equal("thing-2", List.Add(second).Key);

        Assert.NotNull(List.Remove("thing"));
        Assert.Equal("thing-2", Assert.Single(List.Read()).Key);

        Assert.Equal("thing", List.Add(third).Key);
        Assert.Equal(["thing-2", "thing"], List.Read().Select(r => r.Key));
    }

    [Fact]
    public void Removing_takes_a_key_or_a_path_and_leaves_the_repository_alone()
    {
        var (one, two) = (Repo(), Repo());
        var key = List.Add(one.Root).Key;
        List.Add(two.Root);

        Assert.Equal(one.Root, List.Remove(key)!.Path);
        Assert.Equal(two.Root, List.Remove(two.Root + Path.DirectorySeparatorChar)!.Path);

        Assert.Empty(List.Read());
        Assert.True(File.Exists(Path.Combine(one.Root, "README.md")));
        Assert.True(File.Exists(Path.Combine(two.Root, "README.md")));
    }

    [Fact]
    public void On_windows_a_path_spelled_in_another_case_is_the_same_repository()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var repo = Repo();
        List.Add(repo.Root);
        var shouted = repo.Root.ToUpperInvariant();

        Assert.True(RepositoryList.IsPresent(shouted));
        Assert.NotNull(List.Remove(shouted));
        Assert.Empty(List.Read());
    }

    [Fact]
    public void A_worktree_of_a_bare_repository_is_refused_naming_the_bare_repository()
    {
        var repo = Repo();
        var bare = Path.Combine(_home, "bare.git");
        var worktree = Path.Combine(_home, "of-bare");
        Directory.CreateDirectory(_home);
        Git(_home, "clone", "--quiet", "--bare", repo.Root, bare);
        Git(bare, "worktree", "add", "--quiet", "--detach", worktree);

        var refused = Assert.Throws<RepositoryListException>(() => List.Add(worktree));

        Assert.Contains($"at {bare}.", refused.Message);
    }

    [Fact]
    public void What_git_warns_of_after_its_answer_is_not_taken_for_part_of_it()
    {
        var root = OperatingSystem.IsWindows() ? "C:/work/thing" : "/work/thing";
        var answer = $"{root}\n{root}/.git\n{root}/.git\nwarning: something git wanted to say\nand a second line of it\n";

        Assert.Equal(Path.GetFullPath(root), RepositoryList.MainCheckout(root, answer));
        Assert.Throws<RepositoryListException>(() => RepositoryList.MainCheckout(root, $"{root}\n{root}/.git\n"));
    }

    [Fact]
    public void A_repository_whose_git_folder_is_kept_elsewhere_is_present()
    {
        var folder = Path.Combine(_home, "work", "apart");
        Directory.CreateDirectory(folder);
        Git(folder, "init", "--quiet", "--separate-git-dir", Path.Combine(_home, "apart.git"));

        Assert.True(File.Exists(Path.Combine(folder, ".git")));
        Assert.True(RepositoryList.IsPresent(List.Add(folder).Path));
    }

    [Fact]
    public void Two_entries_with_one_path_are_an_error()
    {
        var path = OperatingSystem.IsWindows() ? "C:\\\\x" : "/x";
        Directory.CreateDirectory(_home);
        File.WriteAllText(List.FilePath, $$"""{"repositories":[{"key":"a","path":"{{path}}"},{"key":"b","path":"{{path}}"}]}""");

        Assert.Contains("same path", Assert.Throws<RepositoryListException>(() => List.Read()).Message);
    }

    [Fact]
    public void An_unreadable_list_says_how_to_start_again()
    {
        Directory.CreateDirectory(_home);
        File.WriteAllText(List.FilePath, "");

        Assert.Contains("delete it to start an empty list", Assert.Throws<RepositoryListException>(() => List.Read()).Message);
    }

    [Fact]
    public void Removing_what_is_not_listed_says_so_and_changes_nothing()
    {
        var repo = Repo();
        List.Add(repo.Root);

        Assert.Null(List.Remove("nothing"));

        Assert.Single(List.Read());
    }

    [Fact]
    public void A_repository_whose_folder_has_gone_can_still_be_removed()
    {
        var folder = Named("gone");
        var key = List.Add(folder).Key;
        Assert.True(RepositoryList.IsPresent(folder));
        ForceDelete(folder);

        Assert.False(RepositoryList.IsPresent(folder));
        Assert.NotNull(List.Remove(folder));
        Assert.DoesNotContain(List.Read(), r => r.Key == key);
    }

    [Fact]
    public void A_folder_that_is_no_longer_a_repository_of_its_own_is_not_present()
    {
        var repo = Repo();
        var inner = Path.Combine(repo.Root, "src");

        Assert.True(RepositoryList.IsPresent(repo.Root));
        Assert.False(RepositoryList.IsPresent(inner));
    }

    [Theory]
    [InlineData("not json", "is not valid")]
    [InlineData("{}", "it has no \"repositories\"")]
    [InlineData("""{"repositories":[{"key":"Bad Key","path":"C:\\x"}]}""", "an entry lacks")]
    [InlineData("""{"repositories":[{"key":"a","path":"relative"}]}""", "an entry lacks")]
    [InlineData("""{"repositories":[{"key":"a"}]}""", "an entry lacks")]
    public void A_file_that_is_not_a_list_is_an_error_naming_it_and_is_left_as_it_was(string content, string why)
    {
        Directory.CreateDirectory(_home);
        File.WriteAllText(List.FilePath, content);
        var repo = Repo();

        foreach (var action in new Action[] { () => List.Read(), () => List.Add(repo.Root), () => List.Remove("a") })
        {
            var refused = Assert.Throws<RepositoryListException>(action);
            Assert.Contains(List.FilePath, refused.Message);
            Assert.Contains(why, refused.Message);
        }

        Assert.Equal(content, File.ReadAllText(List.FilePath));
    }

    [Fact]
    public void Two_entries_with_one_key_are_an_error()
    {
        var path = OperatingSystem.IsWindows() ? "C:\\\\x" : "/x";
        Directory.CreateDirectory(_home);
        File.WriteAllText(List.FilePath, $$"""{"repositories":[{"key":"a","path":"{{path}}"},{"key":"a","path":"{{path}}2"}]}""");

        Assert.Contains("same key", Assert.Throws<RepositoryListException>(() => List.Read()).Message);
    }

    [Fact]
    public async Task The_file_can_be_read_while_it_is_replaced_and_no_other_file_is_left()
    {
        var repos = Enumerable.Range(0, 6).Select(_ => Repo().Root).ToArray();
        using var stop = new CancellationTokenSource();
        var reader = Task.Run(() =>
        {
            var most = 0;
            while (!stop.IsCancellationRequested)
            {
                most = Math.Max(most, List.Read().Count);
            }

            return most;
        });

        foreach (var repo in repos)
        {
            List.Add(repo);
        }

        stop.Cancel();
        Assert.InRange(await reader, 0, repos.Length);
        Assert.Equal(repos.Length, List.Read().Count);
        Assert.Equal(["repositories.json", "repositories.lock"], Directory.GetFiles(_home).Select(Path.GetFileName).Order());
    }

    [Fact]
    public async Task Adds_made_at_once_are_all_listed()
    {
        var repos = Enumerable.Range(0, 8).Select(_ => Repo().Root).ToArray();

        await Task.WhenAll(repos.Select(repo => Task.Run(() => List.Add(repo))));

        var listed = List.Read();
        Assert.Equal(repos.Order(), listed.Select(r => r.Path).Order());
        Assert.Equal(listed.Count, listed.Select(r => r.Key).Distinct().Count());
    }

    private static void ForceDelete(string folder)
    {
        foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(folder, recursive: true);
    }
}
