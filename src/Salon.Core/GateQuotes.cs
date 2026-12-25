using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Salon.Core;

/// <summary>What a gate shows for one thing it names to be read.</summary>
/// <param name="Source">What it is quoted from, as a heading over it.</param>
/// <param name="Text">The words quoted, as markdown; empty where nothing was found.</param>
/// <param name="Found">Whether what was named is there.</param>
/// <param name="Left">How many characters were cut from the end of the words; nought where none were.</param>
public sealed record GateQuote(string Source, string Text, bool Found, int Left = 0)
{
    /// <summary>The most characters one quotation keeps.</summary>
    public const int Limit = 4_000;

    /// <summary>
    /// The records that finished the steps whose words an account holds, one for each task, without repository or
    /// checkout. Null for another kind of quotation, and in a log from before these were recorded.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<RecordReference>? TakenFrom { get; init; }

    /// <summary>By content: quotations read afresh from the same record are equal.</summary>
    public bool Equals(GateQuote? other) =>
        other is not null && Source == other.Source && Text == other.Text && Found == other.Found && Left == other.Left
        && (TakenFrom ?? []).SequenceEqual(other.TakenFrom ?? []);

    public override int GetHashCode() => HashCode.Combine(Source, Text, Found, Left);

    /// <summary>A quotation of what was found, cut at the end of a line where it is over <see cref="Limit"/>; null is not found.</summary>
    public static GateQuote Of(GateRead read, string? text)
    {
        var source = SourceOf(read);
        if (text is null)
        {
            return new GateQuote(source, "", false);
        }

        if (text.Length <= Limit)
        {
            return new GateQuote(source, text, true);
        }

        var end = text.LastIndexOf('\n', Limit);
        if (end <= 0)
        {
            end = char.IsHighSurrogate(text[Limit - 1]) ? Limit - 1 : Limit;
        }

        return new GateQuote(source, text[..end], true, text.Length - end);
    }

    public static string SourceOf(GateRead read) => read switch
    {
        PassageRead { Heading: { } heading } x => $"`{x.Path}`, \"{heading}\"",
        PassageRead x => $"`{x.Path}`, {x.Item}",
        AccountRead x => $"account of {x.Step}",
        AddedRead x => $"added lines holding `{x.Words}`",
        _ => throw new ArgumentOutOfRangeException(nameof(read)),
    };
}

public static partial class Plans
{
    [GeneratedRegex(@"^ {0,3}(#{1,6})(?:[ \t]+(.*?))??(?:[ \t]+#+)?[ \t]*$")]
    private static partial Regex Heading();

    /// <summary>
    /// What stands under a heading of a markdown document, up to the next heading of its level or above. Null where
    /// the document has no such heading. None is read inside a fenced block.
    /// </summary>
    public static string? SectionOf(string text, string heading)
    {
        var (lines, fenced) = Fenced(text);
        for (var i = 0; i < lines.Length; i++)
        {
            if (fenced[i] || Heading().Match(lines[i]) is not { Success: true } found || found.Groups[2].Value != heading)
            {
                continue;
            }

            var end = i + 1;
            while (end < lines.Length && !(!fenced[end] && Heading().Match(lines[end]) is { Success: true } next && next.Groups[1].Length <= found.Groups[1].Length))
            {
                end++;
            }

            return Block(lines, i + 1, end, 0);
        }

        return null;
    }

    /// <summary>
    /// The list item of a markdown document that has an id, with the lines indented beneath it: labelled
    /// <c>R9.</c>, <c>**A1**</c>, <c>**N1. A title.**</c> or <c>[[a]]</c>, with or without a box, or else numbered with
    /// it. Null where none is.
    /// </summary>
    public static string? ItemOf(string text, string id)
    {
        var escaped = Regex.Escape(id);
        var labelled = new Regex($@"^\s*(?:[-*+]|[0-9]+[.)])\s+(?:\[[ xX\-]\]\s*)?(?:(?:\*\*{escaped}[.):]?\*\*|\[\[{escaped}\]\]|{escaped}[.):])(?=\s|$)|\*\*{escaped}[.):]\s)");
        var numbered = new Regex($@"^\s*{escaped}[.)](?=\s|$)");
        var (lines, fenced) = Fenced(text);
        foreach (var written in new[] { labelled, numbered })
        {
            for (var i = 0; i < lines.Length; i++)
            {
                if (fenced[i] || !written.IsMatch(lines[i]))
                {
                    continue;
                }

                var indent = Indent(lines[i]);
                var end = i + 1;
                while (end < lines.Length && (string.IsNullOrWhiteSpace(lines[end]) || Indent(lines[end]) > indent))
                {
                    end++;
                }

                return Block(lines, i, end, indent);
            }
        }

        return null;

        static int Indent(string line) => line.Length - line.TrimStart().Length;
    }

    /// <summary>
    /// The lines a difference adds that hold some words, as markdown, a block for each file; null where none does.
    /// </summary>
    /// <param name="skip">Whether a line of a file is left out, though it holds them.</param>
    /// <param name="last">Whether a file is written after the others.</param>
    public static string? AddedHolding(string difference, string words, Func<string, string, bool> skip, Func<string, bool> last)
    {
        var lines = difference.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
        var files = new List<(string Path, List<string> Lines)>();
        var path = "";
        var hunk = false;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (line.StartsWith("diff --git ", StringComparison.Ordinal))
            {
                hunk = false;
            }
            else if (line.StartsWith("+++ ", StringComparison.Ordinal) && i > 0 && lines[i - 1].StartsWith("--- ", StringComparison.Ordinal)
                && i + 1 < lines.Length && lines[i + 1].StartsWith("@@ ", StringComparison.Ordinal))
            {
                var named = GitPath.Unquoted(line[4..]);
                path = named.StartsWith("b/", StringComparison.Ordinal) ? named[2..] : named;
                hunk = false;
            }
            else if (line.StartsWith("@@ ", StringComparison.Ordinal))
            {
                hunk = true;
            }
            else if (hunk && line.StartsWith('+') && line.Contains(words, StringComparison.Ordinal) && !line.Contains('\0') && !skip(path, line[1..]))
            {
                if (files.Count == 0 || files[^1].Path != path)
                {
                    files.Add((path, []));
                }

                files[^1].Lines.Add(line[1..]);
            }
        }

        if (files.Count == 0)
        {
            return null;
        }

        var quoted = new StringBuilder();
        foreach (var (file, added) in files.OrderBy(f => last(f.Path)))
        {
            // Longer than any run of backticks among the lines, so that none of them closes the block.
            var fence = "```";
            while (added.Any(line => line.Contains(fence, StringComparison.Ordinal)))
            {
                fence += "`";
            }

            quoted.Append(quoted.Length == 0 ? "" : "\n\n").Append('`').Append(file).Append("`:\n\n")
                .Append(fence).Append('\n').AppendJoin('\n', added).Append('\n').Append(fence);
        }

        return quoted.ToString();
    }

    /// <summary>A document's lines, and whether each is in a fenced block or opens or closes one.</summary>
    private static (string[] Lines, bool[] Fenced) Fenced(string text)
    {
        var lines = text.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
        var fenced = new bool[lines.Length];
        string? fence = null;
        for (var i = 0; i < lines.Length; i++)
        {
            fenced[i] = fence is not null;
            if (Fence().Match(lines[i]) is { Success: true } marks && (fence is not null || marks.Groups[1].Value[0] != '`' || !marks.Groups[2].Value.Contains('`')))
            {
                var mark = marks.Groups[1].Value;
                fence = fence is null ? mark
                    : mark[0] == fence[0] && mark.Length >= fence.Length && marks.Groups[2].Value.Trim().Length == 0 ? null
                    : fence;
                fenced[i] = true;
            }
        }

        return (lines, fenced);
    }

    /// <summary>Lines of a document as one text, without the blank ones at its ends and that much indentation.</summary>
    private static string Block(string[] lines, int from, int to, int indent)
    {
        while (from < to && string.IsNullOrWhiteSpace(lines[from]))
        {
            from++;
        }

        while (to > from && string.IsNullOrWhiteSpace(lines[to - 1]))
        {
            to--;
        }

        return string.Join('\n', lines[from..to].Select(line => line[Math.Min(indent, line.Length)..]));
    }
}
