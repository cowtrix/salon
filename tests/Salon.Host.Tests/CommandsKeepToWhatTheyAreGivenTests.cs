using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

/// <summary>A command run inside the test, from a folder that is not the process's own.</summary>
public class CommandsKeepToWhatTheyAreGivenTests
{
    [Fact]
    public void No_command_reads_the_processes_working_folder_or_writes_to_its_console()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root!.FullName, "Salon.slnx")))
        {
            root = root.Parent;
        }

        // Composition.cs is where the process's own are handed to a command that is started from a shell, and
        // Utf8Console.cs sets the console's encoding before that.
        // The program's own files are at the top of its folder; those below it are what a build put there.
        var found = Directory.EnumerateFiles(Path.Combine(root.FullName, "src", "Salon.Cli"), "*.cs")
            .Where(file => Path.GetFileName(file) is not ("Composition.cs" or "Utf8Console.cs"))
            .SelectMany(file => File.ReadLines(file).Select((line, at) => (File: Path.GetFileName(file), At: at + 1, Line: line.Trim())))
            .Where(l => new[] { "Console.", "GetCurrentDirectory", "Environment.CurrentDirectory" }.Any(l.Line.Contains))
            .Select(l => $"{l.File}:{l.At} {l.Line}");

        Assert.Empty(found);
    }

    [Fact]
    public async Task A_workflow_file_is_read_from_the_commands_folder()
    {
        using var repo = new SimulatedTestRepo();
        using var home = new DataFolder();
        repo.Write("own-flow.json", SalonJson.Serialize(Templates.Load("direct")));

        var (exitCode, output) = await InProcessSalon.RunAsync(repo.Root, home.Path, repo.Source, "validate", "own-flow.json");

        Assert.True(exitCode == Program.Ok, output);
    }

    [Fact]
    public async Task The_paths_a_task_is_given_are_read_from_the_commands_folder()
    {
        using var repo = new SimulatedTestRepo();
        using var home = new DataFolder();
        repo.Write("words.txt", "Do the thing");

        var options = await ProviderOptionsAsync(
            repo, home,
            "task", "direct", "--provider", "claude-code", "--description-file", "words.txt", "--claude-path", "tools/claude", "--script", "script.json", "--wait");

        Assert.Equal(Path.Combine(repo.Root, "tools", "claude"), options["claude-path"]);
        Assert.Equal(Path.Combine(repo.Root, "script.json"), options["script"]);
    }

    [Fact]
    public async Task The_paths_of_the_settings_are_read_from_the_commands_folder_on_a_desks_turn()
    {
        var config = SimulatedTestRepo.DefaultConfig with
        {
            ProviderOptions = new Dictionary<string, string> { ["script"] = "script.json" },
        };
        using var repo = new SimulatedTestRepo(config);
        using var home = new DataFolder();
        var list = new RepositoryList(home.Path, repo.Source);
        list.Add(repo.Root);

        var options = await ProviderOptionsAsync(repo, home, "desk", "say", list.Read()[0].Key, "hello");

        Assert.Equal(Path.Combine(repo.Root, "script.json"), options["script"]);
    }

    [Fact]
    public async Task The_repository_to_install_from_is_looked_for_in_the_commands_folder()
    {
        using var repo = new SimulatedTestRepo();
        using var home = new DataFolder();

        var (exitCode, output) = await InProcessSalon.RunAsync(repo.Root, home.Path, repo.Source, "install", "--from", "nowhere");

        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains(Path.Combine(repo.Root, "nowhere"), output);
    }

    /// <summary>The options the command makes its provider with. No provider is made of them.</summary>
    private static async Task<IReadOnlyDictionary<string, string>> ProviderOptionsAsync(SimulatedTestRepo repo, DataFolder home, params string[] arguments)
    {
        IReadOnlyDictionary<string, string>? given = null;
        var (_, output) = await InProcessSalon.RunAsync(
            repo.Root, home.Path, repo.Source,
            salon => salon.AddSingleton<ProviderMaker>((_, options) =>
            {
                given = options;
                throw new InvalidOperationException("No provider here.");
            }),
            arguments);

        Assert.True(given is not null, output);
        return given;
    }
}
