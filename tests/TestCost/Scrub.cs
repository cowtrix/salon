using System.Text.RegularExpressions;

namespace TestCost;

/// <summary>A summary is committed, so no path of the machine stays in it beyond a drive letter.</summary>
internal static partial class Scrub
{
    // The known folders first: the pattern below cannot tell where a path with spaces ends when no quote closes it.
    public static string Paths(string text, IEnumerable<string> folders)
    {
        var known = folders
            .Append(Path.GetTempPath())
            .Append(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))
            .Select(folder => folder.TrimEnd('\\', '/'))
            .Where(folder => folder.Length > 2)
            .OrderByDescending(folder => folder.Length);
        foreach (var folder in known)
        {
            foreach (var spelled in new[] { folder, folder.Replace('\\', '/'), folder.Replace("\\", "\\\\", StringComparison.Ordinal) })
            {
                text = text.Replace(spelled, $"{folder[..2]}\\...", StringComparison.OrdinalIgnoreCase);
            }
        }

        return DrivePath().Replace(text, "${drive}:\\...");
    }

    // Also takes what is left after a known folder, so that nothing below it stays.
    [GeneratedRegex("""(?<![A-Za-z])(?<drive>[A-Za-z]):(?:\\|/)[^"'|<>*?\r\n`]+""")]
    private static partial Regex DrivePath();
}
