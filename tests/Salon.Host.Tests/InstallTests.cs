using System.Diagnostics;
using System.Text.Json.Nodes;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

internal static class Commands
{
    public static (int ExitCode, string Output) Run(string fileName, string directory, (string Name, string Value)[] environment, params string[] arguments)
    {
        var info = new ProcessStartInfo(fileName)
        {
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        foreach (var (name, value) in environment)
        {
            info.Environment[name] = value;
        }

        using var process = Process.Start(info)!;
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output + error.Result);
    }

    /// <summary>The build output of a project that sits beside this one's, for the same configuration.</summary>
    public static string BuildOutput(string area, string project)
    {
        var output = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        var root = output.Parent!.Parent!.Parent!.Parent!.Parent!.FullName;
        return Path.Combine(root, area, project, "bin", output.Parent.Name, output.Name);
    }

    public static string ExecutableName => OperatingSystem.IsWindows() ? "salon.exe" : "salon";

    /// <summary>Puts the stub where an installed version of that name would be.</summary>
    public static string InstallStub(string home, string version)
    {
        var folder = Path.Combine(home, "versions", version);
        Directory.CreateDirectory(folder);
        foreach (var file in Directory.EnumerateFiles(BuildOutput("tests", "StubSalon")))
        {
            File.Copy(file, Path.Combine(folder, Path.GetFileName(file)));
        }

        File.Move(Path.Combine(folder, OperatingSystem.IsWindows() ? "stub-salon.exe" : "stub-salon"), Path.Combine(folder, ExecutableName));
        File.WriteAllText(Path.Combine(folder, "complete"), "");
        return folder;
    }
}

/// <summary>A repository holding the sources under test, and one install of its first commit into a folder of its own.</summary>
public sealed class InstalledSalon : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "salon-tests", "install-" + Guid.NewGuid().ToString("N")[..12]);

    public InstalledSalon()
    {
        PublishedBuild.CopySources(Repository);
        Git("init", "--quiet", "--initial-branch", "main");
        Git("config", "user.name", "test");
        Git("config", "user.email", "test@localhost");
        Git("config", "core.autocrlf", "false");
        Git("add", "-A");
        Git("commit", "--quiet", "-m", "sources");
        Hash = Git("rev-parse", "HEAD").Trim();
        First = Install();
    }

    public string Repository => Path.Combine(_root, "repo");

    public string Home => Path.Combine(_root, "home");

    public string Hash { get; }

    public string Version => Hash[..12];

    public string VersionFolder => Path.Combine(Home, "versions", Version);

    public (int ExitCode, string Output) First { get; }

    public string Current => File.ReadAllText(Path.Combine(Home, "current"));

    public (int ExitCode, string Output) Install(params string[] more) =>
        Commands.Run("dotnet", Repository, [("SALON_HOME", Home)], [Path.Combine(AppContext.BaseDirectory, "salon.dll"), "install", .. more]);

    public string Git(params string[] arguments)
    {
        var (exitCode, output) = Commands.Run("git", Repository, [], arguments);
        return exitCode == 0 ? output : throw new InvalidOperationException($"git {string.Join(' ', arguments)} failed.\n{output}");
    }

    /// <summary>Every folder and file under the data folder, to compare before and after.</summary>
    public string[] Listing() =>
        [.. Directory.EnumerateFileSystemEntries(Home, "*", SearchOption.AllDirectories).Select(p => Path.GetRelativePath(Home, p)).Order(StringComparer.Ordinal)];

    public void Dispose()
    {
        // Git marks its object files read-only.
        foreach (var file in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(_root, recursive: true);
    }
}

/// <summary>One install of the sources, shared by every class that asks questions of an installed build.</summary>
[CollectionDefinition(Name)]
public sealed class InstalledSalonCollection : ICollectionFixture<InstalledSalon>
{
    public const string Name = "An installed salon";
}

[Trait("Tier", "slow")]
[Collection(InstalledSalonCollection.Name)]
public class InstallTests(InstalledSalon salon)
{
    private (int ExitCode, string Output) Installed(params string[] arguments) =>
        Commands.Run(Path.Combine(salon.VersionFolder, Commands.ExecutableName), salon.Repository, [], arguments);

    [Fact]
    public void A_commit_is_built_into_its_version_folder_and_becomes_the_version_in_use()
    {
        Assert.True(salon.First.ExitCode == 0, salon.First.Output);
        Assert.Contains($"building {salon.Version}", salon.First.Output);
        Assert.Contains($"current {salon.Version}", salon.First.Output);
        Assert.Equal(salon.Version + "\n", salon.Current);
        Assert.Equal(salon.Hash + "\n", File.ReadAllText(Path.Combine(salon.VersionFolder, "complete")));
        Assert.Equal((0, salon.Version), (Installed("version").ExitCode, Installed("version").Output.Trim()));
        Assert.Equal("valid", Installed("validate", "direct").Output.Trim());
    }

    [Fact]
    public void An_installed_build_serves_no_made_up_world()
    {
        var (exitCode, output) = Installed("serve", "--mock", "quiet-task", "--port", "0");

        Assert.Equal(Salon.Cli.Program.SetupFailed, exitCode);
        Assert.Contains("An installed salon serves no made-up world.", output);
    }

    [Fact]
    public void An_install_leaves_nothing_in_the_repository_and_no_half_built_folder()
    {
        Assert.Single(salon.Git("worktree", "list").Split('\n', StringSplitOptions.RemoveEmptyEntries));
        Assert.Equal("", salon.Git("status", "--porcelain"));
        Assert.Equal([salon.VersionFolder], Directory.GetDirectories(Path.Combine(salon.Home, "versions")));
        Assert.DoesNotContain(Directory.GetFileSystemEntries(salon.Home), e => Path.GetFileName(e).StartsWith('.') || Path.GetFileName(e).StartsWith("current-", StringComparison.Ordinal));
    }

    [Fact]
    public void The_launcher_is_installed_and_starts_the_version_in_use()
    {
        var launcher = Path.Combine(salon.Home, "bin", Commands.ExecutableName);

        var (exitCode, output) = Commands.Run(launcher, salon.Repository, [("SALON_HOME", salon.Home)], "version");

        Assert.Contains($"launcher {Path.Combine(salon.Home, "bin")}", salon.First.Output);
        Assert.Equal((0, salon.Version), (exitCode, output.Trim()));
    }

    [Fact]
    public void Installing_a_version_that_is_already_built_only_makes_it_the_version_in_use()
    {
        var marker = Path.Combine(salon.VersionFolder, "complete");
        var builtAt = File.GetLastWriteTimeUtc(marker);
        File.WriteAllText(Path.Combine(salon.Home, "current"), "000000000000\n");

        var (exitCode, output) = salon.Install(salon.Hash);

        Assert.True(exitCode == 0, output);
        Assert.DoesNotContain("building", output);
        Assert.Equal(salon.Version + "\n", salon.Current);
        Assert.Equal(builtAt, File.GetLastWriteTimeUtc(marker));
    }

    [Fact]
    public void A_commit_that_does_not_build_changes_nothing()
    {
        salon.Git("checkout", "--quiet", "-b", "broken");
        try
        {
            File.AppendAllText(Path.Combine(salon.Repository, "src", "Salon.Cli", "Program.cs"), "\nthis does not compile\n");
            salon.Git("commit", "--quiet", "-am", "broken");
        }
        finally
        {
            salon.Git("checkout", "--quiet", "--force", "main");
        }

        var before = salon.Listing();

        var (exitCode, output) = salon.Install("broken");

        Assert.Equal(4, exitCode);
        Assert.Contains("Salon.Cli did not build.", output);
        Assert.Equal(before, salon.Listing());
        Assert.Equal(salon.Version + "\n", salon.Current);
    }

    [Fact]
    public void A_commit_that_builds_and_fails_its_checks_changes_nothing_and_leaves_nothing()
    {
        salon.Git("checkout", "--quiet", "-b", "unserved");
        try
        {
            var shell = Path.Combine(salon.Repository, "src", "Salon.Host", "Components", "App.razor");
            File.WriteAllText(shell, File.ReadAllText(shell).Replace("<link rel=\"stylesheet\"", "<link rel=\"none\""));
            salon.Git("commit", "--quiet", "-am", "no stylesheet");
        }
        finally
        {
            salon.Git("checkout", "--quiet", "--force", "main");
        }

        var before = salon.Listing();

        var (exitCode, output) = salon.Install("unserved");

        Assert.Equal(4, exitCode);
        Assert.Contains("The new build's page names no stylesheet or no script.", output);
        Assert.Equal(before, salon.Listing());
        Assert.Equal(salon.Version + "\n", salon.Current);
    }

    [Fact]
    public void What_a_killed_install_left_is_cleared_by_the_next()
    {
        var staging = Path.Combine(salon.Home, "versions", ".staging-0123456789ab");
        var launcher = Path.Combine(salon.Home, ".bin-0123456789ab");
        var export = Path.Combine(salon.Home, ".work-0123456789ab");
        Directory.CreateDirectory(Path.Combine(export, "sources"));
        var pending = Path.Combine(salon.Home, "current-0123456789ab");
        Directory.CreateDirectory(staging);
        Directory.CreateDirectory(launcher);
        File.WriteAllText(Path.Combine(staging, "salon.dll"), "partial");
        File.WriteAllText(pending, "partial");

        var (exitCode, output) = salon.Install();

        Assert.True(exitCode == 0, output);
        Assert.False(Directory.Exists(staging));
        Assert.False(Directory.Exists(launcher));
        Assert.False(Directory.Exists(export));
        Assert.False(File.Exists(pending));
    }

    [Fact]
    public async Task A_version_folder_without_its_marker_is_built_again_while_the_machines_server_runs_and_no_other_install_runs_meanwhile()
    {
        var owner = Path.Combine(salon.Home, ServerLock.OwnerFile);
        Assert.False(File.Exists(owner));
        var marker = Path.Combine(salon.VersionFolder, "complete");
        var leftover = Path.Combine(salon.VersionFolder, "left-by-a-crash.txt");
        File.Delete(marker);
        File.WriteAllText(leftover, "partial");
        using var server = ServerLock.Take(salon.Home);
        server.Announce("http://127.0.0.1:1", "dev");
        var announced = File.ReadAllText(owner);

        var first = Task.Run(() => salon.Install());
        HeldTask.WaitFor(() => Directory.GetDirectories(Path.Combine(salon.Home, "versions"), ".staging-*").Length > 0 || first.IsCompleted, "the install to start building");
        var second = salon.Install();
        var (exitCode, output) = await first;

        Assert.Equal(announced, File.ReadAllText(owner));
        Assert.False(File.Exists(Path.Combine(salon.Home, RepositoryList.FileName)));
        Assert.Equal(4, second.ExitCode);
        Assert.Contains("Another install is at work", second.Output);
        Assert.True(exitCode == 0, output);
        Assert.Contains($"building {salon.Version}", output);
        Assert.True(File.Exists(marker));
        Assert.False(File.Exists(leftover));
        Assert.Equal(salon.Version, Installed("version").Output.Trim());
    }

    [Fact]
    public void A_second_install_at_the_same_time_is_refused()
    {
        var before = salon.Listing();
        (int ExitCode, string Output) second;
        using (new FileStream(Path.Combine(salon.Home, "install.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
        {
            second = salon.Install();
        }

        Assert.Equal(4, second.ExitCode);
        Assert.Contains("Another install is at work", second.Output);
        Assert.Equal(before, salon.Listing());
    }

    [Fact]
    public void Uncommitted_changes_are_noted_and_not_installed()
    {
        var stray = Path.Combine(salon.Repository, "src", "stray.txt");
        File.WriteAllText(stray, "not committed");
        try
        {
            var (exitCode, output) = salon.Install();

            Assert.True(exitCode == 0, output);
            Assert.Contains("note: uncommitted changes are not installed", output);
            Assert.Equal(salon.Version + "\n", salon.Current);
        }
        finally
        {
            File.Delete(stray);
        }
    }

    private const string Other = "0123456789ab";

    /// <summary>A task at its gate, started by a build of the source tree, with the version in task.json replaced.</summary>
    private static TestRepo TaskAtGate(string? version)
    {
        var repo = new TestRepo();
        var script = Path.Combine(repo.Root, ".git", "fake-script.json");
        File.WriteAllText(script, TestRepo.Script(TestRepo.Passing).ToJson());
        var (exitCode, output) = Commands.Run("dotnet", repo.Root, [], HeldTask.Cli, "task", "direct", "--provider", "fake", "--script", script, "--task-id", "r", "--wait");
        Assert.True(exitCode == 0, output);

        var path = Path.Combine(repo.TasksDirectory, "r", "task.json");
        var json = File.ReadAllText(path);
        Assert.Contains("\"version\": \"dev\"", json);
        File.WriteAllText(path, json.Replace("\"version\": \"dev\"", version is null ? "\"version\": null" : $"\"version\": \"{version}\""));
        return repo;
    }

    private (int ExitCode, string Output) InstalledIn(TestRepo repo, params string[] arguments) =>
        Commands.Run(Path.Combine(salon.VersionFolder, Commands.ExecutableName), repo.Root, [("SALON_HOME", salon.Home), ("STUB_EXIT", "7")], arguments);

    [Fact]
    public void A_task_records_the_build_that_started_it()
    {
        using var repo = new TestRepo();
        var script = Path.Combine(repo.Root, ".git", "fake-script.json");
        File.WriteAllText(script, TestRepo.Script(TestRepo.Passing).ToJson());

        var (exitCode, output) = InstalledIn(repo, "task", "direct", "--provider", "fake", "--script", script, "--task-id", "r", "--wait");

        Assert.True(exitCode == 0, output);
        Assert.Equal(salon.Version, Driver.ReadTaskInfo(repo.Root, "r", RealGit.Source).Version);
    }

    [Theory]
    [InlineData("resume", "r")]
    [InlineData("decline", "r", "--reason", "not \"worth\" it")]
    public void A_command_for_a_task_of_another_installed_build_is_handed_to_that_build(params string[] command)
    {
        using var repo = TaskAtGate(Other);
        var stub = Commands.InstallStub(salon.Home, Other);
        try
        {
            var before = repo.Events("r").Count;
            var drives = command[0] != "decline";

            // An older build knows --detached, which the server gives it, and not --wait.
            var waited = InstalledIn(repo, drives ? [.. command, "--wait"] : command);
            var returning = InstalledIn(repo, command);

            Assert.Equal((7, 7), (waited.ExitCode, returning.ExitCode));
            Assert.Equal(command.Select(a => $"[{a}]"), Lines(waited.Output));
            Assert.Equal((drives ? ["--detached", .. command] : command).Select(a => $"[{a}]"), Lines(returning.Output));
            Assert.Equal(before, repo.Events("r").Count);
        }
        finally
        {
            Directory.Delete(stub, recursive: true);
        }
    }

    private static IEnumerable<string> Lines(string output) => output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.TrimEnd('\r'));

    // A process, since the handing over is done by an installed build, whose version is built into it.
    [Fact]
    public void A_task_from_before_decline_is_declined_in_the_words_its_build_knows()
    {
        using var repo = TaskAtGate(Other);
        var record = Path.Combine(repo.TasksDirectory, "r", "task.json");
        var info = JsonNode.Parse(File.ReadAllText(record))!.AsObject();
        Assert.True(info.Remove("knowsDecline"), "the record of what the build knows is not in task.json");
        File.WriteAllText(record, info.ToJsonString());
        var stub = Commands.InstallStub(salon.Home, Other);
        try
        {
            var declined = InstalledIn(repo, "decline", "r", "--reason", "no");
            // As the page asks for it.
            var atGate = InstalledIn(repo, "--detached", "decide", "r", "decline", "--reason", "no");

            Assert.Equal(["[abandon]", "[r]", "[--reason]", "[no]"], Lines(declined.Output));
            Assert.Equal(["[--detached]", "[decide]", "[r]", "[reject]", "[--reason]", "[no]"], Lines(atGate.Output));
        }
        finally
        {
            Directory.Delete(stub, recursive: true);
        }
    }

    [Fact]
    public void A_command_for_a_task_of_a_build_that_is_not_installed_is_refused()
    {
        using var repo = TaskAtGate("ffffffffffff");
        var before = repo.Events("r").Count;

        var (exitCode, output) = InstalledIn(repo, "decide", "r", "approve");

        Assert.Equal(4, exitCode);
        Assert.Contains("Task 'r' was started by salon ffffffffffff, which is not installed", output);
        // The person types it to get that version.
        Assert.Contains("salon install ffffffffffff", output);
        Assert.Equal(before, repo.Events("r").Count);
    }

    [Fact]
    public void A_task_whose_version_is_not_a_version_name_is_refused_without_repeating_it()
    {
        using var repo = TaskAtGate("../../elsewhere");
        var before = repo.Events("r").Count;

        var (exitCode, output) = InstalledIn(repo, "decide", "r", "approve");

        Assert.Equal(4, exitCode);
        Assert.Contains("is not a version name", output);
        Assert.DoesNotContain("elsewhere", output);
        Assert.Equal(before, repo.Events("r").Count);
    }

    [Fact]
    public void A_command_that_is_not_one_is_not_handed_over()
    {
        using var repo = TaskAtGate(Other);
        var stub = Commands.InstallStub(salon.Home, Other);
        try
        {
            var (exitCode, output) = InstalledIn(repo, "decide", "r", "maybe");

            Assert.Equal(1, exitCode);
            // A command the person is to type, which shows the usage was printed.
            Assert.Contains("salon decide <task-id> approve|decline", output);
        }
        finally
        {
            Directory.Delete(stub, recursive: true);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("dev")]
    public void A_task_that_names_no_installed_build_is_driven_by_the_build_that_is_asked(string? version)
    {
        using var repo = TaskAtGate(version);

        var (exitCode, output) = InstalledIn(repo, "decide", "r", "approve", "--wait");

        Assert.True(exitCode == 0, output);
        Assert.Contains(repo.Events("r"), e => e is GateDecided { Approved: true });
    }

    [Fact]
    public void A_build_of_the_source_tree_never_hands_a_task_over()
    {
        using var repo = TaskAtGate(Other);
        var stub = Commands.InstallStub(salon.Home, Other);
        try
        {
            var (exitCode, output) = Commands.Run("dotnet", repo.Root, [("SALON_HOME", salon.Home)], HeldTask.Cli, "decide", "r", "approve", "--wait");

            Assert.True(exitCode == 0, output);
            Assert.Contains(repo.Events("r"), e => e is GateDecided { Approved: true });
        }
        finally
        {
            Directory.Delete(stub, recursive: true);
        }
    }

    [Fact]
    public void A_name_that_is_not_a_commit_is_refused()
    {
        var (exitCode, output) = salon.Install("no-such-commit");

        Assert.Equal(4, exitCode);
        Assert.Contains("'no-such-commit' does not name a commit", output);
    }
}

[Trait("Tier", "process")]
public sealed class LauncherTests : IDisposable
{
    private const string Version = "0123456789ab";

    private readonly string _home = Path.Combine(Path.GetTempPath(), "salon-tests", "launcher-" + Guid.NewGuid().ToString("N")[..12]);

    public LauncherTests() => Directory.CreateDirectory(_home);

    public void Dispose() => Directory.Delete(_home, recursive: true);

    private void InstallStub(string version) => Commands.InstallStub(_home, version);

    private static string Launcher => OperatingSystem.IsWindows() ? "salon-launcher.exe" : "salon-launcher";

    private (int ExitCode, string Output) Launch(string exit, params string[] arguments) =>
        Commands.Run(
            Path.Combine(Commands.BuildOutput("src", "Salon.Launcher"), Launcher),
            _home,
            [("SALON_HOME", _home), ("STUB_EXIT", exit)],
            arguments);

    [Fact]
    public void The_launcher_passes_arguments_unchanged_and_the_exit_code_back()
    {
        InstallStub(Version);
        File.WriteAllText(Path.Combine(_home, "current"), Version + "\n");
        string[] arguments = ["task", "two words", "say \"hi\"", "100%", "%PATH%", "x^y", "a&b|c", "ends\\", ""];

        var (exitCode, output) = Launch("7", arguments);

        Assert.Equal(7, exitCode);
        Assert.Equal(arguments.Select(a => $"[{a}]"), output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.TrimEnd('\r')));
    }

    [Fact]
    public void With_nothing_installed_the_launcher_says_how_to_install()
    {
        var (exitCode, output) = Launch("0", "version");

        Assert.Equal(4, exitCode);
        Assert.Contains("No version of salon is in use", output);
        Assert.Contains("-- install", output);
    }

    [Fact]
    public void A_version_in_use_that_is_not_installed_is_named()
    {
        File.WriteAllText(Path.Combine(_home, "current"), Version + "\n");

        var (exitCode, output) = Launch("0", "version");

        Assert.Equal(4, exitCode);
        Assert.Contains($"salon {Version} is named as the version in use and is not in", output);
    }

    [Fact]
    public void A_version_that_cannot_be_started_is_reported_in_one_line()
    {
        var folder = Path.Combine(_home, "versions", Version);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, Commands.ExecutableName), "not a program");
        File.WriteAllText(Path.Combine(folder, "complete"), "");
        File.WriteAllText(Path.Combine(_home, "current"), Version + "\n");

        var (exitCode, output) = Launch("0", "version");

        Assert.Equal(4, exitCode);
        Assert.StartsWith($"salon {Version} could not be started from ", output);
        Assert.DoesNotContain("   at ", output);
    }

    [Fact]
    public void A_version_folder_that_was_never_finished_is_not_started()
    {
        var folder = Commands.InstallStub(_home, Version);
        File.Delete(Path.Combine(folder, "complete"));
        File.WriteAllText(Path.Combine(_home, "current"), Version + "\n");

        var (exitCode, output) = Launch("0", "version");

        Assert.Equal(4, exitCode);
        Assert.Contains($"salon {Version} is named as the version in use and is not in", output);
    }

    [Fact]
    public void A_current_that_is_a_folder_starts_nothing()
    {
        Directory.CreateDirectory(Path.Combine(_home, "current"));

        var (exitCode, output) = Launch("0", "version");

        Assert.Equal(4, exitCode);
        Assert.Contains("No version of salon is in use", output);
    }

    [Theory]
    [InlineData("..\\..\\elsewhere")]
    [InlineData("../../elsewhere")]
    [InlineData("0123456789AB")]
    [InlineData("")]
    public void A_current_file_that_does_not_name_a_version_starts_nothing(string content)
    {
        InstallStub(Version);
        File.WriteAllText(Path.Combine(_home, "current"), content);

        var (exitCode, output) = Launch("0", "version");

        Assert.Equal(4, exitCode);
        Assert.Contains("No version of salon is in use", output);
    }
}

public class HandOverTests
{
    [Theory]
    [InlineData("resume", "r")]
    [InlineData("decide", "r", "approve")]
    [InlineData("decide", "r", "decline", "--reason", "not \"this\" one")]
    [InlineData("decide", "r", "revise", "--reason", "make \"it\" smaller")]
    [InlineData("decide", "r", "revise", "--reason", "smaller", "--to", "implement")]
    [InlineData("retry", "r")]
    [InlineData("retry", "r", "--note", "use the other way")]
    [InlineData("budget", "r", "5000")]
    [InlineData("decline", "r")]
    [InlineData("decline", "r", "--reason", "not worth it")]
    public void A_command_for_a_task_is_one_that_may_be_handed_to_the_build_that_started_it(params string[] command)
    {
        Assert.True(Salon.Cli.Program.IsHandable(command));
        Assert.True(Salon.Cli.Program.IsHandable(["--detached", .. command]));
    }

    [Theory]
    [InlineData("decide", "r", "maybe")]
    [InlineData("decide", "r", "approve", "extra")]
    [InlineData("resume", "r", "extra")]
    [InlineData("decide", "r", "revise")]
    [InlineData("decide", "r", "revise", "--reason")]
    [InlineData("decide", "r", "revise", "--to", "implement")]
    [InlineData("retry", "r", "--note")]
    [InlineData("retry", "r", "extra")]
    [InlineData("budget", "r")]
    [InlineData("budget", "r", "5000", "extra")]
    [InlineData("decline", "r", "extra")]
    [InlineData("decline", "r", "--reason")]
    [InlineData("abandon", "r")]
    [InlineData("decide", "r", "reject")]
    public void Anything_else_is_not_handed_to_the_build_that_started_the_task(params string[] command)
    {
        Assert.False(Salon.Cli.Program.IsHandable(command));
    }

    [Theory]
    [InlineData("decline r", "abandon r")]
    [InlineData("decline r --reason no", "abandon r --reason no")]
    [InlineData("--detached decline r --reason no", "--detached abandon r --reason no")]
    [InlineData("decide r decline", "decide r reject")]
    [InlineData("--detached decide r decline --reason no", "--detached decide r reject --reason no")]
    [InlineData("decide r approve", "decide r approve")]
    [InlineData("decide r revise --reason decline", "decide r revise --reason decline")]
    [InlineData("resume decline", "resume decline")]
    public void A_build_from_before_decline_is_asked_in_its_own_words(string asked, string handed)
    {
        Assert.Equal(handed.Split(' '), HandOver.InEarlierWords(asked.Split(' ')));
    }

    private const string Own = "aaaaaaaaaaaa";
    private const string Other = "bbbbbbbbbbbb";

    [Theory]
    [InlineData(Own, null, true, HandOverKind.Stay)]
    [InlineData(Own, "dev", true, HandOverKind.Stay)]
    [InlineData(Own, Own, false, HandOverKind.Stay)]
    [InlineData(Own, Other, true, HandOverKind.Hand)]
    [InlineData(Own, Other, false, HandOverKind.Refuse)]
    [InlineData(Own, "..\\..\\elsewhere", true, HandOverKind.Refuse)]
    [InlineData("dev", Other, false, HandOverKind.Stay)]
    public void Who_drives_a_task_follows_from_the_two_versions_and_what_is_installed(string own, string? task, bool installed, object expected)
    {
        Assert.Equal((HandOverKind)expected, HandOver.Choose(own, task, _ => installed));
    }
}
