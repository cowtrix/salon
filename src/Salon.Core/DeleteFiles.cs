namespace Salon.Core;

/// <summary>How an author deletes files of its worktree: the paths it may give to the tool <c>delete</c>.</summary>
public static class DeleteFiles
{
    public const string Tool = "delete";

    public const int MostPaths = 50;

    /// <summary>Why the paths are not taken, or null when they are. Each is relative to the worktree and stays inside it.</summary>
    public static string? Refusal(IReadOnlyList<string> paths)
    {
        if (paths.Count == 0)
        {
            return "Give the paths of the files to delete, relative to the worktree.";
        }

        if (paths.Count > MostPaths)
        {
            return $"Give at most {MostPaths} paths in one call. This call gave {paths.Count}.";
        }

        foreach (var path in paths)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return "A path is empty. Give each path relative to the worktree.";
            }

            if (Path.IsPathRooted(path) || path[0] is '/' or '\\' || (path.Length >= 2 && path[1] == ':' && char.IsAsciiLetter(path[0])))
            {
                return $"The path '{path}' is absolute. Give it relative to the worktree.";
            }

            var depth = 0;
            foreach (var segment in path.Split('/', '\\'))
            {
                if (segment == "..")
                {
                    if (--depth < 0)
                    {
                        return $"The path '{path}' reaches outside the worktree with '..'. Give a path inside it.";
                    }
                }
                else if (segment.Length > 0 && segment != ".")
                {
                    depth++;
                }
            }
        }

        return null;
    }
}
