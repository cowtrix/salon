using System.Globalization;
using System.Text;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine;

public sealed partial class StepFiles
{
    private const int LargePart = 60_000;

    private ToolCallResult ReadFile(IReadOnlyList<string> given)
    {
        var path = given[0];
        if (given is [_, "1"] && _pictures.Contains(path))
        {
            try
            {
                if (Plain(Path.GetDirectoryName(path)!) && Plain(path))
                {
                    return new("Picture", 0) { Picture = File.ReadAllBytes(path) };
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return new("The picture could not be read.", null, Refused: true);
            }
        }

        // As given first: a diff is listed by its full path, which the other spelling would not match.
        if (!_texts.TryGetValue(path, out var text) && !_texts.TryGetValue(Listed(path), out text))
        {
            return new("Give a path listed by list_files.", null, Refused: true);
        }

        const string modes = "Choose part (optionally whole), line with lines, or after or offset with count.";
        return given switch
        {
            [_, "clash", var clash] => CannotRead($"{clash} {modes}"),
            [_, var page] when Number(page, out var part) => Page(text, part, Part),
            [_, "whole", var page] when Number(page, out var part) => Page(text, part, LargePart),
            [_, "line", var first, var length] when Number(first, out var line) && Number(length, out var lines)
                => Lines(text, line, lines),
            [_, "after", var anchor, var length] when Number(length, out var count) => After(text, anchor, count),
            [_, "offset", var start, var length] when Number(start, out var offset) && Number(length, out var count)
                => Window(text, offset, count),
            _ => CannotRead(modes),
        };
    }

    /// <summary>
    /// One part of a file of a commit, under the rules of a step's read. A file over the size limit is not loaded.
    /// Null where the commit has no regular file at the path.
    /// </summary>
    internal static ToolCallResult? Committed(IRepository repository, string commit, string path, int part)
    {
        if (repository.ReadFileWithin(commit, Listed(path), FileLimit) is not { } file)
        {
            return null;
        }

        if (file.Content is not { } bytes)
        {
            return CannotRead("This file is over the 2 MiB size limit, so it cannot be read.");
        }

        if (!bytes.Contains((byte)0))
        {
            try
            {
                return Page(Utf8.GetString(bytes).TrimStart('\uFEFF'), part, Part);
            }
            catch (DecoderFallbackException)
            {
                // Refused below, as a file with a zero byte is.
            }
        }

        return CannotRead("This file is not UTF-8 text, so it cannot be read.");
    }

    private static bool Number(string value, out int number) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number);

    private static ToolCallResult CannotRead(string why) => new(why, null, Refused: true);

    private static int Boundary(string text, int at) =>
        at > 0 && at < text.Length && char.IsLowSurrogate(text[at]) ? at - 1 : at;

    /// <param name="what">What the refusal of a part that is not there calls the text.</param>
    internal static ToolCallResult Page(string text, int part, int size, string what = "This file")
    {
        var count = Math.Max(1, (text.Length + size - 1) / size);
        if (part < 1 || part > count)
        {
            return CannotRead($"{what} has {count} part(s). Give part from 1.");
        }

        var start = Boundary(text, (part - 1) * size);
        var end = Boundary(text, Math.Min(text.Length, part * size));
        return new($"Part {part} of {count}\n{text[start..end]}", 0);
    }

    private static ToolCallResult After(string text, string anchor, int count)
    {
        if (anchor.Length is 0 or > 500)
        {
            return CannotRead("Give after as 1 to 500 characters of exact text.");
        }

        var first = text.IndexOf(anchor, StringComparison.Ordinal);
        if (first < 0)
        {
            return CannotRead("No match for after in this file.");
        }
        var second = text.IndexOf(anchor, first + 1, StringComparison.Ordinal);
        if (second >= 0)
        {
            var line = 1;
            var firstLine = 1;
            for (var start = NextLine(text, 0); start <= second; start = NextLine(text, start))
            {
                line++;
                if (start <= first)
                {
                    firstLine = line;
                }
            }
            var where = firstLine == line ? $"on line {line}" : $"on lines {firstLine} and {line}";
            return CannotRead($"More than one match. The first two start {where}. Give a longer anchor or read by line.");
        }
        return Window(text, first + anchor.Length, count);
    }

    private static ToolCallResult Window(string text, int offset, int count)
    {
        if (offset > text.Length || Boundary(text, offset) != offset)
        {
            return CannotRead($"Give offset from 0 to {text.Length} at a character boundary.");
        }
        if (count is < 1 or > Part)
        {
            return CannotRead($"Give count from 1 to {Part}.");
        }

        var end = Boundary(text, Math.Min(offset + count, text.Length));
        if (end == offset && offset < text.Length)
        {
            end += 2;
        }
        return Slice(text, offset, end);
    }

    private static ToolCallResult Lines(string text, int line, int lines)
    {
        if (line < 1 || lines < 1)
        {
            return CannotRead("Give line and lines from 1.");
        }

        var start = 0;
        for (var i = 1; i < line && start < text.Length; i++)
        {
            start = NextLine(text, start);
        }
        if (start == text.Length)
        {
            return CannotRead("The requested line is past the end of the file.");
        }

        var end = start;
        for (var i = 0; i < lines && end < text.Length && end - start < Part; i++)
        {
            end = NextLine(text, end);
        }
        return Slice(text, start, Boundary(text, Math.Min(end, start + Part)));
    }

    private static int NextLine(string text, int start)
    {
        var length = text.AsSpan(start).IndexOfAny('\r', '\n');
        if (length < 0)
        {
            return text.Length;
        }
        var next = start + length + 1;
        return next < text.Length && text[next - 1] == '\r' && text[next] == '\n' ? next + 1 : next;
    }

    private static ToolCallResult Slice(string text, int start, int end)
    {
        var next = end == text.Length ? "End of file." : $"Continue at offset {end}.";
        return new($"Offset {start}, {end - start} characters. {next}\n{text[start..end]}", 0);
    }
}
