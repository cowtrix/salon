namespace Salon.Core;

/// <summary>A plan's document with proposed step lines written into it.</summary>
/// <param name="Text">The document as changed; null where the lines are refused.</param>
/// <param name="Touched">The letters of the steps that were there and are changed.</param>
/// <param name="Added">The letters of the steps that are new.</param>
public sealed record PlanChanged(string? Text, IReadOnlyList<string> Touched, IReadOnlyList<string> Added, IReadOnlyList<string> Refusals);

public static partial class Plans
{
    /// <summary>
    /// A step or a part as a plan's document writes it: one line, and beneath it a line for each of
    /// <see cref="PlanStep.Beneath"/>, joined with <c>\n</c>. A part is indented beneath its step.
    /// </summary>
    public static string Render(Address plan, PlanStep step)
    {
        var indent = step.Of is null ? "" : "  ";
        var line = $"{indent}- [{(step.Ticked ? 'x' : ' ')}] [[{step.Letter}]] {(MarksOf(plan, step) is { Length: > 0 } marks ? $"{{{marks}}} " : "")}{step.Text}".TrimEnd();
        return string.Join('\n', [line, .. step.Beneath.Select(beneath => $"{indent}  - {beneath}")]);
    }

    /// <summary>What a step's braces hold, as <see cref="Render"/> writes them; empty where it has no mark.</summary>
    public static string MarksOf(Address plan, PlanStep step)
    {
        var marks = new List<string>();
        if (step.At is { } at)
        {
            marks.Add($"at {at}");
        }

        if (step.After.Count > 0)
        {
            marks.Add($"after {string.Join(", ", step.After.Select(a => a.Thing == plan && a.Letter is { } letter ? letter : a.ToString()))}");
        }

        if (step is { Ticked: true, By: { } by })
        {
            marks.Add($"by {by}");
        }

        string?[] flags =
        [
            step.Human ? "human" : null, step.Spends ? "spends" : null, step.Gate ? "gate" : null, step.Planning ? "plan" : null, step.Dropped ? "dropped" : null,
            step.Small ? "small" : null, step.Large ? "large" : null, step.Choice ? "choice" : null, step.Unawaited ? "unawaited" : null,
        ];
        if (flags.Any(flag => flag is not null))
        {
            marks.Add(string.Join(", ", flags.Where(flag => flag is not null)));
        }

        return string.Join("; ", marks);
    }

    /// <summary>
    /// Writes proposed step lines into a plan's document. A line with the letter of a step that is there takes
    /// that step's place; one with a new letter is written after the step given before it, or before the plan's
    /// last gate where it is given first. A step that is ticked or dropped is not changed, nor one in
    /// <paramref name="held"/>, and a line the same as the step it names changes nothing and only says where the
    /// next is written.
    /// </summary>
    /// <param name="held">The letters of steps that may not be changed now, each with why.</param>
    public static PlanChanged Change(Address plan, string text, string lines, IReadOnlyDictionary<string, string> held)
    {
        var document = Read(plan, text);
        var proposed = Read(plan, lines.ReplaceLineEndings("\n"));
        var refusals = proposed.Problems.Select(problem => problem.Message).ToList();
        refusals.AddRange(proposed.Steps.GroupBy(step => step.Letter).Where(group => group.Count() > 1).Select(group => $"The letter {group.Key} is given to more than one line."));
        var touched = new List<string>();
        var added = new List<string>();
        foreach (var step in proposed.Steps.DistinctBy(step => step.Letter))
        {
            if (step.Ticked)
            {
                refusals.Add($"Step {step.Letter} is written with its box ticked. A proposal ticks nothing.");
            }
            else if (document.Find(step.Letter) is not { } there)
            {
                added.Add(step.Letter);
            }
            else if (Render(plan, there with { Ticked = false }) == Render(plan, step))
            {
                continue;
            }
            else if (there.Ticked)
            {
                refusals.Add($"Step {step.Letter} is done, and a step that is done is not changed.");
            }
            else if (there.Dropped)
            {
                refusals.Add($"Step {step.Letter} was dropped, and its letter is not given again.");
            }
            else
            {
                if (held.TryGetValue(step.Letter, out var why))
                {
                    refusals.Add($"Step {step.Letter} is not changed now: {why}");
                }

                touched.Add(step.Letter);
            }
        }

        if (refusals.Count > 0)
        {
            return new PlanChanged(null, touched, added, refusals);
        }

        var ending = text.Contains("\r\n", StringComparison.Ordinal) ? "\r" : "";
        var all = text.Split('\n');
        var chunks = new List<(string? Letter, List<string> Lines)>();
        var at = 0;
        foreach (var step in document.Steps)
        {
            var end = step.Line;
            while (end < all.Length && Continues(all[end].TrimEnd('\r')))
            {
                end++;
            }

            chunks.Add((null, [.. all[at..(step.Line - 1)]]));
            chunks.Add((step.Letter, [.. all[(step.Line - 1)..end]]));
            at = end;
        }

        chunks.Add((null, [.. all[at..]]));
        string? before = null;
        foreach (var step in proposed.Steps)
        {
            List<string> written = [.. Render(plan, step).Split('\n').Select(line => line + ending)];
            if (touched.Contains(step.Letter))
            {
                chunks[chunks.FindIndex(chunk => chunk.Letter == step.Letter)] = (step.Letter, written);
            }
            else if (added.Contains(step.Letter))
            {
                var last = document.LastGate?.Letter;
                var index = before is not null ? chunks.FindIndex(chunk => chunk.Letter == before) + 1
                    : last is not null ? chunks.FindIndex(chunk => chunk.Letter == last)
                    : chunks.FindLastIndex(chunk => chunk.Letter is not null);
                chunks.Insert(index < 0 ? chunks.Count : index, (step.Letter, written));
            }

            before = step.Letter;
        }

        return new PlanChanged(string.Join('\n', chunks.SelectMany(chunk => chunk.Lines)), touched, added, []);
    }

    /// <summary>
    /// The steps a proposed change of territory says it is for, as its lines <c>For: b, c</c> name them: each a
    /// letter, one given as an address of this plan's step being its letter.
    /// </summary>
    public static IReadOnlyList<string> For(Address plan, string lines) =>
        [.. lines.Split('\n')
            .Where(line => line.StartsWith("For:", StringComparison.Ordinal))
            .SelectMany(line => line[4..].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            .Select(named => named.Trim('`', '.', ' '))
            .Select(named => Addresses.ParseStep(named) is { } step && step.Plan == plan ? step.Letter : named)
            .Distinct()];

    private static bool Continues(string line) =>
        line.Length > 0 && char.IsWhiteSpace(line[0]) && line.Trim().Length > 0 && !Checkbox().IsMatch(line) && !AnyBox().IsMatch(line)
        && !(Fence().Match(line) is { Success: true } marks && (marks.Groups[1].Value[0] != '`' || !marks.Groups[2].Value.Contains('`')));

    /// <summary>The steps a plan was approved with, as a reading of a document.</summary>
    public static PlanDocument AsApproved(Address plan, IReadOnlyList<ApprovedStep> steps) => new(
        plan,
        [.. steps.Select(step => new PlanStep
        {
            Letter = step.Letter,
            Of = StepLetters.StepOf(step.Letter),
            Text = step.Text,
            After = [.. step.After.Select(Addresses.ParseAfter).Where(after => after is not null).Select(after => after!.Value)],
            Human = step.Human,
            Spends = step.Spends,
            Gate = step.Gate,
            Planning = step.Planning,
            Dropped = step.Dropped,
            Small = step.Small,
            Large = step.Large,
            Choice = step.Choice,
            At = step.At,
            Unawaited = step.Unawaited,
            Beneath = step.Beneath ?? [],
        })],
        []);

    /// <summary>How one reading of a plan differs from another in its steps, each difference a line: a step added, dropped or changed.</summary>
    public static IReadOnlyList<string> Difference(PlanDocument before, PlanDocument after)
    {
        var lines = new List<string>();
        static string OneLine(Address plan, PlanStep step) =>
            string.Join(' ', Render(plan, step with { Ticked = false }).Split('\n').Select((line, i) => i == 0 ? line : line.Trim()));
        foreach (var step in after.Steps)
        {
            var now = OneLine(after.Address, step);
            if (before.Find(step.Letter) is not { } was)
            {
                lines.Add($"Added: {now}");
            }
            else if (OneLine(before.Address, was) is var then && then != now)
            {
                lines.Add(step.Dropped && !was.Dropped ? $"Dropped: {then}" : $"Changed {step.Letter}, which was: {then}");
                if (!step.Dropped || was.Dropped)
                {
                    lines.Add($"  and would be: {now}");
                }
            }
        }

        return lines;
    }
}
