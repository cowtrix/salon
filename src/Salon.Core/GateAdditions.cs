namespace Salon.Core;

/// <summary>A choice a plan's owner added at a gate, with the steps and parts that wait on it.</summary>
/// <param name="Beneath">Its options, <c>Why:</c> and <c>Does:</c> lines, as a plan's document writes them without the <c>- </c>.</param>
public sealed record AddedChoice(string Letter, string Text, IReadOnlyList<string> Beneath, IReadOnlyList<string> Waits, bool Unawaited);

/// <summary>What a plan's owner added to a gate. It stays in the log until the landing's commit writes its choices.</summary>
public sealed record GateAdded : PlanEvent
{
    public required string Gate { get; init; }

    /// <summary>What to quote, each a <c>Read:</c> line without its <c>- </c>.</summary>
    public IReadOnlyList<string> Reads { get; init; } = [];

    /// <summary>The owner's findings, in its own words.</summary>
    public IReadOnlyList<string> Findings { get; init; } = [];

    public IReadOnlyList<AddedChoice> Choices { get; init; } = [];
}

/// <summary>A landing that was held for the plan's owner is shown.</summary>
public sealed record GateShown : PlanEvent
{
    public required string Gate { get; init; }

    public required string Commit { get; init; }
}

public static partial class Plans
{
    /// <summary>
    /// The document with the choices an owner added at its gates, and each step that waits on one written after
    /// it. A choice whose letter the document has already is taken as written.
    /// </summary>
    public static string WithAdded(Address address, string text, IReadOnlyList<GateAdded> added)
    {
        foreach (var (gate, choice) in added.SelectMany(a => a.Choices.Select(choice => (a.Gate, choice))))
        {
            var plan = Read(address, text);
            if (plan.Find(choice.Letter) is not null || plan.Steps.Count == 0)
            {
                continue;
            }

            var lines = text.Split('\n').ToList();
            var eol = lines[plan.Steps[0].Line - 1].EndsWith('\r') ? "\r" : "";
            var marks = $"at {gate}; choice{(choice.Unawaited ? "; unawaited" : "")}";
            var last = plan.Steps.Max(s => s.Last);
            lines.InsertRange(last, new[] { $"- [ ] [[{choice.Letter}]] {{{marks}}} {choice.Text}" }
                .Concat(choice.Beneath.Select(line => $"  - {line}"))
                .Select(line => line + eol));

            // From the last, since a step written again whole may take fewer lines.
            foreach (var step in plan.Steps.Where(s => choice.Waits.Contains(s.Letter)).OrderByDescending(s => s.Line))
            {
                var waiting = step with { After = [.. step.After, new After(address, choice.Letter)] };
                var line = FirstLine().Match(lines[step.Line - 1].TrimEnd('\r'));
                if (line.Groups[4].Success || MarksOf(address, step).Length == 0)
                {
                    var rest = line.Groups[5].Value;
                    lines[step.Line - 1] = $"{line.Groups[1].Value}[{(step.Ticked ? 'x' : ' ')}]{line.Groups[2].Value}[[{step.Letter}]] {{{MarksOf(address, waiting)}}}{(rest.Length == 0 || char.IsWhiteSpace(rest[0]) ? rest : $" {rest}")}{eol}";
                }
                else
                {
                    lines.RemoveRange(step.Line - 1, step.Last - step.Line + 1);
                    lines.InsertRange(step.Line - 1, Render(address, waiting).Split('\n').Select(written => written + eol));
                }
            }

            text = string.Join('\n', lines);
        }

        return text;
    }

    /// <summary>The first letter no step or choice of the plan has.</summary>
    public static string FreeLetter(PlanDocument plan)
    {
        var alphabet = Enumerable.Range('a', 26).Select(c => ((char)c).ToString()).ToList();
        return alphabet.Concat(alphabet.SelectMany(one => alphabet.Select(two => one + two)))
            .First(letter => !Marks.Contains(letter) && plan.Find(letter) is null);
    }
}
