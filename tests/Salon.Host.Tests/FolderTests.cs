using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;

namespace Salon.Host.Tests;

public sealed class MachineFoldersTests : IDisposable
{
    private static readonly char Separator = Path.DirectorySeparatorChar;

    private readonly string _root = Path.Combine(Path.GetFullPath(Path.GetTempPath()), "salon-tests", "folders-" + Guid.NewGuid().ToString("N")[..12]);

    public MachineFoldersTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Folder(params string[] parts)
    {
        var path = Path.Combine([_root, .. parts]);
        Directory.CreateDirectory(path);
        return path;
    }

    private static Task<FolderListing> List(string? path, params ListedRepository[] listed) =>
        new MachineFolders(new FixedRepositories(listed)).ListAsync(path);

    private sealed class Unreadable : IRepositorySource
    {
        public IReadOnlyList<ListedRepository> Read() => throw new RepositoryListException("The list is broken.");
    }

    [Fact]
    public async Task Subfolders_come_sorted_by_name_whatever_their_case_with_their_whole_paths()
    {
        Folder("beta");
        Folder("Alpha");
        Folder("gamma", "inner");
        await File.WriteAllTextAsync(Path.Combine(_root, "a-file"), "");

        var listing = await List(_root);

        Assert.Null(listing.Problem);
        Assert.Equal(_root, listing.Path);
        Assert.Equal(["Alpha", "beta", "gamma"], listing.Folders.Select(f => f.Name));
        Assert.Equal([Path.Combine(_root, "Alpha"), Path.Combine(_root, "beta"), Path.Combine(_root, "gamma")], listing.Folders.Select(f => f.Path));
        Assert.All(listing.Folders, f => Assert.False(f.Repository || f.Listed));
        Assert.False(listing.Repository || listing.Listed);
    }

    [Fact]
    public async Task Hidden_folders_and_names_beginning_with_a_dot_are_left_out()
    {
        Folder("shown");
        Folder(".dotted");
        var hidden = Folder("hidden");
        if (OperatingSystem.IsWindows())
        {
            File.SetAttributes(hidden, File.GetAttributes(hidden) | FileAttributes.Hidden);
        }

        var names = (await List(_root)).Folders.Select(f => f.Name);

        Assert.Equal(OperatingSystem.IsWindows() ? ["shown"] : ["hidden", "shown"], names);
    }

    [Fact]
    public async Task A_folder_holding_a_git_folder_or_a_git_file_is_a_repository()
    {
        Folder("checkout", ".git");
        await File.WriteAllTextAsync(Path.Combine(Folder("linked"), ".git"), "gitdir: elsewhere");
        Folder("plain", "inner", ".git");

        var listing = await List(_root);

        Assert.Equal([("checkout", true), ("linked", true), ("plain", false)], listing.Folders.Select(f => (f.Name, f.Repository)));
        Assert.True((await List(Path.Combine(_root, "checkout"))).Repository);
        Assert.False((await List(Path.Combine(_root, "plain"))).Repository);
    }

    [Fact]
    public async Task The_root_of_a_listed_repository_is_marked_listed_and_nothing_else_is()
    {
        var one = Folder("one", ".git");
        Folder("one", "inner");
        Folder("two", ".git");
        var listed = new ListedRepository("one", Path.Combine(_root, "one") + Separator);

        var listing = await List(_root, listed);

        Assert.Equal([("one", true), ("two", false)], listing.Folders.Select(f => (f.Name, f.Listed)));
        Assert.False(listing.Listed);
        Assert.True((await List(Path.GetDirectoryName(one), listed)).Listed);
        Assert.False((await List(Path.Combine(_root, "one", "inner"), listed)).Listed);
    }

    [Fact]
    public async Task A_listed_path_in_another_case_is_the_same_folder_on_windows_only()
    {
        Folder("One", ".git");
        var listed = new ListedRepository("one", Path.Combine(_root, "One").ToUpperInvariant());

        var listing = await List(_root, listed);

        Assert.Equal(OperatingSystem.IsWindows(), listing.Folders.Single().Listed);
    }

    [Fact]
    public async Task A_path_is_put_in_one_form_and_its_parent_is_the_folder_that_holds_it()
    {
        var inner = Folder("outer", "inner");

        var listing = await List($"  {inner}{Separator}..{Separator}inner{Separator} ");

        Assert.Equal(inner, listing.Path);
        Assert.Equal(Path.Combine(_root, "outer"), listing.Parent);
        Assert.Empty(listing.Folders);
        Assert.Null(listing.Problem);
    }

    [Fact]
    public async Task No_path_is_the_home_folder()
    {
        var listing = await List(null);

        Assert.Null(listing.Problem);
        Assert.Equal(Path.TrimEndingDirectorySeparator(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)), listing.Path);
        Assert.NotNull(listing.Parent);
    }

    [Fact]
    public async Task The_top_is_the_drives_on_windows_and_the_root_elsewhere_and_has_nothing_above_it()
    {
        var top = await List("");
        var root = Path.GetPathRoot(_root)!;

        Assert.Null(top.Problem);
        Assert.Null(top.Parent);
        if (OperatingSystem.IsWindows())
        {
            Assert.Equal("", top.Path);
            Assert.Contains(top.Folders, f => f.Name == root && f.Path == root);
            Assert.Equal("", (await List(root)).Parent);
        }
        else
        {
            Assert.Equal("/", top.Path);
            Assert.Null((await List(root)).Parent);
        }

        Assert.Equal(root, (await List(root)).Path);
    }

    [Fact]
    public async Task A_path_that_is_not_whole_is_refused()
    {
        var listing = await List(Path.Combine("some", "where"));

        Assert.Equal("Give the whole path of a folder.", listing.Problem);
        Assert.Empty(listing.Folders);
    }

    [Fact]
    public async Task A_folder_that_is_not_there_and_a_file_are_said_to_be_no_folder()
    {
        var file = Path.Combine(_root, "a-file");
        await File.WriteAllTextAsync(file, "");
        var gone = Path.Combine(_root, "gone");

        Assert.Equal($"There is no folder at {gone}.", (await List(gone)).Problem);
        Assert.Equal($"There is no folder at {file}.", (await List(file)).Problem);
    }

    [Fact]
    public async Task A_list_of_repositories_that_cannot_be_read_is_the_reason_given()
    {
        var listing = await new MachineFolders(new Unreadable()).ListAsync(_root);

        Assert.Equal("The list is broken.", listing.Problem);
        Assert.Empty(listing.Folders);
    }

    [Fact]
    public async Task A_path_no_system_can_hold_gives_a_reason_and_does_not_throw()
    {
        var listing = await List(Path.Combine(_root, "bad\0name"));

        Assert.NotNull(listing.Problem);
        Assert.Empty(listing.Folders);
    }
}

[Trait("Tier", "process")]
public sealed class FolderHostTests
{
    [Fact]
    public async Task A_host_given_commands_and_folders_offers_to_add_a_repository_and_one_without_either_does_not()
    {
        using var repo = new SimulatedTestRepo();
        var source = FixedRepositories.Of(repo.Root, repo.Source);
        var commands = new MachineCommands(source, null, repo.Source, TestEngine.Of<OwnerRoomFactory>(repo.Source), TestEngine.Of<DeskRoomFactory>(repo.Source), TestEngine.Of<SpecialistRoomFactory>(repo.Source), TestEngine.Of<SpendingLimitFactory>(repo.Source), "no-such-salon", [], archive: null, dataFolder: null, pauses: null, TimeProvider.System);
        var folders = new MachineFolders(source, Directory.Exists);
        WebApplication Build(ITaskCommands? with, IFolders? browsing) =>
            HostApp.Build(Served.With(source, repo.Source, with, browsing), port: 0);

        var both = await PageAsync(Build(commands, folders));
        Assert.Contains("class=\"side-add\"", both);
        Assert.Contains("Add repository</button>", both);
        Assert.DoesNotContain("role=\"dialog\"", both);
        Assert.DoesNotContain("Add repository", await PageAsync(Build(commands, null)));
        Assert.DoesNotContain("Add repository", await PageAsync(Build(null, folders)));
    }

    [Fact]
    public async Task A_repositorys_own_icon_is_served_in_the_sidebar_and_one_without_gets_a_letter()
    {
        using var plain = new SimulatedTestRepo();
        using var pictured = new SimulatedTestRepo();
        pictured.Write("docs/salon/icon.svg", "<svg/>");
        var icon = $"<img class=\"repo-icon\" src=\"data:image/svg+xml;base64,{Convert.ToBase64String("<svg/>"u8)}\"".Replace("+", "&#x2B;");

        Assert.Contains(icon, await PageAsync(Serving(pictured), r => r.Icon is not null));

        var letter = await PageAsync(Serving(plain));
        Assert.DoesNotContain("<img", letter);
        Assert.Matches("<span class=\"repo-icon\" style=\"background: hsl\\(\\d+ 42% 30%\\)\" aria-hidden=\"true\">[A-Z0-9]</span>", letter);
    }

    private static WebApplication Serving(SimulatedTestRepo repo) =>
        HostApp.Build(Served.With(FixedRepositories.Of(repo.Root, repo.Source), repo.Source), port: 0);

    /// <summary>The front page of a host of one repository, which every page shows in its sidebar.</summary>
    private static async Task<string> PageAsync(WebApplication app, Func<RepositoryView, bool>? ready = null)
    {
        await using var running = app;
        await running.StartAsync();
        if (ready is not null)
        {
            // One refresh waits only SeekPatience for the look, which a loaded machine can outlast.
            var feed = running.Services.GetRequiredService<FolderTaskFeed>();
            var waited = System.Diagnostics.Stopwatch.StartNew();
            while (!ready(feed.Repositories.Single()) && waited.Elapsed < TimeSpan.FromSeconds(60))
            {
                feed.Refresh();
            }
        }

        using var http = new HttpClient();
        var html = await http.GetStringAsync(running.Urls.Single());
        var key = running.Services.GetRequiredService<ITaskFeed>().Only();
        Assert.Matches("<aside [^>]*class=\"side ", html);
        Assert.Contains($"href=\"r/{key}\"", html);
        return html;
    }
}
