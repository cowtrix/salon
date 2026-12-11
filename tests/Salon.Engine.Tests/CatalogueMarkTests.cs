using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

internal static class CatalogueFixtures
{
    public static string Scratch(string stem) => Path.Combine(Path.GetTempPath(), "salon-tests", stem + "-" + Guid.NewGuid().ToString("N")[..12]);

    public static string GitDirectory(string root) => Path.Combine(root, ".git");

    public static string MarkOf(string root) => Path.Combine(GitDirectory(root), "salon", "catalogue-mark.json");

    public static string LockOf(string root) => Path.Combine(GitDirectory(root), "salon", "catalogue.lock");

    public static string FileOf(string root) => Path.Combine(root, "docs", "salon", "catalogue.json");

    public static Dictionary<string, long> NextIn(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        return document.RootElement.GetProperty("next").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetInt64());
    }

    /// <summary>Where a folder that is no repository keeps its mark and lock.</summary>
    public static string FallbackFolder(string root)
    {
        var name = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar).ToUpperInvariant())))[..16];
        return Path.Combine(Path.GetTempPath(), "salon", "catalogues", name);
    }

    public static void Delete(string folder)
    {
        try
        {
            if (!Directory.Exists(folder))
            {
                return;
            }

            foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(folder, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}

// Goes back through git's checkout, reset and clean, clones and links worktrees, and asks git of a plain folder.
[Trait("Tier", "process")]
public partial class CatalogueMarkTests : IDisposable
{
    private readonly List<string> _folders = [];

    public void Dispose() => _folders.ForEach(CatalogueFixtures.Delete);

    private static Catalogue Over(string root, string prefix = "SAL") => new(root, prefix);

    private sealed class OpenedOnce : Salon.SourceControl.ISourceControl
    {
        private readonly Salon.SourceControl.GitSourceControl _git = new();
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, Salon.SourceControl.IRepository> _opened = new();

        public Salon.SourceControl.IRepository Open(string folder, Salon.SourceControl.Signature author) =>
            _opened.GetOrAdd(folder, f => _git.Open(f, author));
    }

    private string Folder(string stem)
    {
        var path = CatalogueFixtures.Scratch(stem);
        _folders.Add(path);
        return path;
    }

    private static string FileOf(TestRepo repo) => CatalogueFixtures.FileOf(repo.Root);

    private static string MarkOf(TestRepo repo) => CatalogueFixtures.MarkOf(repo.Root);

    [Theory]
    [InlineData("delete")]
    [InlineData("older")]
    [InlineData("checkout")]
    [InlineData("reset")]
    public void A_catalogue_that_has_gone_back_does_not_give_a_number_again(string how)
    {
        using var repo = new TestRepo();
        var catalogue = Over(repo.Root);
        catalogue.Mint("TK");
        catalogue.Mint("TK");
        catalogue.Mint("TK");
        Assert.Equal(4, CatalogueFixtures.NextIn(FileOf(repo))["TK"]);

        switch (how)
        {
            case "delete":
                File.Delete(FileOf(repo));
                break;
            case "older":
                File.WriteAllText(FileOf(repo), """{ "prefix": "SAL", "next": { "TK": 2 } }""");
                break;
            case "checkout":
                repo.Git("checkout", "HEAD~2", "--", "docs/salon/catalogue.json");
                break;
            default:
                repo.Git("reset", "--quiet", "--hard", "HEAD~2");
                break;
        }

        Assert.NotEqual(4L, File.Exists(FileOf(repo)) ? CatalogueFixtures.NextIn(FileOf(repo)).GetValueOrDefault("TK") : 0L);

        Assert.Equal(4, catalogue.Mint("TK", inUse: 0).Number);
        Assert.Equal(5, Over(repo.Root).Mint("TK", inUse: 0).Number);
        Assert.Equal(6, CatalogueFixtures.NextIn(FileOf(repo))["TK"]);
        Assert.Equal(6, CatalogueFixtures.NextIn(MarkOf(repo))["TK"]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_task_started_after_the_counters_and_task_folders_are_gone_does_not_take_an_address_again(bool reset)
    {
        using var repo = new TestRepo();
        var direct = Templates.Load("direct");
        async Task<string> Start(string id)
        {
            var result = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(direct, new TaskOptions { TaskId = id });
            return Assert.IsType<TaskStarted>(repo.Events(result.TaskId)[0]).Address!;
        }

        Assert.Equal("TST-TK-1", await Start("a"));
        var afterFirst = repo.Git("rev-parse", "HEAD").Trim();
        Assert.Equal("TST-TK-2", await Start("b"));
        Assert.Equal("TST-TK-3", await Start("c"));

        if (reset)
        {
            repo.Git("reset", "--quiet", "--hard", afterFirst);
        }
        else
        {
            repo.Git("checkout", afterFirst, "--", "docs/salon/catalogue.json");
        }

        repo.Git("clean", "-fdx");

        Assert.Equal(2L, CatalogueFixtures.NextIn(FileOf(repo))["TK"]);
        Assert.False(Directory.Exists(Path.Combine(repo.TasksDirectory, "c")));
        Assert.Equal("TST-TK-4", await Start("d"));
    }

    [Fact]
    public void The_mark_and_the_lock_are_in_the_git_directory_and_nothing_shows_as_changed()
    {
        using var repo = new TestRepo();
        for (var i = 0; i < 3; i++)
        {
            Over(repo.Root, "SAL").Mint("TK");
        }

        Assert.Empty(repo.Status());
        Assert.True(File.Exists(MarkOf(repo)));
        Assert.True(File.Exists(CatalogueFixtures.LockOf(repo.Root)));
        Assert.Equal(["catalogue-mark.json", "catalogue.lock"], Directory.EnumerateFiles(Path.GetDirectoryName(MarkOf(repo))!).Select(Path.GetFileName).Order());
        Assert.DoesNotContain(Directory.EnumerateFiles(repo.Root, "*", SearchOption.AllDirectories)
            .Where(f => !f.StartsWith(CatalogueFixtures.GitDirectory(repo.Root), StringComparison.OrdinalIgnoreCase)),
            f => f.Contains("mark", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".lock", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(new[] { "docs", "README.md", "src", ".git" }.Order(), Directory.EnumerateFileSystemEntries(repo.Root).Select(Path.GetFileName).Order());
    }

    [Fact]
    public void A_clean_removes_the_catalogue_but_not_the_mark()
    {
        using var repo = new TestRepo();
        // With no branch checked out the file is not committed, so a clean takes it.
        repo.Git("checkout", "--quiet", "--detach");
        Over(repo.Root).Mint("TK");
        var mark = File.ReadAllBytes(MarkOf(repo));

        repo.Git("clean", "-fdx");

        Assert.False(File.Exists(FileOf(repo)));
        Assert.Equal(mark, File.ReadAllBytes(MarkOf(repo)));
    }

    [Fact]
    public void Git_commits_the_catalogue_alone_over_staged_and_changed_files_new_or_left_from_before()
    {
        using var repo = new TestRepo();
        var branch = repo.Git("rev-parse", "--abbrev-ref", "HEAD").Trim();
        File.WriteAllText(Path.Combine(repo.Root, "README.md"), "staged");
        repo.Git("add", "README.md");
        File.WriteAllText(Path.Combine(repo.Root, "other.txt"), "new");

        // New and untracked.
        Over(repo.Root).Mint("TK");
        Assert.Equal("docs/salon/catalogue.json", repo.Git("show", "--name-only", "--format=", "HEAD").Trim());
        Assert.Equal(["?? other.txt", "M  README.md"], repo.Status().OrderBy(l => l[0] == 'M'));

        // Already changed by an address that was not committed.
        repo.Git("checkout", "--quiet", "--detach");
        var detached = repo.Git("rev-parse", "HEAD");
        Over(repo.Root).Mint("TK");
        Assert.Equal(detached, repo.Git("rev-parse", "HEAD"));
        Assert.Contains(repo.Status(), l => l.EndsWith("docs/salon/catalogue.json", StringComparison.Ordinal));

        repo.Git("checkout", "--quiet", branch);
        Over(repo.Root).Mint("TK");
        Assert.Equal("docs/salon/catalogue.json", repo.Git("show", "--name-only", "--format=", "HEAD").Trim());
        Assert.Equal(2, repo.Status().Count());
        Assert.Contains("\"TK\": 4", repo.Show("HEAD", "docs/salon/catalogue.json"));
    }

    [Fact]
    public void Git_commits_nothing_during_a_merge_and_reports_an_ignore_rule_over_the_new_file()
    {
        using var repo = new TestRepo();
        var head = repo.Git("rev-parse", "HEAD").Trim();
        File.WriteAllText(Path.Combine(repo.Root, ".git", "MERGE_HEAD"), head + "\n");

        var during = Over(repo.Root);
        during.Mint("TK");

        Assert.Null(during.LeftUncommitted);
        Assert.Equal(head, repo.Git("rev-parse", "HEAD").Trim());
        Assert.Equal(["?? docs/salon/catalogue.json"], repo.Status());

        File.Delete(Path.Combine(repo.Root, ".git", "MERGE_HEAD"));
        File.WriteAllText(Path.Combine(repo.Root, ".git", "info", "exclude"), "catalogue.json\n");
        var ignored = Over(repo.Root);

        Assert.Equal(2, ignored.Mint("TK").Number);
        Assert.Contains("was not committed", ignored.LeftUncommitted);
        Assert.Equal(head, repo.Git("rev-parse", "HEAD").Trim());
    }

    [Fact]
    public async Task The_lock_taken_is_the_one_in_the_git_directory()
    {
        using var repo = new TestRepo();
        Over(repo.Root).Mint("TK");

        var held = new FileStream(CatalogueFixtures.LockOf(repo.Root), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        var minting = Task.Run(() => Over(repo.Root).Mint("TK").Number);
        Assert.NotSame(minting, await Task.WhenAny(minting, Task.Delay(600)));

        held.Dispose();
        Assert.Equal(2, await minting.WaitAsync(TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public async Task A_linked_worktree_and_the_main_checkout_share_the_mark_and_the_lock()
    {
        using var repo = new TestRepo();
        var tree = Folder("linked");
        repo.Git("worktree", "add", "--quiet", tree, "-b", "linked");
        var main = Over(repo.Root);
        var linked = Over(tree);

        var given = new List<long>();
        for (var i = 0; i < 6; i++)
        {
            given.Add((i % 2 == 0 ? main : linked).Mint("TK").Number);
        }

        Assert.Equal([1, 2, 3, 4, 5, 6], given);
        Assert.Equal(6, CatalogueFixtures.NextIn(FileOf(repo))["TK"]);
        Assert.Equal(7, CatalogueFixtures.NextIn(CatalogueFixtures.FileOf(tree))["TK"]);
        Assert.Equal(7, CatalogueFixtures.NextIn(MarkOf(repo))["TK"]);

        // Mints queued behind one another must not outlast the lock's wait on a loaded machine, so as few
        // processes as can be are started under it: nothing is committed, and each folder is opened once.
        repo.Git("checkout", "--quiet", "--detach");
        var opened = new OpenedOnce();
        var more = new System.Collections.Concurrent.ConcurrentBag<long>();
        await Task.WhenAll(Enumerable.Range(0, 6).Select(w => Task.Factory.StartNew(() =>
        {
            for (var i = 0; i < 6; i++)
            {
                more.Add(new Catalogue(w % 2 == 0 ? repo.Root : tree, "SAL", opened).Mint("TK").Number);
            }
        }, TaskCreationOptions.LongRunning)));

        Assert.Equal(Enumerable.Range(7, 36).Select(n => (long)n), more.Order());
    }
}

/// <summary>What the mark holds back and what it does not, which needs no git: on the simulation.</summary>
public sealed class CatalogueMarkReadingTests : IDisposable
{
    private SimulatedTestRepo _repo = null!;

    public void Dispose() => _repo?.Dispose();

    private SimulatedTestRepo Repo() => _repo = new SimulatedTestRepo();

    private Catalogue Over(string root, string prefix = "SAL") => new(root, prefix, _repo.Source);

    private static string FileOf(SimulatedTestRepo repo) => CatalogueFixtures.FileOf(repo.Root);

    private static string MarkOf(SimulatedTestRepo repo) =>
        Path.Combine(repo.Source.Open(repo.Root, new("test", "test@localhost")).SharedFolder, "catalogue-mark.json");

    public static TheoryData<string> BadMarks() =>
    [
        "not json",
        "",
        "   ",
        "null",
        "[]",
        """{ "prefix": "SAL" }""",
        """{ "prefix": "SAL", "next": null }""",
        """{ "prefix": "SAL", "next": { "tk": 9 } }""",
        """{ "prefix": "SAL", "next": { "TK": 0 } }""",
        """{ "prefix": "SAL", "next": { "TK": "9" } }""",
        """{ "prefix": "SAL", "next": { "TK": 99999999999999999999 } }""",
        """{ "prefix": "SAL", "next": { "TK": 9 }""",
        """{ "prefix": "OTH", "next": { "TK": 9 } }""",
        """{ "prefix": "sal", "next": { "TK": 9 } }""",
        """{ "next": { "TK": 9 } }""",
        """{ "prefix": "SAL", "next": { "TK": 9, "T": 1 } }""",
    ];

    [Theory]
    [MemberData(nameof(BadMarks))]
    public void A_mark_that_is_corrupt_or_of_another_prefix_holds_nothing_back_and_is_mended(string content)
    {
        var repo = Repo();
        Over(repo.Root).Mint("TK");
        Over(repo.Root).Mint("TK");
        File.WriteAllText(MarkOf(repo), content);

        Assert.Equal(3, Over(repo.Root).Mint("TK").Number);

        Assert.Equal(4, CatalogueFixtures.NextIn(FileOf(repo))["TK"]);
        Assert.Equal(4, CatalogueFixtures.NextIn(MarkOf(repo))["TK"]);
    }

    [Fact]
    public void A_missing_mark_holds_nothing_back()
    {
        var repo = Repo();
        Over(repo.Root).Mint("TK");
        File.Delete(MarkOf(repo));

        Assert.Equal(2, Over(repo.Root).Mint("TK").Number);
        Assert.True(File.Exists(MarkOf(repo)));
    }

    [Fact]
    public void A_mark_that_cannot_be_read_does_not_stop_minting()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var repo = Repo();
        Over(repo.Root).Mint("TK");
        var mark = new FileInfo(MarkOf(repo));
        var user = System.Security.Principal.WindowsIdentity.GetCurrent().User!;
        var security = mark.GetAccessControl();
        security.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.ReadData, AccessControlType.Deny));
        mark.SetAccessControl(security);
        try
        {
            Assert.Throws<UnauthorizedAccessException>(() => File.ReadAllText(mark.FullName));

            Assert.Equal(2, Over(repo.Root).Mint("TK").Number);
        }
        finally
        {
            security = mark.GetAccessControl();
            security.RemoveAccessRule(new FileSystemAccessRule(user, FileSystemRights.ReadData, AccessControlType.Deny));
            mark.SetAccessControl(security);
        }
    }

    [Fact]
    public void A_mark_of_another_kind_is_carried_into_the_file()
    {
        var repo = Repo();
        Over(repo.Root).Mint("TK");
        File.WriteAllText(MarkOf(repo), """{ "prefix": "SAL", "next": { "TK": 2, "ST": 6 } }""");

        Assert.Equal(6, Over(repo.Root).Mint("ST").Number);

        Assert.Equal(new Dictionary<string, long> { ["TK"] = 2, ["ST"] = 7 }, CatalogueFixtures.NextIn(FileOf(repo)));
    }

    [Fact]
    public void A_mark_of_another_prefix_is_replaced_when_the_prefix_is_changed_with_the_file_gone()
    {
        var repo = Repo();
        Over(repo.Root, "SAL").Mint("TK");
        Over(repo.Root, "SAL").Mint("TK");
        File.Delete(FileOf(repo));

        Assert.Equal(1, Over(repo.Root, "NEW").Mint("TK").Number);
        Assert.Equal("NEW", JsonDocument.Parse(File.ReadAllText(MarkOf(repo))).RootElement.GetProperty("prefix").GetString());
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("""{ "prefix": "SAL", "next": { "TK": 0 } }""")]
    [InlineData("""{ "prefix": "OTH", "next": { "TK": 3 } }""")]
    public void A_file_that_cannot_be_read_is_still_refused_when_the_mark_is_fine(string content)
    {
        var repo = Repo();
        Over(repo.Root).Mint("TK");
        File.WriteAllText(FileOf(repo), content);
        var mark = File.ReadAllBytes(MarkOf(repo));

        Assert.Throws<CatalogueException>(() => Over(repo.Root).Mint("TK"));

        Assert.Equal(content, File.ReadAllText(FileOf(repo)));
        Assert.Equal(mark, File.ReadAllBytes(MarkOf(repo)));
    }

    [Fact]
    public void The_refusal_for_another_prefix_says_what_to_put_in_salon_json()
    {
        var repo = Repo();
        Over(repo.Root, "OTH").Mint("TK");

        var e = Assert.Throws<CatalogueException>(() => Over(repo.Root, "SAL").Mint("TK"));

        Assert.Contains("\"prefix\": \"OTH\"", e.Message);
        Assert.Contains("docs/salon/salon.json", e.Message);
        Assert.Contains("SAL", e.Message);
    }
}

// Clones, and a plain folder that git is asked about.
[Trait("Tier", "process")]
public partial class CatalogueMarkTests
{
    [Fact]
    public void A_fresh_clone_goes_on_from_the_committed_numbers()
    {
        using var repo = new TestRepo();
        for (var i = 0; i < 3; i++)
        {
            Over(repo.Root, "TST").Mint("TK");
        }

        var clone = Folder("clone");
        repo.Git("clone", "--quiet", repo.Root, clone);

        Assert.False(File.Exists(CatalogueFixtures.MarkOf(clone)));
        Assert.Equal(4, Over(clone, "TST").Mint("TK").Number);
    }

    [Fact]
    public void Two_clones_that_mint_alone_give_the_same_number()
    {
        using var repo = new TestRepo();
        Over(repo.Root, "TST").Mint("TK");
        var one = Folder("clone-one");
        var two = Folder("clone-two");
        repo.Git("clone", "--quiet", repo.Root, one);
        repo.Git("clone", "--quiet", repo.Root, two);

        var first = Over(one, "TST").Mint("TK");
        var second = Over(two, "TST").Mint("TK");

        Assert.Equal(2, first.Number);
        Assert.Equal(first, second);
    }

    [Fact]
    public void A_folder_that_is_no_repository_still_mints_and_gets_nothing_but_the_catalogue()
    {
        var root = Folder("plain");
        Directory.CreateDirectory(root);
        var inside = new ProcessStartInfo("git", "rev-parse --git-dir") { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true };
        using (var probe = Process.Start(inside)!)
        {
            probe.WaitForExit();
            Assert.NotEqual(0, probe.ExitCode);
        }

        try
        {
            for (var i = 1; i <= 3; i++)
            {
                Assert.Equal(i, Over(root).Mint("TK").Number);
            }

            Assert.Equal(["docs/salon/catalogue.json"], Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(root, f).Replace('\\', '/')));
            Assert.Equal(["catalogue-mark.json", "catalogue.lock"], Directory.EnumerateFiles(CatalogueFixtures.FallbackFolder(root)).Select(Path.GetFileName).Order());
            File.Delete(CatalogueFixtures.FileOf(root));
            Assert.Equal(4, Over(root).Mint("TK").Number);
        }
        finally
        {
            CatalogueFixtures.Delete(CatalogueFixtures.FallbackFolder(root));
        }
    }
}
