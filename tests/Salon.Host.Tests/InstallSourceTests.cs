using Salon.Cli;
using Salon.Engine.Tests;
using Salon.SourceControl;

namespace Salon.Host.Tests;

public class InstallSourceArgumentTests
{
    [Theory]
    [InlineData("HEAD", null)]
    [InlineData("abc123", null, "abc123")]
    [InlineData("HEAD", "somewhere", "--from", "somewhere")]
    [InlineData("abc123", "somewhere", "abc123", "--from", "somewhere")]
    [InlineData("abc123", "somewhere", "--from", "somewhere", "abc123")]
    public void A_commit_and_a_source_may_each_be_left_out_and_come_in_either_order(string commit, string? source, params string[] arguments)
    {
        Assert.Equal((commit, source), Installer.Arguments(arguments));
    }

    [Theory]
    [InlineData("--bogus")]
    [InlineData("abc123", "def456")]
    [InlineData("--from", "a", "--from", "b")]
    [InlineData("--from")]
    public void Anything_else_is_not_an_install(params string[] arguments)
    {
        Assert.Null(Installer.Arguments(arguments));
    }
}

[Trait("Tier", "process")]
public sealed class InstallSourceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "salon-tests", "source-" + Guid.NewGuid().ToString("N")[..12]);

    public InstallSourceTests() => Directory.CreateDirectory(_root);

    private string Home => Path.Combine(_root, "home");

    private string SourceFile => Path.Combine(Home, "source");

    private string Folder(string name)
    {
        var folder = Path.Combine(_root, name);
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static void Git(string directory, params string[] arguments) => GitTemplate.Run(directory, arguments);

    private string GitRepository(string name, bool salon)
    {
        var folder = Folder(name);
        GitTemplate.Initialised.CopyTo(folder);
        var content = salon ? Path.Combine(folder, "src", "Salon.Cli") : Path.Combine(folder, "other");
        Directory.CreateDirectory(content);
        File.WriteAllText(Path.Combine(content, "file.txt"), "x");
        Git(folder, "add", "-A");
        Git(folder, "commit", "--quiet", "-m", "first");
        return folder;
    }

    private (int ExitCode, string Output) Install(string directory, params string[] more)
    {
        Directory.CreateDirectory(Home);
        return Commands.Run("dotnet", directory, [("SALON_HOME", Home)], [Path.Combine(AppContext.BaseDirectory, "salon.dll"), "install", "no-such-commit", .. more]);
    }

    private void Record(string path)
    {
        Directory.CreateDirectory(Home);
        File.WriteAllText(SourceFile, path + "\n");
    }

    private static string? ChosenFrom(string output) =>
        output.Split('\n').Select(l => l.TrimEnd('\r')).FirstOrDefault(l => l.StartsWith("from ", StringComparison.Ordinal))?[5..];

    private static void AssertChose(string expected, (int ExitCode, string Output) result)
    {
        Assert.Equal(4, result.ExitCode);
        Assert.Contains("'no-such-commit' does not name a commit", result.Output);
        var chosen = ChosenFrom(result.Output);
        Assert.True(chosen is not null, result.Output);
        Assert.Equal(Path.GetFullPath(expected), Path.GetFullPath(chosen!), ignoreCase: true);
    }

    [Fact]
    public void The_repository_the_folder_is_in_is_the_source_and_a_failed_install_records_nothing()
    {
        var repo = GitRepository("repo", salon: true);

        AssertChose(repo, Install(repo));

        Assert.False(File.Exists(SourceFile));
    }

    [Fact]
    public void A_subfolder_of_the_repository_is_the_repository()
    {
        var repo = GitRepository("repo", salon: true);

        AssertChose(repo, Install(Path.Combine(repo, "src", "Salon.Cli")));
    }

    [Fact]
    public void Elsewhere_the_recorded_repository_is_the_source()
    {
        var repo = GitRepository("repo", salon: true);
        Record(repo);

        AssertChose(repo, Install(Folder("elsewhere")));
    }

    [Fact]
    public void Elsewhere_with_nothing_recorded_is_refused_with_how_to_name_it()
    {
        var (exitCode, output) = Install(Folder("elsewhere"));

        Assert.Equal(4, exitCode);
        Assert.Contains("no install has yet recorded", output);
        Assert.Contains("--from", output);
        Assert.Null(ChosenFrom(output));
    }

    [Fact]
    public void A_recorded_repository_that_is_gone_is_refused()
    {
        var repo = GitRepository("repo", salon: true);
        Record(repo);
        ForceDelete(repo);

        var (exitCode, output) = Install(Folder("elsewhere"));

        Assert.Equal(4, exitCode);
        Assert.Contains("which is no longer salon's repository", output);
        Assert.Null(ChosenFrom(output));
    }

    [Fact]
    public void A_recorded_folder_that_is_no_longer_salon_is_refused()
    {
        Record(GitRepository("other", salon: false));

        var (exitCode, output) = Install(Folder("elsewhere"));

        Assert.Equal(4, exitCode);
        Assert.Contains("which is no longer salon's repository", output);
    }

    [Fact]
    public void A_named_repository_wins_over_the_folder_and_over_the_record()
    {
        var here = GitRepository("here", salon: true);
        var recorded = GitRepository("recorded", salon: true);
        var named = GitRepository("named", salon: true);
        Record(recorded);

        AssertChose(named, Install(here, "--from", named));
    }

    [Fact]
    public void A_named_folder_that_is_not_salon_is_refused_even_where_the_folder_is_salon()
    {
        var here = GitRepository("here", salon: true);
        var other = GitRepository("other", salon: false);

        var (exitCode, output) = Install(here, "--from", other);

        Assert.Equal(4, exitCode);
        Assert.Contains("is not salon's repository", output);
        Assert.Null(ChosenFrom(output));
    }

    [Fact]
    public void A_named_folder_that_does_not_exist_is_refused()
    {
        var (exitCode, output) = Install(Folder("elsewhere"), "--from", Path.Combine(_root, "missing"));

        Assert.Equal(4, exitCode);
        Assert.Contains("is not salon's repository", output);
    }

    [Fact]
    public void A_folder_in_another_git_repository_falls_back_to_the_record()
    {
        var recorded = GitRepository("recorded", salon: true);
        var other = GitRepository("other", salon: false);
        Record(recorded);

        AssertChose(recorded, Install(other));
    }

    [Fact]
    public void A_folder_in_a_worktree_of_the_repository_is_the_main_working_tree()
    {
        var repo = GitRepository("repo", salon: true);
        var worktree = Path.Combine(_root, "worktree");
        Git(repo, "worktree", "add", "--quiet", "-b", "side", worktree);

        AssertChose(repo, Install(worktree));
        AssertChose(repo, Install(Path.Combine(worktree, "src")));
    }

    // An install lock held by the test stops the install where a build would begin.
    private (int ExitCode, string Output) InstallHead(string directory)
    {
        Directory.CreateDirectory(Home);
        using var held = new FileStream(Path.Combine(Home, "install.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        var result = Commands.Run("dotnet", directory, [("SALON_HOME", Home)], [Path.Combine(AppContext.BaseDirectory, "salon.dll"), "install"]);
        Assert.Contains("Another install is at work", result.Output);
        return result;
    }

    private const string Note = "note: uncommitted changes are not installed";

    [Fact]
    public void In_a_worktree_the_uncommitted_changes_noted_are_the_worktrees_own()
    {
        var repo = GitRepository("repo", salon: true);
        var worktree = Path.Combine(_root, "worktree");
        Git(repo, "worktree", "add", "--quiet", "-b", "side", worktree);
        File.WriteAllText(Path.Combine(worktree, "src", "Salon.Cli", "file.txt"), "changed");

        var result = InstallHead(worktree);

        Assert.Equal(Path.GetFullPath(repo), Path.GetFullPath(ChosenFrom(result.Output)!), ignoreCase: true);
        Assert.Contains(Note, result.Output);
    }

    [Fact]
    public void In_a_clean_worktree_changes_in_the_main_working_tree_are_not_noted()
    {
        var repo = GitRepository("repo", salon: true);
        var worktree = Path.Combine(_root, "worktree");
        Git(repo, "worktree", "add", "--quiet", "-b", "side", worktree);
        File.WriteAllText(Path.Combine(repo, "src", "Salon.Cli", "file.txt"), "changed");

        var result = InstallHead(worktree);

        Assert.DoesNotContain(Note, result.Output);
    }

    [Fact]
    public void A_named_source_is_checked_for_changes_in_its_own_working_tree_not_the_folders()
    {
        var repo = GitRepository("repo", salon: true);
        var here = GitRepository("here", salon: true);
        File.WriteAllText(Path.Combine(here, "src", "Salon.Cli", "file.txt"), "changed");

        Directory.CreateDirectory(Home);
        using var held = new FileStream(Path.Combine(Home, "install.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        var result = Commands.Run("dotnet", here, [("SALON_HOME", Home)], [Path.Combine(AppContext.BaseDirectory, "salon.dll"), "install", "--from", repo]);

        Assert.Contains("Another install is at work", result.Output);
        Assert.DoesNotContain(Note, result.Output);
    }

    [Fact]
    public void A_failed_install_leaves_the_record_as_it_was()
    {
        var recorded = GitRepository("recorded", salon: true);
        var here = GitRepository("here", salon: true);
        Record(recorded);

        AssertChose(here, Install(here));

        Assert.Equal(recorded + "\n", File.ReadAllText(SourceFile));
    }

    private static string Commit(string repo)
    {
        Git(repo, "commit", "--quiet", "-m", "next");
        return GitTemplate.Run(repo, "rev-parse", "HEAD").Trim();
    }

    // Git clones a submodule from a folder only where it is told that it may.
    private static string AddSubmodule(string repo, string library, string path)
    {
        Git(repo, "-c", "protocol.file.allow=always", "submodule", "add", "--quiet", library, path);
        return Commit(repo);
    }

    private (string Sources, string Output) Export(string repo, string hash)
    {
        var output = new StringWriter();
        var sources = Installer.Export(new GitSourceControl(), repo, hash, Folder("work"), output);
        return (sources, output.ToString());
    }

    [Fact]
    public void The_sources_hold_a_submodules_files_and_one_not_initialised_is_named()
    {
        var library = GitRepository("library", salon: false);
        var repo = GitRepository("repo", salon: true);
        AddSubmodule(repo, library, "lib");
        var hash = AddSubmodule(repo, library, "absent");
        Git(repo, "submodule", "deinit", "--quiet", "--force", "absent");

        var (sources, output) = Export(repo, hash);

        Assert.True(File.Exists(Path.Combine(sources, "lib", "other", "file.txt")), output);
        var note = Assert.Single(output.Split('\n', StringSplitOptions.RemoveEmptyEntries));
        Assert.StartsWith("note: ", note);
        Assert.Contains("absent", note);
    }

    [Fact]
    public void A_submodule_commit_that_is_not_there_ends_the_export_with_the_fetch_to_run()
    {
        var repo = GitRepository("repo", salon: true);
        AddSubmodule(repo, GitRepository("library", salon: false), "lib");
        var missing = new string('1', 40);
        Git(repo, "update-index", "--cacheinfo", $"160000,{missing},lib");
        var hash = Commit(repo);

        var thrown = Assert.Throws<SourceControlException>(() => Export(repo, hash));

        Assert.Contains(missing, thrown.Message);
        Assert.Contains("git -C lib fetch", thrown.Message);
    }

    public void Dispose() => ForceDelete(_root);

    private static void ForceDelete(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return;
        }

        // Git marks its object files read-only.
        foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(folder, recursive: true);
    }
}

[Trait("Tier", "slow")]
[Collection(InstalledSalonCollection.Name)]
public class InstallSourceInstalledTests(InstalledSalon salon)
{
    [Fact]
    public void The_first_install_records_the_repository_it_was_made_from()
    {
        Assert.True(salon.First.ExitCode == 0, salon.First.Output);
        var recorded = File.ReadAllText(Path.Combine(salon.Home, "source")).Trim();

        Assert.Equal(Path.GetFullPath(salon.Repository), Path.GetFullPath(recorded), ignoreCase: true);
        Assert.Contains("from ", salon.First.Output);
    }

    [Fact]
    public void An_install_from_an_unrelated_folder_uses_the_recorded_repository()
    {
        var elsewhere = Path.Combine(Path.GetTempPath(), "salon-tests", "unrelated-" + Guid.NewGuid().ToString("N")[..12]);
        Directory.CreateDirectory(elsewhere);
        try
        {
            var (exitCode, output) = Commands.Run("dotnet", elsewhere, [("SALON_HOME", salon.Home)], Path.Combine(AppContext.BaseDirectory, "salon.dll"), "install");

            Assert.True(exitCode == 0, output);
            Assert.Contains("from ", output);
            Assert.Contains($"current {salon.Version}", output);
        }
        finally
        {
            Directory.Delete(elsewhere, recursive: true);
        }
    }

    [Fact]
    public void An_install_from_a_worktree_installs_the_worktrees_commit_not_the_main_working_trees()
    {
        var worktree = Path.Combine(Path.GetTempPath(), "salon-tests", "worktree-" + Guid.NewGuid().ToString("N")[..12]);
        salon.Git("worktree", "add", "--quiet", "--detach", worktree, salon.Hash);
        try
        {
            salon.Git("commit", "--quiet", "--allow-empty", "-m", "newer");

            var (exitCode, output) = Commands.Run("dotnet", worktree, [("SALON_HOME", salon.Home)], Path.Combine(AppContext.BaseDirectory, "salon.dll"), "install");

            Assert.True(exitCode == 0, output);
            Assert.Contains($"current {salon.Version}", output);
            Assert.DoesNotContain("building", output);
        }
        finally
        {
            salon.Git("reset", "--quiet", "--hard", salon.Hash);
            salon.Git("worktree", "remove", "--force", worktree);
        }
    }
}
