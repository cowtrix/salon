namespace Salon.Core;

/// <summary>How an author copies and moves files of its worktree: the pairs of paths it may give to <c>copy</c> and <c>move</c>.</summary>
public static class CopyFiles
{
    public const string Copy = "copy";

    public const string Move = "move";

    public const int MostPairs = 50;

    /// <summary>The most files one call writes, a folder counting each of its files.</summary>
    public const int MostFiles = 200;

    /// <summary>
    /// Why the paths are not taken, or null when they are. They are the pairs in order, each a from path and then its
    /// to path. Each is relative to the worktree, stays inside it and names something in it.
    /// </summary>
    public static string? Refusal(IReadOnlyList<string> paths)
    {
        if (paths.Count == 0 || paths.Count % 2 != 0)
        {
            return "Give pairs of a from path and a to path, each relative to the worktree.";
        }

        if (paths.Count > 2 * MostPairs)
        {
            return $"Give at most {MostPairs} pairs in one call. This call gave {paths.Count / 2}.";
        }

        foreach (var path in paths)
        {
            if (DeleteFiles.Refusal([path]) is { } why)
            {
                return why;
            }

            var segments = path.Split('/', '\\').Where(segment => segment.Length > 0 && segment != ".").ToList();
            if (segments.Count(segment => segment != "..") <= segments.Count(segment => segment == ".."))
            {
                return $"The path '{path}' names the worktree itself. Name a file or a folder inside it.";
            }

            // Windows drops a trailing dot or space and reads ':' as a stream, so such a name reaches another file than it says.
            if (segments.Any(segment => segment != ".."
                && (segment.EndsWith('.') || segment.EndsWith(' ') || segment.Contains(':') || segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)))
            {
                return $"The path '{path}' holds a name no file may have: one that ends with a dot or a space, or holds a character such as ':'.";
            }
        }

        return null;
    }
}
