namespace Salon.Core;

public enum ChangeKind
{
    Edited,
    Added,
    Deleted,
    Renamed,
    Copied,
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
                var at = line.LastIndexOf(" b/", StringComparison.Ordinal);
                file = new ChangedFile(at < 0 ? "" : Unquoted(line[(at + 3)..]), ChangeKind.Edited, 0, 0);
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
                file = file with { Kind = ChangeKind.Renamed, Path = Unquoted(line["rename to ".Length..]) };
            }
            else if (line.StartsWith("copy to ", StringComparison.Ordinal))
            {
                file = file with { Kind = ChangeKind.Copied, Path = Unquoted(line["copy to ".Length..]) };
            }
            else if (line.StartsWith("+++ b/", StringComparison.Ordinal))
            {
                file = file with { Path = Unquoted(line[6..]) };
            }
            else if (line.StartsWith("--- a/", StringComparison.Ordinal) && file.Kind == ChangeKind.Deleted)
            {
                file = file with { Path = Unquoted(line[6..]) };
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

    // Git puts a path with unusual characters in quotes, and a tab after one with spaces.
    private static string Unquoted(string path) => path.TrimEnd('\t').Trim('"');
}
