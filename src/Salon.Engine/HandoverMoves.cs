using Salon.Core;
using Salon.Providers;

namespace Salon.Engine;

/// <summary>What the three kinds of agent share of a hand-over: the person's request for one, and the tool that makes one.</summary>
public static class HandoverMoves
{
    public const string Answering = "The agent is answering. Ask when it has finished.";

    /// <summary>
    /// Records the person's request, which the conversation's next turn takes. Null where it was recorded, and
    /// otherwise why not, with nothing recorded.
    /// </summary>
    /// <param name="refusal">Why salon already knows that no turn can be given to this agent, or null.</param>
    public static string? Ask(ConversationHost host, ConversationSettings settings, TimeProvider time, string keep, Func<string?> refusal)
    {
        // A turn under way is asked for first: what else is known may be said in words that are true of a message only.
        if ((TaskLock.Driver(settings.Directory) is not null ? Answering : refusal()) is { } refused)
        {
            return refused;
        }

        string? why = null;
        var recorded = host.RecordIf(settings, state => (why = Held(settings, state, time.GetUtcNow())) is null, new HandoverAsked { Keep = keep.Trim() });
        return recorded ? null : why;
    }

    /// <summary>Why the repository's configuration gives an agent of this role no turn, or null.</summary>
    public static string? Unfit(SalonConfig config, string role) =>
        config.NoProvider() ?? UnfitModel.Refusal(ModelSelection.UnfitForRole(config, ModelSelection.ConversationProvider(config, role)!, role));

    private static string? Held(ConversationSettings settings, ConversationState state, DateTimeOffset now) =>
        TaskLock.Driver(settings.Directory) is not null ? Answering
        // A caller that names no checkout cannot tell whose quotation the session holds: the turn judges that.
        : Unready(state, settings.Checkout is { } checkout ? state.ToldTo(checkout()).SessionId : state.SessionId, now);

    /// <summary>
    /// Why the conversation itself has nothing to take a hand-over with, or null. A page asks this of what it has read,
    /// to know whether to offer one.
    /// </summary>
    /// <param name="session">The session as the reader may know of it.</param>
    public static string? Unready(ConversationState state, string? session, DateTimeOffset now) =>
        state.HandoverRequest is not null ? "A hand-over is already asked for, and waits for its turn."
        // A hand-over drops the session, so this also says that nothing has happened since the last one.
        : session is null ? "There is nothing to hand over: the agent has no session."
        : state.HeldAtLimit(now) ? "The provider's usage limit is reached."
        : null;

    /// <summary>The <c>hand_over</c> tool: keeps the note, so that the session ends if the turn ends well.</summary>
    /// <param name="onRequest">Whether only a turn of the person's request may hand over.</param>
    public static ToolCallResult HandOver(ConversationHost host, ConversationSettings settings, string note, bool onRequest = false)
    {
        note = note.Trim();
        if (note.Length == 0)
        {
            return Refused("Say what the next session is to be told.");
        }

        if (note.Length > Desk.HandoverLimit)
        {
            return Refused($"That is {note.Length} characters, and a note may be at most {Desk.HandoverLimit}. Keep what the next session cannot read for itself.");
        }

        var state = ConversationHost.Read(settings.Directory);
        if (state.OpenTurn is not { } turn)
        {
            return Refused("No turn is under way.");
        }

        if (onRequest && state.HandoverRequest?.Turn != turn)
        {
            return Refused("Only the user's `/handover` opens this tool, and they have not asked for a hand-over.");
        }

        host.Record(settings, new HandedOver { Turn = turn, Note = note });
        return new ToolCallResult("Kept. This session ends when this turn does, if the turn ends well. Say now what you have to say to the user.", 0);
    }

    private static ToolCallResult Refused(string why) => new($"Refused: {why}", null, Refused: true);
}
