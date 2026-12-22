using System.Text.Json;

namespace Salon.Core;

/// <summary>A part as a task writes it when it splits a step: what of the step's work it is, whether the task built it, and what it comes after.</summary>
public sealed record PartWritten(string Text, bool Built, IReadOnlyList<string> After);

/// <summary>The plan's document as the tool leaves it, and what it says it did; or, with no text, why it refused.</summary>
public sealed record PlanStepWrite(string? Text, string Said);

/// <summary>
/// The tool by which a task keeps its plan in step with its code: it ticks the task's own steps and parts, naming the
/// task, and splits them into parts. It writes nothing else of the plan.
/// </summary>
public static class PlanStepTool
{
    public const string Tool = "plan_step";
    public const string Tick = "tick";
    public const string Split = "split";
    public const string Untick = "untick";
    public const int FewestParts = 2;
    public const int MostParts = 9;

    /// <summary>Whether a step is offered the tool, where its task builds steps of a plan.</summary>
    public static bool OfferedTo(Step step) => step.Kind == StepKind.Author && step.WriteScope.Count > 0;

    /// <summary>The plan whose document a task keeps, and the letters of what it builds of it; null where it has no plan.</summary>
    public static (Address Plan, IReadOnlyList<string> Letters)? Built(TaskState state)
    {
        if ((Addresses.Parse(state.Plan) ?? state.PlanSteps.Select(Addresses.ParseStep).FirstOrDefault(s => s is not null)?.Plan) is not { } plan)
        {
            return null;
        }

        return (plan, [.. state.PlanSteps.Select(Addresses.ParseStep).Where(s => s?.Plan == plan).Select(s => s!.Value.Letter)]);
    }

    /// <summary>Whether a task may tick and split: it has an address and builds steps of the plan.</summary>
    public static bool Offered(Address? task, IReadOnlyCollection<string> letters) => task is not null && letters.Count > 0;

    /// <summary>The document with one of the task's steps or parts ticked, naming the task.</summary>
    /// <param name="steps">The letters of the task's steps and parts in the plan.</param>
    public static PlanStepWrite Ticking(Address plan, string text, string given, IReadOnlyCollection<string> steps, Address task)
    {
        var read = Plans.Read(plan, text);
        if (Mine(plan, read, given, steps) is not { } step)
        {
            return Refused(plan, read, given, steps);
        }

        if (read.PartsOf(step.Letter).Count > 0)
        {
            return new(null, $"Step {step.Letter} is split into parts. Tick the parts the task built; the step is ticked with its last.");
        }

        if (step.Ticked)
        {
            // A later attempt ticks again what an earlier one ticked: the document already says so.
            return step.By == task
                ? new(text, $"{Name(step)} was ticked already, by {task}.")
                : new(null, $"{Name(step)} is ticked already.");
        }

        var written = Plans.TickBy(plan, text, [step.Letter], task);
        if (Unkept(plan, text, written, steps, task) is { } unkept)
        {
            return unkept;
        }

        var whole = step.Of is { } of && Plans.Read(plan, written).Find(of) is { Ticked: true } ? $", and with it step {of}, every part of which is ticked" : "";
        return new(written, $"{Name(step)} is ticked, by {task}{whole}.");
    }

    /// <summary>
    /// The document with the tick this task gave to one of its steps or parts taken back, and with it the box of the
    /// step the part ticked with its last. A tick another task gave, or none, is refused; one not there changes nothing.
    /// </summary>
    public static PlanStepWrite Unticking(Address plan, string text, string given, IReadOnlyCollection<string> steps, Address task)
    {
        var read = Plans.Read(plan, text);
        if (Mine(plan, read, given, steps) is not { } step)
        {
            return Refused(plan, read, given, steps);
        }

        if (read.PartsOf(step.Letter).Count > 0)
        {
            return new(null, $"Step {step.Letter} is split into parts. Untick the parts the task ticked; the step is unticked with the first.");
        }

        if (!step.Ticked)
        {
            return new(text, $"{Name(step)} is not ticked, so nothing is unticked.");
        }

        if (step.By != task)
        {
            return new(null, $"{Name(step)} is ticked, but not by {task}. A task unticks only what it ticked.");
        }

        var parent = step.Of is { } of && read.Find(of) is { Ticked: true } whole ? whole : null;
        var written = Plans.UntickBy(plan, text, step.Letter);
        if (parent is not null)
        {
            var lines = written.Split('\n');
            var line = lines[parent.Line - 1];
            var box = line.IndexOf('[');
            lines[parent.Line - 1] = $"{line[..box]}[ ]{line[(box + 3)..]}";
            written = string.Join('\n', lines);
        }

        // Whether the task may keep the change is for the document's rules, against the document where the task began.
        return new(written, $"{Name(step)} is unticked{(parent is null ? "" : $", and with it step {parent.Letter}")}.");
    }

    /// <summary>
    /// The document with one of the task's steps written as parts beneath it, or one of its parts written again as
    /// parts. The first of a part's parts keeps its letter. A part comes after what the part it was split from came
    /// after, as well as what it is given; it is marked as its step is, but for the size, which a part has none of.
    /// </summary>
    /// <param name="parts">The parts, as a JSON array of <c>{ "text", "built", "after" }</c>.</param>
    public static PlanStepWrite Splitting(Address plan, string text, string given, string parts, IReadOnlyCollection<string> steps, Address task)
    {
        var read = Plans.Read(plan, text);
        if (Mine(plan, read, given, steps) is not { } target)
        {
            return Refused(plan, read, given, steps);
        }

        if (Parse(parts) is not { } written)
        {
            return new(null, "Give the parts as an array, each { \"text\", \"built\", \"after\" }: what of the step's work it is, whether this task built it, and the steps it comes after.");
        }

        if (written.Count is < FewestParts or > MostParts)
        {
            return new(null, $"Give {FewestParts} to {MostParts} parts. A step the task built whole is ticked.");
        }

        if (written.All(p => p.Built))
        {
            return new(null, $"Every part is built. Tick {Name(target).ToLowerInvariant()} instead.");
        }

        foreach (var (part, at) in written.Select((p, i) => (p, i + 1)))
        {
            if (part.Text.Length == 0 || part.Text.Any(char.IsControl) || part.Text.StartsWith('{'))
            {
                return new(null, $"Part {at} needs its text: one line, not beginning with '{{'.");
            }
        }

        if (target.Ticked)
        {
            return new(null, $"{Name(target)} is ticked already.");
        }

        var group = target.Of ?? target.Letter;
        var step = read.Find(group)!;
        if (target.Of is null && read.PartsOf(group).Count > 0)
        {
            return new(null, $"Step {group} is split already. Tick or split one of its parts.");
        }

        var afters = new List<List<After>>();
        foreach (var part in written)
        {
            var after = new List<After>(target.Of is null ? [] : target.After);
            foreach (var named in part.After)
            {
                var one = StepLetters.IsStepOrPart(named.ToLowerInvariant()) ? new After(plan, named.ToLowerInvariant()) : Addresses.ParseAfter(named);
                if (one is not { } met || met == new After(plan, null))
                {
                    return new(null, $"A part comes after '{named}', which is not a step's letter, a step, a task or another plan.");
                }

                if (!after.Contains(met))
                {
                    after.Add(met);
                }
            }

            afters.Add(after);
        }

        var numbers = read.PartsOf(group).Select(p => int.Parse(p.Letter[(group.Length + 1)..], System.Globalization.CultureInfo.InvariantCulture)).ToList();
        var next = numbers.Count == 0 ? 1 : numbers.Max() + 1;
        var letters = written.Select((_, i) => i == 0 && target.Of is not null ? target.Letter : $"{group}.{next++}").ToList();
        var eol = text.Contains("\r\n", StringComparison.Ordinal) ? "\r" : "";
        var rendered = written.Select((part, i) => Plans.Render(plan, new PlanStep
        {
            Letter = letters[i],
            Of = group,
            Ticked = part.Built,
            By = part.Built ? task : null,
            After = afters[i],
            Human = step.Human,
            Spends = step.Spends,
            Text = part.Text,
        }) + eol);

        var lines = text.Split('\n').ToList();
        if (target.Of is null)
        {
            lines.InsertRange(target.Last, rendered);
        }
        else
        {
            lines.RemoveRange(target.Line - 1, target.Last - target.Line + 1);
            lines.InsertRange(target.Line - 1, rendered);
        }

        var result = Plans.Tick(plan, string.Join('\n', lines), []);
        if (!text.EndsWith('\r') && result.EndsWith('\r'))
        {
            result = result[..^1];
        }

        if (Unkept(plan, text, result, steps, task) is { } unkept)
        {
            return unkept;
        }

        var said = string.Join(", ", letters.Select((letter, i) => written[i].Built ? $"{letter} (ticked, by {task})" : letter));
        return new(result, $"{Name(target)} is written as parts: {said}.");
    }

    /// <summary>A refusal where what the tool would write is not what a task may keep, as the document now stands.</summary>
    private static PlanStepWrite? Unkept(Address plan, string text, string written, IReadOnlyCollection<string> steps, Address task) =>
        TaskPlanChanges.Refusals(plan, text, written, steps, task) is { Count: > 0 } refused ? new(null, string.Join(" ", refused)) : null;

    /// <summary>The task's step or part the given letter or address names; null where it names none.</summary>
    private static PlanStep? Mine(Address plan, PlanDocument read, string given, IReadOnlyCollection<string> steps)
    {
        var letter = Letter(plan, given);
        return letter is not null && read.Find(letter) is { } step
            && (steps.Contains(step.Letter) || (step.Of is { } of && steps.Contains(of)))
            ? step
            : null;
    }

    private static string? Letter(Address plan, string given)
    {
        var trimmed = given.Trim();
        return StepLetters.IsStepOrPart(trimmed.ToLowerInvariant()) ? trimmed.ToLowerInvariant()
            : Addresses.ParseStep(trimmed) is { } address && address.Plan == plan ? address.Letter
            : null;
    }

    private static PlanStepWrite Refused(Address plan, PlanDocument read, string given, IReadOnlyCollection<string> steps)
    {
        var mine = $"This task builds {string.Join(", ", steps.Order(StringComparer.Ordinal).Select(s => $"{plan}{s}"))}, and their parts.";
        return Letter(plan, given) is not { } letter ? new(null, $"'{given.Trim()}' is not a step of {plan}. {mine}")
            : read.Find(letter) is null ? new(null, $"{plan} has no step {letter}. {mine}")
            : new(null, $"Step {letter} is not this task's. {mine}");
    }

    private static string Name(PlanStep step) => step.Of is null ? $"Step {step.Letter}" : $"Part {step.Letter}";

    private static List<PartWritten>? Parse(string parts)
    {
        try
        {
            using var document = JsonDocument.Parse(parts);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var parsed = new List<PartWritten>();
            foreach (var item in document.RootElement.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                {
                    return null;
                }

                var text = item.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString()!.Trim() : "";
                var built = item.TryGetProperty("built", out var b) && b.ValueKind == JsonValueKind.True;
                var after = item.TryGetProperty("after", out var a) ? a.ValueKind switch
                {
                    JsonValueKind.Array when a.EnumerateArray().All(e => e.ValueKind == JsonValueKind.String) => a.EnumerateArray().Select(e => e.GetString()!.Trim()).Where(s => s.Length > 0).ToList(),
                    JsonValueKind.String => a.GetString()!.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList(),
                    JsonValueKind.Null => [],
                    _ => null,
                } : [];
                if (after is null)
                {
                    return null;
                }

                parsed.Add(new PartWritten(text, built, after));
            }

            return parsed;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
