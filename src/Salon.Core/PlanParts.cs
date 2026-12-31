using System.Text.RegularExpressions;

namespace Salon.Core;

/// <summary>The document of a plan a task wrote, as a commit holds it.</summary>
public sealed record WrittenPlan(string Path, string Text, string Commit);

public static partial class Plans
{
    /// <summary>
    /// A plan's document cut into parts no longer than <paramref name="longest"/>, so that each can be drawn on its own.
    /// A part ends before a heading or a step's line where one is in reach, else after a blank line, else at a line's
    /// end, none of them inside a fenced block. A block too long for one part is closed at a line's end and opened again
    /// with its own opening line: only those two lines are added to the document. A line too long for a part makes one
    /// that is longer than <paramref name="longest"/>.
    /// </summary>
    public static IReadOnlyList<string> Parts(string text, int longest)
    {
        if (text.Length <= longest)
        {
            return [text];
        }

        // Where each line begins, and after the last, where the document ends.
        List<int> at = [0];
        for (var end = text.IndexOf('\n'); end >= 0 && end + 1 < text.Length; end = text.IndexOf('\n', end + 1))
        {
            at.Add(end + 1);
        }

        var lines = at.Count;
        at.Add(text.Length);
        string Line(int i) => text[at[i]..at[i + 1]];

        // The opening line of the block each line stands in; null where it stands outside every block.
        var within = new string?[lines];
        var closes = new bool[lines];
        string? fence = null, opening = null;
        for (var i = 0; i < lines; i++)
        {
            within[i] = opening;
            if (FenceMark(Line(i).TrimEnd('\r', '\n'), ref fence))
            {
                closes[i] = fence is null;
                opening = fence is null ? null : opening ?? Line(i);
            }
        }

        List<string> parts = [];
        for (var start = 0; start < lines;)
        {
            var again = within[start] ?? "";
            var fits = start;
            while (fits < lines && again.Length + at[fits + 1] - at[start] <= longest)
            {
                fits++;
            }

            var cut = fits == lines ? lines
                : Last(i => within[i] is null && Begins(Line(i)))
                    ?? Last(i => within[i] is null && string.IsNullOrWhiteSpace(Line(i - 1)))
                    ?? Last(i => within[i] is null)
                    // Not before the line that closes the block, which would leave it to open an empty one.
                    ?? Last(i => !closes[i] && again.Length + at[i] - at[start] + Closing(within[i]!).Length <= longest)
                    ?? start + 1;
            var closing = cut < lines && within[cut] is { } open ? Closing(open) : "";
            parts.Add(again + text[at[start]..at[cut]] + closing);
            start = cut;

            // The last line, after the first, that a part may end before.
            int? Last(Func<int, bool> may)
            {
                for (var i = Math.Min(fits, lines - 1); i > start; i--)
                {
                    if (may(i))
                    {
                        return i;
                    }
                }

                return null;
            }
        }

        return parts;
    }

    /// <summary>A heading or a step's line. One indented further would be drawn as code where it began a part.</summary>
    private static bool Begins(string line)
    {
        line = line.TrimEnd('\r', '\n');
        return Heading().IsMatch(line)
            || (line.Length - line.TrimStart(' ').Length <= 3
                && Checkbox().Match(line) is { Success: true } box
                && StepLine().IsMatch(box.Groups[2].Value.Trim()));
    }

    /// <summary>The line that closes the block a line opened, indented as it is, so that it closes within the same list item.</summary>
    private static string Closing(string opening)
    {
        var indent = opening.Length - opening.TrimStart(' ').Length;
        var mark = Fence().Match(opening.TrimEnd('\r', '\n')).Groups[1].Value;
        return opening[..indent] + mark + (opening.EndsWith("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n");
    }
}
