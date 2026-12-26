namespace Salon.SourceControl;

/// <summary>
/// Renames of nothing but the case of a name, under a folder on a file system that takes the two cases for one. Where it
/// tells them apart they are two names, and nothing here finds or moves anything. Paths are from the folder, with
/// forward slashes.
/// </summary>
public static class CaseRenames
{
    /// <summary>
    /// Of <paramref name="paths"/>, those that are there under another case of the name, each with that spelling. None
    /// under a name that <paramref name="committed"/> holds in two cases: those are two, of which such a file system
    /// shows only one. <paramref name="committed"/> is read only where something is found.
    /// </summary>
    public static IReadOnlyList<(string Was, string Now)> Find(
        string folder, IEnumerable<(string Path, bool IsFolder)> paths, Func<IEnumerable<string>> committed)
    {
        var listed = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var found = new List<(string Was, string Now)>();
        foreach (var (path, isFolder) in paths)
        {
            // The old name still leads there only where the two are one name, and not where a folder took a file's.
            if (OnDisk(folder, path, listed) is { } now && now != path
                && (isFolder ? Directory.Exists(Path.Combine(folder, path)) : File.Exists(Path.Combine(folder, path))))
            {
                found.Add((path, now));
            }
        }

        if (found.Count > 0)
        {
            var twice = HeldTwice(committed());
            found.RemoveAll(rename => twice(rename.Was));
        }

        return found;
    }

    /// <summary>Whether a path, or a folder it is in, is a name that <paramref name="paths"/> hold in two cases.</summary>
    public static Func<string, bool> HeldTwice(IEnumerable<string> paths)
    {
        static IEnumerable<string> Beginnings(string path)
        {
            for (var at = path.IndexOf('/'); at >= 0; at = path.IndexOf('/', at + 1))
            {
                yield return path[..at];
            }

            yield return path;
        }

        var twice = paths
            .SelectMany(Beginnings)
            .Distinct(StringComparer.Ordinal)
            .GroupBy(name => name, StringComparer.OrdinalIgnoreCase)
            .Where(spellings => spellings.Count() > 1)
            .Select(spellings => spellings.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return path => Beginnings(path).Any(twice.Contains);
    }

    /// <summary>
    /// Gives the folders and the file along each path the case the path spells them in, where they are there under
    /// another. Their content, and the names of what else is in them, stay as they are.
    /// </summary>
    public static void Respell(string folder, IEnumerable<string> paths)
    {
        var listed = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var path in paths)
        {
            var within = folder;
            foreach (var part in path.Split('/'))
            {
                var wanted = Path.Combine(within, part);
                var names = Names(within, listed);
                if (!names.Contains(part))
                {
                    if (!Path.Exists(wanted) || Other(names, part) is not { } other)
                    {
                        break;
                    }

                    Move(Path.Combine(within, other), wanted);
                    names.Remove(other);
                    names.Add(part);
                }

                within = wanted;
            }
        }
    }

    // By way of a third name, as a folder cannot be moved to its own name in another case.
    private static void Move(string from, string to)
    {
        var aside = Path.Combine(Path.GetDirectoryName(to)!, Guid.NewGuid().ToString("N"));
        try
        {
            if (Directory.Exists(from))
            {
                Directory.Move(from, aside);
                Directory.Move(aside, to);
            }
            else
            {
                File.Move(from, aside);
                File.Move(aside, to);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new SourceControlException($"'{from}' could not be given its name back: {e.Message}");
        }
    }

    /// <summary>
    /// The path as the file system under <paramref name="folder"/> spells it, or null where it holds nothing of that name
    /// in any case. <paramref name="listed"/> keeps the names of the folders already read.
    /// </summary>
    private static string? OnDisk(string folder, string path, Dictionary<string, HashSet<string>> listed)
    {
        var spelled = new List<string>();
        foreach (var part in path.Split('/'))
        {
            var names = Names(Path.Combine([folder, .. spelled]), listed);
            if ((names.Contains(part) ? part : Other(names, part)) is not { } name)
            {
                return null;
            }

            spelled.Add(name);
        }

        return string.Join('/', spelled);
    }

    private static string? Other(HashSet<string> names, string part) =>
        names.FirstOrDefault(name => name.Equals(part, StringComparison.OrdinalIgnoreCase));

    private static HashSet<string> Names(string folder, Dictionary<string, HashSet<string>> listed)
    {
        if (!listed.TryGetValue(folder, out var names))
        {
            names = Directory.Exists(folder)
                ? Directory.EnumerateFileSystemEntries(folder).Select(entry => Path.GetFileName(entry)).ToHashSet(StringComparer.Ordinal)
                : [];
            listed[folder] = names;
        }

        return names;
    }
}
