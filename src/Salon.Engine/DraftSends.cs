using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// What becomes of a Desk's draft in the Desk's own log: it is claimed while a send is under way, then recorded as sent,
/// or released where the act is refused; or it is dismissed or withdrawn; or the person's changed text is returned to the Desk.
/// The act itself is the path the toolbar or the bar uses, which the caller gives.
/// </summary>
/// <param name="holder">The checkout that holds the repository's key, as <see cref="ConversationState.ToldTo"/> asks it; null where that cannot be told.</param>
/// <param name="process">The process that makes claims, and when it started.</param>
public sealed class DraftSends(ConversationHost host, ConversationSettings desk, string? holder, int process, DateTimeOffset? started)
{
    /// <param name="act">Sends the cleaned text with the subject and id the target's log is to record; gives whether it was done, and why not.</param>
    /// <param name="targetHolds">Whether the target's log holds the draft's id, for settling a claim whose process ended.</param>
    public async Task<(bool Done, string Message)> SendAsync(string id, string text, Func<DraftMade, DraftActs.Send, string, Task<(bool Done, string Message)>> act, Func<DraftMade, bool> targetHolds)
    {
        text = DraftActs.Clean(text);
        if (text.Length == 0)
        {
            return (false, "Give the words to send: an empty text cannot be sent.");
        }

        if (text.Length > DraftActs.TextLimit)
        {
            return (false, $"The text is {text.Length} characters, and may be at most {DraftActs.TextLimit}.");
        }

        if (Find(id) is not { } draft)
        {
            return (false, $"There is no draft {Desk.Brief(id)}.");
        }

        if (draft.Claim is { } stale && !(stale.Process > 0 && ProcessIdentity.IsAlive(stale.Process, stale.ProcessStarted)))
        {
            Settle(draft, stale, targetHolds);
        }

        if (!host.RecordIf(desk, s => Of(s, id)?.Sendable == true, new DraftClaimed { Id = id, Holder = holder ?? "", Text = text, Process = process, ProcessStarted = started }))
        {
            return (false, Why(Find(id)));
        }

        var made = Find(id)!.Made;
        (bool Done, string Message) done;
        try
        {
            done = await act(made, new DraftActs.Send(made.Subject, id, DraftActs.Differs(made.Text, text)), text);
        }
        catch
        {
            Release(id);
            throw;
        }

        if (!done.Done)
        {
            Release(id);
            return done;
        }

        Sent(id, text);
        return done;
    }

    /// <summary>Puts the draft aside, and tells the Desk at its next turn. Refused for a draft that has ended or is being sent.</summary>
    public (bool Done, string Message) Dismiss(string id)
    {
        if (Find(id) is not { } draft)
        {
            return (false, $"There is no draft {Desk.Brief(id)}.");
        }

        var line = $"The person dismissed draft {id}, which was for {draft.Made.Act} on {draft.Made.Target}. Nothing was sent.";
        return host.RecordIf(desk, s => Of(s, id) is { Ended: false, Claim: null }, new DraftDismissed { Id = id }, (ConversationState.Salon, line))
            ? (true, "")
            : (false, Why(Find(id)));
    }

    /// <summary>
    /// Takes the Desk's draft back, so that it no longer waits on the person. Refused for a draft that has ended, was replaced
    /// or is being sent; one that is out of date may be withdrawn.
    /// </summary>
    /// <param name="targetHolds">As <see cref="SendAsync"/> takes it.</param>
    /// <param name="by">Who takes it back: <see cref="DraftWithdrawn.Desk"/> or <see cref="DraftWithdrawn.Salon"/>.</param>
    public (bool Done, string Message) Withdraw(string id, Func<DraftMade, bool> targetHolds, string reason, string by = DraftWithdrawn.Desk)
    {
        var state = ConversationHost.Read(desk.Directory);
        if (Of(state, id) is not { } draft)
        {
            if (state.Drafts.Any(d => d.Made.Id == id))
            {
                return (false, $"Draft {id} belongs to another checkout of this repository.");
            }

            var fork = state.Forks.Find(f => f.Put.Options.Any(o => o.Draft?.Id == id));
            return (false, fork is null
                ? $"There is no draft {Desk.Brief(id)}."
                : $"Draft {id} is that of an option of fork {fork.Put.Id}, and the user has not taken that option, so it is not live.");
        }

        if (draft.Claim is { } stale && !(stale.Process > 0 && ProcessIdentity.IsAlive(stale.Process, stale.ProcessStarted)))
        {
            Settle(draft, stale, targetHolds);
        }

        return host.RecordIf(desk, s => Of(s, id)?.Sendable == true, new DraftWithdrawn { Id = id, By = by, Reason = reason })
            ? (true, "")
            : (false, Why(Find(id)));
    }

    /// <summary>Whether the target's log holds the draft's id: what a send cut off after the target took the words leaves.</summary>
    public static bool TargetHolds(string? dataFolder, string repository, string root, TaskArchive archive, Salon.SourceControl.ISourceControl sourceControl, DraftMade made)
    {
        try
        {
            switch (made.Act)
            {
                case DraftActs.SendBack or DraftActs.Retry:
                    var taskId = Addresses.Parse(made.Target) is { Kind: Addresses.Task } task ? archive.TaskIdOf(task) : made.Target;
                    return taskId is not null && archive.Events(taskId).ReadFrom(0).Events.Any(e => e is GateSentBack { Draft: { } a } && a == made.Id || e is Retried { Draft: { } b } && b == made.Id);
                case DraftActs.SendBackLanding when Addresses.Parse(made.Target) is { Kind: Addresses.Plan } plan:
                    return new PlanLog(PlanLandings.Open(root, sourceControl).MainRootFolder, plan).Read().Any(e => e is LandingRevised { Draft: { } a } && a == made.Id);
                case DraftActs.Message when Addresses.Parse(made.Target) is { Kind: Addresses.Plan } plan && dataFolder is not null:
                    return ConversationHost.HoldsDraft(OwnerRoom.Folder(dataFolder, repository, plan), made.Id);
                case DraftActs.Message when dataFolder is not null:
                    return ConversationHost.HoldsDraft(SpecialistRoom.Folder(dataFolder, repository, made.Target), made.Id);
                default:
                    return false;
            }
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Says the person's changed text to the Desk, naming the draft, which stays open. The caller gives the turn.
    /// Refused where the text is the draft's, or the draft has ended.
    /// </summary>
    public (bool Done, string Message) Return(string id, string text)
    {
        if (Find(id) is not { } draft)
        {
            return (false, $"There is no draft {Desk.Brief(id)}.");
        }

        if (draft.Ended)
        {
            return (false, Why(draft));
        }

        text = DraftActs.Clean(text);
        if (!DraftActs.Differs(draft.Made.Text, text))
        {
            return (false, "The text is the draft's own. Change it first.");
        }

        host.Say(desk, ConversationState.Human, $"About draft {id}, for {draft.Made.Act} on {draft.Made.Target}, the person changed the text to:\n{text}");
        return (true, "");
    }

    private Draft? Find(string id) => Of(ConversationHost.Read(desk.Directory), id);

    /// <summary>The draft as the checkout may see it: one of another checkout is none.</summary>
    private Draft? Of(ConversationState state, string id) => state.ToldTo(holder).Drafts.FirstOrDefault(d => d.Made.Id == id);

    private static string Why(Draft? draft) => draft switch
    {
        null => "That draft is not one you may send from here.",
        { Sent: not null } => "That draft was sent already.",
        { Dismissed: true } => "That draft was dismissed.",
        { Withdrawal: { By: DraftWithdrawn.Salon } closed } => $"That draft was withdrawn by salon. {closed.Reason}",
        { Withdrawn: true } => "That draft was withdrawn by the Desk.",
        { Claim: not null } => "That draft is being sent.",
        { Replaced: true } => "A later draft replaced that one.",
        _ => "That draft cannot be used now.",
    };

    /// <summary>
    /// Names the process started for the act on this process's claim, so that a later send leaves the claim while that process runs.
    /// False where the claim is not this process's, or is gone, or the log cannot be read or written: the act's process runs
    /// on, so a failure here must not fail the send.
    /// </summary>
    public bool Child(string id, int childProcess, DateTimeOffset? childStarted)
    {
        try
        {
            if (Find(id)?.Claim is not { } claim)
            {
                return false;
            }

            return host.RecordIf(desk, s => Of(s, id)?.Claim is { } c && c.Process == process && c.ProcessStarted == started,
                new DraftClaimed { Id = id, Holder = claim.Holder, Text = claim.Text, Process = process, ProcessStarted = started, ChildProcess = childProcess, ChildStarted = childStarted });
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SalonSetupException or System.Text.Json.JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Gives up this process's claim after a send that did not finish. Where the act's process still runs it may yet write the id,
    /// so the claim stays for the next send to settle, with this process's share given up (<c>Process</c> 0): this process may be a
    /// server that runs on. It repeats until the claim is released, kept for the act's process, or no longer this process's.
    /// </summary>
    private void Release(string id)
    {
        static bool Lives(DraftClaimed claim) => claim.ChildProcess is { } child && ProcessIdentity.IsAlive(child, claim.ChildStarted);

        while (true)
        {
            if (Find(id)?.Claim is not { } kept || kept.Process != process)
            {
                return;
            }

            var done = Lives(kept)
                ? host.RecordIf(desk, s => Of(s, id)?.Claim == kept,
                    new DraftClaimed { Id = id, Holder = kept.Holder, Text = kept.Text, Process = 0, ProcessStarted = null, ChildProcess = kept.ChildProcess, ChildStarted = kept.ChildStarted })
                : host.RecordIf(desk, s => Of(s, id)?.Claim == kept, new DraftReleased { Id = id });
            if (done)
            {
                return;
            }
        }
    }

    private void Sent(string id, string text) =>
        host.RecordIf(desk, s => Of(s, id)?.Claim is { } claim && claim.Process == process, new DraftSent { Id = id, Text = text }, (ConversationState.Salon, $"The person sent draft {id}. These are the words sent:\n{text}"));

    /// <summary>
    /// Settles a claim whose process ended with no outcome recorded: sent if the target's log holds the id; otherwise released,
    /// unless the process started for the act still runs, since it may yet write the id.
    /// </summary>
    private void Settle(Draft draft, DraftClaimed stale, Func<DraftMade, bool> targetHolds)
    {
        var id = draft.Made.Id;
        if (targetHolds(draft.Made))
        {
            host.RecordIf(desk, s => Of(s, id)?.Claim == stale, new DraftSent { Id = id, Text = stale.Text }, (ConversationState.Salon, $"The person sent draft {id}. These are the words sent:\n{stale.Text}"));
        }
        else if (stale.ChildProcess is not { } child || !ProcessIdentity.IsAlive(child, stale.ChildStarted))
        {
            host.RecordIf(desk, s => Of(s, id)?.Claim == stale, new DraftReleased { Id = id });
        }
    }
}
