using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Salon.Core;

/// <summary>The sections of a plan's document that list questions.</summary>
public enum QuestionSection
{
    Decided,
    AuthorsChoices,
    Open,
}

/// <summary>A question as a plan's document lists it, known by the task that put it and its number there.</summary>
/// <param name="Title">As headed, without the full stop that ends it.</param>
/// <param name="Said">What follows the heading, in one line.</param>
/// <param name="First">The index of its first line in the document, from nought.</param>
/// <param name="Last">The index of its last line.</param>
public sealed record QuestionEntry(Address Task, long Number, QuestionSection Section, string Title, string Said, int First, int Last)
{
    /// <summary>Whether it says the plan was written on this option.</summary>
    public bool WrittenOn(string option) => Said.StartsWith($"Written on option {option}.", StringComparison.Ordinal);

    public bool Of(Address task, long number) => Task == task && Number == number;
}

/// <summary>
/// The form a task's questions take in a plan: list items headed <c>**Choice N of SAL-TK-n: title.**</c> or
/// <c>**Question N of …**</c> under "Decided", "The author's choices" and "Open".
/// </summary>
public static partial class PlanQuestions
{
    private const int Width = 100;
    private const string Nothing = "Nothing.";

    /// <summary>An entry's first line and those beneath it, joined: a heading may break over lines.</summary>
    [GeneratedRegex(@"^- \*\*(?:Choice|Question)\s+([0-9]+)\s+of\s+([A-Z0-9]{3}-TK-[0-9]+)\s*:\s*(.*?[.?!])\*\*(?=\s|$)\s*(.*)$")]
    private static partial Regex Headed();

    [GeneratedRegex(@"^ {0,3}(`{3,}|~{3,})(.*)$")]
    private static partial Regex Fence();

    [GeneratedRegex(@"^#{1,2}(\s|$)")]
    private static partial Regex SectionEnd();

    /// <summary>A word that would open a block of its own, a fence or a checkbox among them, were a line to begin with it.</summary>
    [GeneratedRegex(@"^(?:[-*+>#=|]|```|~~~|[0-9]+[.)])")]
    private static partial Regex BlockMark();

    /// <summary>The entries of a document, in the order written. None is read inside a fenced block.</summary>
    public static IReadOnlyList<QuestionEntry> Read(string text) => Scan(Split(text)).Entries;

    /// <summary>
    /// The document with the thread's entry moved from "Open": to "Decided" where the first reply takes the option
    /// the plan was written on and says nothing, and to "The author's choices" where such a choice is withdrawn.
    /// Given back as it is in every other case, and where "Open" has no entry saying that option.
    /// </summary>
    public static string Move(string text, Address task, QuestionThread thread)
    {
        if (thread.Put is not ChoicesOffered { ProceedsMeanwhile: true, Elevated: { } elevated } choice
            || choice.Options.FirstOrDefault(o => o.Id == elevated) is not { } option)
        {
            return text;
        }

        QuestionSection target;
        string said;
        if (thread.Replies is [var first, ..])
        {
            if (first.Option != elevated || !string.IsNullOrWhiteSpace(first.Text))
            {
                return text;
            }

            target = QuestionSection.Decided;
            said = Taken(option, first);
        }
        else if (thread.Withdrawn is { } withdrawn)
        {
            target = QuestionSection.AuthorsChoices;
            said = Withdrawal(elevated, withdrawn);
        }
        else
        {
            return text;
        }

        var lines = Split(text);
        if (Scan(lines).Entries.FirstOrDefault(e => e.Section == QuestionSection.Open && e.Of(task, thread.Number) && e.WrittenOn(elevated)) is not { } entry)
        {
            return text;
        }

        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var unended = !text.EndsWith('\n');
        if (unended)
        {
            lines[^1] += newline;
        }

        Remove(lines, entry, newline);
        Add(lines, target, Wrapped($"- {Heading(thread.Put, task, entry.Title)} {said}"), newline);
        var moved = string.Concat(lines);
        return unended ? moved.TrimEnd('\r', '\n') : moved;
    }

    /// <summary>What a document's entry for an answered choice says after its heading; null where it has none.</summary>
    public static string? AnswerIn(string text, Address plan, string letter)
    {
        var lines = text.ReplaceLineEndings("\n").Split('\n');
        var at = Array.FindLastIndex(lines, line => line.StartsWith($"- **{plan}{letter}:", StringComparison.Ordinal));
        if (at < 0)
        {
            return null;
        }

        var entry = string.Join(' ', lines.Skip(at).TakeWhile((line, index) => index == 0 || line.StartsWith("  ", StringComparison.Ordinal)).Select(line => line.Trim()));
        var heading = entry.IndexOf("** ", StringComparison.Ordinal);
        return heading < 0 ? null : entry[(heading + 3)..];
    }

    /// <summary>
    /// The document with an entry under "Decided" for each answered choice, headed with the choice's
    /// address and title.
    /// </summary>
    public static string Answered(string text, Address plan, IReadOnlyList<ChoiceAnswered> answers)
    {
        if (answers.Count == 0)
        {
            return text;
        }

        var lines = Split(text);
        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var unended = !text.EndsWith('\n');
        if (unended)
        {
            lines[^1] += newline;
        }

        foreach (var answer in answers)
        {
            var title = OneLine(answer.Choice.Title);
            var heading = $"**{plan}{answer.Choice.Step}: {title}{(title.EndsWith('.') || title.EndsWith('?') || title.EndsWith('!') ? "" : ".")}**";
            var option = answer.Choice.Options.FirstOrDefault(o => o.Letter == answer.Option);
            var who = $"({Person(answer.By)}, {Date(answer.At)})";
            var said = answer.Picked is not null
                ? $"{who}: Picked {(answer.Picked.Count == 0 ? "none" : string.Join(", ", answer.PickedTicks.Select(t => t.Name)))}."
                : option is null
                ? $"{who}:"
                : $"Option {option.Letter} {who}: \"{OneLine(option.Label)}\". Leads to: {OneLine(option.LeadsTo)}";
            if (OneLine(answer.Words) is { Length: > 0 } words)
            {
                said += option is null && answer.Picked is null ? $" \"{words}\"" : $"{(said.EndsWith('.') ? "" : ".")} In words: \"{words}\"";
            }

            Add(lines, QuestionSection.Decided, Wrapped($"- {heading} {said}"), newline);
        }

        var decided = string.Concat(lines);
        return unended ? decided.TrimEnd('\r', '\n') : decided;
    }

    /// <summary>Why the document does not list a task's questions as they stand, each with the line to write.</summary>
    public static IReadOnlyList<string> Refusals(string text, Address task, IReadOnlyList<QuestionThread> threads)
    {
        var entries = Read(text);
        var refusals = new List<string>();
        foreach (var thread in threads)
        {
            var listed = entries.Where(e => e.Of(task, thread.Number)).ToList();
            var open = listed.Where(e => e.Section == QuestionSection.Open).ToList();
            var name = $"Question {thread.Number} of {task}";
            var heading = $"- {Heading(thread.Put, task, listed.FirstOrDefault()?.Title ?? "<title>")}";
            var elevated = thread.Put is ChoicesOffered { ProceedsMeanwhile: true } choice ? choice.Elevated : null;
            if (thread.Replies.Count > 0)
            {
                var line = $"{heading} {Answer(thread)}";
                if (open.Count > 0)
                {
                    refusals.Add($"{name} is answered and has an entry under \"Open\". Take that entry out, and have this under \"Decided\": {line}");
                }

                if (listed.All(e => e.Section != QuestionSection.Decided))
                {
                    refusals.Add($"{name} is answered and has no entry under \"Decided\". Write there: {line}");
                }
            }
            else if (elevated is not null && thread.Withdrawn is { } withdrawn)
            {
                if (open.Count > 0)
                {
                    refusals.Add($"{name} is withdrawn and has an entry under \"Open\". Take that entry out, and write under \"The author's choices\": {heading} {Withdrawal(elevated, withdrawn)}");
                }
            }
            else if (elevated is not null && !open.Any(e => e.WrittenOn(elevated)))
            {
                refusals.Add($"{name} is unanswered, and \"Open\" has no entry saying the plan is written on option {elevated}. Write there: {heading} Written on option {elevated}. <what it holds up>");
            }
        }

        return refusals;
    }

    /// <summary>The bold heading of a question's entry, as <see cref="Read"/> takes it.</summary>
    public static string Heading(QuestionPut put, Address task, string title) =>
        $"**{(put is ChoicesOffered ? "Choice" : "Question")} {put.Seq} of {task}: {title}{(title.EndsWith('?') || title.EndsWith('!') ? "" : ".")}**";

    private static string Taken(ForkOption option, QuestionReplied reply) =>
        $"Option {option.Id} ({Person(reply.By)}, {Date(reply.At)}): \"{OneLine(option.Label)}\". Leads to: {OneLine(option.LeadsTo)}";

    private static string Withdrawal(string option, QuestionWithdrawn withdrawn) =>
        $"Option {option}, as written; withdrawn by {Person(withdrawn.By)}, {Date(withdrawn.At)}.";

    private static string Answer(QuestionThread thread)
    {
        var first = thread.Replies[0];
        var words = string.Join(" ", thread.Replies.Select(r => OneLine(r.Text)).Where(t => t.Length > 0).Select(t => $"\"{t}\""));
        if (thread.Put is ChoicesOffered choice && choice.Options.FirstOrDefault(o => o.Id == thread.Taken) is { } option)
        {
            var taken = Taken(option, thread.Replies.First(r => r.Option is not null));
            return words.Length == 0 ? taken : $"{taken}{(taken.EndsWith('.') ? "" : ".")} In words: {words}";
        }

        return $"({Person(first.By)}, {Date(first.At)}): {words}";
    }

    private static string Person(string by) => by.Length > 0 ? OneLine(by) : "the person";

    private static string Date(DateTimeOffset at) => at.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string OneLine(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static List<string> Wrapped(string item)
    {
        var lines = new List<string>();
        var line = new StringBuilder();
        foreach (var word in item.Split(' '))
        {
            if (line.Length == 0)
            {
                line.Append(word);
            }
            else if (line.Length + 1 + word.Length <= Width || BlockMark().IsMatch(word))
            {
                line.Append(' ').Append(word);
            }
            else
            {
                lines.Add(line.ToString());
                line.Clear().Append("  ").Append(word);
            }
        }

        lines.Add(line.ToString());
        return lines;
    }

    /// <summary>The document's lines, each with its own ending, so that they join back as they were.</summary>
    private static List<string> Split(string text)
    {
        var parts = text.Split('\n');
        var lines = parts.Take(parts.Length - 1).Select(p => p + "\n").ToList();
        if (parts[^1].Length > 0)
        {
            lines.Add(parts[^1]);
        }

        return lines;
    }

    private static bool Blank(string line) => string.IsNullOrWhiteSpace(line);

    private static bool Indented(string line) => !Blank(line) && char.IsWhiteSpace(line[0]);

    /// <summary>Whether the line opens or closes a fenced block, by the rules of <see cref="Plans.Read"/>; <paramref name="fence"/> follows it.</summary>
    private static bool Marks(string line, ref string? fence)
    {
        if (Fence().Match(line.TrimEnd('\r', '\n')) is not { Success: true } marks
            || (fence is null && marks.Groups[1].Value[0] == '`' && marks.Groups[2].Value.Contains('`')))
        {
            return false;
        }

        var mark = marks.Groups[1].Value;
        fence = fence is null ? mark
            : mark[0] == fence[0] && mark.Length >= fence.Length && marks.Groups[2].Value.Trim().Length == 0 ? null
            : fence;
        return true;
    }

    private static (List<(QuestionSection Section, int Head, int End)> Sections, List<QuestionEntry> Entries) Scan(List<string> lines)
    {
        var sections = new List<(QuestionSection Section, int Head, int End)>();
        var entries = new List<QuestionEntry>();
        (QuestionSection Section, int Head)? current = null;
        string? fence = null;
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i].TrimEnd('\r', '\n');
            if (Marks(line, ref fence) || fence is not null)
            {
                continue;
            }

            if (SectionEnd().IsMatch(line))
            {
                End(i);
                current = line.TrimEnd() switch
                {
                    "## Decided" => (QuestionSection.Decided, i),
                    "## The author's choices" => (QuestionSection.AuthorsChoices, i),
                    "## Open" => (QuestionSection.Open, i),
                    _ => null,
                };
            }
            else if (current is { } within && line.StartsWith("- **", StringComparison.Ordinal))
            {
                var last = LastOf(lines, i);
                var joined = string.Join(' ', lines.Skip(i).Take(last - i + 1).Select(l => l.Trim()).Where(l => l.Length > 0));
                if (Headed().Match(joined) is { Success: true } headed
                    && long.TryParse(headed.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                    && Addresses.Parse(headed.Groups[2].Value) is { } task)
                {
                    var title = headed.Groups[3].Value;
                    entries.Add(new(task, number, within.Section, title.EndsWith('.') ? title[..^1] : title, headed.Groups[4].Value, i, last));
                    i = last;
                }
            }
        }

        End(lines.Count);
        return (sections, entries);

        void End(int at)
        {
            if (current is { } ended)
            {
                sections.Add((ended.Section, ended.Head, at));
            }
        }
    }

    /// <summary>
    /// The last line of the list item that begins at <paramref name="first"/>: it runs over the indented lines beneath,
    /// blank lines between them and fenced blocks closed among them included.
    /// </summary>
    private static int LastOf(List<string> lines, int first)
    {
        var last = first;
        string? fence = null;
        for (var i = first + 1; i < lines.Count; i++)
        {
            if (Blank(lines[i]))
            {
                continue;
            }

            if (!Indented(lines[i]))
            {
                break;
            }

            Marks(lines[i], ref fence);
            if (fence is null)
            {
                last = i;
            }
        }

        return last;
    }

    private static void Remove(List<string> lines, QuestionEntry entry, string newline)
    {
        lines.RemoveRange(entry.First, entry.Last - entry.First + 1);
        var (_, head, end) = Scan(lines).Sections.First(s => s.Section == QuestionSection.Open && s.Head < entry.First && s.End >= entry.First);
        if (lines.Skip(head + 1).Take(end - head - 1).All(Blank))
        {
            lines.RemoveRange(head + 1, end - head - 1);
            lines.InsertRange(head + 1, head + 1 < lines.Count ? [newline, Nothing + newline, newline] : [newline, Nothing + newline]);
        }
        else if (Blank(lines[entry.First - 1]) && (entry.First == lines.Count || Blank(lines[entry.First])))
        {
            lines.RemoveAt(entry.First - 1);
        }
    }

    /// <summary>Puts the entry at the end of its section, which is made before those that follow it where the document has none.</summary>
    private static void Add(List<string> lines, QuestionSection target, List<string> entry, string newline)
    {
        var sections = Scan(lines).Sections;
        var added = entry.Select(l => l + newline).ToList();
        if (!sections.Any(s => s.Section == target))
        {
            var before = sections.Where(s => s.Section > target).Select(s => (int?)s.Head).FirstOrDefault() ?? lines.Count;
            var heading = target == QuestionSection.Decided ? "## Decided" : "## The author's choices";
            List<string> made = [heading + newline, newline, .. added];
            if (before < lines.Count)
            {
                made.Add(newline);
            }

            if (before > 0 && !Blank(lines[before - 1]))
            {
                made.Insert(0, newline);
            }

            lines.InsertRange(before, made);
            return;
        }

        var (_, head, end) = sections.First(s => s.Section == target);
        var last = end - 1;
        while (last > head && Blank(lines[last]))
        {
            last--;
        }

        var at = last + 1;
        if (last > head && lines[last].Trim() == Nothing && lines.Skip(head + 1).Take(last - head - 1).All(Blank))
        {
            at = last;
            lines.RemoveAt(last);
        }
        else
        {
            // An entry joins a list that ends the section, and stands apart from anything else.
            var begins = last;
            while (begins > head && (Blank(lines[begins]) || Indented(lines[begins])))
            {
                begins--;
            }

            if (begins == head || !lines[begins].StartsWith("- ", StringComparison.Ordinal))
            {
                added.Insert(0, newline);
            }
        }

        if (at < lines.Count && SectionEnd().IsMatch(lines[at]))
        {
            added.Add(newline);
        }

        lines.InsertRange(at, added);
    }
}
