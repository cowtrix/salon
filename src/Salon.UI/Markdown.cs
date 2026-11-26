namespace Salon.UI;

/// <summary>A run of text within a block, as an agent's Markdown gave it.</summary>
public abstract record Inline;

public sealed record Plain(string Text) : Inline;

public sealed record CodeSpan(string Text) : Inline;

public sealed record Strong(IReadOnlyList<Inline> Inside) : Inline;

public sealed record Emphasis(IReadOnlyList<Inline> Inside) : Inline;

/// <summary>A link to a web address. Anything else written as a link is kept as the text it was.</summary>
public sealed record Link(IReadOnlyList<Inline> Inside, string Address) : Inline;

public sealed record LineBreak : Inline;

public abstract record Block;

public sealed record Heading(int Level, IReadOnlyList<Inline> Inside) : Block;

public sealed record Paragraph(IReadOnlyList<Inline> Inside) : Block;

public sealed record CodeBlock(string Text) : Block;

public sealed record ListBlock(bool Numbered, IReadOnlyList<IReadOnlyList<Inline>> Items) : Block;

/// <summary>
/// Reads the Markdown an agent commonly writes in a message: headings, paragraphs, lists, fenced code, code
/// spans, bold, italics and links. It gives back what to draw and never text to be taken as markup; what it
/// does not know is kept as the text it was.
/// </summary>
public static class Markdown
{
    public static IReadOnlyList<Block> Parse(string? text)
    {
        var lines = (text ?? "").ReplaceLineEndings("\n").Split('\n');
        var blocks = new List<Block>();
        var paragraph = new List<string>();

        void Close()
        {
            if (paragraph.Count > 0)
            {
                var inside = new List<Inline>();
                for (var i = 0; i < paragraph.Count; i++)
                {
                    if (i > 0)
                    {
                        inside.Add(new LineBreak());
                    }

                    inside.AddRange(Inlines(paragraph[i]));
                }

                blocks.Add(new Paragraph(inside));
                paragraph.Clear();
            }
        }

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var trimmed = line.Trim();
            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                Close();
                var code = new List<string>();
                for (i++; i < lines.Length && !lines[i].Trim().StartsWith("```", StringComparison.Ordinal); i++)
                {
                    code.Add(lines[i]);
                }

                blocks.Add(new CodeBlock(string.Join('\n', code)));
            }
            else if (trimmed.Length == 0)
            {
                Close();
            }
            else if (HeadingOf(trimmed) is var (level, title))
            {
                Close();
                blocks.Add(new Heading(level, Inlines(title)));
            }
            else if (ItemOf(line) is var (numbered, first))
            {
                Close();
                var items = new List<string> { first };
                for (; i + 1 < lines.Length && lines[i + 1].Trim().Length > 0; i++)
                {
                    var next = lines[i + 1];
                    if (ItemOf(next) is var (same, more) && same == numbered)
                    {
                        items.Add(more);
                    }
                    else if (ItemOf(next) is null && char.IsWhiteSpace(next[0]))
                    {
                        items[^1] += " " + next.Trim();
                    }
                    else
                    {
                        break;
                    }
                }

                blocks.Add(new ListBlock(numbered, [.. items.Select(Inlines)]));
            }
            else
            {
                paragraph.Add(trimmed);
            }
        }

        Close();
        return blocks;
    }

    private static (int Level, string Title)? HeadingOf(string line)
    {
        var level = line.TakeWhile(c => c == '#').Count();
        return level is >= 1 and <= 6 && line.Length > level && line[level] == ' ' ? (level, line[(level + 1)..].Trim()) : null;
    }

    private static (bool Numbered, string Text)? ItemOf(string line)
    {
        var text = line.TrimStart();
        if (text.Length > 2 && text[0] is '-' or '*' or '+' && text[1] == ' ')
        {
            return (false, text[2..].Trim());
        }

        var digits = text.TakeWhile(char.IsAsciiDigit).Count();
        return digits is >= 1 and <= 9 && text.Length > digits + 1 && text[digits] is '.' or ')' && text[digits + 1] == ' '
            ? (true, text[(digits + 2)..].Trim())
            : null;
    }

    /// <summary>The runs of one line. A mark with no partner is plain text.</summary>
    public static IReadOnlyList<Inline> Inlines(string text)
    {
        var runs = new List<Inline>();
        var plain = new System.Text.StringBuilder();

        void Flush()
        {
            if (plain.Length > 0)
            {
                runs.Add(new Plain(plain.ToString()));
                plain.Clear();
            }
        }

        for (var i = 0; i < text.Length;)
        {
            if (text[i] == '`' && text.IndexOf('`', i + 1) is > 0 and var close)
            {
                Flush();
                runs.Add(new CodeSpan(text[(i + 1)..close]));
                i = close + 1;
            }
            else if ((Marked(text, i, "**") ?? Marked(text, i, "__")) is { } bold)
            {
                Flush();
                runs.Add(new Strong(Inlines(bold)));
                i += bold.Length + 4;
            }
            else if ((Marked(text, i, "*") ?? (WordStart(text, i) ? Marked(text, i, "_") : null)) is { } slanted)
            {
                Flush();
                runs.Add(new Emphasis(Inlines(slanted)));
                i += slanted.Length + 2;
            }
            else if (text[i] == '[' && LinkAt(text, i) is var (label, address, length))
            {
                Flush();
                runs.Add(new Link(Inlines(label), address));
                i += length;
            }
            else
            {
                plain.Append(text[i]);
                i++;
            }
        }

        Flush();
        return runs;
    }

    /// <summary>What lies between a mark at <paramref name="at"/> and its partner, when it has one and holds something that does not begin or end with a space.</summary>
    private static string? Marked(string text, int at, string mark)
    {
        if (string.CompareOrdinal(text, at, mark, 0, mark.Length) != 0)
        {
            return null;
        }

        var from = at + mark.Length;
        var close = text.IndexOf(mark, from, StringComparison.Ordinal);
        return close > from && !char.IsWhiteSpace(text[from]) && !char.IsWhiteSpace(text[close - 1]) ? text[from..close] : null;
    }

    // An underscore inside a word, as in a file's name, marks nothing.
    private static bool WordStart(string text, int at) => at == 0 || !char.IsLetterOrDigit(text[at - 1]);

    private static (string Label, string Address, int Length)? LinkAt(string text, int at)
    {
        var close = text.IndexOf("](", at, StringComparison.Ordinal);
        var end = close < 0 ? -1 : text.IndexOf(')', close + 2);
        if (close <= at + 1 || end < 0)
        {
            return null;
        }

        var address = text[(close + 2)..end].Trim();
        return Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"
            ? (text[(at + 1)..close], address, end - at + 1)
            : null;
    }
}
