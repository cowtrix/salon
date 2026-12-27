using System.Diagnostics;
using Salon.SourceControl;

namespace Salon.Core.Tests.SourceControl;

/// <summary>
/// The contract suite run against the git implementation, on real throwaway repositories: starts git, so the process tier.
/// The two promises the suite leaves to a binding that can hold them (a link in a file tree) are held here.
/// </summary>
[Trait("Tier", "process")]
public sealed class GitSourceControlTests : SourceControlContractTests
{
    protected override ISourceControlFixture CreateFixture() => new GitSourceControlFixture();

    // Beside git alone: the simulation has no run to fail. An answer of "no" may be kept, so a failure must not be one.
    [Fact]
    public void A_run_of_git_that_fails_is_not_answered_as_no()
    {
        using var fixture = new GitSourceControlFixture();
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["a.txt"] = "alpha\n" }, Author);
        var head = fixture.SourceControl.Open(folder, Author).Head();
        var broken = new GitSourceControl(arguments =>
            arguments.Contains("merge-base") || arguments.Contains("ls-tree") ? new GitResult(128, "", "") : null).Open(folder, Author);

        Assert.Throws<SourceControlException>(() => broken.IsAncestor(head, head));
        Assert.Throws<SourceControlException>(() => broken.ReadFileAt(head, "a.txt"));
        Assert.Throws<SourceControlException>(() => broken.FileExistsAt(head, "a.txt"));
    }

    /// <summary>A superproject with a library at <c>Modules/X</c>, which has a submodule of its own at <c>Inner</c>.</summary>
    private static (string Folder, string Commit) WithSubmodules(GitSourceControlFixture fixture)
    {
        var inner = fixture.MakeRepository(new Dictionary<string, string> { ["inner.txt"] = "deep\n" }, Author);
        var library = fixture.MakeRepository(new Dictionary<string, string> { ["lib.txt"] = "one\n" }, Author);
        fixture.AddSubmodule(library, inner, "Inner");
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["a.txt"] = "alpha\n" }, Author);
        return (folder, fixture.AddSubmodule(folder, library, "Modules/X"));
    }

    private static List<(string File, string Content)> FilesUnder(params string[] folders) =>
        [.. folders.SelectMany(folder => Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            .Order(StringComparer.Ordinal)
            .Select(file => (file, Convert.ToBase64String(File.ReadAllBytes(file))))];

    [Fact]
    public void Submodules_are_filled_at_the_recorded_commits_and_git_sees_nothing_of_them()
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, added) = WithSubmodules(fixture);
        // A pointer that .gitmodules does not name is no submodule.
        var commit = fixture.CommitPointer(folder, "stray", added);
        var module = Path.Combine(folder, "Modules", "X");
        fixture.CommitFile(Path.Combine(module, "Inner"), "inner.txt", "newer\n");
        fixture.CommitFile(module, "lib.txt", "two\n");
        var repository = fixture.SourceControl.Open(folder, Author);
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);
        var filled = Path.Combine(copy.Folder, "Modules", "X");
        string[] theirs = [Path.Combine(folder, "Modules"), Path.Combine(folder, ".git", "modules")];
        var files = FilesUnder(theirs);

        Assert.Equal([new("Modules/X", true), new("Modules/X/Inner", true)], repository.FillSubmodules(copy.Folder, commit));
        Assert.Equal("one\n", File.ReadAllText(Path.Combine(filled, "lib.txt")));
        Assert.Equal("deep\n", File.ReadAllText(Path.Combine(filled, "Inner", "inner.txt")));
        Assert.Empty(repository.ChangedPaths(copy));
        Assert.Null(repository.CommitAll(copy, new(CommitKind.Merge, "filled")));

        File.WriteAllText(Path.Combine(filled, "lib.txt"), "changed\n");
        File.WriteAllText(Path.Combine(filled, "more.txt"), "more\n");
        File.WriteAllText(Path.Combine(filled, "Inner", "more.txt"), "more\n");

        Assert.Empty(repository.ChangedPaths(copy));
        Assert.Null(repository.CommitAll(copy, new(CommitKind.Merge, "written")));

        repository.RemoveWorkingCopy(copy.Folder);

        Assert.False(Directory.Exists(copy.Folder));
        Assert.Equal(files, FilesUnder(theirs));
    }

    [Fact]
    public void A_submodule_the_main_checkout_has_not_initialised_is_left_empty_at_any_depth()
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, commit) = WithSubmodules(fixture);
        var repository = fixture.SourceControl.Open(folder, Author);

        fixture.Deinitialise(Path.Combine(folder, "Modules", "X"), "Inner");
        var first = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);

        Assert.Equal([new("Modules/X", true), new("Modules/X/Inner", false)], repository.FillSubmodules(first.Folder, commit));
        Assert.Empty(Directory.EnumerateFileSystemEntries(Path.Combine(first.Folder, "Modules", "X", "Inner")));

        fixture.Deinitialise(folder, "Modules/X");
        var second = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);

        Assert.Equal([new("Modules/X", false)], repository.FillSubmodules(second.Folder, commit));
        Assert.Empty(Directory.EnumerateFileSystemEntries(Path.Combine(second.Folder, "Modules", "X")));
    }

    [Fact]
    public void A_recorded_commit_the_submodule_lacks_is_refused_with_how_to_fetch_it()
    {
        const string Missing = "0123456789012345678901234567890123456789";
        using var fixture = new GitSourceControlFixture();
        var (folder, _) = WithSubmodules(fixture);
        var library = fixture.CommitPointer(Path.Combine(folder, "Modules", "X"), "Inner", Missing);
        var commit = fixture.CommitPointer(folder, "Modules/X", library);
        var repository = fixture.SourceControl.Open(folder, Author);
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);

        var thrown = Assert.Throws<SourceControlException>(() => repository.FillSubmodules(copy.Folder, commit));

        Assert.Contains("'Modules/X/Inner'", thrown.Message);
        Assert.Contains(Missing, thrown.Message);
        Assert.Contains("git -C Modules/X/Inner fetch", thrown.Message);
    }

    // Beside git alone: the simulation starts none.
    [Fact]
    public void Filling_a_folder_without_gitmodules_starts_no_git()
    {
        using var fixture = new GitSourceControlFixture();
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["a.txt"] = "alpha\n" }, Author);
        var repository = fixture.SourceControl.Open(folder, Author);
        var head = repository.Head();
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), head);
        var runs = 0;
        var watched = new GitSourceControl(_ =>
        {
            runs++;
            return null;
        }).Open(folder, Author);
        var opened = runs;

        Assert.Empty(watched.FillSubmodules(copy.Folder, head));
        Assert.Equal(opened, runs);
    }

    [Fact]
    public void ReadFileAt_gives_null_for_a_link_in_the_file_tree()
    {
        using var fixture = new GitSourceControlFixture();
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["a.txt"] = "alpha\n" }, Author);
        var repository = fixture.SourceControl.Open(folder, Author);
        var withLink = fixture.CommitLink(folder, repository.Head(), "link", "a.txt");

        Assert.True(repository.FileExistsAt(withLink, "link"));
        Assert.Null(repository.ReadFileAt(withLink, "link"));
        Assert.Null(repository.ReadFileWithin(withLink, "link", 100));
        Assert.Equal("alpha\n", repository.ReadFileAt(withLink, "a.txt"));
    }

    // Beside git alone: a file tree of the simulation holds text, and what reads the blob is git's own.
    [Fact]
    public void ReadFileWithin_gives_the_bytes_as_committed_and_reads_no_file_over_the_limit()
    {
        using var fixture = new GitSourceControlFixture();
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["a.txt"] = "alpha\n" }, Author);
        var repository = fixture.SourceControl.Open(folder, Author);
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), repository.Head());
        byte[] bytes = [0xEF, 0xBB, 0xBF, (byte)'a', 0xE2, 0x82, 0xFF, 0x00, (byte)'\n'];
        File.WriteAllBytes(Path.Combine(copy.Folder, "bytes.bin"), bytes);
        var commit = repository.CommitFile(copy, "bytes.bin", new(CommitKind.Merge, "bytes"));
        var reads = 0;
        var watched = new GitSourceControl(arguments =>
        {
            reads += arguments.Contains("cat-file") && arguments.Contains("blob") ? 1 : 0;
            return null;
        }).Open(folder, Author);

        Assert.Null(watched.ReadFileWithin(commit, "bytes.bin", bytes.Length - 1)!.Content);
        Assert.Equal(0, reads);
        Assert.Equal(bytes, watched.ReadFileWithin(commit, "bytes.bin", bytes.Length)!.Content);
        Assert.Equal(1, reads);
    }

    [Fact]
    public void ListFilesAt_lists_a_link_so_that_reading_it_can_be_refused()
    {
        using var fixture = new GitSourceControlFixture();
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["dir/a.txt"] = "alpha\n" }, Author);
        var repository = fixture.SourceControl.Open(folder, Author);
        var withLink = fixture.CommitLink(folder, repository.Head(), "dir/link", "a.txt");

        Assert.Equal(["dir/a.txt", "dir/link"], repository.ListFilesAt(withLink, "dir"));
    }

    [Fact]
    public void RemoveWorkingCopy_does_not_follow_a_link_left_in_the_copy()
    {
        using var fixture = new GitSourceControlFixture();
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["a.txt"] = "alpha\n" }, Author);
        var repository = fixture.SourceControl.Open(folder, Author);
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), repository.Head());
        var outside = fixture.NewFolder("outside");
        Directory.CreateDirectory(outside);
        File.WriteAllText(Path.Combine(outside, "precious.txt"), "keep\n");
        if (!TryLinkDirectory(Path.Combine(copy.Folder, "link"), outside))
        {
            // A link cannot be made on this machine: nothing to hold.
            repository.RemoveWorkingCopy(copy.Folder);
            return;
        }

        repository.RemoveWorkingCopy(copy.Folder);

        Assert.False(Directory.Exists(copy.Folder));
        Assert.Equal("keep\n", File.ReadAllText(Path.Combine(outside, "precious.txt")));
    }

    [Fact]
    public void CommitStaged_reports_what_a_hook_that_refuses_said()
    {
        using var fixture = new GitSourceControlFixture();
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["a.txt"] = "alpha\n" }, Author);
        fixture.ConfigurePerson(folder, new Signature("Pat Person", "pat@example.test"));
        var hooks = fixture.NewFolder("hooks");
        Directory.CreateDirectory(hooks);
        var hook = Path.Combine(hooks, "pre-commit");
        File.WriteAllText(hook, "#!/bin/sh\necho the hook says no\nexit 1\n");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(hook, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        fixture.Configure(folder, "core.hooksPath", hooks.Replace('\\', '/'));
        var repository = fixture.SourceControl.Open(folder, Author);
        var head = repository.Head();
        File.WriteAllText(Path.Combine(folder, "a.txt"), "changed\n");
        fixture.Stage(folder, "a.txt");

        var refused = Assert.Throws<SourceControlException>(() => repository.CommitStaged(new CommitMessage(CommitKind.Docs, "Say how")));

        Assert.Contains("the hook says no", refused.Message);
        Assert.Equal(head, repository.Head());
    }

    [Fact]
    public void FastForward_makes_no_commit_where_the_settings_ask_every_merge_to_make_one()
    {
        using var fixture = new GitSourceControlFixture();
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["a.txt"] = "alpha\n" }, Author);
        fixture.Configure(folder, "merge.ff", "false");
        fixture.Configure(folder, "branch.main.mergeoptions", "--no-ff");
        var repository = fixture.SourceControl.Open(folder, Author);
        var next = fixture.CommitByHand(folder, repository.Head(), "Next", Author);

        Assert.Null(repository.FastForward(next));

        Assert.Equal(next, repository.Head());
    }

    private static bool TryLinkDirectory(string link, string target)
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                // A junction needs no privilege.
                var info = new ProcessStartInfo("cmd.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                info.ArgumentList.Add("/c");
                info.ArgumentList.Add($"mklink /J \"{link}\" \"{target}\"");
                using var process = Process.Start(info)!;
                process.StandardOutput.ReadToEnd();
                process.StandardError.ReadToEnd();
                process.WaitForExit();
                return process.ExitCode == 0;
            }

            Directory.CreateSymbolicLink(link, target);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            return false;
        }
    }
}
