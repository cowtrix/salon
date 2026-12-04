using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// The messages of salon's commits. Their lines are made of free text, descriptions, titles, headings and branches'
/// names among it, so each is fitted to what <see cref="CommitMessage.Check"/> takes: no commit fails on its line.
/// </summary>
internal static class CommitLines
{
    public static CommitMessage Message(CommitKind kind, string text, string suffix = "") => new(kind, Fit(text, suffix, kind.Name()));

    /// <summary>
    /// The first line of <paramref name="text"/> that says anything, without a beginning that reads as a prefix, cut
    /// with <c>…</c> so that <paramref name="suffix"/> follows it within the limit; <paramref name="otherwise"/> where
    /// nothing is left to say.
    /// </summary>
    private static string Fit(string text, string suffix, string otherwise)
    {
        var line = text.ReplaceLineEndings("\n").Split('\n')
            .Select(one => Unprefixed(string.Concat(one.Select(c => char.IsControl(c) ? ' ' : c))))
            .FirstOrDefault(one => one.Length > 0) ?? otherwise;
        var room = CommitMessage.LineLimit - suffix.Length;
        if (line.Length > room)
        {
            var keep = char.IsHighSurrogate(line[room - 2]) ? room - 2 : room - 1;
            line = $"{line[..keep].TrimEnd()}…";
        }

        return line + suffix;
    }

    private static string Unprefixed(string line)
    {
        const string Salons = "salon:";
        while (true)
        {
            line = line.Trim();
            if (line.StartsWith(Salons, StringComparison.Ordinal))
            {
                line = line[Salons.Length..];
            }
            else if (line.StartsWith('['))
            {
                // A whole bracket before other words goes; a bracket that holds all there is keeps its words.
                var close = line.IndexOf(']');
                line = close > 0 && line[(close + 1)..].Trim().Length > 0 ? line[(close + 1)..] : line[1..].TrimEnd(']');
            }
            else
            {
                return line;
            }
        }
    }
}
