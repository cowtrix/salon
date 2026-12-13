using System.Text.Json.Serialization;

namespace Salon.Core;

/// <summary>One step a choice of ticks offers: by its address, or by its id in a file.</summary>
/// <param name="Letter">What picks it: <c>a</c> to <c>z</c>, then <c>aa</c> and on.</param>
public sealed record PlanTick(
    string Letter,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] StepAddress? Step,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Id,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Path)
{
    /// <summary>The step as its document wrote it; empty where it was not found.</summary>
    public string Line { get; init; } = "";

    /// <summary>It is the only step not ticked in a plan that has no address.</summary>
    public bool LastOpen { get; init; }

    [JsonIgnore]
    public string Name => Step?.ToString() ?? $"{Id} of `{Path}`";
}

public static partial class Plans
{
    /// <summary>
    /// What a choice's <c>Does:</c> lines offer to tick, each step once, lettered in the order named. The letters
    /// depend on the lines alone, so an answer keeps them however the named steps change.
    /// </summary>
    public static IReadOnlyList<PlanTick> TicksOf(IEnumerable<string> does) =>
        [.. does.Select(DoesOf).OfType<DoesLine>()
            .SelectMany(line => line.Step is { } step
                ? [(Step: (StepAddress?)step, Id: (string?)null, Path: (string?)null)]
                : line.Ids.Select(id => (Step: (StepAddress?)null, Id: (string?)id, line.Path)))
            .Distinct()
            .Select((named, index) => new PlanTick(TickLetter(index), named.Step, named.Id, named.Path))];

    private static string TickLetter(int index) =>
        (index < 26 ? "" : TickLetter((index / 26) - 1)) + (char)('a' + (index % 26));

    /// <summary>A step's line and the indented words beneath it, in one line. <paramref name="line"/> counts from 1.</summary>
    public static string StepAsWritten(string text, int line)
    {
        var lines = text.Split('\n');
        var indent = Indent(lines[line - 1]);
        var beneath = lines.Skip(line).TakeWhile(next => Indent(next) > indent && !ListItem(next.TrimStart()));
        return string.Join(' ', beneath.Prepend(lines[line - 1]).Select(l => l.Trim()));

        static int Indent(string l) => l.Trim().Length == 0 ? 0 : l.Length - l.TrimStart().Length;

        static bool ListItem(string l) => l.StartsWith("- ", StringComparison.Ordinal) || l.StartsWith("* ", StringComparison.Ordinal);
    }

    /// <summary>Whether one box of a list, outside fenced blocks, is left unticked.</summary>
    public static bool OneLeftOpen(string text)
    {
        var open = 0;
        string? fence = null;
        foreach (var written in text.Split('\n'))
        {
            var line = written.TrimEnd('\r');
            if (Fence().Match(line) is { Success: true } marks && (fence is not null || marks.Groups[1].Value[0] != '`' || !marks.Groups[2].Value.Contains('`')))
            {
                var mark = marks.Groups[1].Value;
                fence = fence is null ? mark
                    : mark[0] == fence[0] && mark.Length >= fence.Length && marks.Groups[2].Value.Trim().Length == 0 ? null
                    : fence;
            }
            else if (fence is null && (line.TrimStart().StartsWith("- [ ] ", StringComparison.Ordinal) || line.TrimStart().StartsWith("* [ ] ", StringComparison.Ordinal)))
            {
                open++;
            }
        }

        return open == 1;
    }

    /// <summary>
    /// The text with the box of the step written with an id ticked, and nothing else changed. Null where it has no
    /// such step or the step is ticked.
    /// </summary>
    public static string? TickById(string text, string id)
    {
        if (StepById(text, id) is not { Ticked: false } found)
        {
            return null;
        }

        var lines = text.Split('\n');
        var line = lines[found.Line - 1];
        var box = line.IndexOf("[ ]", StringComparison.Ordinal);
        lines[found.Line - 1] = $"{line[..box]}[x]{line[(box + 3)..]}";
        return string.Join('\n', lines);
    }
}
