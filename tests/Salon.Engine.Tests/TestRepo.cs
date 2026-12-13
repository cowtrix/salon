using System.Diagnostics;
using System.Text;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

/// <summary>A throwaway git repository with a salon configuration and one commit.</summary>
internal sealed class TestRepo : IDisposable
{
    public static readonly string PassingTest = OperatingSystem.IsWindows() ? "findstr /c:pass src\\ok.txt" : "grep -q pass src/ok.txt";
    public static readonly string FailingCheck = OperatingSystem.IsWindows() ? "echo boom & exit /b 7" : "echo boom; exit 7";

    public TestRepo(SalonConfig? config = null)
    {
        Root = Path.Combine(Path.GetTempPath(), "salon-tests", Guid.NewGuid().ToString("N")[..12]);
        Directory.CreateDirectory(Root);
        Git("init", "--quiet", "--initial-branch", "main");
        Git("config", "user.name", "test");
        Git("config", "user.email", "test@localhost");
        Git("config", "core.autocrlf", "false");
        Write("README.md", "readme\n");
        Write("src/existing.txt", "existing\n");
        WriteConfig(config ?? DefaultConfig);

        Commit("initial");
    }

    public static SalonConfig DefaultConfig { get; } = new()
    {
        Models = new Dictionary<string, string> { ["cheap"] = "model-a", ["strong"] = "model-b", ["verifier"] = "model-c" },
        Checks = new Dictionary<string, string> { ["build"] = "git --version", ["test"] = PassingTest },
        Prefix = "TST",
    };

    public string Root { get; }

    public string TasksDirectory => Path.Combine(Root, "docs", "salon", "tasks");

    private const int Attempts = 12;

    /// <summary>
    /// The implement step's attempts, the last repeated for the attempts past the end. A step that changes nothing
    /// fails, so a repeat of what an earlier attempt wrote gets trailing newlines to be a change.
    /// </summary>
    public static FakeScript Script(params FakeAttempt[] implementAttempts)
    {
        var padded = implementAttempts.Length == 0
            ? []
            : implementAttempts.Concat(Enumerable.Repeat(implementAttempts[^1], Math.Max(0, Attempts - implementAttempts.Length))).ToArray();
        var seen = new HashSet<(string, string)>();
        var attempts = new List<FakeAttempt>();
        for (var i = 0; i < padded.Length; i++)
        {
            var attempt = padded[i];
            var files = attempt.Files.ToDictionary(file => file.Key, file => seen.Contains((file.Key, file.Value)) ? file.Value + new string((char)10, i) : file.Value);
            foreach (var file in files)
            {
                seen.Add((file.Key, file.Value));
            }

            attempts.Add(attempt with { Files = files });
        }

        return new() { Steps = { ["implement"] = attempts } };
    }

    public static FakeAttempt Writes(string path, string content, long tokens = 0) =>
        new() { Files = { [path] = content }, InputTokens = tokens };

    public static FakeAttempt Passing => Writes("src/ok.txt", "pass");

    public static FakeAttempt Failing => Writes("src/ok.txt", "nope");

    public Salon.SourceControl.ISourceControl Source { get; } = new Salon.SourceControl.GitSourceControl();

    public Driver Driver(FakeProvider provider) => new(Root, provider, Source);

    public void WriteConfig(SalonConfig config) => Write(SalonConfig.RelativePath, SalonJson.Serialize(config));

    public void Write(string relative, string content)
    {
        var full = Path.Combine(Root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
    }

    public void Commit(string message)
    {
        Git("add", "--all");
        Git("commit", "--quiet", "--message", message);
    }

    public string Git(params string[] arguments)
    {
        var (exit, output) = TryGit(arguments);
        return exit == 0 ? output : throw new InvalidOperationException($"git {string.Join(' ', arguments)}: {output}");
    }

    public (int ExitCode, string Output) TryGit(params string[] arguments)
    {
        var info = new ProcessStartInfo("git")
        {
            WorkingDirectory = Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        using var process = Process.Start(info)!;
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, (output + error.Result).Trim());
    }

    public bool BranchHas(string branch, string path) => TryGit("cat-file", "-e", $"{branch}:{path}").ExitCode == 0;

    public string Show(string branch, string path) => Git("show", $"{branch}:{path}");

    public string Tree(string branch) => Git("rev-parse", $"{branch}^{{tree}}");

    public int WorktreeCount() =>
        Git("worktree", "list", "--porcelain").Split('\n').Count(l => l.StartsWith("worktree ", StringComparison.Ordinal));

    /// <summary>Every branch but main: the ones salon made, and any a test made by hand.</summary>
    public string[] SalonBranches() =>
        [.. Git("branch", "--format", "%(refname:short)").Split('\n', StringSplitOptions.RemoveEmptyEntries).Where(b => b != "main")];

    /// <summary>The branch a started task was given, as its log records it.</summary>
    public string Branch(string taskId) => Events(taskId).OfType<TaskStarted>().Single().TaskBranch;

    public string[] Tags() =>
        Git("tag", "--list").Split('\n', StringSplitOptions.RemoveEmptyEntries);

    public string[] Status() =>
        Git("status", "--porcelain", "--untracked-files=all").Split('\n', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>What git shows changed, without the catalogue, which is left uncommitted where it could not be committed.</summary>
    public string[] StatusBesidesCatalogue() =>
        [.. Status().Where(l => !l.EndsWith("docs/salon/catalogue.json", StringComparison.Ordinal))];

    public IReadOnlyList<TaskEvent> Events(string taskId) =>
        new EventStore(Path.Combine(TasksDirectory, taskId, "events.jsonl")).ReadAll();

    public void Dispose()
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
