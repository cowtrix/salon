namespace Salon.Core;

public enum ChangeKind
{
    Edited,
    Added,
    Deleted,
    Renamed,
    Copied,
}

/// <summary>How big a change is.</summary>
public sealed record ChangeSize(int Files, int Added, int Removed)
{
    /// <summary>Counted from a whole diff: one that was cut short counts short.</summary>
    public static ChangeSize Of(string diff)
    {
        var files = ChangedFile.Parse(diff);
        return new ChangeSize(files.Count, files.Sum(f => f.Added), files.Sum(f => f.Removed));
    }
}

/// <summary>One file of a change, as git's unified diff tells of it.</summary>
public sealed record ChangedFile(string Path, ChangeKind Kind, int Added, int Removed)
{
    /// <summary>The files of a diff, in its order. A renamed or copied file is named by its new path.</summary>
    public static IReadOnlyList<ChangedFile> Parse(string? diff)
    {
        var files = new List<ChangedFile>();
        if (string.IsNullOrEmpty(diff))
        {
            return files;
        }

        ChangedFile? file = null;
        var inHunk = false;
        foreach (var raw in diff.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.StartsWith("diff --git ", StringComparison.Ordinal))
            {
                Keep();
                file = new ChangedFile(HeaderPath(line["diff --git ".Length..]), ChangeKind.Edited, 0, 0);
                inHunk = false;
            }
            else if (file is null)
            {
                continue;
            }
            else if (inHunk)
            {
                file = line switch
                {
                    ['+', ..] => file with { Added = file.Added + 1 },
                    ['-', ..] => file with { Removed = file.Removed + 1 },
                    _ => file,
                };
            }
            else if (line.StartsWith("@@", StringComparison.Ordinal))
            {
                inHunk = true;
            }
            else if (line.StartsWith("new file mode", StringComparison.Ordinal))
            {
                file = file with { Kind = ChangeKind.Added };
            }
            else if (line.StartsWith("deleted file mode", StringComparison.Ordinal))
            {
                file = file with { Kind = ChangeKind.Deleted };
            }
            else if (line.StartsWith("rename to ", StringComparison.Ordinal))
            {
                file = file with { Kind = ChangeKind.Renamed, Path = GitPath.Unquoted(line["rename to ".Length..]) };
            }
            else if (line.StartsWith("copy to ", StringComparison.Ordinal))
            {
                file = file with { Kind = ChangeKind.Copied, Path = GitPath.Unquoted(line["copy to ".Length..]) };
            }
            else if (line.StartsWith("+++ ", StringComparison.Ordinal) && GitPath.Unquoted(line[4..]) is ['b', '/', ..] named)
            {
                file = file with { Path = named[2..] };
            }
            else if (line.StartsWith("--- ", StringComparison.Ordinal) && file.Kind == ChangeKind.Deleted && GitPath.Unquoted(line[4..]) is ['a', '/', ..] old)
            {
                file = file with { Path = old[2..] };
            }
        }

        Keep();
        return files;

        void Keep()
        {
            if (file is { Path.Length: > 0 })
            {
                files.Add(file);
            }
        }
    }

    /// <summary>
    /// The new path of a "diff --git" line's text after the words, where each path is quoted on its own. An unquoted
    /// path holds no quotation mark, so a quote after a space is where the second one starts.
    /// </summary>
    private static string HeaderPath(string names)
    {
        int second;
        if (names.StartsWith('"'))
        {
            var close = 1;
            while (close < names.Length && names[close] != '"')
            {
                close += names[close] == '\\' ? 2 : 1;
            }

            second = close + 2;
        }
        else
        {
            var quoted = names.IndexOf(" \"", StringComparison.Ordinal);
            second = quoted >= 0 ? quoted + 1 : names.LastIndexOf(" b/", StringComparison.Ordinal) + 1;
        }

        if (second <= 0 || second >= names.Length)
        {
            return "";
        }

        return GitPath.Unquoted(names[second..]) is ['b', '/', ..] named ? named[2..] : "";
    }
}
