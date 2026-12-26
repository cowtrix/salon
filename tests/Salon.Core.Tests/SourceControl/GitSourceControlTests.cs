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
