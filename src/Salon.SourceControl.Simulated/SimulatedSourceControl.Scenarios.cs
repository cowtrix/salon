using System.Security.Cryptography;
using System.Text;

namespace Salon.SourceControl.Simulated;

/// <summary>
/// What a repository holds, written so that two can be compared: equal when nothing a failed operation must leave alone
/// has changed. Outside the contract, for tests.
/// </summary>
public sealed record RepositorySnapshot(string Text)
{
    public override string ToString() => Text;
}

// Operations outside the contract, for tests: they put the repository in an awkward state or ask what it holds, in
// salon's words. The contract's promises hold after each of them. Every one throws SourceControlException for a commit,
// branch, tag or path that is not there, and changes nothing when it throws.
public sealed partial class SimulatedSourceControl
{
    /// <summary>
    /// Outside the contract, for tests. Checks the commit out with no branch: <c>CheckedOutBranch()</c> is then null and
    /// <c>Head()</c> is the commit. The main checkout's files become the commit's; throws, changing nothing, where that
    /// would overwrite a change of the person's, or while something is under way.
    /// </summary>
    public void DetachHead(string folder, string commit)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            var target = store.Find(commit);
            SwitchTo(store, target);
            store.DetachedId = target.Id;
            store.CheckedOutBranch = null;
        }
    }

    /// <summary>Outside the contract, for tests. Checks a branch out in the main checkout, as <see cref="DetachHead"/> checks a commit out.</summary>
    public void CheckOutBranch(string folder, string branch)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            if (!store.Branches.TryGetValue(branch, out var id))
            {
                throw new SourceControlException($"There is no branch '{branch}'.");
            }

            SwitchTo(store, store.Find(id));
            store.DetachedId = null;
            store.CheckedOutBranch = branch;
        }
    }

    /// <summary>
    /// Outside the contract, for tests. Moves a branch to a commit with no expected-commit check, as a person's hand does.
    /// The main checkout's files are not touched, even when the branch is the checked-out one. Throws for a branch that is missing.
    /// </summary>
    public void MoveBranch(string folder, string branch, string commit)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            var target = store.Find(commit);
            if (!store.Branches.ContainsKey(branch))
            {
                throw new SourceControlException($"There is no branch '{branch}'.");
            }

            store.Branches[branch] = target.Id;
        }
    }

    /// <summary>
    /// Outside the contract, for tests. Puts a file, or every file under a folder, of the main checkout back to what the
    /// head holds; <c>.</c> or an empty path is everything. Files the head does not have are left. Throws when the head holds nothing there.
    /// </summary>
    public void RestorePath(string folder, string path)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            var clean = path.Replace('\\', '/').Trim('/');
            var whole = clean is "" or ".";
            var head = store.Find(store.HeadId);
            var paths = head.Tree.Keys.Where(p => whole || p == clean || p.StartsWith(clean + "/", StringComparison.Ordinal)).ToList();
            if (paths.Count == 0)
            {
                throw new SourceControlException($"The head holds nothing at '{path}'.");
            }

            foreach (var p in paths)
            {
                Store.Write(store.MainRoot, p, head.Tree[p]);
            }
        }
    }

    /// <summary>
    /// Outside the contract, for tests. Everything a failed operation must leave untouched, as text that is equal when it
    /// is: the head's id, the checked-out branch, what is under way and unmerged, every branch and tag with its id, every
    /// working copy with its commit, and every file of the main checkout (ignored ones too) apart from the working
    /// copies' folders. The shared folder lies outside the main checkout and is not read.
    /// </summary>
    public RepositorySnapshot Snapshot(string folder)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            var text = new StringBuilder();
            text.Append("head ").Append(store.HeadId).Append('\n');
            text.Append("branch ").Append(store.CheckedOutBranch ?? "(none)").Append('\n');
            text.Append("underway ").Append(store.UnderWay ?? "(nothing)").Append('\n');
            foreach (var path in store.MainIndex.Unmerged.Order(StringComparer.Ordinal))
            {
                text.Append("unmerged ").Append(path).Append('\n');
            }

            foreach (var (name, id) in store.Branches.OrderBy(e => e.Key, StringComparer.Ordinal))
            {
                text.Append("branch-ref ").Append(name).Append(' ').Append(id).Append('\n');
            }

            foreach (var (name, id) in store.Tags.OrderBy(e => e.Key, StringComparer.Ordinal))
            {
                text.Append("tag-ref ").Append(name).Append(' ').Append(id).Append('\n');
            }

            foreach (var copy in store.Copies.Values.OrderBy(c => c.Folder, StringComparer.Ordinal))
            {
                text.Append("copy ").Append(copy.Folder).Append(' ').Append(copy.Commit).Append('\n');
            }

            foreach (var (path, content) in Store.Scan(store.MainRoot).OrderBy(e => e.Key, StringComparer.Ordinal))
            {
                var full = Path.Combine(store.MainRoot, path);
                if (store.Copies.Values.Any(c => Store.Within(full, c.Folder)))
                {
                    continue;
                }

                text.Append("file ").Append(path).Append(' ').Append(Hash(content)).Append('\n');
            }

            return new RepositorySnapshot(text.ToString());
        }
    }

    /// <summary>
    /// Outside the contract, for tests. Begins merging a commit into the main checkout and stops at the conflicts, as a
    /// merge that needs a person does: the head and branch stay, the clean changes and the conflicted files (with
    /// conflict markers) are written, <see cref="IRepository.UnderWay"/> says <paramref name="what"/>, and the conflicted
    /// paths are those <see cref="UnmergedPaths"/> gives. Returns them. Throws, changing nothing, when the merge would
    /// be clean, the two share no history, something is already under way, or a file it would write has changes of the person's.
    /// </summary>
    public IReadOnlyList<string> LeaveConflictedMerge(string folder, string commit, string what = "a merge")
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            if (store.UnderWay is { } under)
            {
                throw new SourceControlException($"The checkout is in the middle of something ({under}).");
            }

            var theirs = store.Find(commit);
            var ours = store.Find(store.HeadId);
            var (merged, conflicts) = store.MergeTrees(ours, theirs);
            if (merged is null)
            {
                throw new SourceControlException("The two have no history in common.");
            }

            if (conflicts.Count == 0)
            {
                throw new SourceControlException("The merge would be clean.");
            }

            StopInMerge(store.MainRoot, store.MainIndex, ours, theirs, merged, conflicts);
            if (what != "a merge")
            {
                store.MainIndex.Merging = null;
            }

            store.UnderWay = what;
            return [.. conflicts.Order(StringComparer.Ordinal)];
        }
    }

    /// <summary>
    /// Outside the contract, for tests. Begins merging a commit into the checkout the folder is in, the main one or a
    /// working copy, and stops before the commit: the clean changes are written and staged, and conflicted files are
    /// written with conflict markers and left unmerged. Throws, changing nothing, when the commit is already in what is
    /// checked out, the two share no history, a merge is under way, or a file it would write has changes of the person's.
    /// </summary>
    public void BeginMerge(string folder, string commit)
    {
        var (store, root) = Locate(folder);
        lock (store.Gate)
        {
            var (copy, index) = Checkout(store, root);
            if (index.Merging is not null || (copy is null && store.UnderWay is not null))
            {
                throw new SourceControlException("The checkout is in the middle of something.");
            }

            var theirs = store.Find(commit);
            var ours = store.Find(copy?.Commit ?? store.HeadId);
            if (store.Ancestry(ours.Id).Contains(theirs.Id))
            {
                throw new SourceControlException("That commit is already in what is checked out.");
            }

            var (merged, conflicts) = store.MergeTrees(ours, theirs);
            if (merged is null)
            {
                throw new SourceControlException("The two have no history in common.");
            }

            StopInMerge(root, index, ours, theirs, merged, conflicts);
            if (copy is null)
            {
                store.UnderWay = "a merge";
            }
        }
    }

    /// <summary>
    /// Outside the contract, for tests. Stages paths of the checkout the folder is in (a file, or a folder and what is
    /// under it; changed, new or deleted) as they are on disk now, which also settles an unmerged one.
    /// </summary>
    public void Stage(string folder, IReadOnlyList<string> paths)
    {
        var (store, root) = Locate(folder);
        lock (store.Gate)
        {
            var (copy, index) = Checkout(store, root);
            var held = store.Find(copy?.Commit ?? store.HeadId).Tree;
            var disk = Store.Scan(root);
            var found = new List<string>();
            foreach (var raw in paths)
            {
                var clean = raw.Replace('\\', '/').Trim('/');
                var covered = disk.Keys.Concat(held.Keys).Concat(index.Staged.Keys).Distinct()
                    .Where(p => p == clean || p.StartsWith(clean + "/", StringComparison.Ordinal)).ToList();
                if (covered.Count == 0)
                {
                    throw new SourceControlException($"There is nothing at '{raw}'.");
                }

                found.AddRange(covered);
            }

            foreach (var path in found)
            {
                index.Staged[path] = disk.GetValueOrDefault(path);
                index.Unmerged.Remove(path);
            }
        }
    }

    /// <summary>Outside the contract, for tests. Sets who the person's own commits are by.</summary>
    public void ConfigurePerson(string folder, Signature person)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            store.UserName = person.Name;
            store.UserEmail = person.Email;
        }
    }

    /// <summary>Outside the contract, for tests. The whole message of a commit.</summary>
    public string MessageOf(string folder, string commit)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            return store.Find(commit).Message;
        }
    }

    /// <summary>The working copy whose folder is <paramref name="root"/>, null for the main checkout, and what it holds staged.</summary>
    private static (CopyState? Copy, CheckoutIndex Index) Checkout(Store store, string root)
    {
        if (Store.PathComparer.Equals(root, store.MainRoot))
        {
            return (null, store.MainIndex);
        }

        var copy = store.Copies[root];
        return (copy, copy.Index);
    }

    private static void StopInMerge(string root, CheckoutIndex index, Commit ours, Commit theirs, Dictionary<string, string> merged, List<string> conflicts)
    {
        var touched = ours.Tree.Keys.Concat(merged.Keys).Distinct().Where(p => ours.Tree.GetValueOrDefault(p) != merged.GetValueOrDefault(p)).Concat(conflicts).Distinct().ToList();
        foreach (var path in touched)
        {
            var file = Path.Combine(root, path);
            if ((File.Exists(file) ? File.ReadAllText(file) : null) != ours.Tree.GetValueOrDefault(path))
            {
                throw new SourceControlException($"Changes in {path} would be overwritten.");
            }
        }

        foreach (var path in touched.Except(conflicts))
        {
            if (merged.TryGetValue(path, out var content))
            {
                Store.Write(root, path, content);
                index.Staged[path] = content;
            }
            else
            {
                Store.Delete(root, path);
                index.Staged[path] = null;
            }
        }

        index.Unmerged.Clear();
        foreach (var path in conflicts)
        {
            var o = ours.Tree.GetValueOrDefault(path) ?? "";
            var t = theirs.Tree.GetValueOrDefault(path) ?? "";
            Store.Write(root, path, $"<<<<<<< ours\n{o}\n=======\n{t}\n>>>>>>> theirs\n");
            index.Unmerged.Add(path);
        }

        index.Merging = theirs.Id;
    }

    /// <summary>Outside the contract, for tests. The paths a merge left unmerged, in order; empty when none (<see cref="MarkUnderWay"/> leaves none).</summary>
    public IReadOnlyList<string> UnmergedPaths(string folder)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            return [.. store.MainIndex.Unmerged.Order(StringComparer.Ordinal)];
        }
    }

    /// <summary>Outside the contract, for tests. The id of a tag. Throws when there is no such tag.</summary>
    public string TagId(string folder, string tag)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            return store.Tags.TryGetValue(tag, out var id) ? id : throw new SourceControlException($"There is no tag '{tag}'.");
        }
    }

    /// <summary>
    /// Outside the contract, for tests. An id of the file at a path in a commit (a hash of its text; not git's): the same
    /// text gives the same id, so two commits holding one file unchanged give the same. Throws when the commit or the file is not there.
    /// </summary>
    public string FileId(string folder, string commit, string path)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            return store.Find(commit).Tree.TryGetValue(path.Trim('/'), out var text)
                ? Hash(text)
                : throw new SourceControlException($"The commit '{commit}' has no file '{path}'.");
        }
    }

    /// <summary>
    /// Outside the contract, for tests. The files a commit changed against its first parent (every file for a commit with
    /// none), changed, deleted or new, in order.
    /// </summary>
    public IReadOnlyList<string> ChangedInCommit(string folder, string commit)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            var found = store.Find(commit);
            var before = found.Parents.Count == 0 ? new Dictionary<string, string>() : store.Find(found.Parents[0]).Tree;
            return [.. found.Tree.Keys.Concat(before.Keys).Distinct()
                .Where(p => found.Tree.GetValueOrDefault(p) != before.GetValueOrDefault(p)).Order(StringComparer.Ordinal)];
        }
    }

    /// <summary>Outside the contract, for tests. Every file of a commit's tree, in order.</summary>
    public IReadOnlyList<string> FilesOfCommit(string folder, string commit)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            return [.. store.Find(commit).Tree.Keys.Order(StringComparer.Ordinal)];
        }
    }

    /// <summary>
    /// Outside the contract, for tests. How many commits are behind a commit (itself counted), or, given
    /// <paramref name="notReachableFrom"/>, how many of those that commit does not have.
    /// </summary>
    public int CountCommits(string folder, string commit, string? notReachableFrom = null)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            var set = store.Ancestry(store.Find(commit).Id);
            if (notReachableFrom is not null)
            {
                set.ExceptWith(store.Ancestry(store.Find(notReachableFrom).Id));
            }

            return set.Count;
        }
    }

    /// <summary>
    /// Outside the contract, for tests. The subjects of the commits behind <paramref name="to"/> that <paramref name="from"/>
    /// does not have, newest made first.
    /// </summary>
    public IReadOnlyList<string> SubjectsBetween(string folder, string from, string to)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            var set = store.Ancestry(store.Find(to).Id);
            set.ExceptWith(store.Ancestry(store.Find(from).Id));
            return [.. set.Select(store.Find).OrderByDescending(c => c.Sequence).Select(c => c.Subject)];
        }
    }

    /// <summary>
    /// Outside the contract, for tests. Makes a commit on <paramref name="parent"/> whose files are the parent's with
    /// <paramref name="files"/> laid over them (a null text deletes the file), and returns its id. No branch moves and no
    /// checkout changes; the commit is only there to be named.
    /// </summary>
    public string MakeCommit(string folder, string parent, IReadOnlyDictionary<string, string?> files, string message, Signature author)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            var tree = Store.Laid(store.Find(parent).Tree, files);
            return store.Make([store.Find(parent).Id], author, message, tree).Id;
        }
    }

    /// <summary>
    /// Outside the contract, for tests. Makes a merge of <paramref name="second"/> into <paramref name="first"/> as a
    /// person who resolved it would: its files are the two merged with <paramref name="files"/> laid over them (a null
    /// text deletes the file). A file the two conflict in is there only where given. Returns the commit's id; no branch
    /// moves. Throws when the two share no history.
    /// </summary>
    public string MakeMerge(string folder, string first, string second, IReadOnlyDictionary<string, string?> files, string message, Signature author)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            var (a, b) = (store.Find(first), store.Find(second));
            var merged = store.MergeTrees(a, b).Tree ??throw new SourceControlException("The two have no history in common.");
            return store.Make([a.Id, b.Id], author, message, Store.Laid(merged, files)).Id;
        }
    }

    /// <summary>
    /// Outside the contract, for tests. Commits only the given paths of the main checkout (a file, or a folder and what is
    /// under it; changed, new or deleted) onto what is checked out, leaving other changes uncommitted, and returns the id.
    /// Throws when the paths hold nothing changed.
    /// </summary>
    public string CommitMainCheckoutPaths(string folder, IReadOnlyList<string> paths, string message, Signature author)
    {
        var store = Locate(folder).Store;
        lock (store.Gate)
        {
            var parent = store.Find(store.HeadId);
            var disk = Store.Scan(store.MainRoot);
            var tree = new Dictionary<string, string>(parent.Tree);
            foreach (var raw in paths)
            {
                var clean = raw.Replace('\\', '/').Trim('/');
                bool Covered(string p) => p == clean || p.StartsWith(clean + "/", StringComparison.Ordinal);
                foreach (var gone in parent.Tree.Keys.Where(Covered).Where(p => !disk.ContainsKey(p)).ToList())
                {
                    tree.Remove(gone);
                }

                foreach (var (p, text) in disk.Where(e => Covered(e.Key)))
                {
                    tree[p] = text;
                }
            }

            if (tree.Count == parent.Tree.Count && tree.All(e => parent.Tree.GetValueOrDefault(e.Key) == e.Value))
            {
                throw new SourceControlException("Nothing to commit.");
            }

            var made = store.Make([parent.Id], author, message, tree);
            store.MoveHead(made.Id);
            foreach (var staged in store.MainIndex.Staged.Keys.Where(p => parent.Tree.GetValueOrDefault(p) != tree.GetValueOrDefault(p)).ToList())
            {
                store.MainIndex.Staged.Remove(staged);
            }

            return made.Id;
        }
    }

    /// <summary>
    /// Outside the contract, for tests. Merges a commit into what the main checkout has checked out as
    /// <see cref="IRepository.Merge"/> does, with a person's own message as given. Returns null when done, else the reason.
    /// </summary>
    public string? MergeByHand(string folder, string commit, string message, Signature author) =>
        ((SimulatedRepository)Open(folder, author)).MergeAs(commit, message);

    private static string Hash(string text) => Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    /// <summary>Makes the main checkout's files those of a commit, the way a checkout does: refused where a change of the person's would be lost.</summary>
    private static void SwitchTo(Store store, Commit target)
    {
        if (store.UnderWay is { } under)
        {
            throw new SourceControlException($"The checkout is in the middle of something ({under}).");
        }

        var from = store.Find(store.HeadId);
        var touched = from.Tree.Keys.Concat(target.Tree.Keys).Distinct().Where(p => from.Tree.GetValueOrDefault(p) != target.Tree.GetValueOrDefault(p)).ToList();
        foreach (var path in touched)
        {
            var file = Path.Combine(store.MainRoot, path);
            if ((File.Exists(file) ? File.ReadAllText(file) : null) != from.Tree.GetValueOrDefault(path))
            {
                throw new SourceControlException($"Changes in {path} would be overwritten.");
            }
        }

        foreach (var path in touched)
        {
            if (target.Tree.TryGetValue(path, out var content))
            {
                Store.Write(store.MainRoot, path, content);
            }
            else
            {
                Store.Delete(store.MainRoot, path);
            }
        }
    }
}
