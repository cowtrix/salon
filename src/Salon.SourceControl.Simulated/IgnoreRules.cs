using System.Text.RegularExpressions;

namespace Salon.SourceControl.Simulated;

/// <summary>
/// The ignore rules the simulation knows, read from the <c>.gitignore</c> file at the top of a checkout. Supported, per line:
/// blank lines and <c>#</c> comments skipped; <c>*</c>, <c>?</c> and <c>**</c> in a name; a name with no slash matches a file or
/// folder of that name at any depth; a slash at the start, or inside the name, anchors it to the top; a slash at the end
/// makes it match folders only (so everything under such a folder). Not supported: <c>!</c> negation, escapes, character
/// classes, and ignore files below the top.
/// </summary>
internal sealed class IgnoreRules
{
    private sealed record Rule(Regex Pattern, bool Anchored, bool FoldersOnly);

    private readonly List<Rule> _rules = [];

    public IgnoreRules(string? text)
    {
        foreach (var raw in (text ?? "").Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith('!'))
            {
                continue;
            }

            var foldersOnly = line.EndsWith('/');
            line = line.TrimEnd('/');
            var anchored = line.Contains('/');
            line = line.TrimStart('/');
            if (line.Length > 0)
            {
                _rules.Add(new Rule(ToRegex(line), anchored, foldersOnly));
            }
        }
    }

    /// <summary>Whether a file, by its path from the top with forward slashes, is covered by a rule.</summary>
    public bool Covers(string path)
    {
        var parts = path.Split('/');
        foreach (var rule in _rules)
        {
            for (var i = 0; i < parts.Length; i++)
            {
                var isFile = i == parts.Length - 1;
                if (rule.FoldersOnly && isFile)
                {
                    continue;
                }

                var candidate = rule.Anchored ? string.Join('/', parts[..(i + 1)]) : parts[i];
                if (rule.Pattern.IsMatch(candidate))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static Regex ToRegex(string glob)
    {
        var text = Regex.Escape(glob).Replace(@"\*\*", ".*").Replace(@"\*", "[^/]*").Replace(@"\?", "[^/]");
        return new Regex($"^{text}$", RegexOptions.CultureInvariant);
    }
}
