using System.Text.Json;

namespace Salon.Core;

/// <summary>One of the ways a fork may be taken, by its letter: what it leads to and what it costs to undo.</summary>
public sealed record ForkOption(string Id, string Label, string LeadsTo, string CostToUndo)
{
    /// <summary>A draft the Desk wrote for the option. It is live only once the person takes the option; null for none.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public OptionDraft? Draft { get; init; }
}

/// <summary>
/// The draft of an option of a Desk's fork: what <see cref="DraftMade"/> holds, with the subject and checkout taken when the fork was put.
/// <see cref="Id"/>, <see cref="Subject"/> and <see cref="Checkout"/> are set by the engine once the draft is checked.
/// </summary>
public sealed record OptionDraft(string Act, string Target, string Text)
{
    public string Id { get; init; } = "";
    public string Subject { get; init; } = "";
    public string Checkout { get; init; } = "";

    /// <summary>The problem the Desk names for a message. Only the check of the draft reads it: <see cref="Subject"/> keeps the tie.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string About { get; init; } = "";
}

/// <summary>A question put, with the person's replies to it and their withdrawal of it, if they withdrew it.</summary>
public sealed record QuestionThread(QuestionPut Put, IReadOnlyList<QuestionReplied> Replies, QuestionWithdrawn? Withdrawn)
{
    public long Number => Put.Seq;

    /// <summary>Neither answered nor withdrawn.</summary>
    public bool Open => Replies.Count == 0 && Withdrawn is null;

    /// <summary>The option of a choice the person took, by its letter; null where none was taken.</summary>
    public string? Taken => Replies.FirstOrDefault(r => r.Option is not null)?.Option;
}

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

    /// <summary>What the step put to the person at its earlier attempts, each with its thread, in the order put.</summary>
    public static IReadOnlyList<QuestionThread> Earlier(TaskState state, Step step, int attempt) =>
        [.. state.Threads.Where(t => t.Put.StepId == step.Id && t.Put.Attempt < attempt)];

    public const int FewestOptions = 2;
    public const int MostOptions = 6;

    /// <summary>
    /// Whether the work waits on the answer: every question and fork does, save a fork an earlier salon recorded as one
    /// the plan may go on past meanwhile.
    /// </summary>
    public static bool Blocks(QuestionPut put) => put is not ChoicesOffered { ProceedsMeanwhile: true };

    /// <summary>Whether a step may put questions to the person: the author of a <see cref="Plans.Workflow"/> task.</summary>
    public static bool OfferedTo(Step step, Workflow workflow) => step.Kind == StepKind.Author && workflow.Id == Plans.Workflow;

    /// <summary>Why a question is not taken, or null when it is.</summary>
    /// <param name="mayBlockNothing">Set for a Specialist's question, which may be advice or hold work by its address alone.</param>
    public static string? AskRefusal(string question, string background, string blocks, bool mayBlockNothing = false) =>
        question.Length == 0 ? "Give the question."
        : blocks.Length == 0 && !mayBlockNothing ? "Say what the question blocks: which part of the plan waits on the answer."
        : TextRefusal(("question", question), ("background", background), ("blocks", blocks));

    /// <summary>
    /// The options of a fork, given as a JSON array of objects with <c>label</c>, <c>leadsTo</c> and <c>costToUndo</c>,
    /// lettered a, b and on; or why they and the rest of the fork are not taken.
    /// </summary>
    public static (IReadOnlyList<ForkOption>? Options, string? Refusal) Fork(string fork, string options, string? elevated, string why, string stake, bool mayDraft = false)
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
            if (o.Draft is not null && !mayDraft)
            {
                return (null, $"Option {o.Id} carries a draft. Only the Desk's fork may; give the option no draft.");
            }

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

        return TextRefusal(("fork", fork), ("why", why), ("stake", stake)) is { } refusal ? (null, refusal) : (parsed, null);
    }

    /// <summary>
    /// Why the person's reply to question <paramref name="number"/> is not taken, or null when it is. A reply takes
    /// an option of a choice not yet answered, or is in words, or both; the first answers the question and a later one follows it up.
    /// </summary>
    public static string? ReplyRefusal(TaskState state, long number, string text, string? option)
    {
        if (Thread(state, number, out var thread) is { } refusal)
        {
            return refusal;
        }

        if (thread!.Withdrawn is not null)
        {
            return $"Question {number} was withdrawn.";
        }

        if (option is not null)
        {
            if (thread.Put is not ChoicesOffered choice)
            {
                return $"Question {number} has no options. Reply in words.";
            }

            if (choice.Options.All(o => o.Id != option))
            {
                return $"Question {number} has no option '{(option.Length <= 10 ? option : option[..10])}'. Its options are {string.Join(", ", choice.Options.Select(o => o.Id))}.";
            }

            if (!thread.Open)
            {
                return $"Question {number} is answered. Follow it up in words.";
            }
        }
        else if (text.Length == 0)
        {
            return thread.Put is ChoicesOffered ? "Take an option, or reply in words." : "Reply in words.";
        }

        return TextRefusal(("reply", text));
    }

    /// <summary>Why question <paramref name="number"/> may not be withdrawn, or null when it may: only an open question is.</summary>
    public static string? WithdrawRefusal(TaskState state, long number) =>
        Thread(state, number, out var thread) is { } refusal ? refusal
        : thread!.Withdrawn is not null ? $"Question {number} was withdrawn already."
        : !thread.Open ? $"Question {number} is answered, and an answered question is not withdrawn."
        : null;

    /// <summary>
    /// How the note of salon's own send-back for replies opens. It is all a log has to tell that send-back from the
    /// person's, so a new wording must still know this one.
    /// </summary>
    public const string SendBackOpening = "These replies are not in the plan.";

    /// <summary>What a step sent back for replies is told: each question of <paramref name="left"/>, and what was replied.</summary>
    public static string SendBackNote(TaskState state, IReadOnlyList<QuestionMove> left)
    {
        var lines = left.GroupBy(move => move.Question).Select(moves =>
        {
            var put = state.Questions.First(q => q.Seq == moves.Key);
            var choice = put as ChoicesOffered;
            var said = moves.Select(move => move switch
            {
                QuestionReplied { Option: { } id } reply => $"Took option {id}, \"{choice!.Options.First(o => o.Id == id).Label}\"."
                    + (reply.Text.Length > 0 ? $" In words: \"{reply.Text}\"" : ""),
                QuestionReplied reply => $"Replied: \"{reply.Text}\"",
                _ => "Withdrew it.",
            });
            return $"- {(choice is null ? "Question" : "Choice")} {put.Seq}: {choice?.Fork ?? ((QuestionAsked)put).Question}\n  {string.Join("\n  ", said)}";
        });
        return $"{SendBackOpening} Bring the plan up to date with each.\n\n{string.Join('\n', lines)}";
    }

    private static string? Thread(TaskState state, long number, out QuestionThread? thread)
    {
        thread = state.Threads.FirstOrDefault(t => t.Number == number);
        return state.Finished ? "The task has ended, and its questions are closed."
            : thread is null ? $"The task has no question {number}."
            : null;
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

                // A draft that is not an object is kept empty, so that the checks of its act refuse it.
                var draft = item.TryGetProperty("draft", out var given) && given.ValueKind != JsonValueKind.Null
                    ? given.ValueKind == JsonValueKind.Object ? new OptionDraft(Text(given, "act"), Text(given, "target"), Text(given, "text")) { About = Text(given, "about") } : new OptionDraft("", "", "")
                    : null;
                parsed.Add(new ForkOption(((char)('a' + parsed.Count)).ToString(), Text(item, "label"), Text(item, "leadsTo"), Text(item, "costToUndo")) { Draft = draft });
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
