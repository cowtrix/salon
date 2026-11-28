using System.Text;
using System.Text.RegularExpressions;

namespace Salon.Core;

public static class Globs
{
    public static string Normalize(string path)
    {
        var p = path.Replace('\\', '/');
        while (p.StartsWith("./", StringComparison.Ordinal))
        {
            p = p[2..];
        }

        return p.TrimStart('/');
    }

    public static bool Matches(string pattern, string path, bool ignoreCase = false)
    {
        var options = RegexOptions.CultureInvariant | (ignoreCase ? RegexOptions.IgnoreCase : RegexOptions.None);
        return Regex.IsMatch(Normalize(path), ToRegex(Normalize(pattern)), options);
    }

    public static bool MatchesAny(IEnumerable<string> patterns, string path, bool ignoreCase = false) =>
        patterns.Any(p => Matches(p, path, ignoreCase));

    /// <summary>
    /// Conservative: true when either pattern's literal prefix is a segment-wise prefix of the other's,
    /// so some path could match both. May report overlap where none exists; never the reverse.
    /// Segments are compared the way <see cref="Matches"/> compares when ignoring case, so the two cannot disagree.
    /// </summary>
    public static bool Overlaps(string a, string b)
    {
        var pa = LiteralPrefix(a);
        var pb = LiteralPrefix(b);
        var shared = Math.Min(pa.Length, pb.Length);
        for (var i = 0; i < shared; i++)
        {
            if (!Regex.IsMatch(pb[i], $"^{Regex.Escape(pa[i])}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Conservative: true when every path <paramref name="inner"/> matches is matched by <paramref name="outer"/>,
    /// which is seen only where the two are the same pattern or the outer is a folder and everything under it.
    /// May report false where it holds; never the reverse. Case counts, as it does when a write scope is matched.
    /// </summary>
    public static bool Within(string inner, string outer)
    {
        var a = Normalize(inner);
        var b = Normalize(outer);
        if (a == b)
        {
            return true;
        }

        var folder = LiteralPrefix(b);
        if (b != string.Join('/', folder.Append("**")))
        {
            return false;
        }

        // "src/**" does not match "src" itself, so a pattern with no wildcard must go deeper than the folder.
        var prefix = LiteralPrefix(a);
        var literal = prefix.Length == a.Split('/', StringSplitOptions.RemoveEmptyEntries).Length;
        return prefix.Length >= folder.Length + (literal ? 1 : 0)
            && !folder.Where((segment, i) => segment != prefix[i]).Any();
    }

    public static string[] LiteralPrefix(string pattern)
    {
        var segments = Normalize(pattern).Split('/', StringSplitOptions.RemoveEmptyEntries);
        var count = Array.FindIndex(segments, s => s.AsSpan().IndexOfAny('*', '?', '[') >= 0);
        return count < 0 ? segments : segments[..count];
    }

    private static string ToRegex(string pattern)
    {
        var sb = new StringBuilder("^");
        for (var i = 0; i < pattern.Length; i++)
        {
            var c = pattern[i];
            if (c == '*' && i + 1 < pattern.Length && pattern[i + 1] == '*')
            {
                if (i + 2 < pattern.Length && pattern[i + 2] == '/')
                {
                    sb.Append("(?:.*/)?");
                    i += 2;
                }
                else
                {
                    sb.Append(".*");
                    i += 1;
                }
            }
            else if (c == '*')
            {
                sb.Append("[^/]*");
            }
            else if (c == '?')
            {
                sb.Append("[^/]");
            }
            else
            {
                sb.Append(Regex.Escape(c.ToString()));
            }
        }

        return sb.Append('$').ToString();
    }
}
