using System.Globalization;
using System.Text;
using Salon.Core;

namespace Salon.UI;

/// <summary>A piece of feedback in words, and as Markdown to paste elsewhere.</summary>
internal static class FeedbackMarkdown
{
    public static string Kind(FeedbackKind kind) => kind == FeedbackKind.Friction ? "Friction" : "Design idea";

    public static string State(FeedbackState state) => state.Status switch
    {
        FeedbackStatus.TakenUp => $"Taken up by {state.Work}",
        FeedbackStatus.Done => "Done",
        FeedbackStatus.SetAside => $"Set aside: {state.Reason}",
        _ => "Open",
    };

    /// <summary>
    /// What a person wrote and what a page held is put in code blocks and code spans, fenced by more backticks than it
    /// holds, so that none of it is read as Markdown.
    /// </summary>
    public static string Of(Feedback piece)
    {
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"## Feedback {piece.Number}: {Kind(piece.Kind)}\n\n");
        text.Append(CultureInfo.InvariantCulture, $"- Given: {piece.At:yyyy-MM-dd HH:mm zzz}\n");
        text.Append($"- Version: {Span(piece.Version)}\n");
        if (piece.Repository is { } repository)
        {
            text.Append($"- Repository: {Span(repository)}\n");
        }

        var state = piece.State.Status switch
        {
            FeedbackStatus.TakenUp => $"Taken up by {Span(piece.State.Work ?? "")}",
            FeedbackStatus.SetAside => $"Set aside: {Span(piece.State.Reason ?? "")}",
            _ => State(piece.State),
        };
        text.Append($"- State: {state}\n\n{Block(piece.Words)}");

        if (piece.Place is { } place && FeedbackRecorded.Recorded(place) is { Count: > 0 } recorded)
        {
            text.Append($"\nRecorded:\n\n{Block(string.Join('\n', recorded.Select(item => $"{item.Name}: {item.Value}")))}");
        }

        return text.ToString();
    }

    private static string Block(string text)
    {
        var fence = new string('`', Math.Max(3, LongestRun(text) + 1));
        return $"{fence}text\n{text}\n{fence}\n";
    }

    private static string Span(string text)
    {
        var line = text.ReplaceLineEndings(" ");
        var ticks = new string('`', LongestRun(line) + 1);
        var pad = line.StartsWith('`') || line.EndsWith('`') ? " " : "";
        return ticks + pad + line + pad + ticks;
    }

    private static int LongestRun(string text)
    {
        var (longest, run) = (0, 0);
        foreach (var c in text)
        {
            run = c == '`' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        return longest;
    }
}
