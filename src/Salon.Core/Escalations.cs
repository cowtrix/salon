namespace Salon.Core;

/// <summary>Something of a plan that waits on someone above its tasks.</summary>
/// <param name="Key">What tells it from every other, and one time it came about from the next.</param>
/// <param name="About">What an agent names it by when it passes it up.</param>
public sealed record PlanEscalation(string Key, string About, string Text);

/// <summary>An agent's passing of an escalation to the one above it, as the plan's log has it.</summary>
/// <param name="From">Who passed it: <see cref="Escalations.Owner"/> or <see cref="Escalations.Desk"/>.</param>
/// <param name="Line">What the agent said of it. Empty where it said nothing.</param>
/// <param name="How">Whether the agent passed it, ended its turn with nothing done, or had no turn that ended well.</param>
public sealed record EscalationPass(string Key, string About, string Text, string From, string Line, string How);

/// <summary>How an escalation of a plan goes up: its owner, then the repository's Desk, then the user. No I/O.</summary>
public static class Escalations
{
    /// <summary>The tool by which an agent passes an escalation to the one above it.</summary>
    public const string Tool = "pass_up";

    public const string Owner = "owner";
    public const string Desk = "desk";
    public const string User = "user";

    public const string Said = "said";
    public const string Unanswered = "unanswered";
    public const string Failed = "failed";

    /// <summary>The longest line an agent may pass an escalation up with, in characters.</summary>
    public const int LineLimit = 600;

    /// <summary>Who has an escalation now.</summary>
    public static string With(IReadOnlyList<EscalationPass> passes, string key) =>
        passes.Any(pass => pass.Key == key && pass.From == Desk) ? User
        : passes.Any(pass => pass.Key == key && pass.From == Owner) ? Desk
        : Owner;

    /// <summary>The key a Desk is told of a plan's escalation under.</summary>
    public static string DeskKey(Address plan, string key) => $"plan:{plan}:{key}";

    /// <summary>What a Desk names a plan's escalation by.</summary>
    public static string DeskAbout(Address plan, string about) => $"{plan}/{about}";

    /// <summary>
    /// How an agent's turn on what it was told at a line has ended, or null while a turn on it is still to come or
    /// under way: <see cref="Unanswered"/> for a turn that ended well, <see cref="Failed"/> where a turn told of
    /// it failed, or one was refused after it was said. A turn cut off counts as under way until another closes
    /// it or is refused.
    /// </summary>
    /// <param name="held">A process holds the conversation.</param>
    /// <param name="acts">
    /// The agent may have asked for something about it: null too while anything said to the agent has had no
    /// turn, so that it has a turn on what came of what it asked for.
    /// </param>
    public static string? Ended(ConversationState conversation, long line, bool held, bool acts = true) =>
        held || (conversation.OpenTurn is not null && conversation.FailedUpTo < conversation.OpenUpTo) ? null
        : acts && conversation.Pending.Any(said => said.Seq > conversation.FailedUpTo) ? null
        : line <= conversation.AnsweredUpTo ? Unanswered
        : line <= conversation.FailedUpTo ? Failed
        : null;

    /// <summary>What an owner is told after an escalation.</summary>
    public static string OwnerEnding(string about) =>
        $" If you cannot settle this, call `{Tool}` with `about` `{about}` and a line saying why: it then goes to the repository's Desk, and from there to the user. "
        + "If your turn ends with nothing done about it, it goes up without your line.";

    /// <summary>One passing, as a sentence.</summary>
    public static string Passing(EscalationPass pass)
    {
        var who = pass.From == Owner ? "The plan's owner" : "The Desk";
        return pass.How switch
        {
            Said => $"{who} passed it up, saying: \"{pass.Line.Replace('"', '\'')}\"",
            Failed => $"{who} had no turn on it that ended well, so it went up by itself.",
            _ => $"{who} ended its turn with nothing done about it and nothing said of it, so it went up by itself.",
        };
    }

    /// <summary>What a Desk is told of an escalation that a plan's owner did not settle.</summary>
    public static string DeskText(Address plan, PlanEscalation escalation, EscalationPass passed) =>
        $"Plan {plan} has something its owner did not settle. {escalation.Text} {Passing(passed)} "
        + "You have no tool that acts on a plan or its tasks. Say what you make of it, above all a cause that lies outside the plan, "
        + $"and call `{Tool}` with `about` `{DeskAbout(plan, escalation.About)}` and a line for the user. It goes to the user when your turn ends, with your line or without.";

    /// <summary>A line as it is kept: on one line, its ends trimmed.</summary>
    public static string OneLine(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
