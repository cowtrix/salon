using System.Globalization;
using System.Text;

namespace Salon.SourceControl;

/// <summary>Source control through the <c>git</c> executable.</summary>
public sealed class GitSourceControl : ISourceControl
{
    private readonly GitProcess _git;

    public GitSourceControl() => _git = new GitProcess();

    internal GitSourceControl(Func<IReadOnlyList<string>, GitResult?> intercept) => _git = new GitProcess(intercept);

    internal static readonly IReadOnlyList<string> Variables = ["GIT_DIR", "GIT_WORK_TREE", "GIT_INDEX_FILE"];

    public IReadOnlyList<string> RepositoryVariables => Variables;

    // Looked for and not asked of git, which cannot say it of a repository it cannot read, or where it is not there to ask.
    public bool BelongsToRepository(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return false;
        }

        for (var at = new DirectoryInfo(Path.GetFullPath(folder)); at is not null; at = at.Parent)
        {
            if (Path.Exists(Path.Combine(at.FullName, ".git")))
            {
                return true;
            }
        }

        return false;
    }

    public IRepository Open(string folder, Signature author)
    {
        if (!Directory.Exists(folder))
        {
            throw new SourceControlException($"'{folder}' is not a folder.");
        }

        var found = _git.Run(["rev-parse", "--path-format=absolute", "--show-toplevel", "--git-dir", "--git-common-dir"], folder);
        var lines = found.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (found.ExitCode != 0 || lines.Length < 3)
        {
            throw new SourceControlException($"'{folder}' is not inside a git repository.");
        }

        var root = Normalise(lines[0]);
        var own = Normalise(lines[1]);
        var shared = Normalise(lines[2]);
        var main = root;
        if (!GitRepository.SamePath(own, shared))
        {
            main = Path.GetFileName(shared) == ".git" ? Path.GetDirectoryName(shared)! : shared;
        }

        return new GitRepository(_git, author, root, main, shared);
    }

    private static string Normalise(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
}

internal sealed class GitRepository(GitProcess git, Signature author, string root, string main, string commonDirectory) : IRepository
{
    private const string NoCommit = "0000000000000000000000000000000000000000";

    private const string SalonStart = "salon: ";

    private static readonly StringComparison PathComparison =
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>Where main-checkout work is run: the main checkout's folder, or the opened checkout's when that is gone.</summary>
    private readonly string _main = Directory.Exists(main) ? main : root;

    public string RootFolder => root;

    public string MainRootFolder => main;

    public string SharedFolder
    {
        get
        {
            try
            {
                if (!Directory.Exists(commonDirectory))
                {
                    throw new SourceControlException($"Git could not say where the repository at {root} keeps its own files.");
                }

                var folder = Path.Combine(commonDirectory, "salon");
                Directory.CreateDirectory(folder);
                return folder;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                throw new SourceControlException($"The repository at {root} keeps its own files where salon cannot use them: {e.Message}");
            }
        }
    }

    public static bool SamePath(string left, string right) => string.Equals(left, right, PathComparison);

    /// <summary>Full commit ids this instance has returned, so that asking for one again needs no <c>rev-parse</c>.</summary>
    private readonly HashSet<string> _given = [];

    /// <summary>Most ids kept in <see cref="_given"/>; at that many it starts again empty, which only costs a <c>rev-parse</c>.</summary>
    private const int MostGiven = 4096;

    private string Given(string id)
    {
        if (id.Length == 40 && id.All(Uri.IsHexDigit))
        {
            lock (_given)
            {
                if (_given.Count >= MostGiven)
                {
                    _given.Clear();
                }

                _given.Add(id.ToLowerInvariant());
            }
        }

        return id;
    }

    private bool WasGiven(string name)
    {
        if (name.Length != 40 || !name.All(char.IsAsciiHexDigitLower))
        {
            return false;
        }

        lock (_given)
        {
            return _given.Contains(name);
        }
    }

    public string Head() => Given(Must(_main, null, "rev-parse", "--verify", "HEAD^{commit}").Trim());

    public string? CheckedOutBranch()
    {
        var result = git.Run(["symbolic-ref", "--quiet", "--short", "HEAD"], _main);
        return result.ExitCode == 0 ? result.Stdout.Trim() : null;
    }

    public string ResolveBranch(string branch)
    {
        var result = git.Run(["rev-parse", "--verify", "--quiet", $"refs/heads/{branch}^{{commit}}"], _main);
        return result.ExitCode == 0 ? Given(result.Stdout.Trim()) : throw new SourceControlException($"There is no branch '{branch}'.");
    }

    public bool BranchExists(string branch) =>
        git.Run(["rev-parse", "--verify", "--quiet", $"refs/heads/{branch}"], _main).ExitCode == 0;

    public IReadOnlyDictionary<string, string> BranchTips()
    {
        var tips = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in Must(_main, null, "for-each-ref", "--format=%(refname:strip=2) %(objectname)", "refs/heads/").Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            // A branch name holds no space, so the last one parts the commit.
            var line2 = line.Trim();
            var space = line2.LastIndexOf(' ');
            if (space > 0)
            {
                tips[line2[..space]] = Given(line2[(space + 1)..]);
            }
        }

        return tips;
    }

    public void CreateBranch(string branch, string commit)
    {
        var id = Resolve(commit);
        Must(_main, null, "update-ref", $"refs/heads/{branch}", id, NoCommit);
    }

    public void AdvanceBranch(string branch, string commit, string expected)
    {
        var id = Resolve(commit);
        var was = TryResolve(expected) ?? throw new SourceControlException($"There is no commit '{expected}'.");
        Must(_main, null, "update-ref", $"refs/heads/{branch}", id, was);
    }

    public bool DeleteBranch(string branch, string expected)
    {
        if (TryResolve(expected) is not { } was)
        {
            return false;
        }

        return git.Run(["update-ref", "-d", $"refs/heads/{branch}", was], _main).ExitCode == 0;
    }

    public string Tag(string name, string commit)
    {
        var id = Resolve(commit);
        for (var n = 1; ; n++)
        {
            var tag = n == 1 ? name : $"{name}-{n}";
            var at = git.Run(["rev-parse", "--verify", "--quiet", $"refs/tags/{tag}^{{commit}}"], _main);
            if (at.ExitCode == 0 && at.Stdout.Trim() == id)
            {
                return tag;
            }

            if (at.ExitCode != 0)
            {
                Must(_main, null, "update-ref", $"refs/tags/{tag}", id, NoCommit);
                return tag;
            }
        }
    }

    // Filtered here: a pattern of git's matches whole parts of a name, or stops a star at a slash.
    public IReadOnlyList<string> TagsBeginning(string prefix) =>
        [.. Must(_main, null, "for-each-ref", "--format=%(refname:strip=2)", "refs/tags/")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(tag => tag.StartsWith(prefix, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)];

    public CommitInfo Describe(string commit) =>
        Log(commit, 1) is [var entry] ? entry.Info : throw new SourceControlException($"Git gave no description of commit '{commit}'.");

    public IReadOnlyList<LogEntry> Log(string from, int count)
    {
        var id = Resolve(from);
        // A count below nought is no limit to git.
        var parts = Must(_main, null, "log", "--first-parent", $"--max-count={Math.Max(count, 0)}", "-z", "--format=%H%x00%P%x00%an%x00%ae%x00%cI%x00%B", id, "--")
            .Split('\0');
        var entries = new List<LogEntry>();
        for (var at = 0; at + 5 < parts.Length; at += 6)
        {
            // Git's own subject joins the lines of the first paragraph; the contract's is the first line alone.
            var signature = new Signature(parts[at + 2], parts[at + 3]);
            var subject = parts[at + 5].TrimStart('\n', '\r').Split('\n')[0].TrimEnd('\r');
            entries.Add(new LogEntry(parts[at], new CommitInfo(
                parts[at + 1].Split(' ', StringSplitOptions.RemoveEmptyEntries),
                signature,
                subject,
                signature == author && subject.StartsWith(SalonStart, StringComparison.Ordinal),
                DateTimeOffset.Parse(parts[at + 4], CultureInfo.InvariantCulture))));
        }

        return entries;
    }

    public bool Carries(string commit, CommitMessage message)
    {
        var text = Text(message);
        var parts = Must(_main, null, "log", "--max-count=1", "--format=%an%x00%ae%x00%B", Resolve(commit), "--").Split('\0');
        return parts.Length == 3 && new Signature(parts[0], parts[1]) == author && parts[2].TrimEnd('\n', '\r') == text;
    }

    public string? ResolveCommit(string name) => TryResolve(name);

    public bool HasCommit(string commit) =>
        IsFullId(commit) && string.Equals(Find(commit), commit, StringComparison.OrdinalIgnoreCase);

    // Only a commit's own line ends so: a tree, a blob and a tag say their type, and what is not there says "missing".
    public IReadOnlySet<string> Present(IReadOnlyCollection<string> commits) =>
        Told(commits, "cat-file", "--batch-check=%(objectname) %(objecttype)")
            .Where(line => line.EndsWith(" commit", StringComparison.Ordinal))
            .Select(line => line[..line.IndexOf(' ')])
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    // --ignore-missing is read before --stdin, so that it stands for the ids given there.
    public IReadOnlySet<string> Behind(IReadOnlyCollection<string> commits) =>
        Told(commits, "rev-list", "--ignore-missing", "--stdin").ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>What git says of the full ids among these, given on its standard input: a thousand do not fit a command line.</summary>
    private string[] Told(IReadOnlyCollection<string> commits, params string[] arguments)
    {
        var ids = string.Concat(commits.Where(IsFullId).Select(id => id + "\n"));
        if (ids.Length == 0)
        {
            return [];
        }

        var result = git.Run(arguments, _main, input: ids);
        return result.ExitCode == 0
            ? result.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : throw Failed(arguments, result);
    }

    public string AncestryRecords()
    {
        try
        {
            // Replaced commits are refs: each a file, packed into packed-refs, or in the tables of the reftable format.
            var replaced = new DirectoryInfo(Path.Combine(commonDirectory, "refs", "replace"));
            var records = new[] { "shallow", "info/grafts", "packed-refs", "reftable/tables.list" }
                .Select(name => new FileInfo(Path.Combine(commonDirectory, name)))
                .Concat(replaced.Exists ? replaced.GetFiles().OrderBy(file => file.Name, StringComparer.Ordinal) : Enumerable.Empty<FileInfo>());
            return string.Join('\n', records.Where(file => file.Exists).Select(file => $"{file.FullName} {file.Length} {file.LastWriteTimeUtc.Ticks}"));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new SourceControlException($"The records of ancestry of the repository at {root} could not be read: {e.Message}");
        }
    }

    public bool IsAncestor(string commit, string of)
    {
        if (Find(commit) is not { } a || Find(of) is not { } b)
        {
            return false;
        }

        string[] arguments = ["merge-base", "--is-ancestor", a, b];
        var result = git.Run(arguments, _main);
        return result.ExitCode switch
        {
            0 => true,
            1 => false,
            _ => throw Failed(arguments, result),
        };
    }

    public IReadOnlyList<string>? Conflicts(string ours, string theirs)
    {
        var (a, b) = (Resolve(ours), Resolve(theirs));
        var result = git.Run(["merge-tree", "--write-tree", "--name-only", "--no-messages", "-z", a, b], _main);
        return result.ExitCode switch
        {
            0 => [],
            1 => [.. result.Stdout.Split('\0', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Skip(1).Distinct()],
            _ => null,
        };
    }

    public IReadOnlyList<string> PathsChanged(string from, string to)
    {
        var (a, b) = (Resolve(from), Resolve(to));
        return [.. Must(_main, null, "diff", "--name-only", "-z", "--no-renames", "--no-relative", "--ignore-submodules=none", a, b, "--")
            .Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Order(StringComparer.Ordinal)];
    }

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

        return Must(_main, null, "ls-files", "--unmerged").Trim().Length > 0 ? "paths left unmerged" : null;
    }

    public bool HasUncommittedChanges() =>
        Must(_main, null, "status", "--porcelain=v1", "--untracked-files=normal").Trim().Length > 0;

    public IReadOnlyList<string> UncommittedPaths() =>
        [.. Must(_main, null, "-c", "core.quotepath=false", "status", "--porcelain=v1", "-z", "--untracked-files=all", "--no-renames")
            .Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Where(entry => entry.Length > 3)
            .Select(entry => entry[3..])
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)];

    public string? Merge(string commit, CommitMessage message)
    {
        var text = Text(message);
        if (UnderWay() is { } already)
        {
            return $"The repository has {already} under way.";
        }

        if (TryResolve(commit) is not { } id)
        {
            return $"There is no commit '{commit}' to merge.";
        }

        // The options are spelled out so that none set for the branch in the person's configuration leaves the merge unmade.
        var result = git.Run(
            ["-c", "commit.gpgsign=false", "merge", "--strategy=ort", "--commit", "--no-squash", "--no-autostash", "--no-verify", "--no-edit", "--no-log", "--cleanup=verbatim", "-m", text, id],
            _main,
            Identity());
        if (result.ExitCode == 0 && IsAncestor(id, "HEAD"))
        {
            return null;
        }

        // Nothing was under way before, so a merge found now is the one begun here.
        if (Holds("MERGE_HEAD"))
        {
            git.Run(["merge", "--abort"], _main);
        }

        return result.ExitCode == 0 ? "git said it merged, and the commit is not in what is checked out." : result.Output.Trim();
    }

    public string? CommitStaged(CommitMessage message)
    {
        var text = CommitRenderer.Render(message, CommitBy.Hand);
        if (!Holds("MERGE_HEAD", root) && git.Run(["diff", "--cached", "--quiet", "--ignore-submodules=none"], root).ExitCode == 0)
        {
            return null;
        }

        // No identity, hook or signing option of salon's: the commit is the person's, made as their configuration says.
        var result = git.Run(["commit", "--cleanup=verbatim", "--message", text], root);
        if (result.ExitCode != 0)
        {
            throw new SourceControlException($"The commit was not made: {result.Output.Trim()}");
        }

        return Must(root, null, "rev-parse", "HEAD").Trim();
    }

    public string? CommitMainFile(string relativePath, CommitMessage message)
    {
        var text = Text(message);
        if (!File.Exists(Path.Combine(_main, relativePath)))
        {
            throw new SourceControlException($"There is no file '{relativePath}' in the main checkout.");
        }

        var added = Must(_main, null, "--literal-pathspecs", "ls-files", "--", relativePath).Trim().Length == 0;
        if (added)
        {
            Must(_main, null, "--literal-pathspecs", "add", "--", relativePath);
        }
        else if (git.Run(["--literal-pathspecs", "diff", "--quiet", "HEAD", "--", relativePath], _main).ExitCode == 0)
        {
            return null;
        }

        var result = git.Run(
            ["--literal-pathspecs", "-c", "commit.gpgsign=false", "commit", "--no-verify", "--cleanup=verbatim", "--only", "--message", text, "--", relativePath],
            _main,
            Identity());
        if (result.ExitCode != 0)
        {
            if (added)
            {
                git.Run(["--literal-pathspecs", "rm", "--cached", "--quiet", "--force", "--", relativePath], _main);
            }

            throw new SourceControlException($"The commit was not made: {result.Output.Trim()}");
        }

        return Head();
    }

    public string? MergeCommits(string ours, string theirs, CommitMessage message)
    {
        var text = Text(message);
        var (a, b) = (Resolve(ours), Resolve(theirs));
        if (IsAncestor(b, a))
        {
            return a;
        }

        if (IsAncestor(a, b))
        {
            return b;
        }

        var tree = git.Run(["merge-tree", "--write-tree", "--no-messages", a, b], _main);
        return tree.ExitCode == 0
            ? Must(_main, Identity(), "-c", "commit.gpgsign=false", "commit-tree", tree.Stdout.Trim(), "-p", a, "-p", b, "-m", text).Trim()
            : null;
    }

    public string? MergeMarked(string ours, string theirs, CommitMessage message)
    {
        var text = Text(message);
        var (a, b) = (Resolve(ours), Resolve(theirs));
        var tree = git.Run(["merge-tree", "--write-tree", "--no-messages", a, b], _main);
        return tree.ExitCode == 1 && tree.Stdout.Split('\n', 2)[0].Trim() is { Length: > 0 } marked
            ? Must(_main, Identity(), "-c", "commit.gpgsign=false", "commit-tree", marked, "-p", a, "-p", b, "-m", text).Trim()
            : null;
    }

    public string CommitAs(string files, IReadOnlyList<string> parents, CommitMessage message)
    {
        var text = Text(message);
        var tree = $"{Resolve(files)}^{{tree}}";
        string[] under = [.. parents.SelectMany(parent => new[] { "-p", Resolve(parent) })];
        return Must(_main, Identity(), ["-c", "commit.gpgsign=false", "commit-tree", tree, .. under, "-m", text]).Trim();
    }

    public string? FastForward(string commit)
    {
        if (UnderWay() is { } already)
        {
            return $"The repository has {already} under way.";
        }

        if (TryResolve(commit) is not { } id)
        {
            return $"There is no commit '{commit}' to move to.";
        }

        // --ff-only stands over merge.ff; the rest are spelled out for the same reason as in Merge.
        var result = git.Run(["merge", "--ff-only", "--no-squash", "--no-autostash", "--no-verify-signatures", id], _main);
        if (result.ExitCode == 0 && IsAncestor(id, "HEAD"))
        {
            return null;
        }

        return result.ExitCode == 0 ? "git said it moved, and the commit is not in what is checked out." : result.Output.Trim();
    }

    // A submodule's entry names a commit this repository need not hold, so it is nothing that is there. No path at all
    // is the top of the commit. A leading "./" is from the top too, and a trailing slash names a folder only.
    public bool FileExistsAt(string commit, string path)
    {
        if (Find(commit, trustGiven: true) is not { } id)
        {
            return false;
        }

        var named = path.StartsWith("./", StringComparison.Ordinal) ? path[2..] : path;
        if (named.Length == 0)
        {
            return Find(id) is not null;
        }

        // ls-tree lists what is in a folder named with a slash, not the folder.
        var folder = named.Length > 1 && named.EndsWith('/');
        return Entry(id, folder ? named[..^1] : named) is { } entry
            && !entry.StartsWith("160000", StringComparison.Ordinal)
            && (!folder || entry.StartsWith("040000", StringComparison.Ordinal));
    }

    public string? ReadFileAt(string commit, string path)
    {
        if (Find(commit, trustGiven: true) is not { } id || path.Length == 0
            || Entry(id, path) is not { } entry || !entry.StartsWith("100", StringComparison.Ordinal))
        {
            return null;
        }

        string[] arguments = ["cat-file", "blob", $"{id}:{path}"];
        var content = git.Run(arguments, _main);
        return content.ExitCode == 0 ? content.Stdout : Find(id) is null ? null : throw Failed(arguments, content);
    }

    /// <summary>
    /// The entry of a commit's tree at exactly this path, "&lt;mode&gt; &lt;type&gt; &lt;id&gt;\t&lt;path&gt;", and null
    /// where there is none. ls-tree succeeds for a path that is not there, so a failure of git is told apart from that.
    /// </summary>
    private string? Entry(string id, string path)
    {
        // No commit holds such a path, and git fails for one that leads out of the repository.
        if (Path.IsPathRooted(path) || path.Split('/', Path.DirectorySeparatorChar).Contains(".."))
        {
            return null;
        }

        string[] arguments = ["--literal-pathspecs", "ls-tree", "-z", id, "--", path];
        var result = git.Run(arguments, _main);
        if (result.ExitCode != 0)
        {
            return Find(id) is null ? null : throw Failed(arguments, result);
        }

        var entry = result.Stdout.TrimEnd('\0');
        return entry.EndsWith($"\t{path}", StringComparison.Ordinal) ? entry : null;
    }

    /// <summary>
    /// Two runs of <c>cat-file --batch</c> for all the files: one for the commits and the folders on the way to each
    /// file, one for the files' content. git gives no mode with an object, so that a link would pass for a file: the
    /// mode is read from the folder's tree. A file whose commit or folder cannot be named on a line of its own is read
    /// by <see cref="ReadFileAt"/>.
    /// </summary>
    public IReadOnlyList<string?> ReadFilesAt(IReadOnlyList<(string Commit, string Path)> files)
    {
        var answers = new string?[files.Count];
        var together = new List<(int Index, string Commit, string[] Parts)>();
        for (var index = 0; index < files.Count; index++)
        {
            var (commit, path) = files[index];
            var parts = path.Split('/');

            // A tree holds no entry with an empty name, "." or "..", and git takes such a path for another one.
            if (commit.Length == 0 || commit[0] == '-' || Path.IsPathRooted(path) || parts.Any(part => part is "" or "." or "..")
                || (Path.DirectorySeparatorChar != '/' && path.Contains(Path.DirectorySeparatorChar)))
            {
                continue;
            }

            // ':' parts the commit from the folder, so a commit's name that has one cannot be followed by another.
            if (commit.AsSpan().ContainsAny("\n\r\0:") || parts[..^1].Any(part => part.AsSpan().ContainsAny("\n\r\0")))
            {
                answers[index] = ReadFileAt(commit, path);
                continue;
            }

            together.Add((index, commit, parts));
        }

        static string CommitName(string commit) => $"{commit}^{{commit}}";
        static string FolderName(string commit, string[] parts, int depth) => $"{CommitName(commit)}:{string.Join('/', parts.Take(depth))}";

        var found = Objects([.. together.SelectMany(file => Enumerable.Range(0, file.Parts.Length)
            .Select(depth => FolderName(file.Commit, file.Parts, depth))
            .Prepend(CommitName(file.Commit))).Distinct()]);
        var blobs = new List<(int Index, string Id)>();
        foreach (var (index, commit, parts) in together)
        {
            if (found[CommitName(commit)] is null)
            {
                continue;
            }

            for (var depth = 0; depth < parts.Length; depth++)
            {
                var name = FolderName(commit, parts, depth);
                if (found[name] is not { Type: "tree" } tree)
                {
                    throw new SourceControlException($"git has the commit '{commit}' and does not give the folder '{name}' of it.");
                }

                if (EntryOf(tree.Content, parts[depth], tree.Id.Length / 2) is not { } entry)
                {
                    break;
                }

                if (depth == parts.Length - 1)
                {
                    if (entry.Mode.StartsWith("100", StringComparison.Ordinal))
                    {
                        blobs.Add((index, entry.Id));
                    }
                }
                else if (entry.Mode.TrimStart('0') != "40000")
                {
                    break;
                }
            }
        }

        var contents = Objects([.. blobs.Select(blob => blob.Id).Distinct()]);
        foreach (var (index, id) in blobs)
        {
            if (contents[id] is not { Type: "blob" } blob)
            {
                throw new SourceControlException($"git names the file '{files[index].Path}' and does not give its content, '{id}'.");
            }

            // Read as GitProcess reads what git says: UTF-8, without a byte order mark.
            using var reader = new StreamReader(new MemoryStream(blob.Content), Encoding.UTF8);
            answers[index] = reader.ReadToEnd();
        }

        return answers;
    }

    /// <summary>The objects git knows by these names, all asked in one run of it; null for a name it finds none by.</summary>
    private Dictionary<string, (string Id, string Type, byte[] Content)?> Objects(IReadOnlyList<string> names)
    {
        var found = new Dictionary<string, (string Id, string Type, byte[] Content)?>(StringComparer.Ordinal);
        if (names.Count == 0)
        {
            return found;
        }

        string[] arguments = ["cat-file", "--batch"];
        var (exitCode, output, error) = git.RunForBytes(arguments, _main, string.Concat(names.Select(name => name + "\n")));
        if (exitCode != 0)
        {
            throw Failed(arguments, new GitResult(exitCode, error, ""));
        }

        var at = 0;
        foreach (var name in names)
        {
            var end = Array.IndexOf(output, (byte)'\n', at);
            if (end < 0)
            {
                throw new SourceControlException($"git {string.Join(' ', arguments)} said nothing of '{name}': {error.Trim()}");
            }

            // "<id> <type> <size>" with the content after it, or the name or id and a word that says why there is none.
            var header = Encoding.UTF8.GetString(output, at, end - at).Split(' ');
            at = end + 1;
            if (header.Length != 3 || !int.TryParse(header[2], NumberStyles.None, CultureInfo.InvariantCulture, out var size))
            {
                found[name] = null;
                continue;
            }

            if (size >= output.Length - at)
            {
                throw new SourceControlException($"git {string.Join(' ', arguments)} broke off in '{name}': {error.Trim()}");
            }

            found[name] = (header[0], header[1], output[at..(at + size)]);
            at += size + 1;
        }

        return found;
    }

    /// <summary>
    /// The entry of this name in a tree object, which holds one after another "&lt;mode&gt; &lt;name&gt;", a zero byte
    /// and the bytes of an id.
    /// </summary>
    private static (string Mode, string Id)? EntryOf(byte[] tree, string name, int idLength)
    {
        var wanted = Encoding.UTF8.GetBytes(name);
        for (var rest = tree.AsSpan(); !rest.IsEmpty;)
        {
            var space = rest.IndexOf((byte)' ');
            var end = rest.IndexOf((byte)0);
            if (rest[(space + 1)..end].SequenceEqual(wanted))
            {
                return (Encoding.ASCII.GetString(rest[..space]), Convert.ToHexStringLower(rest.Slice(end + 1, idLength)));
            }

            rest = rest[(end + 1 + idLength)..];
        }

        return null;
    }

    public CommittedFile? ReadFileWithin(string commit, string path, int limit)
    {
        if (TryResolve(commit, trustGiven: true) is not { } id || path.Length == 0)
        {
            return null;
        }

        // "<mode> <type> <id> <size>\t<path>", the size padded with spaces.
        var entry = git.Run(["ls-tree", "-z", "-l", id, "--", path], _main);
        if (entry.ExitCode != 0 || entry.Stdout.TrimEnd('\0').Split('\t', 2) is not [var about, var named]
            || named != path || !about.StartsWith("100", StringComparison.Ordinal))
        {
            return null;
        }

        var fields = about.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var size = long.Parse(fields[3], CultureInfo.InvariantCulture);
        if (size > limit)
        {
            return new(size, null);
        }

        var content = git.RunForBytes(["cat-file", "blob", fields[2]], _main);
        return content.ExitCode == 0 ? new(size, content.Stdout) : null;
    }

    public IReadOnlyList<string> ListFilesAt(string commit, string folder)
    {
        if (Find(commit) is not { } id || folder.Trim('/') is not { Length: > 0 } clean)
        {
            return [];
        }

        // Each entry is "<mode> <type> <id>\t<path>".
        return [.. Must(_main, null, "--literal-pathspecs", "ls-tree", "-z", id, "--", clean + "/")
            .Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Select(entry => entry.Split('\t', 2))
            .Where(entry => entry[0].Split(' ')[1] != "tree" && entry[1].StartsWith(clean + "/", StringComparison.Ordinal))
            .Select(entry => entry[1])
            .Order(StringComparer.Ordinal)];
    }

    public IReadOnlyList<string> ListFilesUnder(string commit, string folder)
    {
        if (Find(commit) is not { } id)
        {
            return [];
        }

        var clean = folder.Trim('/');

        // No commit holds such a folder, and git fails for one that leads out of the repository.
        if (Path.IsPathRooted(clean) || clean.Split('/', Path.DirectorySeparatorChar).Contains(".."))
        {
            return [];
        }

        var prefix = clean.Length == 0 ? "" : clean + "/";
        string[] within = prefix.Length == 0 ? [] : [prefix];
        return [.. Must(_main, null, ["--literal-pathspecs", "ls-tree", "-r", "-z", id, "--", .. within])
            .Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Select(entry => entry.Split('\t', 2)[1])
            .Where(path => path.StartsWith(prefix, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)];
    }

    public string UserName()
    {
        var result = git.Run(["config", "user.name"], _main);
        return result.ExitCode == 0 ? result.Stdout.Trim() : "";
    }

    public void WriteDiff(string from, string to, string file)
    {
        var (a, b) = (Resolve(from), Resolve(to));
        Difference(a, b, Path.GetFullPath(file));
    }

    public string? ReadDiff(string from, string to)
    {
        if (TryResolve(from) is not { } a || TryResolve(to) is not { } b)
        {
            return null;
        }

        try
        {
            return Difference(a, b, null);
        }
        catch (SourceControlException)
        {
            return null;
        }
    }

    /// <summary>
    /// The difference between two commits: written to <paramref name="file"/> where one is given, and returned where not.
    /// Git holds renames and copies to one likeness, so no one run gives exact copies and also renames of edited files.
    /// And where it looks for copies, it can take a file that is still there for a moved file's source.
    /// So unchanged moves are found first, then copies among the other new files, and last the renames without the copies.
    /// </summary>
    private string Difference(string from, string to, string? file)
    {
        // Spelled out so that no setting of the person's has a say.
        string[] diff = ["diff", "--no-color", "--no-ext-diff", "--no-textconv", "--src-prefix=a/", "--dst-prefix=b/", "-l0"];
        string[] copying = [.. diff, "--find-copies=100%", "--find-copies-harder", "--no-rename-empty", "--diff-filter=CR"];
        string[] output = file is null ? [] : [$"--output={file}"];

        // An index of its own holds the second commit without the paths a run is to leave out.
        var index = Path.Combine(Path.GetTempPath(), $"salon-diff-{Guid.NewGuid():N}");
        var environment = new Dictionary<string, string> { ["GIT_INDEX_FILE"] = index };
        string Compare(string[] without, params string[] arguments)
        {
            if (without.Length == 0)
            {
                return Must(_main, null, [.. arguments, from, to, "--"]);
            }

            Must(_main, environment, "read-tree", to);
            foreach (var batch in without.Chunk(50))
            {
                Must(_main, environment, ["update-index", "--force-remove", "--", .. batch]);
            }

            return Must(_main, environment, [.. arguments, "--cached", from, "--"]);
        }

        string[] NewPaths(string[] without, string[] arguments) =>
            Compare(without, [.. arguments, "--name-only", "-z"]).Split('\0', StringSplitOptions.RemoveEmptyEntries);

        try
        {
            var moved = NewPaths([], [.. diff, "--find-renames=100%", "--diff-filter=R"]);
            var copied = NewPaths(moved, copying);

            // With the moved files' new paths left out, git calls one copy of each moved file its rename. These sections
            // have no content lines, so only headers can read so.
            var copies = copied.Length == 0
                ? ""
                : Compare(moved, copying)
                    .Replace("\nrename from ", "\ncopy from ", StringComparison.Ordinal)
                    .Replace("\nrename to ", "\ncopy to ", StringComparison.Ordinal);
            var rest = Compare(copied, [.. diff, "--find-renames", .. output]);
            if (file is null)
            {
                return rest + copies;
            }

            try
            {
                File.AppendAllText(file, copies);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                throw new SourceControlException($"The file '{file}' cannot be written: {e.Message}");
            }

            return "";
        }
        finally
        {
            File.Delete(index);
        }
    }

    public void Export(string commit, string folder) => WriteFiles(_main, Resolve(commit), Path.GetFullPath(folder));

    /// <summary>
    /// Writes the files of a commit of the repository <paramref name="checkout"/> is a checkout of into
    /// <paramref name="target"/>, a full path, which is made if missing.
    /// </summary>
    private void WriteFiles(string checkout, string id, string target, IReadOnlyDictionary<string, string>? also = null)
    {
        try
        {
            Directory.CreateDirectory(target);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new SourceControlException($"The folder '{target}' cannot be made: {e.Message}");
        }

        // A temporary index keeps the repository's own, and so the checkout, as it is.
        var index = Path.Combine(Path.GetTempPath(), $"salon-export-{Guid.NewGuid():N}");
        var environment = new Dictionary<string, string>(also ?? new Dictionary<string, string>()) { ["GIT_INDEX_FILE"] = index };
        try
        {
            Must(checkout, environment, "read-tree", id);
            Must(checkout, environment, "checkout-index", "--all", "--force", $"--prefix={target.Replace('\\', '/').TrimEnd('/')}/");
        }
        finally
        {
            File.Delete(index);
        }
    }

    public IReadOnlyList<Submodule> FillSubmodules(string folder, string commit)
    {
        var target = Path.GetFullPath(folder);
        var answered = new List<Submodule>();
        // Looked for before the commit is resolved, which may start git.
        if (File.Exists(Path.Combine(target, ".gitmodules")))
        {
            Fill(_main, Resolve(commit), target, "", answered);
        }

        return answered;
    }

    /// <summary>Keeps git from fetching what a partial clone lacks, which it would do as it reads.</summary>
    private static readonly IReadOnlyDictionary<string, string> NoFetch = new Dictionary<string, string> { ["GIT_NO_LAZY_FETCH"] = "1" };

    /// <summary>
    /// Fills the submodules of one repository, checked out at <paramref name="checkout"/>, of whose
    /// <paramref name="commit"/> the files are in <paramref name="target"/>. <paramref name="above"/> is what stands before
    /// a path of that repository to make it one from the top.
    /// </summary>
    private void Fill(string checkout, string commit, string target, string above, List<Submodule> answered)
    {
        var modules = Path.Combine(target, ".gitmodules");
        if (!File.Exists(modules))
        {
            return;
        }

        var named = ModulePaths(modules);
        foreach (var (held, path) in Entries(Must(checkout, NoFetch, "ls-tree", "-r", "-z", "--full-tree", commit)))
        {
            if (held[0] != "160000" || !named.Contains(path))
            {
                continue;
            }

            var fromTop = above + path;
            var source = Path.Combine(checkout, path);
            // Without a repository of its own, git would answer there from the one around it.
            if (!Path.Exists(Path.Combine(source, ".git")))
            {
                answered.Add(new Submodule(fromTop, false));
                continue;
            }

            var recorded = held[2];
            string[] arguments = ["rev-parse", "--verify", "--quiet", $"{recorded}^{{commit}}"];
            var found = git.Run(arguments, source, NoFetch);
            if (found.ExitCode != 0)
            {
                // 1 is git's own "no"; anything else is a failure to say.
                throw found.ExitCode != 1
                    ? Failed(arguments, found)
                    : new SourceControlException(
                        $"The submodule '{fromTop}' is recorded at commit {recorded}, which its repository does not hold. Run 'git -C {fromTop} fetch' in the main checkout.");
            }

            var within = Path.Combine(target, path);
            WriteFiles(source, recorded, within, NoFetch);
            answered.Add(new Submodule(fromTop, true));
            Fill(source, recorded, within, fromTop + "/", answered);
        }
    }

    /// <summary>The paths a <c>.gitmodules</c> file names as submodules.</summary>
    private HashSet<string> ModulePaths(string file)
    {
        string[] arguments = ["config", "--file", file, "--null", "--get-regexp", @"^submodule\..*\.path$"];
        var result = git.Run(arguments, _main);
        // 1 says that it names none.
        if (result.ExitCode is not (0 or 1))
        {
            throw Failed(arguments, result);
        }

        return result.Stdout.Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Select(entry => entry.Split('\n', 2))
            .Where(entry => entry.Length == 2)
            .Select(entry => entry[1])
            .ToHashSet(StringComparer.Ordinal);
    }

    public WorkingCopy AddWorkingCopy(string folder, string commit)
    {
        var id = Resolve(commit);
        var path = Path.GetFullPath(folder);
        if (File.Exists(path) || (Directory.Exists(path) && Directory.EnumerateFileSystemEntries(path).Any()))
        {
            throw new SourceControlException($"The folder '{folder}' is taken.");
        }

        WorkingCopyFolders.Make(Path.GetDirectoryName(path)!);
        Must(_main, null, "worktree", "add", "--detach", path, id);
        var gitDirectory = Must(path, null, "rev-parse", "--absolute-git-dir").Trim();
        return new WorkingCopy(path, Path.GetFullPath(gitDirectory)) { PrivateEntry = ".git" };
    }

    public void RemoveWorkingCopy(string folder)
    {
        // A folder that is no working copy of this repository is not salon's to delete.
        var path = Path.GetFullPath(folder);
        if (IsWorkingCopy(path))
        {
            Folders.Discard(path);
        }

        git.Run(["worktree", "prune"], _main);
    }

    /// <summary>Whether the repository lists the folder as a linked working copy (the main checkout is not one).</summary>
    private bool IsWorkingCopy(string path)
    {
        var listed = git.Run(["worktree", "list", "--porcelain"], _main);
        if (listed.ExitCode != 0)
        {
            return false;
        }

        return listed.Stdout.Split('\n')
            .Where(line => line.StartsWith("worktree ", StringComparison.Ordinal))
            .Select(line => Path.TrimEndingDirectorySeparator(Path.GetFullPath(line["worktree ".Length..].Trim())))
            .Where(listedPath => !SamePath(listedPath, Path.TrimEndingDirectorySeparator(main)))
            .Any(listedPath => SamePath(listedPath, Path.TrimEndingDirectorySeparator(path)));
    }

    public void RemoveWorkingCopiesUnder(string folder)
    {
        var path = Path.GetFullPath(folder);
        if (Directory.Exists(path))
        {
            foreach (var copy in Directory.GetDirectories(path))
            {
                Folders.Discard(copy);
            }

            Folders.Discard(path);
        }

        git.Run(["worktree", "prune"], _main);
    }

    public IReadOnlyList<string> ChangedPaths(WorkingCopy copy)
    {
        var environment = InCopy(copy);
        var seen = Must(copy.Folder, environment, "status", "--porcelain=v1", "-z", "--untracked-files=all", "--no-renames")
            .Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Where(entry => entry.Length > 3)
            .Select(entry => entry[3..]);
        // Status does not see a rename of nothing but case, where the file system takes the two names for one.
        var renamed = CaseRenamed(copy.Folder, environment, Staged(copy.Folder, environment));
        return [.. seen.Concat(renamed.SelectMany(rename => new[] { rename.Was, rename.Now })).Distinct(StringComparer.Ordinal)];
    }

    public void PutBack(WorkingCopy copy, IReadOnlyList<string> paths)
    {
        // git follows a junction as it would a folder.
        WorkingCopyFolders.RequireNoLink(copy.Folder, paths);
        var environment = InCopy(copy);
        var held = Committed(copy.Folder, environment);
        var committed = held.Select(entry => entry.Path).ToHashSet(StringComparer.Ordinal);

        // A rename of nothing but case is one file under two names, so either of them given is both.
        var given = paths.ToHashSet(StringComparer.Ordinal);
        var renamed = CaseRenamed(copy.Folder, environment, held)
            .Where(rename => given.Contains(rename.Was) || given.Contains(rename.Now))
            .ToList();
        var spelledAnew = renamed.Select(rename => rename.Now).ToHashSet(StringComparer.Ordinal);
        string[] all = [.. paths.Concat(renamed.SelectMany(rename => new[] { rename.Was, rename.Now })).Distinct(StringComparer.Ordinal)];

        // In batches, as a command line holds only so much.
        void On(IEnumerable<string> some, params string[] command)
        {
            foreach (var batch in some.Chunk(50))
            {
                Must(copy.Folder, environment, ["--literal-pathspecs", .. command, "--", .. batch]);
            }
        }

        On(all, "reset", "--quiet", "HEAD");
        // New files go first, as one may stand where a committed file or folder was. A new spelling is no new file,
        // though git takes it for one where it does not fold the case of its letters.
        On(all.Where(path => !committed.Contains(path) && !spelledAnew.Contains(path)), "clean", "--quiet", "--force", "--force", "-d");
        // Checkout writes into the file that is there, and leaves the name it has.
        var twice = CaseRenames.HeldTwice(committed);
        CaseRenames.Respell(copy.Folder, all.Where(path => committed.Contains(path) && !twice(path)));
        On(all.Where(committed.Contains), "checkout", "--quiet", "HEAD");
    }

    public IReadOnlyList<string> IgnoredFiles(WorkingCopy copy) =>
        Must(copy.Folder, InCopy(copy), "ls-files", "--others", "--ignored", "--exclude-standard", "-z")
            .Split('\0', StringSplitOptions.RemoveEmptyEntries);

    public IReadOnlyList<string> WouldIgnore(WorkingCopy copy, IReadOnlyList<string> paths)
    {
        var environment = InCopy(copy);
        var covered = new List<string>();
        // In batches, as a command line holds only so much.
        foreach (var batch in paths.Chunk(50))
        {
            // The rules alone: set against the index, git takes a path with a bracket in it for a pattern.
            string[] arguments = ["-c", "core.quotePath=false", "check-ignore", "--no-index", "--", .. batch];
            var result = git.Run(arguments, copy.Folder, environment);
            // 1 says that no path of them is ignored.
            if (result.ExitCode is not (0 or 1))
            {
                throw new SourceControlException($"git {string.Join(' ', arguments)} failed ({result.ExitCode}): {result.Output.Trim()}");
            }

            covered.AddRange(result.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r')));
        }

        if (covered.Count == 0)
        {
            return covered;
        }

        // A tracked file is committed whatever the rules say, also while it is deleted.
        var tracked = Must(copy.Folder, environment, "ls-files", "-z")
            .Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        return covered.Where(path => !tracked.Contains(path)).ToList();
    }

    public string? CommitAll(WorkingCopy copy, CommitMessage message)
    {
        var text = Text(message);
        var environment = InCopy(copy);
        StageCaseRenames(copy.Folder, environment);
        Must(copy.Folder, environment, "add", "--all");
        if (git.Run(["diff", "--cached", "--quiet"], copy.Folder, environment).ExitCode == 0)
        {
            return null;
        }

        Must(copy.Folder, environment, "-c", "commit.gpgsign=false", "commit", "--no-verify", "--cleanup=verbatim", "--message", text);
        return Must(copy.Folder, environment, "rev-parse", "HEAD").Trim();
    }

    /// <summary>
    /// Where the file system takes two cases of a name for one, <c>add</c> keeps the name the index has, and takes a new
    /// case of a letter outside ASCII for a new file. So before <c>add</c>, each such entry is entered again under the
    /// name on disk, with the mode and content it has: added afresh from disk, a file would lose its executable mode on
    /// Windows, and be left out where an ignore rule covers it. <c>add</c> then stages what the file holds.
    /// </summary>
    private void StageCaseRenames(string folder, IReadOnlyDictionary<string, string> environment)
    {
        // An unmerged path is listed once for each of its sides.
        var staged = Staged(folder, environment).DistinctBy(entry => entry.Path).ToList();
        var renamed = CaseRenamed(folder, environment, staged);
        if (renamed.Count == 0)
        {
            return;
        }

        var held = staged.ToDictionary(entry => entry.Path, entry => entry.Held, StringComparer.Ordinal);

        // All old names go before a new one is entered. In batches, as a command line holds only so much.
        foreach (var batch in renamed.Chunk(50))
        {
            Must(folder, environment, ["update-index", "--force-remove", "--", .. batch.Select(rename => rename.Was)]);
        }

        foreach (var batch in renamed.Chunk(50))
        {
            Must(folder, environment, ["update-index", "--add", .. batch.SelectMany(rename => new[] { "--cacheinfo", $"{held[rename.Was][0]},{held[rename.Was][1]},{rename.Now}" })]);
        }
    }

    private List<(string[] Held, string Path)> Staged(string folder, IReadOnlyDictionary<string, string> environment) =>
        Entries(Must(folder, environment, "ls-files", "--stage", "-z"));

    private List<(string[] Held, string Path)> Committed(string folder, IReadOnlyDictionary<string, string> environment) =>
        Entries(Must(folder, environment, "ls-tree", "-r", "-z", "--full-tree", "HEAD"));

    /// <summary>The entries of the index or of a tree, each listed as "&lt;mode&gt; … …\t&lt;path&gt;".</summary>
    private static List<(string[] Held, string Path)> Entries(string listing) =>
        listing.Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Select(entry => entry.Split('\t', 2))
            .Select(entry => (Held: entry[0].Split(' '), Path: entry[1]))
            .ToList();

    /// <summary>Those of the entries that are renamed only by case on disk.</summary>
    private IReadOnlyList<(string Was, string Now)> CaseRenamed(string folder, IReadOnlyDictionary<string, string> environment, List<(string[] Held, string Path)> entries) =>
        CaseRenames.Find(
            folder,
            // A submodule is a folder.
            entries.Select(entry => (entry.Path, entry.Held[0] == "160000")),
            () => Committed(folder, environment).Select(entry => entry.Path));

    public string CommitFile(WorkingCopy copy, string relativePath, CommitMessage message)
    {
        var text = Text(message);
        var environment = InCopy(copy);
        Must(copy.Folder, environment, "--literal-pathspecs", "add", "--force", "--", relativePath);
        Must(copy.Folder, environment, "--literal-pathspecs", "-c", "commit.gpgsign=false", "commit", "--no-verify", "--cleanup=verbatim", "--only", "--message", text, "--", relativePath);
        return Must(copy.Folder, environment, "rev-parse", "HEAD").Trim();
    }

    /// <summary>The whole text of a commit of salon's. Throws <see cref="CommitMessageException"/> where the message does not hold together.</summary>
    private static string Text(CommitMessage message) => SalonStart + CommitRenderer.Render(message, CommitBy.Salon);

    private Dictionary<string, string> Identity() => new()
    {
        ["GIT_AUTHOR_NAME"] = author.Name,
        ["GIT_AUTHOR_EMAIL"] = author.Email,
        ["GIT_COMMITTER_NAME"] = author.Name,
        ["GIT_COMMITTER_EMAIL"] = author.Email,
    };

    /// <summary>The git folder is the one recorded when the copy was made, so nothing written into the copy can redirect git.</summary>
    private Dictionary<string, string> InCopy(WorkingCopy copy)
    {
        var environment = Identity();
        environment["GIT_DIR"] = copy.Token;
        environment["GIT_WORK_TREE"] = copy.Folder;
        return environment;
    }

    /// <summary>Resolves a commit. With <paramref name="trustGiven"/> an id this instance gave out is returned unchecked: only for a caller whose next command answers the same for a pruned commit as a failed resolve does.</summary>
    private string? TryResolve(string name, bool trustGiven = false, bool throwUnlessNo = false)
    {
        if (name.Length == 0 || name[0] == '-')
        {
            return null;
        }

        if (trustGiven && WasGiven(name))
        {
            return name;
        }

        string[] arguments = ["rev-parse", "--verify", "--quiet", $"{name}^{{commit}}"];
        var result = git.Run(arguments, _main);
        if (result.ExitCode == 0 && result.Stdout.Trim() is { Length: > 0 } id)
        {
            return Given(id);
        }

        return throwUnlessNo && result.ExitCode != 1 ? throw Failed(arguments, result) : null;
    }

    /// <summary>
    /// As <see cref="TryResolve"/>, for a question whose answer may be kept as long as the process runs: of a full id only
    /// git's own "no" is a "no", and any other failure throws.
    /// </summary>
    private string? Find(string name, bool trustGiven = false) => TryResolve(name, trustGiven, throwUnlessNo: IsFullId(name));

    private static bool IsFullId(string name) => name.Length == 40 && name.All(char.IsAsciiHexDigit);

    private static SourceControlException Failed(IEnumerable<string> arguments, GitResult result) =>
        new($"git {string.Join(' ', arguments)} failed ({result.ExitCode}): {result.Output.Trim()}");

    private string Resolve(string commit) =>
        TryResolve(commit) ?? throw new SourceControlException($"There is no commit '{commit}'.");

    /// <summary>Whether a checkout's git folder, the main checkout's unless another is given, holds the file or folder git names so.</summary>
    private bool Holds(string name, string? checkout = null)
    {
        var folder = checkout ?? _main;
        var path = Path.GetFullPath(Must(folder, null, "rev-parse", "--git-path", name).Trim(), folder);
        return File.Exists(path) || Directory.Exists(path);
    }

    private string Must(string directory, IReadOnlyDictionary<string, string>? environment, params string[] arguments)
    {
        var result = git.Run(arguments, directory, environment);
        if (result.ExitCode != 0)
        {
            throw Failed(arguments, result);
        }

        return result.Stdout;
    }
}
