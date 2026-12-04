using System.Globalization;

namespace Salon.SourceControl;

/// <summary>
/// The one writer of a commit message's text, so that every implementation writes the same. It is internal so that
/// no caller can build a prefix. What an implementation puts before the first line of salon's commits is its own.
/// </summary>
internal static class CommitRenderer
{
    /// <summary>
    /// The first line, then the body, then the trailers, with a blank line between them and no line end after the
    /// last. Throws <see cref="CommitMessageException"/> as <see cref="CommitMessage.Check"/> does.
    /// </summary>
    public static string Render(CommitMessage message, CommitBy by)
    {
        message.Check(by);

        var kind = message.Kind.Name();
        var attempt = message.Attempt?.ToString(CultureInfo.InvariantCulture);

        var prefix = new List<string>();
        var trailers = new List<string>();
        void Serves(string trailer, object address)
        {
            prefix.Add($"{address}");
            trailers.Add($"{CommitMessage.TrailerStart}{trailer}: {address}");
        }

        if (message.Task is { } task)
        {
            Serves("Task", task);
        }

        if (message.Plan is { } plan)
        {
            Serves("Plan", plan);
        }

        foreach (var step in message.Steps)
        {
            Serves("Step", step);
        }

        prefix.Add(attempt is null ? kind : $"{kind}·{attempt}");
        trailers.Add($"{CommitMessage.TrailerStart}Kind: {kind}");
        if (attempt is not null)
        {
            trailers.Add($"{CommitMessage.TrailerStart}Attempt: {attempt}");
        }

        string?[] paragraphs = [$"[{string.Join(' ', prefix)}] {message.Line}", message.BodyText, string.Join('\n', trailers)];
        return string.Join("\n\n", paragraphs.Where(paragraph => paragraph is not null));
    }
}
