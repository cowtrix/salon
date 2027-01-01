using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Salon.SourceControl;

/// <summary>Source control through the <c>git</c> executable.</summary>
public sealed class GitSourceControl : ISourceControl
{
    private readonly GitProcess _git;

    private readonly KeptAnswers _kept = new();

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

        var stamp = KeptAnswers.PlaceStamp(folder);
        if (stamp is not null && _kept.Place(folder, stamp) is { } known)
        {
            return new GitRepository(_git, _kept, author, known.Root, known.Main, known.Shared, () => null);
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

        if (stamp is not null)
        {
            _kept.Keep(folder, stamp, new(root, main, own, shared));
        }

        return new GitRepository(_git, _kept, author, root, main, shared, () => null);
    }

    private static string Normalise(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
}

internal sealed class GitRepository(
    GitProcess git, KeptAnswers kept, Signature author, string root, string main, string commonDirectory, Func<SubmoduleLibraries?> libraries) : IRepository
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

    /// <summary>Runs git on what only the main checkout's HEAD and the branches decide, or gives what it last said of them.</summary>
    private GitResult AskRefs(params string[] arguments) =>
        kept.OfRefs(commonDirectory, _main == main, arguments, () => git.Run(arguments, _main));

    private string MustRefs(params string[] arguments)
    {
        var result = AskRefs(arguments);
        return result.ExitCode == 0 ? result.Stdout : throw Failed(arguments, result);
    }

    public string Head() => Given(MustRefs("rev-parse", "--verify", "HEAD^{commit}").Trim());

    public string? CheckedOutBranch()
    {
        var result = AskRefs("symbolic-ref", "--quiet", "--short", "HEAD");
        return result.ExitCode == 0 ? result.Stdout.Trim() : null;
    }

    public string ResolveBranch(string branch)
    {
        var result = AskRefs("rev-parse", "--verify", "--quiet", $"refs/heads/{branch}^{{commit}}");
        return result.ExitCode == 0 ? Given(result.Stdout.Trim()) : throw new SourceControlException($"There is no branch '{branch}'.");
    }

    public bool BranchExists(string branch) =>
        AskRefs("rev-parse", "--verify", "--quiet", $"refs/heads/{branch}").ExitCode == 0;

    public IReadOnlyDictionary<string, string> BranchTips()
    {
        var tips = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in MustRefs("for-each-ref", "--format=%(refname:strip=2) %(objectname)", "refs/heads/").Split('\n', StringSplitOptions.RemoveEmptyEntries))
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
        var moved = MovedBothWays(libraries(), a, b);
        // The pointers that do not merge are named here, as git is given none of them to merge.
        var (x, y) = Standing(a, b, moved);
        var result = git.Run(["merge-tree", "--write-tree", "--name-only", "--no-messages", "-z", x, y], _main);
        var refused = moved.Where(pointer => pointer.Refused is not null).Select(pointer => pointer.Path);
        return result.ExitCode switch
        {
            0 => [.. refused],
            1 => [.. Named(result, x, y).Concat(refused).Distinct()],
            _ => null,
        };
    }

    /// <summary>The conflicted paths of a <c>merge-tree --name-only -z</c> of the two commits.</summary>
    private IEnumerable<string> Named(GitResult merge, string a, string b) =>
        merge.Stdout.Split('\0', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Skip(1).Select(path => OwnName(path, a, b)).Distinct();

    // Where the other commit has files at a submodule's path, git names the pointer `path~commit`.
    private string OwnName(string conflict, string a, string b)
    {
        foreach (var commit in new[] { a, b })
        {
            if (conflict.EndsWith($"~{commit}", StringComparison.Ordinal) && SubmodulesAt(commit, [conflict[..^(commit.Length + 1)]]) is [var pointer])
            {
                return pointer.Path;
            }
        }

        return conflict;
    }

    public IReadOnlyList<string> PathsChanged(string from, string to)
    {
        var (a, b) = (Resolve(from), Resolve(to));
        return Changed(_main, null, a, b);
    }

    private IReadOnlyList<string> Changed(string checkout, IReadOnlyDictionary<string, string>? environment, string from, string to) =>
        [.. Must(checkout, environment, "diff", "--name-only", "-z", "--no-renames", "--no-relative", "--ignore-submodules=none", from, to, "--")
            .Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Order(StringComparer.Ordinal)];

    public IReadOnlyList<string>? PathsChangedWithLibraries(string from, string to)
    {
        var (a, b) = (Resolve(from), Resolve(to));
        var own = Changed(_main, null, a, b);
        var given = libraries();
        if (given is not ({ Libraries.Count: > 0 } or { Unresolved: not null }))
        {
            return own;
        }

        var unresolved = given.Unresolved;
        IReadOnlyList<string>? paths = unresolved is null ? [.. given.Libraries.Select(library => library.Path)] : unresolved.Paths;
        var before = PointersAt(a, paths);
        var after = PointersAt(b, paths);
        var differing = before.Keys.Union(after.Keys).Where(path => before.GetValueOrDefault(path) != after.GetValueOrDefault(path)).ToList();
        if (differing.Count == 0)
        {
            return own;
        }

        if (unresolved is not null)
        {
            return null;
        }

        try
        {
            return [.. own, .. differing.SelectMany(path => LibraryChanged(FolderOf(given, path)!, path, before.GetValueOrDefault(path), after.GetValueOrDefault(path)))];
        }
        catch (SourceControlException)
        {
            return null;
        }
    }

    /// <summary>The files that differ between two pointers of a library, by their paths from the top; all of one where the other is null.</summary>
    private IEnumerable<string> LibraryChanged(string library, string path, string? from, string? to)
    {
        foreach (var commit in new[] { from, to }.OfType<string>())
        {
            RequireHeld(library, commit, path, inLibrary: true);
        }

        var files = from is not null && to is not null
            ? Changed(library, NoFetch, from, to)
            : Must(library, NoFetch, "ls-tree", "-r", "-z", "--name-only", "--full-tree", from ?? to!).Split('\0', StringSplitOptions.RemoveEmptyEntries);
        return files.Select(file => $"{path}/{file}");
    }

    /// <summary>The pointers that a commit of the repository records at <paramref name="paths"/>, at any path where null.</summary>
    private Dictionary<string, string> PointersAt(string commit, IReadOnlyList<string>? paths) =>
        Pointers(_main, NoFetch, commit, paths).ToDictionary(pointer => pointer.Path, pointer => pointer.Commit, StringComparer.Ordinal);

    public IReadOnlyList<UnmergedPointer> UnmergedPointers(string ours, string theirs) =>
        [.. MovedBothWays(libraries(), Resolve(ours), Resolve(theirs))
            .Where(pointer => pointer.Lacks is not null)
            .Select(pointer => new UnmergedPointer(pointer.Path, pointer.Lacks!))];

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

        var given = libraries();
        string? LibraryOf(string path) => FolderOf(given, path);
        if (given is { Libraries.Count: > 0 } or { Unresolved: not null })
        {
            string? whole = null;
            try
            {
                var head = Head();
                if (MovedBothWays(given, head, id) is { Count: > 0 } moved)
                {
                    (whole, var refused) = WholeMerge(head, id, moved, text);
                    if (refused is not null)
                    {
                        return refused;
                    }
                }
            }
            catch (SourceControlException e)
            {
                return e.Message;
            }

            // The branch is moved only to a commit that is made, so a run cut off before this changes none.
            if (whole is not null)
            {
                return MoveTo(whole, LibraryOf);
            }
        }

        var before = HeadBeforeMove();
        // The options are spelled out so that none set for the branch in the person's configuration leaves the merge unmade.
        var result = git.Run(
            ["-c", "commit.gpgsign=false", "merge", "--strategy=ort", "--commit", "--no-squash", "--no-autostash", "--no-verify", "--no-edit", "--no-log", "--cleanup=verbatim", "-m", text, id],
            _main,
            Identity());
        if (result.ExitCode == 0 && IsAncestor(id, "HEAD"))
        {
            FollowPointers(before, LibraryOf);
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

        if (MovedBothWays(libraries(), a, b) is { Count: > 0 } moved)
        {
            return WholeMerge(a, b, moved, text).Commit;
        }

        var tree = git.Run(["merge-tree", "--write-tree", "--no-messages", a, b], _main);
        return tree.ExitCode == 0 ? CommitMerge(_main, tree.Stdout.Trim(), a, b, text) : null;
    }

    public string? MergeMarked(string ours, string theirs, CommitMessage message)
    {
        var text = Text(message);
        var (a, b) = (Resolve(ours), Resolve(theirs));
        var moved = MovedBothWays(libraries(), a, b);
        // A marked commit would hold one side's pointer, which reads as merged once the files' marks are gone.
        if (moved.Any(pointer => pointer.Refused is not null))
        {
            return null;
        }

        var (x, y) = Standing(a, b, moved);
        var tree = git.Run(["merge-tree", "--write-tree", "--no-messages", x, y], _main);
        return tree.ExitCode == 1 && tree.Stdout.Split('\n', 2)[0].Trim() is { Length: > 0 } marked
            ? CommitPointed(marked, moved, a, b, text)
            : null;
    }

    /// <summary>
    /// The commit of a merge whose files are <paramref name="files"/>, its pointers those of <paramref name="moved"/>
    /// merged. The libraries are committed in only here, so a merge that is not made leaves no ref in one.
    /// </summary>
    private string CommitPointed(string files, IReadOnlyList<MovedPointer> moved, string ours, string theirs, string text) =>
        CommitMerge(_main, Recording(files, CommitInLibraries(moved, text)), ours, theirs, text);

    private string CommitMerge(string checkout, string tree, string ours, string theirs, string text) =>
        Must(checkout, Identity(), "-c", "commit.gpgsign=false", "commit-tree", tree, "-p", ours, "-p", theirs, "-m", text).Trim();

    /// <summary>
    /// A submodule with a library whose pointer both sides of a merge moved from the merge base's, to two commits: the
    /// library's tree that merges the two, or why there is none. <see cref="Lacks"/> is
    /// <see cref="UnmergedPointer.Lacks"/> where the merge is refused before the files are compared.
    /// </summary>
    private sealed record MovedPointer(string Consumer, string Path, string Library, string Ours, string Theirs, string? Tree, string? Refused, IReadOnlyList<string>? Lacks);

    /// <summary>
    /// Those of two commits of the consumer, which git must not be left to merge: it takes the later of two commits
    /// where one holds the other, which brings back what was reverted between them. No branch or ref is written.
    /// </summary>
    /// <exception cref="UnresolvedLibrariesException">The libraries cannot be told, and both moved a pointer that one may stand for.</exception>
    private IReadOnlyList<MovedPointer> MovedBothWays(SubmoduleLibraries? given, string ours, string theirs)
    {
        if (given is not ({ Libraries.Count: > 0 } or { Unresolved: not null }))
        {
            return [];
        }

        var unresolved = given.Unresolved;
        IReadOnlyList<string>? paths = unresolved is null ? [.. given.Libraries.Select(library => library.Path)] : unresolved.Paths;
        Dictionary<string, string> At(string commit) => PointersAt(commit, paths);

        var (here, there) = (At(ours), At(theirs));
        var differing = here.Keys.Where(path => there.TryGetValue(path, out var other) && other != here[path]).ToList();
        if (differing.Count == 0)
        {
            return [];
        }

        string[] arguments = ["merge-base", "--all", ours, theirs];
        var found = git.Run(arguments, _main);
        // 1 says that the two share no history.
        if (found.ExitCode is not (0 or 1))
        {
            throw Failed(arguments, found);
        }

        var bases = found.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(At).ToList();
        var moved = new List<MovedPointer>();
        foreach (var path in differing)
        {
            if (bases.Count == 0 || !bases.All(at => at.ContainsKey(path)))
            {
                continue;
            }

            var was = bases.Select(at => at[path]).Distinct().ToList();
            if (was is [var one] && (one == here[path] || one == there[path]))
            {
                continue;
            }

            if (unresolved is not null)
            {
                throw new UnresolvedLibrariesException(unresolved.Reason);
            }

            var library = FolderOf(given, path)!;
            var (tree, refused, lacks) = was is [var from]
                ? MergeInLibrary(library, path, from, here[path], there[path])
                : (null, $"The merge bases record different commits of the submodule '{path}', so which side moved it cannot be told.", []);
            moved.Add(new(given.Consumer, path, library, here[path], there[path], tree, refused, lacks));
        }

        return moved;
    }

    /// <summary>
    /// Merges the files of two commits of a library with those of <paramref name="from"/> as their base, whatever the
    /// library's history makes of the three. Git before 2.40 takes no base, so it is given commits made for this.
    /// </summary>
    private (string? Tree, string? Refused, IReadOnlyList<string>? Lacks) MergeInLibrary(string library, string path, string from, string ours, string theirs)
    {
        string[] lacks = [];
        try
        {
            lacks = [.. new[] { from, ours, theirs }.Where(commit => !HasCommit(library, commit))];
            if (lacks.Length > 0)
            {
                // Throws, with the words for the first of them.
                RequireHeld(library, lacks[0], path, inLibrary: true);
            }

            var environment = new Dictionary<string, string>(Identity()) { ["GIT_NO_LAZY_FETCH"] = "1" };
            string Made(string files, params string[] parent) =>
                Must(library, environment, ["-c", "commit.gpgsign=false", "commit-tree", $"{files}^{{tree}}", .. parent, "-m", "salon: made to merge"]).Trim();

            var root = Made(from);
            string[] arguments = ["merge-tree", "--write-tree", "--no-messages", Made(ours, "-p", root), Made(theirs, "-p", root)];
            var result = git.Run(arguments, library, environment);
            return result.ExitCode switch
            {
                0 => (result.Stdout.Trim(), null, null),
                1 => (null, $"The commits {ours} and {theirs} of the submodule '{path}' conflict in the library '{library}'.", null),
                _ => throw Failed(arguments, result),
            };
        }
        catch (SourceControlException e)
        {
            return (null, e.Message, lacks.Length > 0 ? lacks : null);
        }
    }

    /// <summary>Commits each merged tree on the two pointers in its library and holds it by a ref, before anything records it.</summary>
    private List<(string Path, string Commit)> CommitInLibraries(IReadOnlyList<MovedPointer> moved, string text)
    {
        var made = new List<(string Path, string Commit)>();
        foreach (var pointer in moved)
        {
            var commit = CommitMerge(pointer.Library, pointer.Tree!, pointer.Ours, pointer.Theirs, text);
            Must(pointer.Library, NoFetch, "update-ref", KeptAs(pointer.Consumer, commit), commit);
            made.Add((pointer.Path, commit));
        }

        return made;
    }

    /// <summary>
    /// What git is to merge in place of two commits so that it merges their files and no pointer of
    /// <paramref name="moved"/>: a commit on each that records the same pointer, ours, which leaves the merge base as it
    /// is. The two commits themselves where there are none.
    /// </summary>
    private (string Ours, string Theirs) Standing(string ours, string theirs, IReadOnlyList<MovedPointer> moved)
    {
        if (moved.Count == 0)
        {
            return (ours, theirs);
        }

        (string Path, string Commit)[] pointers = [.. moved.Select(pointer => (pointer.Path, pointer.Ours))];
        string On(string side) =>
            Must(_main, Identity(), "-c", "commit.gpgsign=false", "commit-tree", Recording(side, pointers), "-p", side, "-m", "salon: made to merge").Trim();

        return (On(ours), On(theirs));
    }

    /// <summary>The tree of <paramref name="files"/> with these pointers in it; <paramref name="files"/> itself where there are none.</summary>
    private string Recording(string files, IReadOnlyList<(string Path, string Commit)> pointers)
    {
        if (pointers.Count == 0)
        {
            return files;
        }

        var index = Path.Combine(Path.GetTempPath(), $"salon-merge-{Guid.NewGuid():N}");
        var environment = new Dictionary<string, string> { ["GIT_INDEX_FILE"] = index, ["GIT_NO_LAZY_FETCH"] = "1" };
        try
        {
            Must(_main, environment, "read-tree", files);
            foreach (var (path, commit) in pointers)
            {
                Must(_main, environment, "update-index", "--add", "--cacheinfo", $"160000,{commit},{path}");
            }

            return Must(_main, environment, "write-tree").Trim();
        }
        finally
        {
            File.Delete(index);
        }
    }

    /// <summary>
    /// The commit that merges <paramref name="theirs"/> into <paramref name="ours"/> with the pointers of
    /// <paramref name="moved"/> merged, or why there is none.
    /// </summary>
    private (string? Commit, string? Refused) WholeMerge(string ours, string theirs, IReadOnlyList<MovedPointer> moved, string text)
    {
        if (moved.Select(pointer => pointer.Refused).OfType<string>().ToList() is { Count: > 0 } refused)
        {
            return (null, string.Join(' ', refused));
        }

        var (x, y) = Standing(ours, theirs, moved);
        var tree = git.Run(["merge-tree", "--write-tree", "--name-only", "--no-messages", "-z", x, y], _main);
        return tree.ExitCode switch
        {
            0 => (CommitPointed(tree.Stdout.Split('\0')[0].Trim(), moved, ours, theirs, text), null),
            1 => (null, $"The merge conflicts in {string.Join(", ", Named(tree, x, y))}."),
            _ => (null, $"git could not merge the two: {tree.Output.Trim()}"),
        };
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

        return MoveTo(id, LibraryFolders());
    }

    private string? MoveTo(string id, Func<string, string?> libraryOf)
    {
        var before = HeadBeforeMove();
        // --ff-only stands over merge.ff; the rest are spelled out for the same reason as in Merge.
        var result = git.Run(["merge", "--ff-only", "--no-squash", "--no-autostash", "--no-verify-signatures", id], _main);
        if (result.ExitCode == 0 && IsAncestor(id, "HEAD"))
        {
            FollowPointers(before, libraryOf);
            return null;
        }

        return result.ExitCode == 0 ? "git said it moved, and the commit is not in what is checked out." : result.Output.Trim();
    }

    // Null where no submodule can follow the move. The file is looked for before git is started for one.
    private string? HeadBeforeMove() => File.Exists(Path.Combine(_main, ".gitmodules")) ? TryResolve("HEAD") : null;

    /// <summary>
    /// Has the submodules' checkouts follow the pointers that the main checkout's move from <paramref name="before"/> changed.
    /// The move is made, so nothing here fails it: a submodule that cannot follow is left, and git's status shows it.
    /// </summary>
    private void FollowPointers(string? before, Func<string, string?> libraryOf)
    {
        if (before is null)
        {
            return;
        }

        try
        {
            Follow(_main, before, Head(), libraryOf);
        }
        catch (SourceControlException)
        {
            // What changed cannot be told, so every submodule is left.
        }
    }

    /// <summary>
    /// Checks out, in each submodule of the repository checked out at <paramref name="checkout"/>, the pointer of
    /// <paramref name="to"/>, where its checkout is at the pointer of <paramref name="from"/> and holds no uncommitted
    /// change, and so on into those within it. One with a library by <paramref name="libraryOf"/> that lacks the new commit
    /// is given it from there first; nothing is fetched further down.
    /// </summary>
    private void Follow(string checkout, string from, string to, Func<string, string?> libraryOf)
    {
        var changed = Changed(checkout, NoFetch, from, to);
        var now = Pointers(checkout, NoFetch, to, changed).ToDictionary(pointer => pointer.Path, pointer => pointer.Commit, StringComparer.Ordinal);
        foreach (var (path, old) in Pointers(checkout, NoFetch, from, changed))
        {
            var submodule = Path.Combine(checkout, path);
            // One that the move removes is left, as is one that it adds, which is no pointer of the old commit.
            if (!now.TryGetValue(path, out var moved) || !Initialised(submodule))
            {
                continue;
            }

            try
            {
                var head = git.Run(["rev-parse", "--verify", "--quiet", "HEAD"], submodule, NoFetch);
                // An untracked file counts, as in HasUncommittedChanges, and no setting may hide a change further down.
                if (head.Stdout.Trim() != old
                    || Must(submodule, NoFetch, "status", "--porcelain=v1", "--untracked-files=normal", "--ignore-submodules=none").Trim().Length > 0)
                {
                    continue;
                }

                if (libraryOf(path) is { } library && git.Run(["rev-parse", "--verify", "--quiet", $"{moved}^{{commit}}"], submodule, NoFetch).ExitCode != 0)
                {
                    Fetch(submodule, library, moved);
                }

                // Git would otherwise write over an ignored file that the new commit tracks, without a word.
                if (git.Run(["checkout", "--quiet", "--detach", "--no-recurse-submodules", "--no-overwrite-ignore", moved], submodule, NoFetch).ExitCode == 0)
                {
                    Follow(submodule, old, moved, NoLibrary);
                }
            }
            catch (SourceControlException)
            {
                // This one is left; the others follow all the same.
            }
        }
    }

    /// <summary>
    /// Brings a commit from a library into a submodule's repository and changes nothing a person would see there: no
    /// branch, tag or remote-tracking ref, no <c>FETCH_HEAD</c>, and nothing of the submodules within it. Where it fails,
    /// the submodule still lacks the commit.
    /// </summary>
    private void Fetch(string submodule, string library, string commit) =>
        git.Run(
            // The commit may be the tip of no branch, and only protocol 2 gives such a one by its id, whatever the person
            // has set. --no-prune keeps fetch.pruneTags from fetching and pruning tags.
            ["-c", "protocol.version=2", "fetch", "--quiet", "--no-tags", "--no-prune", "--no-recurse-submodules", "--no-write-fetch-head", library, commit],
            submodule,
            NoFetch);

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
    /// The difference between two commits, and after it that of each library whose pointer the two record differently:
    /// written to <paramref name="file"/> where one is given, and returned where not. A library that lacks one of its two
    /// commits throws where a file is given, and is left out where not.
    /// </summary>
    private string Difference(string from, string to, string? file)
    {
        // Looked into before anything is written, so that a library that cannot be read leaves no diff that seems whole.
        var inside = LibraryTrees(from, to, everyOne: file is not null);
        var own = Difference(_main, null, from, to, file);
        if (file is null)
        {
            return own + string.Concat(inside.Select(library => Difference(library.Folder, NoFetch, library.From, library.To, null)));
        }

        foreach (var (folder, old, now) in inside)
        {
            var part = Path.Combine(Path.GetTempPath(), $"salon-diff-{Guid.NewGuid():N}");
            try
            {
                Difference(folder, NoFetch, old, now, part);
                // As bytes: a library's file may hold what is no UTF-8.
                using var into = new FileStream(file, FileMode.Append);
                using var written = File.OpenRead(part);
                written.CopyTo(into);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                throw new SourceControlException($"The file '{file}' cannot be written: {e.Message}");
            }
            finally
            {
                File.Delete(part);
            }
        }

        return "";
    }

    /// <summary>
    /// For each library whose pointer the two commits both record, and differently: its folder, and a tree for each of the
    /// two pointers that has the library's files under the submodule's path. So git names every line of their difference
    /// by the path from the consumer's top, which its prefixes would not do for a rename or a copy.
    /// </summary>
    private List<(string Folder, string From, string To)> LibraryTrees(string from, string to, bool everyOne)
    {
        var trees = new List<(string Folder, string From, string To)>();
        if (libraries() is not { Libraries.Count: > 0 } given)
        {
            return trees;
        }

        string[] paths = [.. given.Libraries.Select(library => library.Path)];
        var before = Pointers(_main, NoFetch, from, paths).ToDictionary(pointer => pointer.Path, pointer => pointer.Commit, StringComparer.Ordinal);
        foreach (var (path, now) in Pointers(_main, NoFetch, to, paths))
        {
            if (!before.TryGetValue(path, out var old) || old == now)
            {
                continue;
            }

            var library = FolderOf(given, path)!;
            try
            {
                RequireHeld(library, old, path, inLibrary: true);
                RequireHeld(library, now, path, inLibrary: true);
            }
            catch (SourceControlException) when (!everyOne)
            {
                continue;
            }

            trees.Add((library, Under(library, path, old), Under(library, path, now)));
        }

        return trees;
    }

    /// <summary>Makes, in a library, the tree that holds the files of a commit under <paramref name="path"/> and nothing else.</summary>
    private string Under(string library, string path, string commit)
    {
        var index = Path.Combine(Path.GetTempPath(), $"salon-diff-{Guid.NewGuid():N}");
        var environment = new Dictionary<string, string>(NoFetch) { ["GIT_INDEX_FILE"] = index };
        try
        {
            Must(library, environment, "read-tree", $"--prefix={path}/", commit);
            return Must(library, environment, "write-tree").Trim();
        }
        finally
        {
            File.Delete(index);
        }
    }

    /// <summary>
    /// The difference between two commits or trees of the repository <paramref name="checkout"/> is a checkout of: written
    /// to <paramref name="file"/> where one is given, and returned where not.
    /// Git holds renames and copies to one likeness, so no one run gives exact copies and also renames of edited files.
    /// And where it looks for copies, it can take a file that is still there for a moved file's source.
    /// So unchanged moves are found first, then copies among the other new files, and last the renames without the copies.
    /// </summary>
    private string Difference(string checkout, IReadOnlyDictionary<string, string>? also, string from, string to, string? file)
    {
        // Spelled out so that no setting of the person's has a say.
        string[] diff = ["diff", "--no-color", "--no-ext-diff", "--no-textconv", "--src-prefix=a/", "--dst-prefix=b/", "-l0", "--ignore-submodules=none", "--submodule=short"];
        string[] copying = [.. diff, "--find-copies=100%", "--find-copies-harder", "--no-rename-empty", "--diff-filter=CR"];
        string[] output = file is null ? [] : [$"--output={file}"];

        // An index of its own holds the second commit without the paths a run is to leave out.
        var index = Path.Combine(Path.GetTempPath(), $"salon-diff-{Guid.NewGuid():N}");
        var environment = new Dictionary<string, string>(also ?? new Dictionary<string, string>()) { ["GIT_INDEX_FILE"] = index };
        string Compare(string[] without, params string[] arguments)
        {
            if (without.Length == 0)
            {
                return Must(checkout, also, [.. arguments, from, to, "--"]);
            }

            Must(checkout, environment, "read-tree", to);
            foreach (var batch in without.Chunk(50))
            {
                Must(checkout, environment, ["update-index", "--force-remove", "--", .. batch]);
            }

            return Must(checkout, environment, [.. arguments, "--cached", from, "--"]);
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
    /// <paramref name="target"/>, a full path, which is made if missing. <paramref name="inLibrary"/> says that the checkout
    /// is a library's or lies within one; <paramref name="target"/> must then be empty.
    /// </summary>
    private void WriteFiles(string checkout, string id, string target, IReadOnlyDictionary<string, string>? also = null, bool inLibrary = false)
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
        // Git takes .gitattributes from its work tree before its index. A library's files are of whatever is checked out
        // there, so the target is made the work tree, which holds none but those of the commit.
        var runIn = inLibrary ? target : checkout;
        var environment = inLibrary ? OnLibrary(checkout, target) : new Dictionary<string, string>(also ?? new Dictionary<string, string>());
        environment["GIT_INDEX_FILE"] = index;
        try
        {
            Must(runIn, environment, "read-tree", id);
            Must(runIn, environment, "checkout-index", "--all", "--force", $"--prefix={target.Replace('\\', '/').TrimEnd('/')}/");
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
            Fill(_main, Resolve(commit), target, "", answered, LibraryFolders(), inLibrary: false);
        }

        return answered;
    }

    /// <summary>Keeps git from fetching what a partial clone lacks, which it would do as it reads.</summary>
    private static readonly IReadOnlyDictionary<string, string> NoFetch = new Dictionary<string, string> { ["GIT_NO_LAZY_FETCH"] = "1" };

    /// <summary>The library of no submodule: a library stands for a submodule of the consumer, not for one further down.</summary>
    private static readonly Func<string, string?> NoLibrary = _ => null;

    /// <summary>
    /// The folder of a submodule's library by the submodule's path, null where it has none. The libraries are asked for at
    /// the first path, and once for all that follow.
    /// </summary>
    private Func<string, string?> LibraryFolders()
    {
        var given = new Lazy<SubmoduleLibraries?>(libraries);
        return path => FolderOf(given.Value, path);
    }

    private static string? FolderOf(SubmoduleLibraries? given, string path) => given?.Libraries.FirstOrDefault(library => library.Path == path)?.Folder;

    /// <summary>
    /// Throws unless the repository in <paramref name="source"/> holds the commit recorded for the submodule at
    /// <paramref name="path"/>. <paramref name="inLibrary"/> says that the folder is a library's or lies within one, and is
    /// no submodule of the main checkout.
    /// </summary>
    private void RequireHeld(string source, string recorded, string path, bool inLibrary)
    {
        if (!HasCommit(source, recorded))
        {
            throw new SourceControlException($"The submodule '{path}' is recorded at commit {recorded}, which " + (inLibrary
                ? $"the repository in '{source}' does not hold. Run 'git -C \"{source}\" fetch'."
                : $"its repository does not hold. Run 'git -C {path} fetch' in the main checkout."));
        }
    }

    private bool HasCommit(string source, string commit)
    {
        string[] arguments = ["rev-parse", "--verify", "--quiet", $"{commit}^{{commit}}"];
        var found = git.Run(arguments, source, NoFetch);
        // 1 is git's own "no"; anything else is a failure to say.
        return found.ExitCode switch
        {
            0 => true,
            1 => false,
            _ => throw Failed(arguments, found),
        };
    }

    /// <summary>The ref that holds a commit in a library for a consumer, whatever its branches there come to.</summary>
    private static string KeptAs(string consumer, string commit) => $"refs/salon/{consumer}/{commit}";

    /// <summary>What the name of every branch a consumer has in a library begins with.</summary>
    private static string BranchesOf(string consumer) => $"consumer/{consumer}/";

    /// <summary>
    /// Refuses a commit that no branch of a library holds from which a consumer may take it: the one checked out there,
    /// where salon lands the library's tasks, a remote-tracking one, or one of this consumer's.
    /// </summary>
    private void RequireOnABranch(string library, string consumer, string path, string commit)
    {
        string[] arguments = ["symbolic-ref", "--quiet", "HEAD"];
        var head = git.Run(arguments, library, NoFetch);
        // 1 says that the HEAD is detached.
        if (head.ExitCode is not (0 or 1))
        {
            throw Failed(arguments, head);
        }

        var checkedOut = head.ExitCode == 0 ? head.Stdout.Trim() : null;
        var ours = BranchesOf(consumer);
        string[] holders = [.. checkedOut is null ? Array.Empty<string>() : [checkedOut], "refs/remotes/", $"refs/heads/{ours}"];
        if (Must(library, NoFetch, ["for-each-ref", "--count=1", "--format=%(refname)", "--contains", commit, .. holders]).Trim().Length == 0)
        {
            var named = checkedOut is null ? "a checked-out branch (it has none)" : $"its checked-out branch '{checkedOut.Replace("refs/heads/", "")}'";
            throw new SourceControlException(
                $"The library '{library}' of the submodule '{path}' holds commit {commit} on none of these: {named}, a remote-tracking branch, a branch '{ours}…'. Merge it there; where it is pushed already, run 'git -C \"{library}\" fetch'.");
        }
    }

    /// <summary>
    /// Fills the submodules of one repository, checked out at <paramref name="checkout"/>, of whose
    /// <paramref name="commit"/> the files are in <paramref name="target"/>. <paramref name="above"/> is what stands before
    /// a path of that repository to make it one from the top. A submodule with a library by <paramref name="libraryOf"/> is
    /// read from there; <paramref name="inLibrary"/> says that the checkout itself is a library's or lies within one.
    /// </summary>
    private void Fill(string checkout, string commit, string target, string above, List<Submodule> answered, Func<string, string?> libraryOf, bool inLibrary)
    {
        var modules = Path.Combine(target, ".gitmodules");
        if (!File.Exists(modules))
        {
            return;
        }

        var named = ModulePaths("--file", modules);
        foreach (var (held, path) in Entries(Must(checkout, NoFetch, "ls-tree", "-r", "-z", "--full-tree", commit)))
        {
            if (held[0] != "160000" || !named.Contains(path))
            {
                continue;
            }

            var fromTop = above + path;
            var library = libraryOf(path);
            var source = library ?? Path.Combine(checkout, path);
            if (library is null && !Initialised(source))
            {
                answered.Add(new Submodule(fromTop, false));
                continue;
            }

            var recorded = held[2];
            var fromLibrary = inLibrary || library is not null;
            RequireHeld(source, recorded, fromTop, fromLibrary);
            var within = Path.Combine(target, path);
            WriteFiles(source, recorded, within, NoFetch, fromLibrary);
            answered.Add(new Submodule(fromTop, true));
            Fill(source, recorded, within, fromTop + "/", answered, NoLibrary, fromLibrary);
        }
    }

    // Without a repository of its own, git would answer in a submodule's folder from the one around it.
    private static bool Initialised(string submodule) => Path.Exists(Path.Combine(submodule, ".git"));

    public IReadOnlyList<SubmodulePointer> SubmodulesAt(string commit, IReadOnlyList<string> paths) => Pointers(_main, null, Resolve(commit), paths);

    public IRepository WithLibraries(Func<SubmoduleLibraries?> libraries) => new GitRepository(git, kept, author, root, main, commonDirectory, libraries);

    public SubmoduleLibraries? GivenLibraries() => libraries();

    public IReadOnlyList<LibraryBranchNotSet> SetLibraryBranches(string branch)
    {
        if (libraries() is not { Libraries.Count: > 0 } given)
        {
            return [];
        }

        IReadOnlyList<SubmodulePointer> pointers;
        try
        {
            pointers = Pointers(_main, NoFetch, ResolveBranch(branch), [.. given.Libraries.Select(library => library.Path)]);
        }
        catch (SourceControlException e)
        {
            return [.. given.Libraries.Select(library => new LibraryBranchNotSet(library.Path, $"The pointer could not be read from '{branch}'. {e.Message}"))];
        }

        var name = BranchesOf(given.Consumer) + branch;
        var notSet = new List<LibraryBranchNotSet>();
        foreach (var pointer in pointers)
        {
            var library = FolderOf(given, pointer.Path)!;
            try
            {
                SetLibraryBranch(library, given.Consumer, name, pointer);
            }
            catch (SourceControlException e)
            {
                notSet.Add(new(pointer.Path, $"The branch '{name}' of the library '{library}' was not set. {e.Message}"));
            }
        }

        return notSet;
    }

    /// <summary>Sets a branch of the repository in <paramref name="library"/> to a pointer. Throws where the branch is left as it is.</summary>
    private void SetLibraryBranch(string library, string consumer, string name, SubmodulePointer pointer)
    {
        // Without a repository of its own, git would write in the one around the folder.
        if (!Initialised(library))
        {
            throw new SourceControlException("There is no repository in that folder. Put the library back there, or list it where it is now.");
        }

        var target = $"refs/heads/{name}";
        // Every consumer's branch there: the one wanted and any that stands in its way.
        var branches = Must(library, NoFetch, "for-each-ref", "--format=%(refname) %(objectname)", "refs/heads/consumer")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => line.Split(' '))
            .ToDictionary(parts => parts[0], parts => parts[1], StringComparer.Ordinal);
        var was = branches.GetValueOrDefault(target);
        if (was == pointer.Commit)
        {
            return;
        }

        RequireHeld(library, pointer.Commit, pointer.Path, inLibrary: true);

        // Git cannot have a branch under the name of another.
        if (branches.Keys.FirstOrDefault(other => other.StartsWith($"{target}/", StringComparison.Ordinal) || target.StartsWith($"{other}/", StringComparison.Ordinal)) is { } blocking)
        {
            var other = blocking["refs/heads/".Length..];
            throw new SourceControlException($"The branch '{other}' there blocks that name. Rename '{other}', or delete it once you need its commits no longer.");
        }

        // update-ref moves a branch that is checked out, which would leave that checkout's files behind it.
        if (WorkingCopyOn(library, target) is { } checkedOut)
        {
            throw new SourceControlException(
                $"It is checked out in '{checkedOut}'. Check out another branch there; where that folder is gone, run 'git -C \"{library}\" worktree prune'.");
        }

        if (was is not null)
        {
            string[] arguments = ["merge-base", "--is-ancestor", was, pointer.Commit];
            var ahead = git.Run(arguments, library, NoFetch);
            // 1 says that the pointer is not ahead.
            if (ahead.ExitCode is not (0 or 1))
            {
                throw Failed(arguments, ahead);
            }

            // Kept before the branch moves, so that a run cut off between the two loses nothing.
            if (ahead.ExitCode == 1)
            {
                Must(library, NoFetch, "update-ref", KeptAs(consumer, was), was);
            }
        }

        // A branch that only names another is replaced, never followed.
        Must(library, NoFetch, "update-ref", "--no-deref", target, pointer.Commit, was ?? NoCommit);
    }

    /// <summary>The folder of the main or a linked working copy that has <paramref name="branch"/> checked out, a full ref name; null where none has.</summary>
    private string? WorkingCopyOn(string repository, string branch)
    {
        var folder = "";
        foreach (var line in Must(repository, NoFetch, "worktree", "list", "--porcelain").Split('\n').Select(line => line.TrimEnd('\r')))
        {
            if (line.StartsWith("worktree ", StringComparison.Ordinal))
            {
                folder = line["worktree ".Length..];
            }
            else if (line == $"branch {branch}")
            {
                return Path.GetFullPath(folder);
            }
        }

        return null;
    }

    private IReadOnlyList<SubmodulePointer> Pointers(string checkout, IReadOnlyDictionary<string, string>? environment, string id, IReadOnlyList<string>? paths)
    {
        var wanted = paths?.ToHashSet(StringComparer.Ordinal);
        var entries = Entries(Must(checkout, environment, "ls-tree", "-r", "-z", "--full-tree", id));
        var pointers = entries.Where(entry => entry.Held[0] == "160000" && wanted?.Contains(entry.Path) != false).ToList();
        if (pointers.Count == 0 || !entries.Any(entry => entry.Path == ".gitmodules"))
        {
            return [];
        }

        var named = ModulePaths("--blob", $"{id}:.gitmodules", checkout, environment);
        return [.. pointers.Where(entry => named.Contains(entry.Path)).Select(entry => new SubmodulePointer(entry.Path, entry.Held[2]))];
    }

    public SubmoduleMove MoveSubmodule(WorkingCopy copy, string path, string commit)
    {
        var modules = Path.Combine(copy.Folder, ".gitmodules");
        var environment = InCopy(copy);
        if (!File.Exists(modules) || !ModulePaths("--file", modules).Contains(path)
            || Staged(copy.Folder, environment).Where(entry => entry.Path == path && entry.Held[0] == "160000").Select(entry => entry.Held[1]).FirstOrDefault() is not { } from)
        {
            throw new SourceControlException($"'{path}' is no submodule of this repository.");
        }

        var given = libraries();
        var library = FolderOf(given, path);
        var source = library ?? Path.Combine(_main, path);
        if (library is null && !Initialised(source))
        {
            throw new SourceControlException($"The submodule '{path}' is not initialised. Run 'git submodule update --init -- {path}' in the main checkout.");
        }

        // To git a name that begins with a dash is an option, and one that begins with ^ is what to leave out: neither names a commit.
        string[] arguments = ["rev-parse", "--verify", "--quiet", $"{commit}^{{commit}}"];
        var found = commit.Length == 0 || commit[0] is '-' or '^' ? null : git.Run(arguments, source, NoFetch);
        // 1 is git's own "no", and so is 128 with nothing said, which it gives for an entry a reflog does not hold.
        if (found is null || found.ExitCode == 1 || (found.ExitCode == 128 && found.Output.Trim().Length == 0))
        {
            throw new SourceControlException(library is null
                ? $"The submodule '{path}' has no commit '{commit}'. Run 'git -C {path} fetch' in the main checkout."
                : $"The library '{library}' of the submodule '{path}' has no commit '{commit}'. Run 'git -C \"{library}\" fetch'.");
        }

        var to = found.ExitCode == 0 ? found.Stdout.Trim() : throw Failed(arguments, found);
        if (library is not null)
        {
            RequireOnABranch(library, given!.Consumer, path, to);
            // The count and the subjects are read from the old commit too.
            RequireHeld(library, from, path, inLibrary: true);
        }
        else if (Must(source, NoFetch, "remote").Trim().Length > 0
            && Must(source, NoFetch, "for-each-ref", "--count=1", "--format=%(refname)", "--contains", to, "refs/remotes/").Trim().Length == 0)
        {
            throw new SourceControlException(
                $"No remote-tracking branch of the submodule '{path}' holds commit {to}, so another clone could not get it. Push it; where it is pushed already, run 'git -C {path} fetch' in the main checkout.");
        }

        WorkingCopyFolders.RequireNoLink(copy.Folder, [path]);
        if (library is not null)
        {
            var submodule = new LibrarySubmodule(given!.Consumer, path, library, Path.Combine(copy.Folder, path), from);
            if (Filled(copy, submodule) && LibraryChanges(copy, submodule) is { Count: > 0 } changed)
            {
                var named = string.Join(", ", changed.Take(20).Select(file => $"'{path}/{file}'")) + (changed.Count > 20 ? ", …" : "");
                throw new SourceControlException(
                    $"The folder of the submodule '{path}' holds changes that are not committed, which a move would discard: {named}. Put them back first, or move after they are committed.");
            }
        }

        // How many commits only the old one has, and how many only the new one.
        var sides = Must(source, NoFetch, "rev-list", "--left-right", "--count", $"{from}...{to}", "--").Split('\t', StringSplitOptions.TrimEntries);
        var way = sides[0] == "0" ? PointerWay.Forward : sides[1] == "0" ? PointerWay.Back : PointerWay.Aside;
        // Each subject ends in a zero byte, so that an empty one is one too.
        var subjects = Must(source, NoFetch, "log", "--max-count=20", "--no-show-signature", "-z", "--format=%s", $"{from}...{to}", "--").Split('\0')[..^1];

        Refill(copy.Folder, path, to, library, () => Must(copy.Folder, environment, "update-index", "--add", "--cacheinfo", $"160000,{to},{path}"));
        return new SubmoduleMove(from, to, way, subjects);
    }

    /// <summary>
    /// Puts the files of a commit of a submodule, and of those within it, in place of all that is in its folder of a
    /// working copy, read from <paramref name="library"/> where the submodule has one; without one the folder is left empty
    /// where the main checkout never initialised the submodule. All is written beside the copy first, so that a commit that
    /// is not there leaves the folder as it was. <paramref name="then"/> runs while what the folder held is still kept, and
    /// where it throws, the folder gets that back.
    /// </summary>
    private void Refill(string folder, string path, string recorded, string? library, Action? then = null)
    {
        var beside = $"{Path.TrimEndingDirectorySeparator(folder)}.{Guid.NewGuid().ToString("N")[..8]}";
        var stranded = false;
        var (fresh, old) = (Path.Combine(beside, "new"), Path.Combine(beside, "old"));
        var source = library ?? Path.Combine(_main, path);
        var target = Path.Combine(folder, path);
        try
        {
            Directory.CreateDirectory(fresh);
            if (library is not null)
            {
                RequireHeld(library, recorded, path, inLibrary: true);
            }

            if (library is not null || Initialised(source))
            {
                WriteFiles(source, recorded, fresh, NoFetch, inLibrary: library is not null);
                Fill(source, recorded, fresh, path + "/", [], NoLibrary, inLibrary: library is not null);
            }

            // The folder is moved whole, so that a link left in it is never followed, and one that is held open stays whole.
            if (Directory.Exists(target))
            {
                Directory.Move(target, old);
            }
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Delete(target);
            }

            try
            {
                Directory.Move(fresh, target);
            }
            catch when (Directory.Exists(old))
            {
                Directory.Move(old, target);
                throw;
            }

            try
            {
                then?.Invoke();
            }
            catch (Exception failed)
            {
                try
                {
                    Directory.Move(target, fresh);
                    if (Directory.Exists(old))
                    {
                        Directory.Move(old, target);
                    }
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    // What the folder held may be nowhere else, so it is not discarded.
                    stranded = true;
                    throw new SourceControlException(
                        $"{failed.Message.TrimEnd()}\nThe folder of the submodule '{path}' cannot be put back as it was: {e.Message} What it held is in '{old}'.");
                }

                throw;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new SourceControlException($"The folder of the submodule '{path}' cannot be replaced: {e.Message}");
        }
        finally
        {
            if (!stranded)
            {
                Folders.Discard(beside);
            }
        }
    }

    /// <summary>
    /// The paths a <c>.gitmodules</c> names as submodules: one in a <c>--file</c>, or in a <c>--blob</c> of the repository,
    /// which is the main checkout's unless another <paramref name="checkout"/> is given.
    /// </summary>
    private HashSet<string> ModulePaths(string kind, string modules, string? checkout = null, IReadOnlyDictionary<string, string>? environment = null)
    {
        string[] arguments = ["config", kind, modules, "--null", "--get-regexp", @"^submodule\..*\.path$"];
        var result = git.Run(arguments, checkout ?? _main, environment);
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
        var status = Must(copy.Folder, environment, "status", "--porcelain=v1", "-z", "--untracked-files=all", "--no-renames", "--ignore-submodules=none")
            .Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Where(entry => entry.Length > 3);
        // Status does not see a rename of nothing but case, where the file system takes the two names for one.
        var staged = Staged(copy.Folder, environment);
        var renamed = CaseRenamed(copy.Folder, environment, staged, "HEAD");

        var shared = LibrarySubmodules(copy, () => staged);
        // " D" is a folder that is gone with the pointer staged as before.
        var absent = Absent(copy, shared).Select(submodule => submodule.Path).ToHashSet(StringComparer.Ordinal);
        var seen = status.Where(entry => !(entry.StartsWith(" D", StringComparison.Ordinal) && absent.Contains(entry[3..]))).Select(entry => entry[3..]);
        var inside = shared.Where(submodule => Filled(copy, submodule))
            .SelectMany(submodule => LibraryChanges(copy, submodule).Select(path => $"{submodule.Path}/{path}"));
        return [.. seen.Concat(renamed.SelectMany(rename => new[] { rename.Was, rename.Now })).Concat(inside).Distinct(StringComparer.Ordinal)];
    }

    /// <summary>
    /// A submodule of a working copy that has a library: its path from the top, the library's folder, the submodule's
    /// folder in the copy, and the commit the pointer staged in the copy records.
    /// </summary>
    private sealed record LibrarySubmodule(string Consumer, string Path, string Library, string Folder, string Recorded);

    /// <summary>Those among the copy's staged pointers. <paramref name="staged"/> is asked only where there is a library.</summary>
    private IReadOnlyList<LibrarySubmodule> LibrarySubmodules(WorkingCopy copy, Func<List<(string[] Held, string Path)>> staged)
    {
        if (libraries() is not { Libraries.Count: > 0 } given)
        {
            return [];
        }

        return [.. staged()
            .Where(entry => entry.Held[0] == "160000" && FolderOf(given, entry.Path) is not null)
            .Select(entry => new LibrarySubmodule(given.Consumer, entry.Path, FolderOf(given, entry.Path)!, Path.Combine(copy.Folder, entry.Path), entry.Held[1]))];
    }

    // An empty or absent folder was never filled, and would read as every file of the library deleted. A link is not followed.
    private static bool Filled(WorkingCopy copy, LibrarySubmodule submodule) =>
        !WorkingCopyFolders.ThroughLink(copy.Folder, submodule.Path + "/")
        && Directory.Exists(submodule.Folder)
        && Directory.EnumerateFileSystemEntries(submodule.Folder).Any();

    /// <summary>
    /// Those that the copy's <c>.gitmodules</c> still names and whose folder is not there. Git takes such a one for a
    /// removed submodule, which it is only where its name is gone too.
    /// </summary>
    private IReadOnlyList<LibrarySubmodule> Absent(WorkingCopy copy, IReadOnlyList<LibrarySubmodule> submodules)
    {
        var gone = submodules.Where(submodule => !Path.Exists(submodule.Folder)).ToList();
        var modules = Path.Combine(copy.Folder, ".gitmodules");
        if (gone.Count == 0 || !File.Exists(modules))
        {
            return [];
        }

        var named = ModulePaths("--file", modules);
        return [.. gone.Where(submodule => named.Contains(submodule.Path))];
    }

    /// <summary>
    /// The variables that run git on the repository of a library, or of a folder within one, with <paramref name="folder"/>
    /// as its work tree.
    /// </summary>
    private Dictionary<string, string> OnLibrary(string library, string folder)
    {
        var environment = Identity();
        environment["GIT_DIR"] = Must(library, NoFetch, "rev-parse", "--absolute-git-dir").Trim();
        environment["GIT_WORK_TREE"] = folder;
        environment["GIT_NO_LAZY_FETCH"] = "1";

        // Settings of the library that would have git answer from the files of its own folder, pass entries over, or run
        // its hooks on the copy. They come after any the process was given this way.
        var count = int.TryParse(Environment.GetEnvironmentVariable("GIT_CONFIG_COUNT"), NumberStyles.None, CultureInfo.InvariantCulture, out var had) ? had : 0;
        foreach (var (key, value) in new[] { ("core.fsmonitor", "false"), ("core.sparseCheckout", "false"), ("core.hooksPath", "/dev/null") })
        {
            environment[$"GIT_CONFIG_KEY_{count}"] = key;
            environment[$"GIT_CONFIG_VALUE_{count}"] = value;
            environment["GIT_CONFIG_COUNT"] = (++count).ToString(CultureInfo.InvariantCulture);
        }

        return environment;
    }

    /// <summary>
    /// The variables that run git on the library's repository with the submodule's folder as its work tree, and an index
    /// of its own that holds the recorded commit. Nothing asked through them may be answered by the library's HEAD, which
    /// stands for whatever is checked out in the library's folder.
    /// <para>
    /// The index is kept in the working copy's git folder, so that a file is hashed again only once its times change, and
    /// is set to the recorded commit at each use. Each recorded commit has an index of its own: the files written for
    /// another may be of other sizes, by its attributes, and git calls a file of another size changed without reading it.
    /// </para>
    /// </summary>
    private Dictionary<string, string> InLibrary(WorkingCopy copy, LibrarySubmodule submodule)
    {
        // Without a repository of its own, git would answer from the one around the folder.
        if (!Initialised(submodule.Library))
        {
            throw new SourceControlException($"The library '{submodule.Library}' of the submodule '{submodule.Path}' holds no repository.");
        }

        var environment = OnLibrary(submodule.Library, submodule.Folder);
        var name = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{submodule.Path}\0{submodule.Recorded}")))[..16];
        environment["GIT_INDEX_FILE"] = Path.Combine(copy.Token, $"salon-library-{name}");

        try
        {
            Directory.CreateDirectory(submodule.Folder);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new SourceControlException($"The folder of the submodule '{submodule.Path}' cannot be made: {e.Message}");
        }

        string[] arguments = ["read-tree", "--reset", submodule.Recorded];
        var read = git.Run(arguments, submodule.Folder, environment);
        if (read.ExitCode != 0)
        {
            RequireHeld(submodule.Library, submodule.Recorded, submodule.Path, inLibrary: true);
            throw Failed(arguments, read);
        }

        return environment;
    }

    /// <summary>
    /// The paths, from the submodule's folder, of the files there that are changed, deleted or new against the recorded
    /// commit. A submodule within the library is not looked into.
    /// </summary>
    private IReadOnlyList<string> LibraryChanges(WorkingCopy copy, LibrarySubmodule submodule)
    {
        var environment = InLibrary(copy, submodule);
        Must(submodule.Folder, environment, "update-index", "-q", "--refresh");
        var staged = Staged(submodule.Folder, environment);
        var seen = Must(submodule.Folder, environment, "ls-files", "-z", "--modified", "--others", "--exclude-standard")
            .Split('\0', StringSplitOptions.RemoveEmptyEntries);
        var renamed = CaseRenamed(submodule.Folder, environment, staged, submodule.Recorded);
        var nested = staged.Where(entry => entry.Held[0] == "160000").Select(entry => entry.Path).ToList();
        return [.. seen.Concat(renamed.SelectMany(rename => new[] { rename.Was, rename.Now }))
            .Where(path => !nested.Any(within => path == within || path.StartsWith($"{within}/", StringComparison.Ordinal)))
            .Distinct(StringComparer.Ordinal)];
    }

    /// <summary>
    /// Commits the submodule's folder into its library, on top of the recorded commit, and holds the commit by a ref.
    /// Null, with no commit made, where the files are those of the recorded commit.
    /// </summary>
    private string? CommitInLibrary(WorkingCopy copy, LibrarySubmodule submodule, string text)
    {
        var environment = InLibrary(copy, submodule);
        var folder = submodule.Folder;
        StageCaseRenames(folder, environment, submodule.Recorded);
        var nested = Staged(folder, environment).Where(entry => entry.Held[0] == "160000").ToList();
        Must(folder, environment, "add", "--all");
        // A submodule within the library keeps the pointer recorded, also where its folder is gone.
        foreach (var (held, path) in nested)
        {
            Must(folder, environment, "update-index", "--add", "--cacheinfo", $"160000,{held[1]},{path}");
        }

        var tree = Must(folder, environment, "write-tree").Trim();
        if (tree == Must(folder, environment, "rev-parse", "--verify", $"{submodule.Recorded}^{{tree}}").Trim())
        {
            return null;
        }

        var commit = Must(folder, environment, "-c", "commit.gpgsign=false", "commit-tree", tree, "-p", submodule.Recorded, "-m", text).Trim();
        Must(folder, environment, "update-ref", KeptAs(submodule.Consumer, commit), commit);
        return commit;
    }

    public void PutBack(WorkingCopy copy, IReadOnlyList<string> paths)
    {
        // git follows a junction as it would a folder.
        WorkingCopyFolders.RequireNoLink(copy.Folder, paths);
        var environment = InCopy(copy);
        var shared = LibrarySubmodules(copy, () => Staged(copy.Folder, environment));
        // The consumer's git takes no path inside a submodule.
        var (held, all) = PutBackTo(copy.Folder, environment, "HEAD", [.. paths.Where(path => !shared.Any(submodule => IsInside(submodule, path)))]);

        // Git puts a pointer back and leaves the folder's files, which salon wrote and writes again.
        var modules = Path.Combine(copy.Folder, ".gitmodules");
        var put = all.ToHashSet(StringComparer.Ordinal);
        var pointers = held.Where(entry => entry.Held[0] == "160000" && put.Contains(entry.Path)).ToList();
        if (pointers.Count > 0 && File.Exists(modules))
        {
            var named = ModulePaths("--file", modules);
            var libraryOf = LibraryFolders();
            foreach (var (entry, path) in pointers.Where(pointer => named.Contains(pointer.Path)))
            {
                Refill(copy.Folder, path, entry[2], libraryOf(path));
            }
        }

        // A submodule whose own path was given is whole again, the files given inside it too.
        foreach (var submodule in shared.Where(submodule => !put.Contains(submodule.Path)))
        {
            var within = Inside(submodule, paths);
            if (within.Count > 0)
            {
                PutBackTo(submodule.Folder, InLibrary(copy, submodule), submodule.Recorded, within);
            }
        }
    }

    private static bool IsInside(LibrarySubmodule submodule, string path) => path.StartsWith($"{submodule.Path}/", PathComparison);

    /// <summary>Those of the paths that are inside the submodule's folder, from that folder.</summary>
    private static List<string> Inside(LibrarySubmodule submodule, IEnumerable<string> paths) =>
        [.. paths.Where(path => IsInside(submodule, path)).Select(path => path[(submodule.Path.Length + 1)..])];

    /// <summary>
    /// Puts paths of a work tree back as <paramref name="commit"/> has them. Answers the commit's entries, and the paths
    /// put back, which may be more than those given.
    /// </summary>
    private (List<(string[] Held, string Path)> Held, string[] All) PutBackTo(
        string folder, IReadOnlyDictionary<string, string> environment, string commit, IReadOnlyList<string> paths)
    {
        var held = Committed(folder, environment, commit);
        var committed = held.Select(entry => entry.Path).ToHashSet(StringComparer.Ordinal);

        // A rename of nothing but case is one file under two names, so either of them given is both.
        var given = paths.ToHashSet(StringComparer.Ordinal);
        var renamed = CaseRenamed(folder, environment, held, commit)
            .Where(rename => given.Contains(rename.Was) || given.Contains(rename.Now))
            .ToList();
        var spelledAnew = renamed.Select(rename => rename.Now).ToHashSet(StringComparer.Ordinal);
        string[] all = [.. paths.Concat(renamed.SelectMany(rename => new[] { rename.Was, rename.Now })).Distinct(StringComparer.Ordinal)];

        // In batches, as a command line holds only so much.
        void On(IEnumerable<string> some, params string[] command)
        {
            foreach (var batch in some.Chunk(50))
            {
                Must(folder, environment, ["--literal-pathspecs", .. command, "--", .. batch]);
            }
        }

        // A submodule's folder holds no repository here, so git is told not to go into one, whatever the settings say.
        On(all, "reset", "--quiet", "--no-recurse-submodules", commit);
        // New files go first, as one may stand where a committed file or folder was. A new spelling is no new file,
        // though git takes it for one where it does not fold the case of its letters.
        On(all.Where(path => !committed.Contains(path) && !spelledAnew.Contains(path)), "clean", "--quiet", "--force", "--force", "-d");
        // Checkout writes into the file that is there, and leaves the name it has.
        var twice = CaseRenames.HeldTwice(committed);
        CaseRenames.Respell(folder, all.Where(path => committed.Contains(path) && !twice(path)));
        On(all.Where(committed.Contains), "checkout", "--quiet", "--no-recurse-submodules", commit);
        return (held, all);
    }

    public IReadOnlyList<string> IgnoredFiles(WorkingCopy copy) =>
        Must(copy.Folder, InCopy(copy), "ls-files", "--others", "--ignored", "--exclude-standard", "-z")
            .Split('\0', StringSplitOptions.RemoveEmptyEntries);

    public IReadOnlyList<string> WouldIgnore(WorkingCopy copy, IReadOnlyList<string> paths)
    {
        var environment = InCopy(copy);
        var shared = LibrarySubmodules(copy, () => Staged(copy.Folder, environment));
        var covered = new List<string>(Unkept(copy.Folder, environment, [.. paths.Where(path => !shared.Any(submodule => IsInside(submodule, path)))]));
        foreach (var submodule in shared)
        {
            var within = Inside(submodule, paths);
            if (within.Count > 0 && !WorkingCopyFolders.ThroughLink(copy.Folder, submodule.Path + "/"))
            {
                covered.AddRange(Unkept(submodule.Folder, InLibrary(copy, submodule), within).Select(path => $"{submodule.Path}/{path}"));
            }
        }

        return covered;
    }

    /// <summary>Those of the paths of a work tree that an ignore rule covers and its index does not hold.</summary>
    private List<string> Unkept(string folder, IReadOnlyDictionary<string, string> environment, IReadOnlyList<string> paths)
    {
        var covered = new List<string>();
        // In batches, as a command line holds only so much.
        foreach (var batch in paths.Chunk(50))
        {
            // The rules alone: set against the index, git takes a path with a bracket in it for a pattern.
            string[] arguments = ["-c", "core.quotePath=false", "check-ignore", "--no-index", "--", .. batch];
            var result = git.Run(arguments, folder, environment);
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
        var tracked = Must(folder, environment, "ls-files", "-z")
            .Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        return covered.Where(path => !tracked.Contains(path)).ToList();
    }

    public string? CommitAll(WorkingCopy copy, CommitMessage message)
    {
        var text = Text(message);
        var environment = InCopy(copy);
        // Asked before anything is staged: the pointer staged now is the one the folder's files were written from.
        var shared = LibrarySubmodules(copy, () => Staged(copy.Folder, environment));
        StageCaseRenames(copy.Folder, environment, "HEAD");
        Must(copy.Folder, environment, "add", "--all");
        var absent = Absent(copy, shared);
        foreach (var submodule in shared)
        {
            // "add" took an absent folder for a removed submodule.
            var pointer = absent.Contains(submodule) ? submodule.Recorded
                : Filled(copy, submodule) ? CommitInLibrary(copy, submodule, text)
                : null;
            if (pointer is not null)
            {
                Must(copy.Folder, environment, "update-index", "--add", "--cacheinfo", $"160000,{pointer},{submodule.Path}");
            }
        }

        if (git.Run(["diff", "--cached", "--quiet", "--ignore-submodules=none"], copy.Folder, environment).ExitCode == 0)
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
    private void StageCaseRenames(string folder, IReadOnlyDictionary<string, string> environment, string commit)
    {
        // An unmerged path is listed once for each of its sides.
        var staged = Staged(folder, environment).DistinctBy(entry => entry.Path).ToList();
        var renamed = CaseRenamed(folder, environment, staged, commit);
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

    private List<(string[] Held, string Path)> Committed(string folder, IReadOnlyDictionary<string, string> environment, string commit) =>
        Entries(Must(folder, environment, "ls-tree", "-r", "-z", "--full-tree", commit));

    /// <summary>The entries of the index or of a tree, each listed as "&lt;mode&gt; … …\t&lt;path&gt;".</summary>
    private static List<(string[] Held, string Path)> Entries(string listing) =>
        listing.Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Select(entry => entry.Split('\t', 2))
            .Select(entry => (Held: entry[0].Split(' '), Path: entry[1]))
            .ToList();

    /// <summary>Those of the entries that are renamed only by case on disk, against what <paramref name="commit"/> holds.</summary>
    private IReadOnlyList<(string Was, string Now)> CaseRenamed(
        string folder, IReadOnlyDictionary<string, string> environment, List<(string[] Held, string Path)> entries, string commit) =>
        CaseRenames.Find(
            folder,
            // A submodule is a folder.
            entries.Select(entry => (entry.Path, entry.Held[0] == "160000")),
            () => Committed(folder, environment, commit).Select(entry => entry.Path));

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
