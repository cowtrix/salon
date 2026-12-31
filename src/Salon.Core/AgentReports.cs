using System.Text;
using System.Text.Json;

namespace Salon.Core;

/// <summary>What a finding of an agent's report is.</summary>
public enum FindingKind
{
    ToFix,
    Unverified,
    FollowUp,
    Note,
}

/// <summary>One finding: a short title, and a detail that may be empty.</summary>
public sealed record Finding(FindingKind Kind, string Title, string Detail);

/// <summary>
/// An act an agent suggests: its name as the toolbar words it, an amount for a budget act, and why this time. Only a
/// suggestion; the person presses the toolbar's own button.
/// </summary>
public sealed record SuggestedAct(string Act, long? Amount, string Reason);

/// <summary>How an author says its step went.</summary>
public enum ReportVerdict
{
    Done,
    PartlyDone,
    NeedsYou,
}

/// <summary>An agent's report, a list of findings and an author's verdict: what makes one acceptable, and the text made of it.</summary>
public static class AgentReports
{
    /// <summary>The tool by which an agent sends its report. `report` is taken by the build and test reports.</summary>
    public const string Tool = "send_report";

    public const int LongestTitle = 60;

    public const int LongestReason = 120;

    public const int MostShown = 4;

    public const int LongestCaption = 120;

    /// <summary>The acts that may be suggested: those that end and undo nothing. Decline and Revert are never.</summary>
    public static readonly IReadOnlyList<string> Suggestible =
        ["approve", "send back", "retry", "retry with a note", "add budget", "merge", "resume", "archive", "message"];

    private static readonly (string Name, FindingKind Kind)[] Kinds =
        [("to fix", FindingKind.ToFix), ("unverified", FindingKind.Unverified), ("follow-up", FindingKind.FollowUp), ("note", FindingKind.Note)];

    /// <summary>The kinds a new report may give. A log may still hold a note, which <see cref="Kinds"/> names.</summary>
    private static readonly (string Name, FindingKind Kind)[] Taken = [.. Kinds.Where(k => k.Kind != FindingKind.Note)];

    private static readonly string Shape = "Give the findings as an array, each { \"kind\", \"title\", \"detail\" }.";

    private static readonly (string Name, ReportVerdict Verdict)[] Verdicts =
        [("done", ReportVerdict.Done), ("partly done", ReportVerdict.PartlyDone), ("needs you", ReportVerdict.NeedsYou)];

    /// <summary>
    /// What a call of the tool gave, the findings and then any verdict, or why it is not taken. An author gives a
    /// verdict; a reviewer gives its own in its answer, and none here.
    /// </summary>
    public static (IReadOnlyList<Finding>? Findings, ReportVerdict? Verdict, string? Refusal) Sent(IReadOnlyList<string> given, bool author)
    {
        if (given is not ([_] or [_, _] or [_, _, _] or [_, _, _, _]))
        {
            return (null, null, "Give the findings.");
        }

        ReportVerdict? verdict = null;
        var said = given.Count > 1 && !string.IsNullOrEmpty(given[1]) ? given[1] : null;
        var names = string.Join(", ", Verdicts.Select(v => v.Name));
        if (!author && said is not null)
        {
            return (null, null, "A review's verdict is given in your answer. Send the findings alone.");
        }

        if (author)
        {
            if (said is null)
            {
                return (null, null, $"Give the verdict, one of: {names}.");
            }

            if (Array.FindIndex(Verdicts, v => v.Name == said.Trim()) is not (>= 0 and var at))
            {
                return (null, null, $"The verdict is not one of: {names}.");
            }

            verdict = Verdicts[at].Verdict;
        }

        var (findings, why) = Read(given[0]);
        return (findings, findings is null ? null : verdict, why);
    }

    /// <summary>
    /// The act a call of the tool suggested, which is its third argument as JSON, or why it is not taken. Null with no
    /// refusal where none was suggested. <paramref name="budget"/> is the budget as it stands, where known.
    /// </summary>
    public static (SuggestedAct? Act, string? Refusal) Suggested(IReadOnlyList<string> given, long? budget)
    {
        if (given.Count < 3 || string.IsNullOrWhiteSpace(given[2]))
        {
            return (null, null);
        }

        const string Form = "Give the suggested act as { \"act\", \"amount\", \"reason\" }.";
        try
        {
            using var document = JsonDocument.Parse(given[2]);
            var item = document.RootElement;
            if (item.ValueKind != JsonValueKind.Object)
            {
                return (null, Form);
            }

            var act = Text(item, "act").ToLowerInvariant();
            var reason = Text(item, "reason");
            if (act is "decline" or "revert" or "revert…")
            {
                return (null, $"{char.ToUpperInvariant(act[0])}{act[1..]} is never suggested. Say so in words.");
            }

            if (!Suggestible.Contains(act))
            {
                return (null, $"The act is not one of: {string.Join(", ", Suggestible)}.");
            }

            if (reason.Length == 0 || reason.Any(char.IsControl))
            {
                return (null, "Give a reason of one line, which says only what differs this time.");
            }

            if (reason.Length > LongestReason)
            {
                return (null, $"The reason is {reason.Length} characters long, and the most is {LongestReason}. Say only what differs this time.");
            }

            long? amount = null;
            if (item.TryGetProperty("amount", out var said) && said.ValueKind != JsonValueKind.Null)
            {
                if (act != "add budget")
                {
                    return (null, "Only add budget takes an amount.");
                }

                if (said.ValueKind != JsonValueKind.Number || !said.TryGetInt64(out var tokens))
                {
                    return (null, "The amount is a whole number of weighted tokens.");
                }

                if (tokens <= 0)
                {
                    return (null, "The amount must be more than zero.");
                }

                if (budget is { } stands && tokens > stands)
                {
                    return (null, $"The amount is more than the budget as it stands, {stands}. Give no more than that.");
                }

                amount = tokens;
            }

            return (new SuggestedAct(act, amount, reason), null);
        }
        catch (JsonException)
        {
            return (null, Form);
        }
    }

    /// <summary>
    /// The pictures a call of the tool chose to show, which are its fourth argument as JSON, or why they are not taken.
    /// None where the argument is left out. Whether a path is a picture's is for the caller to say.
    /// </summary>
    public static (IReadOnlyList<(string Path, string Caption)>? Chosen, string? Refusal) Choosing(IReadOnlyList<string> given)
    {
        if (given.Count < 4 || string.IsNullOrWhiteSpace(given[3]))
        {
            return ([], null);
        }

        const string Form = "Give the pictures to show as an array, each { \"path\", \"caption\" }.";
        try
        {
            using var document = JsonDocument.Parse(given[3]);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return (null, Form);
            }

            if (document.RootElement.GetArrayLength() is > MostShown and var count)
            {
                return (null, $"{count} pictures are given to show, and the most is {MostShown}.");
            }

            var chosen = new List<(string Path, string Caption)>();
            foreach (var item in document.RootElement.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                {
                    return (null, Form);
                }

                var number = chosen.Count + 1;
                var (path, caption) = (Text(item, "path"), Text(item, "caption"));
                if (path.Length == 0)
                {
                    return (null, $"Picture {number} needs a path.");
                }

                if (caption.Length == 0 || caption.Any(char.IsControl))
                {
                    return (null, $"Picture {number} needs a caption of one line.");
                }

                if (caption.Length > LongestCaption)
                {
                    return (null, $"The caption of picture {number} is {caption.Length} characters long, and the most is {LongestCaption}.");
                }

                if (chosen.Any(c => c.Path == path))
                {
                    return (null, $"Picture {number} is given already. Give each picture once.");
                }

                chosen.Add((path, caption));
            }

            return (chosen, null);
        }
        catch (JsonException)
        {
            return (null, Form);
        }
    }

    /// <summary>The findings in the JSON given, or why they are not taken. None at all is a report too.</summary>
    public static (IReadOnlyList<Finding>? Findings, string? Refusal) Read(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return (null, Shape);
            }

            var findings = new List<Finding>();
            foreach (var item in document.RootElement.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                {
                    return (null, Shape);
                }

                var number = findings.Count + 1;
                var (kind, title) = (Text(item, "kind"), Text(item, "title"));
                if (Array.FindIndex(Taken, k => k.Name == kind) is not (>= 0 and var at))
                {
                    return (null, $"The kind of finding {number} is not one of: {string.Join(", ", Taken.Select(k => k.Name))}.");
                }

                if (title.Length == 0)
                {
                    return (null, $"Finding {number} needs a title.");
                }

                if (title.Length > LongestTitle)
                {
                    return (null, $"The title of finding {number} is {title.Length} characters long, and the most is {LongestTitle}. Put the rest in its detail.");
                }

                if (title.Any(char.IsControl))
                {
                    return (null, $"The title of finding {number} must be one line.");
                }

                findings.Add(new Finding(Taken[at].Kind, title, Text(item, "detail")));
            }

            return (findings, null);
        }
        catch (JsonException)
        {
            return (null, Shape);
        }
    }

    /// <summary>
    /// A review step's result, given what the reviewer reported: the findings where there are any. A passed review
    /// with none is "pass", which counts as having nothing to say; a failed one with none keeps what it had.
    /// </summary>
    public static string Result(IReadOnlyList<Finding> findings, bool passed, string otherwise)
    {
        if (findings.Count == 0)
        {
            return passed ? "pass" : otherwise;
        }

        var text = new StringBuilder();
        foreach (var finding in findings)
        {
            text.Append(text.Length == 0 ? "- " : "\n- ").Append(Kinds.First(k => k.Kind == finding.Kind).Name).Append(": ").Append(finding.Title);
            if (finding.Detail.Length > 0)
            {
                text.Append("\n  ").Append(finding.Detail.Replace("\n", "\n  ", StringComparison.Ordinal));
            }
        }

        return text.ToString();
    }

    private static string Text(JsonElement item, string name) =>
        item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()!.ReplaceLineEndings("\n").Trim() : "";
}
