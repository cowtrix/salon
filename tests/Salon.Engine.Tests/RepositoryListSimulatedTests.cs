namespace Salon.Engine.Tests;

/// <summary>The list of repositories, and the one repository a server is given, over the in-memory source control.</summary>
public sealed class RepositoryListSimulatedTests : IDisposable
{
    private readonly SimulatedWorld _world = new(name: "My Repo");

    public void Dispose() => _world.Dispose();

    private RepositoryList List => new(_world.Data, _world.Source);

    /// <summary>One more repository, in a folder of the given name, or of a name of its own.</summary>
    private string Named(string? name = null)
    {
        var apart = Path.Combine(Path.GetDirectoryName(_world.Data)!, "repos-" + Guid.NewGuid().ToString("N")[..8]);
        var files = new Dictionary<string, string> { ["README.md"] = "hello" };
        return _world.Source.AddRepository(Path.Combine(apart, name ?? "other-" + Guid.NewGuid().ToString("N")[..8]), files, SimulatedWorld.Author);
    }

    [Fact]
    public void With_no_file_the_list_is_empty()
    {
        Assert.Empty(List.Read());
        Assert.False(Directory.Exists(_world.Data));
    }

    [Fact]
    public void Adding_one_already_listed_under_another_spelling_changes_nothing()
    {
        var first = List.Add(_world.Root);
        var written = File.GetLastWriteTimeUtc(List.FilePath);
        var spelled = _world.Root.Replace('\\', '/') + "/";

        var again = List.Add(OperatingSystem.IsWindows() ? spelled.ToUpperInvariant() : spelled);

        Assert.Equal(first, again);
        Assert.Single(List.Read());
        Assert.Equal(written, File.GetLastWriteTimeUtc(List.FilePath));
    }

    [Fact]
    public void A_folder_that_does_not_exist_is_refused()
    {
        var refused = Assert.Throws<RepositoryListException>(() => List.Add(Path.Combine(_world.Data, "nowhere")));

        Assert.Contains("is not a folder", refused.Message);
    }

    [Theory]
    [InlineData("Salon", "salon")]
    [InlineData("My Project#1", "my-project-1")]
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
        var (one, two) = (Named(), Named());
        var key = List.Add(one).Key;
        List.Add(two);

        Assert.Equal(one, List.Remove(key)!.Path);
        Assert.Equal(two, List.Remove(two + Path.DirectorySeparatorChar)!.Path);

        Assert.Empty(List.Read());
        Assert.True(File.Exists(Path.Combine(one, "README.md")));
        Assert.True(File.Exists(Path.Combine(two, "README.md")));
    }

    [Fact]
    public void On_windows_a_path_spelled_in_another_case_is_the_same_repository()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        List.Add(_world.Root);
        var shouted = _world.Root.ToUpperInvariant();

        Assert.True(RepositoryList.IsPresent(shouted, _world.Source));
        Assert.NotNull(List.Remove(shouted));
        Assert.Empty(List.Read());
    }

    [Fact]
    public void Two_entries_with_one_path_or_one_key_are_an_error()
    {
        var path = OperatingSystem.IsWindows() ? "C:\\\\x" : "/x";
        Directory.CreateDirectory(_world.Data);
        File.WriteAllText(List.FilePath, $$"""{"repositories":[{"key":"a","path":"{{path}}"},{"key":"b","path":"{{path}}"}]}""");

        Assert.Contains("same path", Assert.Throws<RepositoryListException>(() => List.Read()).Message);

        File.WriteAllText(List.FilePath, $$"""{"repositories":[{"key":"a","path":"{{path}}"},{"key":"a","path":"{{path}}2"}]}""");

        Assert.Contains("same key", Assert.Throws<RepositoryListException>(() => List.Read()).Message);
    }

    [Fact]
    public void An_unreadable_list_says_how_to_start_again()
    {
        Directory.CreateDirectory(_world.Data);
        File.WriteAllText(List.FilePath, "");

        Assert.Contains("delete it to start an empty list", Assert.Throws<RepositoryListException>(() => List.Read()).Message);
    }

    [Fact]
    public void Removing_what_is_not_listed_says_so_and_changes_nothing()
    {
        List.Add(_world.Root);

        Assert.Null(List.Remove("nothing"));

        Assert.Single(List.Read());
    }

    [Fact]
    public void A_repository_whose_folder_has_gone_can_still_be_removed()
    {
        var folder = Named("gone");
        var key = List.Add(folder).Key;
        Assert.True(RepositoryList.IsPresent(folder, _world.Source));
        Directory.Delete(folder, recursive: true);

        Assert.False(RepositoryList.IsPresent(folder, _world.Source));
        Assert.NotNull(List.Remove(folder));
        Assert.DoesNotContain(List.Read(), r => r.Key == key);
    }

    [Theory]
    [InlineData("not json", "is not valid")]
    [InlineData("{}", "it has no \"repositories\"")]
    [InlineData("""{"repositories":[{"key":"Bad Key","path":"C:\\x"}]}""", "an entry lacks")]
    [InlineData("""{"repositories":[{"key":"a","path":"relative"}]}""", "an entry lacks")]
    [InlineData("""{"repositories":[{"key":"a"}]}""", "an entry lacks")]
    public void A_file_that_is_not_a_list_is_an_error_naming_it_and_is_left_as_it_was(string content, string why)
    {
        Directory.CreateDirectory(_world.Data);
        File.WriteAllText(List.FilePath, content);

        foreach (var action in new Action[] { () => List.Read(), () => List.Add(_world.Root), () => List.Remove("a") })
        {
            var refused = Assert.Throws<RepositoryListException>(action);
            Assert.Contains(List.FilePath, refused.Message);
            Assert.Contains(why, refused.Message);
        }

        Assert.Equal(content, File.ReadAllText(List.FilePath));
    }

    [Fact]
    public async Task The_file_can_be_read_while_it_is_replaced_and_no_other_file_is_left()
    {
        var repos = Enumerable.Range(0, 6).Select(_ => Named()).ToArray();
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
        Assert.Equal(["repositories.json", "repositories.lock"], Directory.GetFiles(_world.Data).Select(Path.GetFileName).Order());
    }

    [Fact]
    public async Task Adds_made_at_once_are_all_listed()
    {
        var repos = Enumerable.Range(0, 8).Select(_ => Named()).ToArray();

        await Task.WhenAll(repos.Select(repo => Task.Run(() => List.Add(repo))));

        var listed = List.Read();
        Assert.Equal(repos.Order(), listed.Select(r => r.Path).Order());
        Assert.Equal(listed.Count, listed.Select(r => r.Key).Distinct().Count());
    }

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
