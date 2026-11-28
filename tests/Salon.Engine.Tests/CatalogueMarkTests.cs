using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Xunit.Abstractions;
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

[Trait("Tier", "process")]
public class CatalogueMarkTests : IDisposable
{
    private readonly List<string> _folders = [];
    private readonly ITestOutputHelper _output;

    public CatalogueMarkTests(ITestOutputHelper output) => _output = output;

    public void Dispose() => _folders.ForEach(CatalogueFixtures.Delete);

    private static Catalogue Over(string root, string prefix = "SAL") => new(root, prefix);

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
    [InlineData("stash-u")]
    [InlineData("stash-a")]
    [InlineData("clean")]
    public void A_catalogue_that_has_gone_back_does_not_give_a_number_again(string how)
    {
        using var repo = new TestRepo();
        var catalogue = Over(repo.Root);
        catalogue.Mint("TK");
        if (how != "clean")
        {
            repo.Git("add", "docs/salon/catalogue.json");
            repo.Git("commit", "--quiet", "--message", "catalogue");
        }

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
                repo.Git("clean", "-fdx");
                repo.Git("checkout", "--", ".");
                break;
            case "stash-u":
                repo.Git("stash", "push", "-u");
                break;
            case "stash-a":
                repo.Git("stash", "push", "-a");
                break;
            default:
                repo.Git("clean", "-fdx");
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
    public async Task A_task_started_after_the_counters_and_task_folders_are_gone_does_not_take_an_address_again(bool stash)
    {
        using var repo = new TestRepo();
        var direct = Templates.Load("direct");
        async Task<string> Start(string id)
        {
            var result = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(direct, new TaskOptions { TaskId = id });
            return Assert.IsType<TaskStarted>(repo.Events(result.TaskId)[0]).Address!;
        }

        Assert.Equal("TST-TK-1", await Start("a"));
        repo.Git("add", "docs/salon/catalogue.json");
        repo.Git("commit", "--quiet", "--message", "catalogue");
        Assert.Equal("TST-TK-2", await Start("b"));
        Assert.Equal("TST-TK-3", await Start("c"));

        if (stash)
        {
            repo.Git("stash", "push", "-u");
        }
        else
        {
            repo.Git("clean", "-fdx");
            repo.Git("checkout", "--", ".");
        }

        Assert.Equal(2L, CatalogueFixtures.NextIn(FileOf(repo))["TK"]);
        Assert.False(Directory.Exists(Path.Combine(repo.TasksDirectory, "c")));
        Assert.Equal("TST-TK-4", await Start("d"));
    }

    [Fact]
    public void The_mark_and_the_lock_are_in_the_git_directory_and_only_the_catalogue_shows_as_changed()
    {
        using var repo = new TestRepo();
        for (var i = 0; i < 3; i++)
        {
            Over(repo.Root, "SAL").Mint("TK");
        }

        Assert.Equal(["?? docs/salon/catalogue.json"], repo.Status());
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
        Over(repo.Root).Mint("TK");
        var mark = File.ReadAllBytes(MarkOf(repo));

        repo.Git("clean", "-fdx");

        Assert.False(File.Exists(FileOf(repo)));
        Assert.Equal(mark, File.ReadAllBytes(MarkOf(repo)));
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
        Assert.Equal(2, await minting.WaitAsync(TimeSpan.FromSeconds(8)));
    }

    [Fact]
    public void Mints_do_not_use_a_lock_in_the_temporary_folder_for_a_repository()
    {
        using var repo = new TestRepo();
        var locks = Path.Combine(Path.GetTempPath(), "salon", "locks");
        var before = Directory.Exists(locks) ? Directory.GetFileSystemEntries(locks).Length : 0;
        var catalogues = CatalogueFixtures.FallbackFolder(repo.Root);

        Over(repo.Root).Mint("TK");

        Assert.False(Directory.Exists(catalogues));
        Assert.Equal(before, Directory.Exists(locks) ? Directory.GetFileSystemEntries(locks).Length : 0);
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

        var more = new System.Collections.Concurrent.ConcurrentBag<long>();
        await Task.WhenAll(Enumerable.Range(0, 6).Select(w => Task.Factory.StartNew(() =>
        {
            for (var i = 0; i < 6; i++)
            {
                more.Add((w % 2 == 0 ? Over(repo.Root) : Over(tree)).Mint("TK").Number);
            }
        }, TaskCreationOptions.LongRunning)));

        Assert.Equal(Enumerable.Range(7, 36).Select(n => (long)n), more.Order());
    }

    [Fact]
    public void Each_mint_costs_one_git_call_and_this_is_measured()
    {
        using var repo = new TestRepo();
        var catalogue = Over(repo.Root);
        catalogue.Mint("TK");

        var watch = Stopwatch.StartNew();
        for (var i = 0; i < 20; i++)
        {
            catalogue.Mint("TK");
        }

        var each = watch.Elapsed / 20;
        _output.WriteLine($"mean mint: {each.TotalMilliseconds:0} ms");
        Assert.True(each < TimeSpan.FromSeconds(2));
    }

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
        using var repo = new TestRepo();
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
        using var repo = new TestRepo();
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

        using var repo = new TestRepo();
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
        using var repo = new TestRepo();
        Over(repo.Root).Mint("TK");
        File.WriteAllText(MarkOf(repo), """{ "prefix": "SAL", "next": { "TK": 2, "ST": 6 } }""");

        Assert.Equal(6, Over(repo.Root).Mint("ST").Number);

        Assert.Equal(new Dictionary<string, long> { ["TK"] = 2, ["ST"] = 7 }, CatalogueFixtures.NextIn(FileOf(repo)));
    }

    [Fact]
    public void A_mark_of_another_prefix_is_replaced_when_the_prefix_is_changed_with_the_file_gone()
    {
        using var repo = new TestRepo();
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
        using var repo = new TestRepo();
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
        using var repo = new TestRepo();
        Over(repo.Root, "OTH").Mint("TK");

        var e = Assert.Throws<CatalogueException>(() => Over(repo.Root, "SAL").Mint("TK"));

        Assert.Contains("\"prefix\": \"OTH\"", e.Message);
        Assert.Contains("docs/salon/salon.json", e.Message);
        Assert.Contains("SAL", e.Message);
    }

    [Fact]
    public void A_fresh_clone_goes_on_from_the_committed_numbers()
    {
        using var repo = new TestRepo();
        for (var i = 0; i < 3; i++)
        {
            Over(repo.Root, "TST").Mint("TK");
        }

        repo.Git("add", "docs/salon/catalogue.json");
        repo.Git("commit", "--quiet", "--message", "catalogue");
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
        repo.Git("add", "docs/salon/catalogue.json");
        repo.Git("commit", "--quiet", "--message", "catalogue");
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
