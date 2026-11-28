using System.Diagnostics;
using System.Text;

namespace Salon.Engine;

public sealed class GitException(string message) : Exception(message);

internal sealed record ProcessResult(int ExitCode, string Output);

internal static class Processes
{
    public static ProcessResult Run(
        string fileName,
        IEnumerable<string> arguments,
        string workingDirectory,
        IReadOnlyDictionary<string, string>? environment = null)
    {
        var info = NewStartInfo(fileName, workingDirectory);
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        foreach (var (key, value) in environment ?? new Dictionary<string, string>())
        {
            info.Environment[key] = value;
        }

        return Run(info);
    }

    public static ProcessResult RunShell(string commandLine, string workingDirectory) => Run(ShellStartInfo(commandLine, workingDirectory));

    public static ProcessStartInfo ShellStartInfo(string commandLine, string workingDirectory)
    {
        ProcessStartInfo info;
        if (OperatingSystem.IsWindows())
        {
            info = NewStartInfo("cmd.exe", workingDirectory);
            info.Arguments = $"/d /s /c \"{commandLine}\"";
        }
        else
        {
            info = NewStartInfo("/bin/sh", workingDirectory);
            info.ArgumentList.Add("-c");
            info.ArgumentList.Add(commandLine);
        }

        return info;
    }

    private static ProcessStartInfo NewStartInfo(string fileName, string workingDirectory)
    {
        var info = new ProcessStartInfo(fileName)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        // Inherited values would point git at some other repository or index.
        foreach (var name in new[] { "GIT_DIR", "GIT_WORK_TREE", "GIT_INDEX_FILE" })
        {
            info.Environment.Remove(name);
        }

        // Salon's own switches, such as the one that lets its tests spend money, are not for a project's commands.
        foreach (var name in info.Environment.Keys.Where(k => k.StartsWith("SALON_", StringComparison.OrdinalIgnoreCase)).ToList())
        {
            info.Environment.Remove(name);
        }

        return info;
    }

    private static ProcessResult Run(ProcessStartInfo info)
    {
        using var process = Process.Start(info) ?? throw new InvalidOperationException($"Could not start '{info.FileName}'.");
        process.StandardInput.Close();
        var stderr = process.StandardError.ReadToEndAsync();
        var stdout = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        var error = stderr.GetAwaiter().GetResult();
        return new ProcessResult(process.ExitCode, error.Length == 0 ? stdout : stdout + error);
    }
}

/// <summary>
/// A step's worktree. <see cref="GitDirectory"/> is recorded before the agent runs and used for every
/// later git call, so nothing the agent writes into the worktree can redirect them.
/// </summary>
internal sealed record Worktree(string Path, string GitDirectory)
{
    public IReadOnlyDictionary<string, string> Environment { get; } = new Dictionary<string, string>
    {
        ["GIT_DIR"] = GitDirectory,
        ["GIT_WORK_TREE"] = Path,
        ["GIT_AUTHOR_NAME"] = Git.AuthorName,
        ["GIT_AUTHOR_EMAIL"] = Git.AuthorEmail,
        ["GIT_COMMITTER_NAME"] = Git.AuthorName,
        ["GIT_COMMITTER_EMAIL"] = Git.AuthorEmail,
    };
}

internal sealed class Git(string repositoryRoot)
{
    public const string AuthorName = "salon";
    public const string AuthorEmail = "salon@localhost";
    public const string CommitPrefix = "salon: ";

    private const string NoCommit = "0000000000000000000000000000000000000000";

    public string Root { get; } = repositoryRoot;

    public static string FindRoot(string directory)
    {
        var result = Processes.Run("git", ["rev-parse", "--show-toplevel"], directory);
        if (result.ExitCode != 0)
        {
            throw new GitException($"'{directory}' is not inside a git repository.");
        }

        return Path.GetFullPath(result.Output.Trim());
    }

    public string Head() => Run(Root, null, "rev-parse", "--verify", "HEAD^{commit}").Trim();

    /// <summary>The branch checked out in the main checkout, or null when HEAD is detached.</summary>
    public string? CheckedOutBranch()
    {
        var result = Processes.Run("git", ["symbolic-ref", "--quiet", "--short", "HEAD"], Root);
        return result.ExitCode == 0 ? result.Output.Trim() : null;
    }

    public string ResolveBranch(string branch) => Run(Root, null, "rev-parse", "--verify", $"refs/heads/{branch}").Trim();

    public bool BranchExists(string branch) =>
        Processes.Run("git", ["rev-parse", "--verify", "--quiet", $"refs/heads/{branch}"], Root).ExitCode == 0;

    public void DeleteBranch(string branch, string expected) =>
        Processes.Run("git", ["update-ref", "-d", $"refs/heads/{branch}", expected], Root);

    public void CreateBranch(string branch, string commit) => Run(Root, null, "update-ref", $"refs/heads/{branch}", commit, NoCommit);

    /// <summary>Fails if the branch is not at <paramref name="expected"/>: something other than salon moved it.</summary>
    public void AdvanceBranch(string branch, string commit, string expected) =>
        Run(Root, null, "update-ref", $"refs/heads/{branch}", commit, expected);

    /// <summary>
    /// Puts the branch back to where an interrupted attempt began. The branch may be there already,
    /// or one commit ahead if the attempt was cut off between its commit and its step-finished event.
    /// </summary>
    public void RewindBranch(string branch, string commit)
    {
        var current = ResolveBranch(branch);
        if (current == commit)
        {
            return;
        }

        if (!IsSalonChildOf(current, commit))
        {
            throw new GitException($"Branch '{branch}' was moved outside salon. It is at {current}; the task expects {commit} or its direct child.");
        }

        AdvanceBranch(branch, commit, current);
    }

    /// <summary>True when <paramref name="commit"/> is a single salon-authored commit on top of <paramref name="parent"/>.</summary>
    public bool IsSalonChildOf(string commit, string parent)
    {
        var parents = Run(Root, null, "rev-list", "--parents", "--max-count=1", commit).Trim().Split(' ');
        var signature = Run(Root, null, "log", "--max-count=1", "--format=%an <%ae> %s", commit).Trim();
        return parents.Length == 2 && parents[1] == parent
            && signature.StartsWith($"{AuthorName} <{AuthorEmail}> {CommitPrefix}", StringComparison.Ordinal);
    }

    /// <summary>
    /// Tags a commit and returns the tag's name: the one asked for, or that with a number after it where the
    /// name is already a tag of some other commit. A tag is never moved.
    /// </summary>
    public string Tag(string name, string commit)
    {
        for (var n = 1; ; n++)
        {
            var tag = n == 1 ? name : $"{name}-{n}";
            var at = Processes.Run("git", ["rev-parse", "--verify", "--quiet", $"refs/tags/{tag}^{{commit}}"], Root);
            if (at.ExitCode == 0 && at.Output.Trim() == commit)
            {
                return tag;
            }

            if (at.ExitCode != 0)
            {
                Run(Root, null, "update-ref", $"refs/tags/{tag}", commit, NoCommit);
                return tag;
            }
        }
    }

    public bool IsAncestor(string commit, string of) =>
        Processes.Run("git", ["merge-base", "--is-ancestor", commit, of], Root).ExitCode == 0;

    /// <summary>The paths two commits would conflict in if merged, none when they merge cleanly; null when this git cannot say.</summary>
    public IReadOnlyList<string>? Conflicts(string ours, string theirs)
    {
        var result = Processes.Run("git", ["merge-tree", "--write-tree", "--name-only", "--no-messages", "-z", ours, theirs], Root);
        return result.ExitCode switch
        {
            0 => [],
            1 => [.. result.Output.Split('\0', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Skip(1)],
            _ => null,
        };
    }

    /// <summary>What the main checkout is in the middle of, or null when nothing: a merge, a rebase, a pick, a revert, or paths left unmerged.</summary>
    public string? UnderWay()
    {
        foreach (var (name, what) in new[]
        {
            ("MERGE_HEAD", "a merge"), ("CHERRY_PICK_HEAD", "a cherry-pick"), ("REVERT_HEAD", "a revert"), ("sequencer", "a run of picks or reverts"),
            ("rebase-merge", "a rebase"), ("rebase-apply", "a rebase or a run of patches"),
        })
        {
            if (Holds(name))
            {
                return what;
            }
        }

        return Run(Root, null, "ls-files", "--unmerged").Trim().Length > 0 ? "paths left unmerged" : null;
    }

    /// <summary>
    /// Merges a commit into the branch checked out in the main checkout. Returns null when done, else what git
    /// said. A merge git began here and could not finish is undone; one that was under way before is refused
    /// and left as it was.
    /// </summary>
    public string? Merge(string commit, string message)
    {
        if (UnderWay() is { } already)
        {
            return $"The repository has {already} under way.";
        }

        // The options are spelled out so that none set for the branch in the person's configuration leaves the merge unmade.
        var result = Processes.Run("git", ["-c", "commit.gpgsign=false", "merge", "--strategy=ort", "--commit", "--no-squash", "--no-autostash", "--no-verify", "--no-edit", "-m", message, commit], Root);
        if (result.ExitCode == 0 && IsAncestor(commit, "HEAD"))
        {
            return null;
        }

        // Nothing was under way before, so a merge found now is the one begun here.
        if (Holds("MERGE_HEAD"))
        {
            Processes.Run("git", ["merge", "--abort"], Root);
        }

        return result.ExitCode == 0 ? "git said it merged, and the branch is not in what is checked out." : result.Output.Trim();
    }

    /// <summary>Whether the main checkout's git folder holds the file or folder git names so.</summary>
    private bool Holds(string name)
    {
        var path = Path.GetFullPath(Run(Root, null, "rev-parse", "--git-path", name).Trim(), Root);
        return File.Exists(path) || Directory.Exists(path);
    }

    public bool FileExistsAt(string commit, string path) =>
        Processes.Run("git", ["cat-file", "-e", $"{commit}:{path}"], Root).ExitCode == 0;

    /// <summary>The name git would put on the user's own commits here, or an empty string.</summary>
    public string UserName()
    {
        var result = Processes.Run("git", ["config", "user.name"], Root);
        return result.ExitCode == 0 ? result.Output.Trim() : "";
    }

    /// <summary>Git writes the file itself, so the bytes are exactly its diff, whatever the encoding of the content.</summary>
    public void WriteDiff(string from, string to, string path) =>
        Run(Root, null, "diff", "--no-color", "--no-ext-diff", $"--output={path}", from, to);

    /// <summary>The text of a regular file as committed, or null when the path is missing, a directory or a link.</summary>
    public string? ReadFileAt(string commit, string path)
    {
        var entry = Processes.Run("git", ["ls-tree", commit, "--", path], Root);
        return entry.ExitCode == 0 && entry.Output.StartsWith("100", StringComparison.Ordinal) && entry.Output.TrimEnd('\n').EndsWith($"\t{path}", StringComparison.Ordinal)
            ? Run(Root, null, "show", $"{commit}:{path}")
            : null;
    }

    public Worktree AddWorktree(string path, string commit)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        Run(Root, null, "worktree", "add", "--detach", path, commit);
        var gitDirectory = Run(path, null, "rev-parse", "--absolute-git-dir").Trim();
        return new Worktree(path, Path.GetFullPath(gitDirectory));
    }

    /// <summary>Deletes the folder here, not with git, which follows a directory link an agent left and deletes what it points at.</summary>
    public void RemoveWorktree(string path)
    {
        Discard(path);
        Processes.Run("git", ["worktree", "prune"], Root);
    }

    public void RemoveWorktreesUnder(string directory)
    {
        if (Directory.Exists(directory))
        {
            foreach (var path in Directory.GetDirectories(directory))
            {
                RemoveWorktree(path);
            }

            Discard(directory);
        }

        Processes.Run("git", ["worktree", "prune"], Root);
    }

    /// <summary>Every changed, deleted and untracked file in the worktree, relative to its root.</summary>
    public static IReadOnlyList<string> ChangedPaths(Worktree worktree)
    {
        var output = Run(worktree.Path, worktree.Environment, "status", "--porcelain=v1", "-z", "--untracked-files=all", "--no-renames");
        return output.Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Where(entry => entry.Length > 3)
            .Select(entry => entry[3..])
            .ToList();
    }

    /// <summary>Every file in the worktree that git ignores.</summary>
    public static IReadOnlyList<string> IgnoredFiles(Worktree worktree) =>
        Run(worktree.Path, worktree.Environment, "ls-files", "--others", "--ignored", "--exclude-standard", "-z")
            .Split('\0', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Commits everything in the worktree. Returns null when there is nothing to commit.</summary>
    public static string? CommitAll(Worktree worktree, string message)
    {
        Run(worktree.Path, worktree.Environment, "add", "--all");
        if (Processes.Run("git", ["diff", "--cached", "--quiet"], worktree.Path, worktree.Environment).ExitCode == 0)
        {
            return null;
        }

        Run(worktree.Path, worktree.Environment, "-c", "commit.gpgsign=false", "commit", "--no-verify", "--message", message);
        return Run(worktree.Path, worktree.Environment, "rev-parse", "HEAD").Trim();
    }

    /// <summary>Commits one file, even where an ignore rule covers it.</summary>
    public static string CommitFile(Worktree worktree, string relativePath, string message)
    {
        Run(worktree.Path, worktree.Environment, "add", "--force", "--", relativePath);
        Run(worktree.Path, worktree.Environment, "-c", "commit.gpgsign=false", "commit", "--no-verify", "--message", message);
        return Run(worktree.Path, worktree.Environment, "rev-parse", "HEAD").Trim();
    }

    private static string Run(string directory, IReadOnlyDictionary<string, string>? environment, params string[] arguments)
    {
        var result = Processes.Run("git", arguments, directory, environment);
        if (result.ExitCode != 0)
        {
            throw new GitException($"git {string.Join(' ', arguments)} failed ({result.ExitCode}): {result.Output.Trim()}");
        }

        return result.Output;
    }

    /// <summary>
    /// Deletes a directory salon is done with. One a process still holds a file in, such as a test run that outlived
    /// its step, is left where it is: false is returned, and the next sweep of the task's worktrees takes it.
    /// </summary>
    public static bool Discard(string path, TimeSpan? wait = null)
    {
        var until = DateTime.UtcNow + (wait ?? TimeSpan.FromSeconds(3));
        while (true)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    DeleteDirectory(path);
                }

                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                if (DateTime.UtcNow >= until)
                {
                    return false;
                }

                Thread.Sleep(100);
            }
        }
    }

    /// <summary>Deletes a directory an agent may have written in. Links are removed, never followed.</summary>
    public static void DeleteDirectory(string path)
    {
        var directory = new DirectoryInfo(path);
        if (!directory.Attributes.HasFlag(FileAttributes.ReparsePoint))
        {
            foreach (var entry in directory.EnumerateFileSystemInfos())
            {
                if (entry is DirectoryInfo)
                {
                    DeleteDirectory(entry.FullName);
                }
                else
                {
                    if (!entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    {
                        entry.Attributes = FileAttributes.Normal;
                    }

                    entry.Delete();
                }
            }

        }

        directory.Attributes &= ~FileAttributes.ReadOnly;
        directory.Delete();
    }
}
