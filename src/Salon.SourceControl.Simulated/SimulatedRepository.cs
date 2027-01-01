using System.Text;

namespace Salon.SourceControl.Simulated;

/// <summary>A repository of the simulation, reached from one folder of it. Every member holds the store's lock while it runs.</summary>
internal sealed class SimulatedRepository(Store store, string root, Signature author) : IRepository
{
    private const string SalonStart = "salon: ";

    public string RootFolder => root;

    public string MainRootFolder => store.MainRoot;

    public string SharedFolder
    {
        get
        {
            Directory.CreateDirectory(store.SharedFolder);
            return store.SharedFolder;
        }
    }

    public string Head() => Locked(() => store.HeadId);

    public string? CheckedOutBranch() => Locked<string?>(() => store.CheckedOutBranch);

    public string ResolveBranch(string branch) => Locked(() =>
        store.Branches.TryGetValue(branch, out var id) ? id : throw new SourceControlException($"There is no branch '{branch}'."));

    public bool BranchExists(string branch) => Locked(() => store.Branches.ContainsKey(branch));

    public IReadOnlyDictionary<string, string> BranchTips() => Locked<IReadOnlyDictionary<string, string>>(() => new Dictionary<string, string>(store.Branches));

    public void CreateBranch(string branch, string commit) => Locked(() =>
    {
        if (string.IsNullOrWhiteSpace(branch))
        {
            throw new SourceControlException("A branch needs a name.");
        }

        if (store.Branches.ContainsKey(branch))
        {
            throw new SourceControlException($"The branch '{branch}' exists.");
        }

        store.Branches[branch] = store.Find(commit).Id;
    });

    public void AdvanceBranch(string branch, string commit, string expected) => Locked(() =>
    {
        var target = store.Find(commit);
        if (!store.Branches.TryGetValue(branch, out var now))
        {
            throw new SourceControlException($"There is no branch '{branch}'.");
        }

        if (now != expected)
        {
            throw new SourceControlException($"The branch '{branch}' is not at '{expected}'.");
        }

        store.Branches[branch] = target.Id;
    });

    public bool DeleteBranch(string branch, string expected) => Locked(() =>
    {
        if (!store.Branches.TryGetValue(branch, out var now) || now != expected)
        {
            return false;
        }

        if (branch == store.CheckedOutBranch)
        {
            throw new SourceControlException($"The branch '{branch}' is checked out.");
        }

        return store.Branches.Remove(branch);
    });

    public string Tag(string name, string commit) => Locked(() =>
    {
        var target = store.Find(commit);
        for (var n = 1; ; n++)
        {
            var candidate = n == 1 ? name : $"{name}-{n}";
            if (!store.Tags.TryGetValue(candidate, out var tagged))
            {
                store.Tags[candidate] = target.Id;
                return candidate;
            }

            if (tagged == target.Id)
            {
                return candidate;
            }
        }
    });

    public IReadOnlyList<string> TagsBeginning(string prefix) => Locked<IReadOnlyList<string>>(() =>
        [.. store.Tags.Keys.Where(tag => tag.StartsWith(prefix, StringComparison.Ordinal)).Order(StringComparer.Ordinal)]);

    public CommitInfo Describe(string commit) => Log(commit, 1)[0].Info;

    public IReadOnlyList<LogEntry> Log(string from, int count) => Locked<IReadOnlyList<LogEntry>>(() =>
    {
        var entries = new List<LogEntry>();
        for (var next = store.Find(from); entries.Count < count; next = store.Find(next.Parents[0]))
        {
            var bySalon = next.Author == author && next.Subject.StartsWith(SalonStart, StringComparison.Ordinal);
            entries.Add(new LogEntry(next.Id, new CommitInfo(next.Parents, next.Author, next.Subject, bySalon, next.Time)));
            if (next.Parents.Count == 0)
            {
                break;
            }
        }

        return entries;
    });

    public bool Carries(string commit, CommitMessage message)
    {
        var text = Text(message);
        return Locked(() => store.Find(commit) is var found && found.Author == author && found.Message.TrimEnd('\n', '\r') == text);
    }

    public string? ResolveCommit(string name) => Locked<string?>(() =>
    {
        if (store.Commits.ContainsKey(name))
        {
            return name;
        }

        if (store.Tags.TryGetValue(name, out var tagged) || store.Branches.TryGetValue(name, out tagged))
        {
            return tagged;
        }

        if (name == "HEAD")
        {
            return store.HeadId;
        }

        var starting = name.Length >= 4 ? store.Commits.Keys.Where(id => id.StartsWith(name, StringComparison.OrdinalIgnoreCase)).Take(2).ToList() : [];
        return starting.Count == 1 ? starting[0] : null;
    });

    public bool HasCommit(string commit) => Locked(() => store.Commits.ContainsKey(commit));

    public IReadOnlySet<string> Present(IReadOnlyCollection<string> commits) => Locked<IReadOnlySet<string>>(() =>
        commits.Where(store.Commits.ContainsKey).ToHashSet(StringComparer.OrdinalIgnoreCase));

    public IReadOnlySet<string> Behind(IReadOnlyCollection<string> commits) => Locked<IReadOnlySet<string>>(() =>
        store.Ancestry(commits.Where(store.Commits.ContainsKey)));

    // Nothing here changes what lies behind a commit.
    public string AncestryRecords() => Locked(() => "");

    public bool IsAncestor(string commit, string of) => Locked(() =>
        store.Commits.ContainsKey(commit) && store.Commits.ContainsKey(of) && store.Ancestry(of).Contains(commit));

    public IReadOnlyList<string>? Conflicts(string ours, string theirs) => Locked<IReadOnlyList<string>?>(() =>
    {
        var a = store.Find(ours);
        var b = store.Find(theirs);
        if (store.Ancestry(a.Id).Contains(b.Id) || store.Ancestry(b.Id).Contains(a.Id))
        {
            return [];
        }

        return store.MergeTrees(a, b).Conflicts;
    });

    public IReadOnlyList<string> PathsChanged(string from, string to) => Locked<IReadOnlyList<string>>(() =>
    {
        var a = store.Find(from).Tree;
        var b = store.Find(to).Tree;
        return [.. a.Keys.Union(b.Keys).Where(path => a.GetValueOrDefault(path) != b.GetValueOrDefault(path)).Order(StringComparer.Ordinal)];
    });

    public string? UnderWay() => Locked<string?>(() => store.UnderWay);

    public bool HasUncommittedChanges() => Locked(() => Store.Changed(store.MainRoot, store.Find(store.HeadId).Tree).Count > 0);

    public IReadOnlyList<string> UncommittedPaths() => Locked<IReadOnlyList<string>>(() => Store.Changed(store.MainRoot, store.Find(store.HeadId).Tree));

    public string? Merge(string commit, CommitMessage message) => MergeAs(commit, Text(message));

    /// <summary><see cref="Merge"/> with the whole text of the message as it is to be written, which a person's merge is.</summary>
    internal string? MergeAs(string commit, string message) => Locked<string?>(() =>
    {
        if (store.UnderWay is { } under)
        {
            return $"Not merged: the checkout is in the middle of something ({under}).";
        }

        if (!store.Commits.TryGetValue(commit, out var theirs))
        {
            return $"Not merged: there is no commit '{commit}'.";
        }

        var ours = store.Find(store.HeadId);
        if (store.Ancestry(ours.Id).Contains(theirs.Id))
        {
            return null;
        }

        IReadOnlyDictionary<string, string> tree;
        if (store.Ancestry(theirs.Id).Contains(ours.Id))
        {
            tree = theirs.Tree;
        }
        else
        {
            var (merged, conflicts) = store.MergeTrees(ours, theirs);
            if (merged is null)
            {
                return "Not merged: the two have no history in common.";
            }

            if (conflicts.Count > 0)
            {
                return $"Not merged: conflicts in {string.Join(", ", conflicts)}.";
            }

            tree = merged;
        }

        var touched = Touched(ours.Tree, tree);
        if (InTheWay(ours.Tree, touched) is { } changed)
        {
            return $"Not merged: changes in {changed} would be overwritten.";
        }

        var result = ReferenceEquals(tree, theirs.Tree) && !store.MergesMakeACommit ? theirs : store.Make([ours.Id, theirs.Id], author, message, tree);
        Take(tree, touched);
        store.MoveHead(result.Id);
        return null;
    });

    public string CommitAs(string files, IReadOnlyList<string> parents, CommitMessage message)
    {
        var text = Text(message);
        return Locked(() => store.Make([.. parents.Select(parent => store.Find(parent).Id)], author, text, store.Find(files).Tree).Id);
    }

    public string? FastForward(string commit) => Locked<string?>(() =>
    {
        if (store.UnderWay is { } under)
        {
            return $"Not moved: the checkout is in the middle of something ({under}).";
        }

        if (!store.Commits.TryGetValue(commit, out var target))
        {
            return $"Not moved: there is no commit '{commit}'.";
        }

        var ours = store.Find(store.HeadId);
        if (store.Ancestry(ours.Id).Contains(target.Id))
        {
            return null;
        }

        if (!store.Ancestry(target.Id).Contains(ours.Id))
        {
            return "Not moved: it is no fast-forward.";
        }

        var touched = Touched(ours.Tree, target.Tree);
        if (InTheWay(ours.Tree, touched) is { } changed)
        {
            return $"Not moved: changes in {changed} would be overwritten.";
        }

        Take(target.Tree, touched);
        store.MoveHead(target.Id);
        return null;
    });

    private static List<string> Touched(IReadOnlyDictionary<string, string> from, IReadOnlyDictionary<string, string> to) =>
        [.. from.Keys.Concat(to.Keys).Distinct().Where(p => from.GetValueOrDefault(p) != to.GetValueOrDefault(p))];

    /// <summary>The first of the paths about to change in the main checkout that is not as the head left it, or null.</summary>
    private string? InTheWay(IReadOnlyDictionary<string, string> head, IReadOnlyList<string> touched) => touched.FirstOrDefault(path =>
    {
        var file = Path.Combine(store.MainRoot, path);
        return (File.Exists(file) ? File.ReadAllText(file) : null) != head.GetValueOrDefault(path);
    });

    private void Take(IReadOnlyDictionary<string, string> tree, IReadOnlyList<string> touched)
    {
        foreach (var path in touched)
        {
            if (tree.TryGetValue(path, out var content))
            {
                Store.Write(store.MainRoot, path, content);
            }
            else
            {
                Store.Delete(store.MainRoot, path);
            }
        }
    }

    public string? CommitStaged(CommitMessage message) => Locked<string?>(() =>
    {
        var text = CommitRenderer.Render(message, CommitBy.Hand);
        var main = Store.PathComparer.Equals(root, store.MainRoot);
        var copy = main ? null : store.Copies.GetValueOrDefault(root) ?? throw new SourceControlException($"There is no working copy in '{root}'.");
        var index = copy?.Index ?? store.MainIndex;
        var parent = store.Find(copy?.Commit ?? store.HeadId);
        var tree = Store.Laid(parent.Tree, index.Staged);
        var changed = tree.Count != parent.Tree.Count || tree.Any(e => parent.Tree.GetValueOrDefault(e.Key) != e.Value);
        if (!changed && index.Merging is null)
        {
            return null;
        }

        if (index.Unmerged.Count > 0)
        {
            throw new SourceControlException($"The commit was not made: paths are left unmerged: {string.Join(", ", index.Unmerged.Order(StringComparer.Ordinal))}.");
        }

        if (store.UserName.Length == 0)
        {
            throw new SourceControlException("The commit was not made: no one is configured to commit as.");
        }

        IReadOnlyList<string> parents = index.Merging is { } merging ? [parent.Id, merging] : [parent.Id];
        var made = store.Make(parents, new Signature(store.UserName, store.UserEmail), text, tree);
        if (copy is not null)
        {
            copy.Commit = made.Id;
        }
        else
        {
            store.MoveHead(made.Id);
            if (index.Merging is not null)
            {
                store.UnderWay = null;
            }
        }

        index.Clear();
        return made.Id;
    });

    public string? CommitMainFile(string relativePath, CommitMessage message) => Locked<string?>(() =>
    {
        var text = Text(message);
        var file = Path.Combine(store.MainRoot, relativePath);
        if (!File.Exists(file))
        {
            throw new SourceControlException($"There is no file '{relativePath}' in the main checkout.");
        }

        var parent = store.Find(store.HeadId);
        var content = File.ReadAllText(file);
        if (parent.Tree.GetValueOrDefault(relativePath) == content)
        {
            return null;
        }

        var ignoring = Path.Combine(store.MainRoot, ".gitignore");
        if (!parent.Tree.ContainsKey(relativePath) && new IgnoreRules(File.Exists(ignoring) ? File.ReadAllText(ignoring) : null).Covers(relativePath))
        {
            throw new SourceControlException($"The commit was not made: an ignore rule covers '{relativePath}'.");
        }

        var made = store.Make([parent.Id], author, text, new Dictionary<string, string>(parent.Tree) { [relativePath] = content });
        store.MoveHead(made.Id);
        store.MainIndex.Staged.Remove(relativePath);
        return made.Id;
    });

    public string? MergeCommits(string ours, string theirs, CommitMessage message) => Locked<string?>(() =>
    {
        var text = Text(message);
        var a = store.Find(ours);
        var b = store.Find(theirs);
        if (store.Ancestry(a.Id).Contains(b.Id))
        {
            return a.Id;
        }

        if (store.Ancestry(b.Id).Contains(a.Id))
        {
            return b.Id;
        }

        var (merged, conflicts) = store.MergeTrees(a, b);
        return merged is null || conflicts.Count > 0 ? null : store.Make([a.Id, b.Id], author, text, merged).Id;
    });

    public string? MergeMarked(string ours, string theirs, CommitMessage message) => Locked<string?>(() =>
    {
        var text = Text(message);
        var a = store.Find(ours);
        var b = store.Find(theirs);
        if (store.Ancestry(a.Id).Contains(b.Id) || store.Ancestry(b.Id).Contains(a.Id))
        {
            return null;
        }

        var (merged, conflicts) = store.MergeTrees(a, b);
        if (merged is null || conflicts.Count == 0)
        {
            return null;
        }

        foreach (var path in conflicts)
        {
            a.Tree.TryGetValue(path, out var o);
            b.Tree.TryGetValue(path, out var t);
            merged[path] = o is null || t is null
                ? (o ?? t)!
                : $"<<<<<<< {a.Id}\n{Ended(o)}=======\n{Ended(t)}>>>>>>> {b.Id}\n";
        }

        return store.Make([a.Id, b.Id], author, text, merged).Id;

        static string Ended(string text) => text.EndsWith('\n') || text.Length == 0 ? text : text + "\n";
    });

    public bool FileExistsAt(string commit, string path) => Locked(() =>
    {
        if (!store.Commits.TryGetValue(commit, out var found))
        {
            return false;
        }

        var named = path.StartsWith("./", StringComparison.Ordinal) ? path[2..] : path;
        var clean = named.Trim('/');
        if (named.Length == 0)
        {
            return true;
        }

        return (!named.EndsWith('/') && found.Tree.ContainsKey(clean))
            || found.Tree.Keys.Any(p => p.StartsWith(clean + "/", StringComparison.Ordinal));
    });

    public string? ReadFileAt(string commit, string path) => Locked<string?>(() =>
        store.Commits.TryGetValue(commit, out var found) ? found.Tree.GetValueOrDefault(path) : null);

    public IReadOnlyList<string?> ReadFilesAt(IReadOnlyList<(string Commit, string Path)> files) =>
        Locked<IReadOnlyList<string?>>(() => [.. files.Select(file => ReadFileAt(file.Commit, file.Path))]);

    public CommittedFile? ReadFileWithin(string commit, string path, int limit) => Locked<CommittedFile?>(() =>
    {
        if (!store.Commits.TryGetValue(commit, out var found) || !found.Tree.TryGetValue(path, out var text))
        {
            return null;
        }

        var size = Encoding.UTF8.GetByteCount(text);
        return new(size, size <= limit ? Encoding.UTF8.GetBytes(text) : null);
    });

    public IReadOnlyList<string> ListFilesAt(string commit, string folder) => Locked<IReadOnlyList<string>>(() =>
    {
        var prefix = folder.Trim('/') + "/";
        return store.Commits.TryGetValue(commit, out var found)
            ? [.. found.Tree.Keys
                .Where(p => p.StartsWith(prefix, StringComparison.Ordinal) && p.IndexOf('/', prefix.Length) < 0)
                .Order(StringComparer.Ordinal)]
            : [];
    });

    public IReadOnlyList<string> ListFilesUnder(string commit, string folder) => Locked<IReadOnlyList<string>>(() =>
    {
        var clean = folder.Trim('/');
        var prefix = clean.Length == 0 ? "" : clean + "/";
        return store.Commits.TryGetValue(commit, out var found)
            ? [.. found.Tree.Keys.Where(p => p.StartsWith(prefix, StringComparison.Ordinal)).Order(StringComparer.Ordinal)]
            : [];
    });

    public string UserName() => Locked(() => store.UserName);

    public void WriteDiff(string from, string to, string file) => Locked(() =>
    {
        var text = Store.Diff(store.Find(from).Tree, store.Find(to).Tree);
        try
        {
            File.WriteAllText(file, text, new UTF8Encoding(false));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new SourceControlException($"The file '{file}' cannot be written: {e.Message}");
        }
    });

    public string? ReadDiff(string from, string to) => Locked<string?>(() =>
        store.Commits.TryGetValue(from, out var a) && store.Commits.TryGetValue(to, out var b) ? Store.Diff(a.Tree, b.Tree) : null);

    public void Export(string commit, string folder) => Locked(() => Store.WriteTree(Store.Full(folder), store.Find(commit).Tree));

    // A file tree of the simulation holds no pointer, so there is never a submodule.
    public IReadOnlyList<Submodule> FillSubmodules(string folder, string commit) => [];

    public IReadOnlyList<SubmodulePointer> SubmodulesAt(string commit, IReadOnlyList<string> paths) => Locked<IReadOnlyList<SubmodulePointer>>(() =>
    {
        store.Find(commit);
        return [];
    });

    public SubmoduleMove MoveSubmodule(WorkingCopy copy, string path, string commit) =>
        throw new SourceControlException($"'{path}' is no submodule of this repository.");

    // It holds no submodule.
    public IReadOnlyList<string>? PathsChangedWithLibraries(string from, string to) => PathsChanged(from, to);

    public IReadOnlyList<UnmergedPointer> UnmergedPointers(string ours, string theirs) => [];

    // With no submodule there is no library to read, so none is ever asked for.
    public IRepository WithLibraries(Func<SubmoduleLibraries?> libraries) => this;

    public SubmoduleLibraries? GivenLibraries() => null;

    public IReadOnlyList<LibraryBranchNotSet> SetLibraryBranches(string branch) => [];

    public WorkingCopy AddWorkingCopy(string folder, string commit) => Locked(() =>
    {
        var found = store.Find(commit);
        var full = Store.Full(folder);
        if (File.Exists(full) || store.Copies.ContainsKey(full) || (Directory.Exists(full) && Directory.EnumerateFileSystemEntries(full).Any()))
        {
            throw new SourceControlException($"The folder '{folder}' is taken.");
        }

        WorkingCopyFolders.Make(full);
        Store.WriteTree(full, found.Tree);
        var copy = new CopyState(full, Guid.NewGuid().ToString("N"), found.Id);
        store.Copies[full] = copy;
        return new WorkingCopy(full, copy.Token);
    });

    public void RemoveWorkingCopy(string folder) => Locked(() =>
    {
        var full = Store.Full(folder);
        if (store.Copies.Remove(full))
        {
            DeleteFolder(full);
        }
    });

    public void RemoveWorkingCopiesUnder(string folder) => Locked(() =>
    {
        foreach (var gone in store.Copies.Values.Where(c => !Directory.Exists(c.Folder)).ToList())
        {
            store.Copies.Remove(gone.Folder);
        }

        var full = Store.Full(folder);
        if (!Directory.Exists(full))
        {
            return;
        }

        foreach (var copy in store.Copies.Values.Where(c => Store.PathComparer.Equals(Path.GetDirectoryName(c.Folder), full)).ToList())
        {
            store.Copies.Remove(copy.Folder);
        }

        DeleteFolder(full);
    });

    public IReadOnlyList<string> ChangedPaths(WorkingCopy copy) => Locked(() =>
    {
        var state = Known(copy);
        return Store.Changed(state.Folder, store.Find(state.Commit).Tree);
    });

    public void PutBack(WorkingCopy copy, IReadOnlyList<string> paths) => Locked(() =>
    {
        var state = Known(copy);
        var tree = store.Find(state.Commit).Tree;
        WorkingCopyFolders.RequireNoLink(state.Folder, paths);
        if (paths.FirstOrDefault(path => !Store.Within(Store.Full(Path.Combine(state.Folder, path)), state.Folder)) is { } outside)
        {
            throw new SourceControlException($"'{outside}' is not in the working copy.");
        }

        // A rename of nothing but case is one file under two names, so either of them given is both.
        var given = paths.ToHashSet(StringComparer.Ordinal);
        var renamed = CaseRenames.Find(state.Folder, tree.Keys.Select(path => (path, false)), () => tree.Keys)
            .Where(rename => given.Contains(rename.Was) || given.Contains(rename.Now))
            .ToList();
        var spelledAnew = renamed.Select(rename => rename.Now).ToHashSet(StringComparer.Ordinal);
        var all = paths.Concat(renamed.SelectMany(rename => new[] { rename.Was, rename.Now })).Distinct(StringComparer.Ordinal).ToList();

        foreach (var path in all.Where(path => !tree.ContainsKey(path) && !spelledAnew.Contains(path) && File.Exists(Path.Combine(state.Folder, path))))
        {
            Store.Delete(state.Folder, path);
        }

        var twice = CaseRenames.HeldTwice(tree.Keys);
        CaseRenames.Respell(state.Folder, all.Where(path => tree.ContainsKey(path) && !twice(path)));
        foreach (var path in all)
        {
            if (tree.TryGetValue(path, out var content))
            {
                Store.Write(state.Folder, path, content);
            }

            state.Index.Staged.Remove(path);
        }
    });

    public IReadOnlyList<string> IgnoredFiles(WorkingCopy copy) => Locked(() =>
    {
        var state = Known(copy);
        return Store.Ignored(state.Folder, store.Find(state.Commit).Tree);
    });

    public IReadOnlyList<string> WouldIgnore(WorkingCopy copy, IReadOnlyList<string> paths) => Locked<IReadOnlyList<string>>(() =>
    {
        var state = Known(copy);
        var tree = store.Find(state.Commit).Tree;
        var ignoring = Path.Combine(state.Folder, ".gitignore");
        var ignore = new IgnoreRules(File.Exists(ignoring) ? File.ReadAllText(ignoring) : null);
        return paths.Where(path => !tree.ContainsKey(path) && ignore.Covers(path)).ToList();
    });

    public string? CommitAll(WorkingCopy copy, CommitMessage message) => Locked<string?>(() =>
    {
        var text = Text(message);
        var state = Known(copy);
        var parent = store.Find(state.Commit);
        if (Store.Changed(state.Folder, parent.Tree).Count == 0)
        {
            return null;
        }

        var (files, ignored) = Store.Read(state.Folder, parent.Tree);
        var tree = files.Where(e => !ignored.Contains(e.Key)).ToDictionary(e => e.Key, e => e.Value);
        state.Commit = store.Make([parent.Id], author, text, tree).Id;
        state.Index.Clear();
        return state.Commit;
    });

    public string CommitFile(WorkingCopy copy, string relativePath, CommitMessage message) => Locked(() =>
    {
        var text = Text(message);
        var state = Known(copy);
        var path = relativePath.Replace('\\', '/').Trim('/');
        var file = Store.Full(Path.Combine(state.Folder, path));
        if (!Store.Within(file, state.Folder) || !File.Exists(file))
        {
            throw new SourceControlException($"There is no file '{relativePath}' in the working copy.");
        }

        var parent = store.Find(state.Commit);
        var tree = new Dictionary<string, string>(parent.Tree) { [path] = File.ReadAllText(file) };
        if (parent.Tree.GetValueOrDefault(path) == tree[path])
        {
            throw new SourceControlException($"The file '{relativePath}' is not changed.");
        }

        state.Commit = store.Make([parent.Id], author, text, tree).Id;
        state.Index.Staged.Remove(path);
        return state.Commit;
    });

    /// <summary>The whole text of a commit of salon's. Throws <see cref="CommitMessageException"/> where the message does not hold together.</summary>
    private static string Text(CommitMessage message) => SalonStart + CommitRenderer.Render(message, CommitBy.Salon);

    /// <summary>The copy the token says it is, or an exception: a folder that holds a different copy now does not redirect anything.</summary>
    private CopyState Known(WorkingCopy copy) =>
        store.Copies.TryGetValue(Store.Full(copy.Folder), out var state) && state.Token == copy.Token
            ? state
            : throw new SourceControlException($"There is no working copy in '{copy.Folder}'.");

    private static void DeleteFolder(string folder)
    {
        try
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Held open by something: it stays, and the next RemoveWorkingCopiesUnder takes it.
        }
    }

    private T Locked<T>(Func<T> action)
    {
        lock (store.Gate)
        {
            return action();
        }
    }

    private void Locked(Action action) => Locked(() =>
    {
        action();
        return 0;
    });
}
