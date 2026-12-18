namespace Salon.Core;

public enum DiffLineKind
{
    Context,
    FileStart,
    File,
    Hunk,
    Added,
    Removed,
}

/// <summary>A stretch of a line, and whether it is among the words that changed.</summary>
public sealed record DiffPart(string Text, bool Changed);

/// <summary>One line of a unified diff. Its parts, put together, are its text.</summary>
public sealed record DiffLine(string Text, DiffLineKind Kind, IReadOnlyList<DiffPart> Parts)
{
    // What bounds the cost. A line or a pair over its limit is left unmarked, as is what follows once the diff's
    // allowance, in characters read and token pairs compared, is spent.
    private const int LongestLine = 20_000;
    private const int PairCells = 1_000_000;
    private const int DiffAllowance = 8_000_000;

    // How far ahead a removed line looks for the added line that replaces it.
    private const int Reach = 8;

    // The share of two lines' characters, spaces aside, that must be common for their words to be marked.
    private const double Alike = 0.4;

    /// <summary>The lines of a unified diff, with the words marked that differ between a removed line and its replacement.</summary>
    public static IReadOnlyList<DiffLine> Read(string diff)
    {
        var lines = new List<DiffLine>();
        var removed = new List<int>();
        var added = new List<int>();
        var allowance = DiffAllowance;
        var inHunk = false;
        foreach (var text in diff.Split('\n'))
        {
            var kind = text switch
            {
                _ when text.StartsWith("diff ", StringComparison.Ordinal) => DiffLineKind.FileStart,
                _ when text.StartsWith("@@", StringComparison.Ordinal) => DiffLineKind.Hunk,
                _ when !inHunk && (text.StartsWith("+++", StringComparison.Ordinal) || text.StartsWith("---", StringComparison.Ordinal)) => DiffLineKind.File,
                ['+', ..] => DiffLineKind.Added,
                ['-', ..] => DiffLineKind.Removed,
                _ => DiffLineKind.Context,
            };
            inHunk = kind != DiffLineKind.FileStart && (inHunk || kind == DiffLineKind.Hunk);

            // "\ No newline at end of file" may stand between the removals and the additions.
            var note = text.StartsWith('\\');
            if (!note && (kind is not (DiffLineKind.Added or DiffLineKind.Removed) || (kind == DiffLineKind.Removed && added.Count > 0)))
            {
                Pair(lines, removed, added, ref allowance);
            }

            if (kind == DiffLineKind.Removed)
            {
                removed.Add(lines.Count);
            }
            else if (kind == DiffLineKind.Added)
            {
                added.Add(lines.Count);
            }

            lines.Add(new DiffLine(text, kind, [new DiffPart(text, false)]));
        }

        Pair(lines, removed, added, ref allowance);
        return lines;
    }

    // Pairs keep the order of both runs.
    private static void Pair(List<DiffLine> lines, List<int> removed, List<int> added, ref int allowance)
    {
        var next = 0;
        foreach (var from in removed)
        {
            (double Share, int At, bool[] Old, bool[] New, List<Token> OldTokens, List<Token> NewTokens)? best = null;
            for (var at = next; at < Math.Min(next + Reach, added.Count); at++)
            {
                var old = lines[from].Text;
                var replacement = lines[added[at]].Text;
                if (old.Length > LongestLine || replacement.Length > LongestLine || allowance < old.Length + replacement.Length)
                {
                    continue;
                }

                allowance -= old.Length + replacement.Length;
                var a = Tokens(old);
                var b = Tokens(replacement);
                if (Compare(a, b, ref allowance) is { } found && found.Share >= Alike && found.Share > (best?.Share ?? 0))
                {
                    best = (found.Share, at, found.Old, found.New, a, b);
                }
            }

            if (best is { } pair)
            {
                lines[from] = Marked(lines[from], pair.OldTokens, pair.Old);
                lines[added[pair.At]] = Marked(lines[added[pair.At]], pair.NewTokens, pair.New);
                next = pair.At + 1;
            }
        }

        removed.Clear();
        added.Clear();
    }

    private readonly record struct Token(string Text)
    {
        public bool Blank => char.IsWhiteSpace(Text[0]);

        // A word that is kept counts for more than the spaces about it.
        public int Weight => Blank ? 1 : 2 * Text.Length;
    }

    // Words and runs of space are whole; every other character stands alone. The line's marker is left out.
    private static List<Token> Tokens(string line)
    {
        static int Class(char c) => char.IsLetterOrDigit(c) || c == '_' || char.IsSurrogate(c) ? 1 : char.IsWhiteSpace(c) ? 2 : 0;

        var tokens = new List<Token>();
        for (int start = 1, end; start < line.Length; start = end)
        {
            var kind = Class(line[start]);
            end = start + 1;
            while (kind != 0 && end < line.Length && Class(line[end]) == kind)
            {
                end++;
            }

            tokens.Add(new Token(line[start..end]));
        }

        return tokens;
    }

    /// <summary>Which tokens of each line are not kept in the other; null where that costs too much to find.</summary>
    private static (double Share, bool[] Old, bool[] New)? Compare(List<Token> a, List<Token> b, ref int allowance)
    {
        var head = 0;
        while (head < a.Count && head < b.Count && a[head] == b[head])
        {
            head++;
        }

        var tail = 0;
        while (tail < a.Count - head && tail < b.Count - head && a[^(tail + 1)] == b[^(tail + 1)])
        {
            tail++;
        }

        var rows = a.Count - head - tail;
        var columns = b.Count - head - tail;
        var cells = (long)rows * columns;
        if (cells > PairCells || cells > allowance)
        {
            return null;
        }

        allowance -= (int)cells;

        // The heaviest common subsequence of what lies between the common start and end.
        var weight = new int[rows + 1, columns + 1];
        for (var i = rows - 1; i >= 0; i--)
        {
            for (var j = columns - 1; j >= 0; j--)
            {
                weight[i, j] = a[head + i] == b[head + j]
                    ? weight[i + 1, j + 1] + a[head + i].Weight
                    : Math.Max(weight[i + 1, j], weight[i, j + 1]);
            }
        }

        var old = new bool[a.Count];
        var added = new bool[b.Count];
        Array.Fill(old, true, head, rows);
        Array.Fill(added, true, head, columns);
        for (int i = 0, j = 0; i < rows && j < columns;)
        {
            if (a[head + i] == b[head + j])
            {
                old[head + i++] = false;
                added[head + j++] = false;
            }
            else if (weight[i + 1, j] >= weight[i, j + 1])
            {
                i++;
            }
            else
            {
                j++;
            }
        }

        static int Inked(List<Token> tokens) => tokens.Sum(t => t.Blank ? 0 : t.Text.Length);

        var all = Inked(a) + Inked(b);
        var common = 2 * a.Where((t, i) => !old[i] && !t.Blank).Sum(t => t.Text.Length);
        return (all == 0 ? 0 : (double)common / all, old, added);
    }

    private static DiffLine Marked(DiffLine line, List<Token> tokens, bool[] changed)
    {
        // A space between two changed words is marked with them, so that they read as one change.
        for (var i = 1; i < tokens.Count - 1; i++)
        {
            changed[i] |= tokens[i].Blank && changed[i - 1] && changed[i + 1];
        }

        var parts = new List<DiffPart> { new(line.Text[..1], false) };
        for (int start = 0, end; start < tokens.Count; start = end)
        {
            end = start + 1;
            while (end < tokens.Count && changed[end] == changed[start])
            {
                end++;
            }

            parts.Add(new DiffPart(string.Concat(tokens.Skip(start).Take(end - start).Select(t => t.Text)), changed[start]));
        }

        return line with { Parts = parts };
    }
}
