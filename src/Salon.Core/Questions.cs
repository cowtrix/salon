using System.Text.Json;

namespace Salon.Core;

/// <summary>One of the ways a fork may be taken, by its letter: what it leads to and what it costs to undo.</summary>
public sealed record ForkOption(string Id, string Label, string LeadsTo, string CostToUndo);

/// <summary>
/// How a planning step puts something to the person: <see cref="Ask"/>, an open question, or <see cref="Choose"/>,
/// a fork with a closed list of options. Each is recorded in the task's log, its number the event's.
/// </summary>
public static class Questions
{
    public const string Ask = "ask";
    public const string Choose = "choose";

    /// <summary>The longest any one text of a question may be, in characters. A longer one is refused, never cut.</summary>
    public const int Longest = 2000;

    public const int FewestOptions = 2;
    public const int MostOptions = 6;

    /// <summary>Whether the work waits on the answer: every question does, and a fork the plan may not go on past meanwhile.</summary>
    public static bool Blocks(QuestionPut put) => put is not ChoicesOffered { ProceedsMeanwhile: true };

    /// <summary>Whether a step may put questions to the person: the author of a <see cref="Plans.Workflow"/> task.</summary>
    public static bool OfferedTo(Step step, Workflow workflow) => step.Kind == StepKind.Author && workflow.Id == Plans.Workflow;

    /// <summary>Why a question is not taken, or null when it is.</summary>
    public static string? AskRefusal(string question, string background, string blocks) =>
        question.Length == 0 ? "Give the question."
        : blocks.Length == 0 ? "Say what the question blocks: which part of the plan waits on the answer."
        : TextRefusal(("question", question), ("background", background), ("blocks", blocks));

    /// <summary>
    /// The options of a fork, given as a JSON array of objects with <c>label</c>, <c>leadsTo</c> and <c>costToUndo</c>,
    /// lettered a, b and on; or why they and the rest of the fork are not taken.
    /// </summary>
    public static (IReadOnlyList<ForkOption>? Options, string? Refusal) Fork(string fork, string options, string? elevated, string why, string stake, bool meanwhile)
    {
        if (fork.Length == 0)
        {
            return (null, "Give the fork: what is to be decided.");
        }

        if (Parse(options) is not { } parsed)
        {
            return (null, "Give the options as an array, each { \"label\", \"leadsTo\", \"costToUndo\" }.");
        }

        if (parsed.Count is < FewestOptions or > MostOptions)
        {
            return (null, $"Give {FewestOptions} to {MostOptions} options. A question with one answer or none is asked with `{Ask}`.");
        }

        foreach (var o in parsed)
        {
            if (o.Label.Length == 0 || o.LeadsTo.Length == 0 || o.CostToUndo.Length == 0)
            {
                return (null, $"Option {o.Id} needs a label, what it leads to and what it costs to undo.");
            }

            if (TextRefusal(($"label of option {o.Id}", o.Label), ($"leadsTo of option {o.Id}", o.LeadsTo), ($"costToUndo of option {o.Id}", o.CostToUndo)) is { } unfit)
            {
                return (null, unfit);
            }
        }

        if (parsed.Select(o => o.Label).Distinct(StringComparer.OrdinalIgnoreCase).Count() < parsed.Count)
        {
            return (null, "Two options have the same label.");
        }

        if (elevated is not null && parsed.All(o => o.Id != elevated))
        {
            return (null, $"'{(elevated.Length <= 10 ? elevated : elevated[..10])}' is not an option. Elevate one by its letter, a for the first, or none.");
        }

        if (elevated is not null && why.Length == 0)
        {
            return (null, "Say why the elevated option is elevated.");
        }

        if (elevated is null && why.Length > 0)
        {
            return (null, "A reason is given for elevating, and no option is elevated.");
        }

        if (meanwhile && elevated is null)
        {
            return (null, "The plan may be written meanwhile only on an elevated option. Elevate one, or let the fork block.");
        }

        return TextRefusal(("fork", fork), ("why", why), ("stake", stake)) is { } refusal ? (null, refusal) : (parsed, null);
    }

    private static List<ForkOption>? Parse(string options)
    {
        try
        {
            using var document = JsonDocument.Parse(options);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var parsed = new List<ForkOption>();
            foreach (var item in document.RootElement.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                {
                    return null;
                }

                parsed.Add(new ForkOption(((char)('a' + parsed.Count)).ToString(), Text(item, "label"), Text(item, "leadsTo"), Text(item, "costToUndo")));
            }

            return parsed;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string Text(JsonElement item, string name) =>
        item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()!.ReplaceLineEndings("\n").Trim() : "";

    private static string? TextRefusal(params (string Name, string Text)[] texts)
    {
        foreach (var (name, text) in texts)
        {
            if (text.Length > Longest)
            {
                return $"The {name} is {text.Length} characters, and may be at most {Longest}. Shorten it; nothing is cut for you.";
            }

            if (text.Any(c => char.IsControl(c) && c != '\n'))
            {
                return $"The {name} may not contain a control character other than a newline.";
            }
        }

        return null;
    }
}
