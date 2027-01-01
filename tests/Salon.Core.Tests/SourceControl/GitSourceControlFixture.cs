using System.Diagnostics;
using System.Globalization;
using Salon.Engine.Tests;
using Salon.SourceControl;

namespace Salon.Core.Tests.SourceControl;

/// <summary>
/// Makes real throwaway git repositories under a temp folder of its own, for the contract suite run against
/// <see cref="GitSourceControl"/>. Git is kept from the machine's configuration, signing keys and hooks.
/// </summary>
internal sealed class GitSourceControlFixture : ISourceControlFixture
{
    private static readonly string Isolation = Path.Combine(Path.GetTempPath(), "salon-sc-contract-git-config");

    // The hooks path is relative, so that each copy has an empty hooks folder of its own.
    private static readonly GitTemplate Template = new(folder =>
    {
        const string NoHooks = ".git/no-hooks";
        Git(folder, null, "init", "--quiet", "--initial-branch", "main");
        Git(folder, null, "config", "core.autocrlf", "false");
        Git(folder, null, "config", "core.hooksPath", NoHooks);
        Git(folder, null, "config", "commit.gpgsign", "false");
        Git(folder, null, "config", "tag.gpgsign", "false");
        Directory.CreateDirectory(Path.Combine(folder, NoHooks));
    });

    private readonly string _root = Path.Combine(Path.GetTempPath(), "salon-sc-contract-git", Guid.NewGuid().ToString("N"));
    private readonly GitSourceControl _git = new();
    private int _count;

    static GitSourceControlFixture()
    {
        // GitSourceControl starts git with this process's environment, so the isolation is the process's. An empty
        // configuration file stands for the person's own, and no system one is read.
        Directory.CreateDirectory(Isolation);
        var empty = Path.Combine(Isolation, "empty.gitconfig");
        if (!File.Exists(empty))
        {
            File.WriteAllText(empty, "");
        }

        Environment.SetEnvironmentVariable("GIT_CONFIG_GLOBAL", empty);
        Environment.SetEnvironmentVariable("GIT_CONFIG_SYSTEM", empty);
        Environment.SetEnvironmentVariable("GIT_CONFIG_NOSYSTEM", "1");
        Environment.SetEnvironmentVariable("GIT_TERMINAL_PROMPT", "0");
        Environment.SetEnvironmentVariable("GIT_OPTIONAL_LOCKS", "0");

        // A person's own commit is by whom the repository has configured, which these would stand in front of.
        foreach (var name in new[] { "GIT_AUTHOR_NAME", "GIT_AUTHOR_EMAIL", "GIT_COMMITTER_NAME", "GIT_COMMITTER_EMAIL" })
        {
            Environment.SetEnvironmentVariable(name, null);
        }
    }

    public ISourceControl SourceControl => _git;

    public string FirstBranch => "main";

    public string NewFolder(string name) => Path.Combine(_root, $"{name}-{++_count}");

    public string MakeRepository(IReadOnlyDictionary<string, string> files, Signature author)
    {
        var folder = NewFolder("repo");
        Template.CopyTo(folder);
        foreach (var (path, content) in files)
        {
            var full = Path.Combine(folder, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, content);
        }

        Git(folder, null, "add", "--all");
        Git(folder, Identity(author), "commit", "--quiet", "--no-verify", "--message", "First commit");
        return folder;
    }

    /// <summary>Git clones a submodule from a folder only where it is told that it may.</summary>
    private static readonly string[] FromFolders = ["-c", "protocol.file.allow=always"];

    /// <summary>
    /// Adds the repository in <paramref name="library"/> as a submodule of a checkout at <paramref name="path"/>,
    /// initialises it and those within it, and commits. Returns the commit.
    /// </summary>
    public string AddSubmodule(string repositoryFolder, string library, string path)
    {
        Git(repositoryFolder, null, [.. FromFolders, "submodule", "add", "--quiet", library, path]);
        Git(repositoryFolder, null, [.. FromFolders, "submodule", "update", "--quiet", "--init", "--recursive"]);
        return CommitStaged(repositoryFolder);
    }

    /// <summary>Writes a file into a checkout and commits everything changed there. Returns the commit.</summary>
    public string CommitFile(string repositoryFolder, string path, string content, string message = "Next")
    {
        File.WriteAllText(Path.Combine(repositoryFolder, path), content);
        Git(repositoryFolder, null, "add", "--all");
        return CommitStaged(repositoryFolder, message);
    }

    public string Head(string repositoryFolder) => Git(repositoryFolder, null, "rev-parse", "HEAD").Trim();

    /// <summary>What git's status lists in a checkout, with no setting to hide what is changed in a submodule.</summary>
    public string Status(string repositoryFolder) => Git(repositoryFolder, null, "status", "--porcelain", "--untracked-files=normal", "--ignore-submodules=none");

    /// <summary>Fetches from the folder a submodule was cloned from, after which what was committed there is pushed.</summary>
    public void Fetch(string repositoryFolder) => Git(repositoryFolder, null, "fetch", "--quiet", "--no-recurse-submodules", "origin");

    public void RemoveRemote(string repositoryFolder) => Git(repositoryFolder, null, "remote", "remove", "origin");

    /// <summary>Sets a value in a checkout's <c>.gitmodules</c> and commits it. Returns the commit.</summary>
    public string ConfigureModules(string repositoryFolder, string name, string value)
    {
        Git(repositoryFolder, null, "config", "--file", ".gitmodules", name, value);
        Git(repositoryFolder, null, "add", ".gitmodules");
        return CommitStaged(repositoryFolder);
    }

    /// <summary>Commits a pointer at <paramref name="path"/> to a commit nothing need hold. Returns the commit.</summary>
    public string CommitPointer(string repositoryFolder, string path, string pointed)
    {
        Git(repositoryFolder, null, "update-index", "--add", "--cacheinfo", $"160000,{pointed},{path}");
        return CommitStaged(repositoryFolder);
    }

    public void UpdateRef(string repositoryFolder, string name, string commit) => Git(repositoryFolder, null, "update-ref", name, commit);

    /// <summary>Every ref of a repository with the id it is at.</summary>
    public string Refs(string repositoryFolder) => Git(repositoryFolder, null, "for-each-ref", "--format=%(refname) %(objectname)");

    /// <summary>Removes every object that nothing holds.</summary>
    public void Gc(string repositoryFolder) => Git(repositoryFolder, null, "gc", "--quiet", "--prune=now");

    /// <summary>A commit's parents, author and message.</summary>
    public string Log(string repositoryFolder, string commit) => Git(repositoryFolder, null, "log", "-1", "--format=%P%n%an <%ae>%n%B", commit);

    public void Detach(string repositoryFolder) => Git(repositoryFolder, null, "checkout", "--quiet", "--detach");

    public void Checkout(string repositoryFolder, string branch) => Git(repositoryFolder, null, "checkout", "--quiet", branch);

    /// <summary>A linked working copy of a repository in <paramref name="folder"/>, with <paramref name="branch"/> checked out.</summary>
    public void AddWorktree(string repositoryFolder, string folder, string branch) => Git(repositoryFolder, null, "worktree", "add", "--quiet", folder, branch);

    /// <summary>Takes a submodule's files out of a checkout, which leaves its folder empty.</summary>
    public void Deinitialise(string repositoryFolder, string path) => Git(repositoryFolder, null, "submodule", "deinit", "--quiet", "--force", path);

    private static string CommitStaged(string repositoryFolder, string message = "Next")
    {
        Git(repositoryFolder, null, "commit", "--quiet", "--no-verify", "--message", message);
        return Git(repositoryFolder, null, "rev-parse", "HEAD").Trim();
    }

    public void ConfigureUserName(string repositoryFolder, string name) => Git(repositoryFolder, null, "config", "user.name", name);

    public void ConfigurePerson(string repositoryFolder, Signature person)
    {
        Git(repositoryFolder, null, "config", "user.name", person.Name);
        Git(repositoryFolder, null, "config", "user.email", person.Email);
    }

    public void Stage(string checkoutFolder, params string[] paths) => Git(checkoutFolder, null, ["add", "--all", "--", .. paths]);

    public void BeginMerge(string checkoutFolder, string commit)
    {
        try
        {
            Git(checkoutFolder, null, "merge", "--no-commit", "--no-ff", commit);
        }
        catch (InvalidOperationException) when (Git(checkoutFolder, null, "ls-files", "--unmerged").Length > 0)
        {
            // Stopped at its conflicts, which is a merge begun.
        }
    }

    public void Break(string repositoryFolder) => File.Delete(Path.Combine(repositoryFolder, ".git", "HEAD"));

    public IReadOnlyDictionary<string, string> PointingAt(string repositoryFolder) => new Dictionary<string, string>
    {
        ["GIT_DIR"] = Path.Combine(repositoryFolder, ".git"),
        ["GIT_WORK_TREE"] = repositoryFolder,
        ["GIT_INDEX_FILE"] = Path.Combine(repositoryFolder, ".git", "index"),
    };

    public string AnswerIn(string folder, IReadOnlyDictionary<string, string> environment)
    {
        var variables = new Dictionary<string, string>(environment);
        return Git(folder, variables, "rev-parse", "--absolute-git-dir", "--show-toplevel") + Git(folder, variables, "ls-files");
    }

    /// <summary>Sets a configuration value of a repository the fixture made.</summary>
    public void Configure(string repositoryFolder, string name, string value) => Git(repositoryFolder, null, "config", name, value);

    /// <summary>
    /// A merge of a commit that adds a file, stopped before it is committed: the checkout's files other than the new one
    /// and the branch are as they were, and git has a merge under way.
    /// </summary>
    public void LeaveUnderWay(string repositoryFolder)
    {
        var who = new Signature("Fixture", "fixture@example.test");
        var head = Git(repositoryFolder, null, "rev-parse", "HEAD").Trim();
        var blob = Git(repositoryFolder, null, "hash-object", "-w", "--stdin", "--", "left under way\n").Trim();
        var index = Path.Combine(_root, $"index-{++_count}");
        var environment = Identity(who);
        environment["GIT_INDEX_FILE"] = index;
        Git(repositoryFolder, environment, "read-tree", head);
        Git(repositoryFolder, environment, "update-index", "--add", "--cacheinfo", $"100644,{blob},under-way.txt");
        var tree = Git(repositoryFolder, environment, "write-tree").Trim();
        File.Delete(index);
        var side = Git(repositoryFolder, Identity(who), "commit-tree", tree, "-p", head, "-m", "Side").Trim();
        Git(repositoryFolder, Identity(who), "merge", "--no-commit", "--no-ff", side);
    }

    /// <summary>Moving a branch leaves git's index as it was; the files were written by hand, so the index is made to match the commit.</summary>
    public string CommitByHand(string repositoryFolder, string parent, string message, Signature author, DateTimeOffset? at = null)
    {
        var environment = Identity(author);
        if (at is { } made)
        {
            environment["GIT_COMMITTER_DATE"] = made.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture);
        }

        return Git(repositoryFolder, environment, "commit-tree", $"{parent}^{{tree}}", "-p", parent, "-m", message).Trim();
    }

    public void SettleCheckout(string repositoryFolder) => Git(repositoryFolder, null, "reset", "--quiet");

    /// <summary>Commits a link (a git symbolic link entry) at <paramref name="path"/> on top of <paramref name="parent"/>, without making one on disk. Returns the commit.</summary>
    public string CommitLink(string repositoryFolder, string parent, string path, string target)
    {
        var who = new Signature("Fixture", "fixture@example.test");
        var blob = Git(repositoryFolder, null, "hash-object", "-w", "--stdin", "--", target).Trim();
        var index = Path.Combine(_root, $"index-{++_count}");
        var environment = Identity(who);
        environment["GIT_INDEX_FILE"] = index;
        Git(repositoryFolder, environment, "read-tree", parent);
        Git(repositoryFolder, environment, "update-index", "--add", "--cacheinfo", $"120000,{blob},{path}");
        var tree = Git(repositoryFolder, environment, "write-tree").Trim();
        File.Delete(index);
        return Git(repositoryFolder, Identity(who), "commit-tree", tree, "-p", parent, "-m", "A link").Trim();
    }

    public void Dispose()
    {
        if (!Directory.Exists(_root))
        {
            return;
        }

        for (var attempt = 0; ; attempt++)
        {
            try
            {
                Clear(new DirectoryInfo(_root));
                return;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException && attempt < 20)
            {
                Thread.Sleep(100);
            }
        }
    }

    /// <summary>Git leaves read-only files in its folders. Links are removed and never followed.</summary>
    private static void Clear(DirectoryInfo directory)
    {
        if (!directory.Attributes.HasFlag(FileAttributes.ReparsePoint))
        {
            foreach (var entry in directory.EnumerateFileSystemInfos())
            {
                if (entry is DirectoryInfo child)
                {
                    Clear(child);
                }
                else
                {
                    entry.Attributes = FileAttributes.Normal;
                    entry.Delete();
                }
            }
        }

        directory.Attributes &= ~FileAttributes.ReadOnly;
        directory.Delete();
    }

    private static Dictionary<string, string> Identity(Signature who) => new()
    {
        ["GIT_AUTHOR_NAME"] = who.Name,
        ["GIT_AUTHOR_EMAIL"] = who.Email,
        ["GIT_COMMITTER_NAME"] = who.Name,
        ["GIT_COMMITTER_EMAIL"] = who.Email,
    };

    private static Dictionary<string, string> Identity() => Identity(new Signature("Fixture", "fixture@example.test"));

    /// <summary>Runs git in <paramref name="folder"/>; the standard input, when the last argument follows <c>--stdin</c>, is that argument.</summary>
    private static string Git(string folder, IReadOnlyDictionary<string, string>? environment, params string[] arguments)
    {
        var stdin = arguments.Contains("--stdin") && arguments[^2] == "--" ? arguments[^1] : null;
        var info = GitProgram.Installed.StartInfo();
        info.WorkingDirectory = folder;
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        info.RedirectStandardInput = true;
        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        foreach (var argument in stdin is null ? arguments : arguments[..^2])
        {
            info.ArgumentList.Add(argument);
        }

        foreach (var (key, value) in environment ?? new Dictionary<string, string>())
        {
            info.Environment[key] = value;
        }

        // Every call has an identity to commit with, whoever the person is.
        foreach (var (key, value) in Identity())
        {
            info.Environment.TryAdd(key, value);
        }

        using var process = Process.Start(info)!;
        if (stdin is not null)
        {
            process.StandardInput.Write(stdin);
        }

        process.StandardInput.Close();
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0
            ? output
            : throw new InvalidOperationException($"git {string.Join(' ', arguments)} in {folder} failed ({process.ExitCode}): {output}{error.Result}");
    }
}
