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

/// <summary>An agent's report, a list of findings: what makes one acceptable, and the text made of it.</summary>
public static class AgentReports
{
    /// <summary>The tool by which an agent sends its report. `report` is taken by the build and test reports.</summary>
    public const string Tool = "send_report";

    public const int LongestTitle = 60;

    private static readonly (string Name, FindingKind Kind)[] Kinds =
        [("to fix", FindingKind.ToFix), ("unverified", FindingKind.Unverified), ("follow-up", FindingKind.FollowUp), ("note", FindingKind.Note)];

    private static readonly string Shape = "Give the findings as an array, each { \"kind\", \"title\", \"detail\" }.";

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
                if (Array.FindIndex(Kinds, k => k.Name == kind) is not (>= 0 and var at))
                {
                    return (null, $"The kind of finding {number} is not one of: {string.Join(", ", Kinds.Select(k => k.Name))}.");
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

                findings.Add(new Finding(Kinds[at].Kind, title, Text(item, "detail")));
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
