using System.Text.RegularExpressions;

namespace Salon.Core;

/// <summary>
/// Reads an author's account for the files it says were renamed or deleted, and holds each to the paths that were
/// changed. A file is named by a path or a bare name with a known extension, mostly in backticks. An account says as
/// often that a test or a member was renamed, which names no file. It is free prose, so a claim can be missed, or
/// read where none was made.
/// </summary>
public static class ClaimedFiles
{
    private const string Extension =
        "(?:cs|razor|cshtml|csproj|slnx?|props|targets|rsp|jsx?|tsx?|mjs|cjs|vue|svelte|css|scss|html?|jsonl?|ya?ml|toml|xml|mdx?|txt|" +
        "py|rb|go|rs|java|kt|swift|c|h|cpp|hpp|php|sql|sh|ps1|cmd|bat|svg|png|jpe?g|gif|ico|diff|ini|cfg|config|lock)";

    private const string NameChar = @"[^`\s*?<>{}|""…]";

    private const string Quoted =
        $@"(?:{NameChar}*[^`\s*?<>{{}}|""…/\\]\.{Extension}|(?:{NameChar}*[/\\])?\.(?:gitignore|gitattributes|editorconfig))";

    private const string Bare = $@"(?<![\w./\\`@-])[\w@./\\-]*\w\.{Extension}(?![\w/\\`-]|\.\w)";

    // "temporary" and "scratch" are left out: a file made and deleted in one attempt leaves no changed path.
    private const string Filler = @"(?:(?:the|a|an|its|my|old|now|empty|emptied|unused|file|files|test)\s+){0,4}";

    private const string To = @"(?:\s+(?:to|as)(?:\s+the)?\s+|\s*(?:→|->|=>)\s*)";

    // "is deleted when …" says what code does, not what the author did.
    private const string Done = @"\b(?!\s+(?:if|when|whenever|once|where|unless|only|after|before|over)\b)";

    private const string Been = @"(?:,[^,.`\r\n]{0,30},)?\s+(?:is|are|was|were|(?:has|have)\s+(?:now\s+|also\s+)?been)\s+(?:now\s+|also\s+)?";

    private static readonly string List = $@"{File("f")}(?:\s*(?:,\s*and\b|,|\band\b)\s*{File("f")})*";

    private static readonly Regex Deleted = Pattern(
        $@"\bdeleted\b(?:(?:[ \t]+files?)?\**:?\**[ \t]*(?:(?:\r?\n[ \t]*)+[-*][ \t]+{File("f")}(?=[ \t]*(?:\r?$|[(:—–]|-[ \t])).*)+|\**:?\**\s+{Filler}{List})");

    private static readonly Regex Renamed = Pattern($@"\brenamed\b\**:?\**\s+{Filler}{File("from")}(?:{To}{File("to")})?");

    // The new name may come first, as in "`b.cs` (renamed from `a.cs`)".
    private static readonly Regex RenamedFrom = Pattern(
        $@"(?:{File("to")}(?:{Been}|[ \t]*[,(:—–-]?[ \t]*))?\brenamed\b\**:?\**\s+{Filler}from\s+{File("from")}(?:{To}{File("to")})?");

    // Code is moved as often as a file, so a move counts only from a file to a file or a folder.
    private static readonly Regex Moved = Pattern($@"\bmoved\s+{Filler}{File("from")}{To}(?:{File("to")}|`[^`\s]*[/\\]`)");

    private static readonly Regex WasDeleted = Pattern($@"{List}{Been}deleted{Done}");

    private static readonly Regex WasRenamed = Pattern($@"{File("from")}{Been}renamed{Done}(?!\**\s+from\b)(?:(?:{To}|\s+){File("to")})?");

    private static readonly Regex Temporary = Pattern(@"\b(?:temporary|scratch)(?:\s+file)?\s+\z");

    private static readonly Regex ClauseEnd = Pattern(@"[.!?;,](?=\s)|\n");

    private static readonly Regex Unsaid = Pattern(@"\b(?:not|never|neither|nor|nothing|no|if|whether|when|once|unless|until|should|would|could|may|might|must)\b|n't\b");

    // "The test in `a.cs` is deleted" is of the test, not the file.
    private static readonly Regex Within = Pattern(@"\b(?:in|of|from|to|into|on|under|by|with|for|at|inside|about)(?:[ \t]+|[ \t]*\r?\n[ \t]*)(?:the\s+)?\z");

    /// <summary>A rename or a deletion of files. <see cref="To"/> is empty for a deletion, and for a rename that names no new file.</summary>
    public sealed record Claim(bool Deletion, string From, string To);

    /// <summary>
    /// One line for each rename or deletion the account claims that <paramref name="changed"/> does not bear out and
    /// that is none of <paramref name="borne"/>: a deletion bears out where the file is a changed path, and a rename
    /// where both its names are.
    /// </summary>
    public static IReadOnlyList<string> Unborne(string account, IReadOnlyCollection<string> changed, IReadOnlyCollection<Claim> borne)
    {
        var lines = new List<string>();
        foreach (var claim in Read(account))
        {
            string[] names = claim.To.Length == 0 ? [claim.From] : [claim.From, claim.To];
            var missing = names.Where(name => !changed.Any(path => Names(name, path))).ToList();
            if (missing.Count == 0 || borne.Any(b => b.Deletion == claim.Deletion && Names(claim.From, b.From) && (claim.To.Length == 0 || Names(claim.To, b.To))))
            {
                continue;
            }

            lines.Add(claim.Deletion
                ? $"deleted {claim.From}"
                : $"renamed {claim.From}{(claim.To.Length == 0 ? "" : $" to {claim.To}")}; not changed: {string.Join(", ", missing)}");
        }

        return [.. lines.Distinct(StringComparer.Ordinal)];
    }

    /// <summary>The claims of the account that <paramref name="changed"/> bears out, each file given as its changed path.</summary>
    public static IEnumerable<Claim> Borne(string account, IReadOnlyCollection<string> changed) =>
        from claim in Read(account)
        from source in changed.Where(path => Names(claim.From, path))
        from target in claim.To.Length == 0 ? [""] : changed.Where(path => Names(claim.To, path))
        select new Claim(claim.Deletion, source, target);

    private static IEnumerable<Claim> Read(string account)
    {
        var deletions = Matches(Deleted).Concat(Matches(WasDeleted, passive: true))
            .SelectMany(match => match.Groups["f"].Captures.Select(c => new Claim(true, c.Value, "")));
        var renames = Matches(Renamed).Concat(Matches(RenamedFrom)).Concat(Matches(Moved)).Concat(Matches(WasRenamed, passive: true))
            .Select(match => new Claim(false, match.Groups["from"].Value, match.Groups["to"].Value));
        return deletions.Concat(renames);

        IEnumerable<Match> Matches(Regex pattern, bool passive = false) => pattern.Matches(account).Where(match =>
        {
            var before = account[..match.Index];
            var clause = before[(ClauseEnd.Matches(before).LastOrDefault() is { } end ? end.Index + 1 : 0)..];
            return !Unsaid.IsMatch(clause) && !(passive && (Within.IsMatch(before) || Temporary.IsMatch(before)));
        });
    }

    /// <summary>Whether what an account calls a file is that path: the path, its end from a folder on, or the path in full from a drive or a root.</summary>
    private static bool Names(string name, string path)
    {
        name = name.Replace('\\', '/');
        name = name.StartsWith("./", StringComparison.Ordinal) ? name[2..] : name;
        var rooted = name.StartsWith('/') || (name.Length > 1 && name[1] == ':');
        return path == name
            || path.EndsWith($"/{name}", StringComparison.Ordinal)
            || (rooted && name.EndsWith($"/{path}", StringComparison.Ordinal));
    }

    private static string File(string group) => $@"(?:\*\*)?(?:`(?<{group}>{Quoted})`|(?<{group}>{Bare}))(?:\*\*)?(?!['’]s)";

    private static Regex Pattern(string pattern) => new(pattern, RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant);
}
