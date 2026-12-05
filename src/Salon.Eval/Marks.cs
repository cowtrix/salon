using System.Security.Cryptography;
using System.Text;

namespace Salon.Eval;

/// <summary>Short names for a text, by which two results are told to have been given by the same one.</summary>
public static class Marks
{
    /// <summary>A shortened SHA-256. Line endings are made alike first, since a checkout may change them.</summary>
    public static string Of(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ReplaceLineEndings("\n"))))[..16];

    /// <summary>
    /// The mark of a text or prompt with each working folder replaced by a fixed name, so that the temporary folders
    /// of a run do not change it.
    /// </summary>
    /// <param name="folders">Each working folder the text may name, with the name that stands for it, such as <c>{worktree}</c>.</param>
    public static string OfText(string text, IReadOnlyDictionary<string, string> folders)
    {
        // The longest first: one folder's path may begin another's.
        foreach (var (folder, name) in folders.OrderByDescending(f => f.Key.Length))
        {
            var path = folder.TrimEnd('/', '\\');
            text = text.Replace(path.Replace('/', '\\'), name, StringComparison.Ordinal)
                .Replace(path.Replace('\\', '/'), name, StringComparison.Ordinal);
        }

        return Of(text);
    }
}
