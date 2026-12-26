using System.Security.Cryptography;
using System.Text;

namespace Salon.SourceControl.Simulated;

/// <summary>A commit held in memory: its tree is every file's text, by path from the top with forward slashes.</summary>
internal sealed record Commit(string Id, int Sequence, IReadOnlyList<string> Parents, Signature Author, string Message, IReadOnlyDictionary<string, string> Tree, DateTimeOffset Time)
{
    /// <summary>The first line of the message.</summary>
    public string Subject => Message.Split('\n')[0].TrimEnd('\r');
}

/// <summary>A working copy the repository knows: its folder, the token given back to the caller, and the commit it is at.</summary>
internal sealed class CopyState(string folder, string token, string commit)
{
    public string Folder { get; } = folder;
    public string Token { get; } = token;
    public string Commit { get; set; } = commit;
    public CheckoutIndex Index { get; } = new();
}

/// <summary>What one checkout holds for its next commit.</summary>
internal sealed class CheckoutIndex
{
    /// <summary>The staged text of each path, null for a staged deletion.</summary>
    public Dictionary<string, string?> Staged { get; } = new(StringComparer.Ordinal);

    /// <summary>The commit being merged in, while a merge is under way.</summary>
    public string? Merging { get; set; }

    /// <summary>The paths a conflicted merge left unmerged.</summary>
    public HashSet<string> Unmerged { get; } = new(StringComparer.Ordinal);

    public void Clear()
    {
        Staged.Clear();
        Unmerged.Clear();
        Merging = null;
    }
}

/// <summary>
/// One repository in memory: commits, branches, tags and the working copies it knows. The main checkout and each
/// working copy are folders on disk; what is changed in one is the folder set against its commit's tree.
/// </summary>
internal sealed class Store(string mainRoot, string sharedFolder, Func<DateTimeOffset> now)
{
    public static readonly StringComparer PathComparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    public object Gate { get; } = new();
    public string MainRoot { get; } = mainRoot;
    public string SharedFolder { get; } = sharedFolder;
    public Dictionary<string, Commit> Commits { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, string> Branches { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, string> Tags { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, CopyState> Copies { get; } = new(PathComparer);
    public string? CheckedOutBranch { get; set; }
    public string UserName { get; set; } = "";
    public string UserEmail { get; set; } = "";
    public string? UnderWay { get; set; }
    public bool Broken { get; set; }
    public bool MergesMakeACommit { get; set; }
    public CheckoutIndex MainIndex { get; } = new();

    /// <summary>The commit the head is at when no branch is checked out; null while a branch is.</summary>
    public string? DetachedId { get; set; }

    public string HeadId => DetachedId ?? Branches[CheckedOutBranch!];

    /// <summary>Moves what is checked out to a commit: the checked-out branch, or the head itself when there is none.</summary>
    public void MoveHead(string id)
    {
        if (CheckedOutBranch is null)
        {
            DetachedId = id;
        }
        else
        {
            Branches[CheckedOutBranch] = id;
        }
    }

    public Commit Make(IReadOnlyList<string> parents, Signature author, string message, IReadOnlyDictionary<string, string> tree)
    {
        var sequence = Commits.Count + 1;
        var text = new StringBuilder().Append(sequence).Append('|').AppendJoin(',', parents).Append('|').Append(author.Name).Append('|').Append(author.Email).Append('|').Append(message);
        foreach (var (path, content) in tree.OrderBy(e => e.Key, StringComparer.Ordinal))
        {
            text.Append('\n').Append(path).Append('\0').Append(content);
        }

        var id = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(text.ToString()))).ToLowerInvariant();
        var commit = new Commit(id, sequence, parents, author, message, new Dictionary<string, string>(tree), now());
        Commits[id] = commit;
        return commit;
    }

    public Commit Find(string id) =>
        Commits.TryGetValue(id, out var commit) ? commit : throw new SourceControlException($"There is no commit '{id}'.");

    /// <summary>The commit and every one behind it.</summary>
    public HashSet<string> Ancestry(string id) => Ancestry([id]);

    public HashSet<string> Ancestry(IEnumerable<string> ids)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var todo = new Stack<string>(ids);
        while (todo.Count > 0)
        {
            var next = todo.Pop();
            if (seen.Add(next))
            {
                foreach (var parent in Commits[next].Parents)
                {
                    todo.Push(parent);
                }
            }
        }

        return seen;
    }

    /// <summary>The latest commit that both are built on, or null when they share none.</summary>
    public Commit? MergeBase(Commit ours, Commit theirs)
    {
        var common = Ancestry(ours.Id).Intersect(Ancestry(theirs.Id)).Select(Find).ToList();
        var best = common.Where(c => !common.Any(other => other.Id != c.Id && Ancestry(other.Id).Contains(c.Id)));
        return best.OrderByDescending(c => c.Sequence).FirstOrDefault();
    }

    /// <summary>
    /// Merges two trees by whole file against their base. The merged tree is null when there is no shared history;
    /// the conflicts are the paths changed on both sides to different content.
    /// </summary>
    public (Dictionary<string, string>? Tree, List<string> Conflicts) MergeTrees(Commit ours, Commit theirs)
    {
        var baseCommit = MergeBase(ours, theirs);
        if (baseCommit is null)
        {
            return (null, []);
        }

        var merged = new Dictionary<string, string>();
        var conflicts = new List<string>();
        var paths = baseCommit.Tree.Keys.Concat(ours.Tree.Keys).Concat(theirs.Tree.Keys).Distinct().Order(StringComparer.Ordinal);
        foreach (var path in paths)
        {
            baseCommit.Tree.TryGetValue(path, out var b);
            ours.Tree.TryGetValue(path, out var o);
            theirs.Tree.TryGetValue(path, out var t);
            string? result;
            if (o == t || t == b)
            {
                result = o;
            }
            else if (o == b)
            {
                result = t;
            }
            else
            {
                conflicts.Add(path);
                continue;
            }

            if (result is not null)
            {
                merged[path] = result;
            }
        }

        return (merged, conflicts);
    }

    /// <summary>A tree with files laid over it, a null text deleting the file.</summary>
    public static Dictionary<string, string> Laid(IReadOnlyDictionary<string, string> under, IReadOnlyDictionary<string, string?> files)
    {
        var tree = new Dictionary<string, string>(under);
        foreach (var (path, text) in files)
        {
            var clean = path.Replace('\\', '/').Trim('/');
            if (text is null)
            {
                tree.Remove(clean);
            }
            else
            {
                tree[clean] = text;
            }
        }

        return tree;
    }

    public static string Full(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

    public static bool Within(string folder, string root) =>
        PathComparer.Equals(folder, root) || folder.StartsWith(root + Path.DirectorySeparatorChar, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    /// <summary>Every regular file under a folder, by path from it with forward slashes. Links are not followed and not counted.</summary>
    public static Dictionary<string, string> Scan(string folder)
    {
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
        foreach (var file in Directory.EnumerateFiles(folder, "*", options))
        {
            files[Path.GetRelativePath(folder, file).Replace('\\', '/')] = File.ReadAllText(file);
        }

        return files;
    }

    public static void Write(string folder, string path, string content)
    {
        var file = Path.Combine(folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content, new UTF8Encoding(false));
    }

    public static void WriteTree(string folder, IReadOnlyDictionary<string, string> tree)
    {
        Directory.CreateDirectory(folder);
        foreach (var (path, content) in tree)
        {
            Write(folder, path, content);
        }
    }

    /// <summary>Deletes a file and the folders above it that it leaves empty, up to but not including the top.</summary>
    public static void Delete(string folder, string path)
    {
        var file = Path.Combine(folder, path);
        File.Delete(file);
        for (var dir = Path.GetDirectoryName(file); dir is not null && !PathComparer.Equals(dir, folder) && Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any(); dir = Path.GetDirectoryName(dir))
        {
            Directory.Delete(dir);
        }
    }

    /// <summary>
    /// The files of a folder as a repository whose commit has that tree sees them, and which of them it ignores. A file
    /// of the tree renamed only by case is tracked under its new name too, whatever the rules say.
    /// </summary>
    public static (Dictionary<string, string> Files, HashSet<string> Ignored) Read(string folder, IReadOnlyDictionary<string, string> tree)
    {
        var disk = Scan(folder);
        var files = new Dictionary<string, string>(disk, StringComparer.Ordinal);

        // A name the tree holds in two cases is two files, though the two may be one on disk: each is seen under its own.
        var twice = CaseRenames.HeldTwice(tree.Keys);
        foreach (var path in tree.Keys.Where(p => twice(p) && !disk.ContainsKey(p) && File.Exists(Path.Combine(folder, p))))
        {
            if (disk.Keys.FirstOrDefault(other => other.Equals(path, StringComparison.OrdinalIgnoreCase)) is { } there)
            {
                files[path] = disk[there];
                if (!tree.ContainsKey(there))
                {
                    files.Remove(there);
                }
            }
        }

        var renamed = CaseRenames.Find(folder, tree.Keys.Select(p => (p, false)), () => tree.Keys).Select(r => r.Now).ToHashSet(StringComparer.Ordinal);
        var ignore = new IgnoreRules(files.GetValueOrDefault(".gitignore"));
        return (files, files.Keys.Where(p => !tree.ContainsKey(p) && !renamed.Contains(p) && ignore.Covers(p)).ToHashSet(StringComparer.Ordinal));
    }

    /// <summary>The paths of a folder that are changed, deleted or new against a tree, ignored files left out.</summary>
    public static List<string> Changed(string folder, IReadOnlyDictionary<string, string> tree)
    {
        var (files, ignored) = Read(folder, tree);
        var changed = tree.Where(e => !files.TryGetValue(e.Key, out var now) || now != e.Value).Select(e => e.Key)
            .Concat(files.Keys.Where(p => !tree.ContainsKey(p) && !ignored.Contains(p)));
        return [.. changed.Order(StringComparer.Ordinal)];
    }

    public static List<string> Ignored(string folder, IReadOnlyDictionary<string, string> tree) =>
        [.. Read(folder, tree).Ignored.Order(StringComparer.Ordinal)];

    /// <summary>
    /// The simulation's own diff format: for each changed path in order, <c>--- a/path</c> and <c>+++ b/path</c>
    /// (<c>/dev/null</c> for the side that has no file), an <c>@@ -old +new @@</c> line counting lines, then every line
    /// of the old text with <c>-</c> and of the new text with <c>+</c>. Copies and renames come after these, each under
    /// git's <c>diff --git</c> and <c>copy</c> or <c>rename</c> lines, with the lines above only where it was edited.
    /// </summary>
    public static string Diff(IReadOnlyDictionary<string, string> from, IReadOnlyDictionary<string, string> to)
    {
        var moves = Moves(from, to);
        var moved = moves.Where(m => m.Kind == "rename").Select(m => m.From).ToHashSet(StringComparer.Ordinal);
        var arrived = moves.Select(m => m.To).ToHashSet(StringComparer.Ordinal);
        var text = new StringBuilder();
        foreach (var path in from.Keys.Concat(to.Keys).Distinct().Order(StringComparer.Ordinal))
        {
            from.TryGetValue(path, out var before);
            to.TryGetValue(path, out var after);
            if (before != after && !moved.Contains(path) && !arrived.Contains(path))
            {
                Whole(text, path, before, path, after);
            }
        }

        foreach (var (kind, source, target) in moves.OrderBy(m => m.To, StringComparer.Ordinal))
        {
            text.Append($"diff --git a/{source} b/{target}\n");
            var same = from[source] == to[target];
            if (same)
            {
                text.Append("similarity index 100%\n");
            }

            text.Append($"{kind} from {source}\n{kind} to {target}\n");
            if (!same)
            {
                Whole(text, source, from[source], target, to[target]);
            }
        }

        return text.ToString();
    }

    private static void Whole(StringBuilder text, string source, string? before, string target, string? after)
    {
        var old = before is null ? [] : Lines(before);
        var now = after is null ? [] : Lines(after);
        text.Append("--- ").Append(before is null ? "/dev/null" : "a/" + source).Append('\n');
        text.Append("+++ ").Append(after is null ? "/dev/null" : "b/" + target).Append('\n');
        text.Append($"@@ -{old.Length} +{now.Length} @@\n");
        foreach (var line in old)
        {
            text.Append('-').Append(line).Append('\n');
        }

        foreach (var line in now)
        {
            text.Append('+').Append(line).Append('\n');
        }
    }

    /// <summary>Which new paths are copies or renames, and of what: the unchanged ones first, then the removed files most alike.</summary>
    private static List<(string Kind, string From, string To)> Moves(IReadOnlyDictionary<string, string> was, IReadOnlyDictionary<string, string> now)
    {
        var moves = new List<(string Kind, string From, string To)>();
        var removed = was.Keys.Where(p => !now.ContainsKey(p)).Order(StringComparer.Ordinal).ToList();
        var edited = new List<string>();
        foreach (var path in now.Keys.Where(p => !was.ContainsKey(p)).Order(StringComparer.Ordinal))
        {
            var content = now[path];
            if (removed.Find(p => was[p] == content) is { } gone)
            {
                removed.Remove(gone);
                moves.Add(("rename", gone, path));
            }
            else if (content.Length > 0 && was.Where(e => e.Value == content).Select(e => e.Key).Order(StringComparer.Ordinal).FirstOrDefault() is { } source)
            {
                moves.Add(("copy", source, path));
            }
            else
            {
                edited.Add(path);
            }
        }

        var alike = edited
            .SelectMany(target => removed.Select(source => (Source: source, Target: target, Likeness: Likeness(was[source], now[target]))))
            .Where(pair => pair.Likeness >= 0.5)
            .OrderByDescending(pair => pair.Likeness)
            .ToList();
        foreach (var (source, target, _) in alike)
        {
            if (removed.Contains(source) && edited.Contains(target))
            {
                removed.Remove(source);
                edited.Remove(target);
                moves.Add(("rename", source, target));
            }
        }

        return moves;
    }

    /// <summary>How much of the longer text is whole lines both have, roughly as git measures a rename.</summary>
    private static double Likeness(string before, string after)
    {
        var left = Lines(before).CountBy(line => line, StringComparer.Ordinal).ToDictionary(StringComparer.Ordinal);
        var shared = 0;
        foreach (var line in Lines(after))
        {
            if (left.GetValueOrDefault(line) > 0)
            {
                left[line]--;
                shared += line.Length + 1;
            }
        }

        var longer = Math.Max(before.Length, after.Length);
        return longer == 0 ? 0 : (double)shared / longer;
    }

    private static string[] Lines(string content) => content.Length == 0 ? [] : content.TrimEnd('\n').Split('\n');
}
