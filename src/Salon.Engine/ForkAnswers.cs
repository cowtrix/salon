using Salon.Core;

namespace Salon.Engine;

/// <summary>What starting an approved proposal's task came to.</summary>
/// <param name="Reference">How the task is referred to: its address, or its id.</param>
public sealed record ProposalStarted(bool Done, string Message, string? TaskId, string? Reference)
{
    /// <summary>Set where nothing was started because a fork holds the proposal, which then waits: what it waits on.</summary>
    public string? WaitsOn { get; init; }
}

/// <summary>The answers to a proposed task, a Desk's or a Specialist's, and the claim that holds them off while its task starts.</summary>
public static class ProposalAnswers
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> Gates = new(StringComparer.OrdinalIgnoreCase);

    private static bool CanClaim(ConversationState state, string id) => state.Proposals.Any(p => p.Asked.Id == id && (p.Open || p.Waiting));

    /// <summary>The gate of a conversation's decisions in this process: one approval runs at a time, so that two cannot both start one proposal.</summary>
    public static SemaphoreSlim Gate(string directory) => Gates.GetOrAdd(directory, _ => new SemaphoreSlim(1, 1));

    /// <summary>
    /// Claims an open proposal for its approval, so that it is not withdrawn while its task starts. The Desk's turn runs in a
    /// process of its own, so the mark is in the log, where the check and the write are one act under the log's lock, and it names this
    /// process, and later the task's process (<see cref="Child"/>). False where the proposal is no longer open, since another process
    /// may have approved it to wait after this one read it, or is claimed already. A claim whose process has ended is first settled by
    /// <see cref="Settle"/>.
    /// </summary>
    public static bool ClaimOpen(ConversationHost host, ConversationSettings settings, string id) => Claim(host, settings, id, p => p.Open);

    /// <summary>
    /// As <see cref="ClaimOpen"/>, for the start of a waiting proposal: false where the proposal does not wait, or is claimed already,
    /// as by another process that follows the Desk.
    /// </summary>
    public static bool ClaimWaiting(ConversationHost host, ConversationSettings settings, string id) => Claim(host, settings, id, p => p.Waiting);

    private static bool Claim(ConversationHost host, ConversationSettings settings, string id, Func<Proposal, bool> stands)
    {
        var process = Environment.ProcessId;
        return host.RecordIf(settings, s => s.Proposals.FirstOrDefault(p => p.Asked.Id == id) is { Claimed: false } proposal && stands(proposal),
            new ProposalClaimed { Id = id, Process = process, ProcessStarted = ProcessIdentity.StartOf(process) });
    }

    /// <summary>
    /// Names the process started for the task on this process's claim, so that <see cref="Settle"/> leaves the claim while that
    /// process runs. False where the claim is not this process's, or is gone.
    /// </summary>
    public static bool Child(ConversationHost host, ConversationSettings settings, string id, int childProcess, DateTimeOffset? childStarted)
    {
        var process = Environment.ProcessId;
        var started = ProcessIdentity.StartOf(process);
        try
        {
            return host.RecordIf(settings,
                s => s.Proposals.Any(p => p.Asked.Id == id && p.Claim is { Released: false } c && c.Process == process && c.ProcessStarted == started),
                new ProposalClaimed { Id = id, Process = process, ProcessStarted = started, ChildProcess = childProcess, ChildStarted = childStarted });
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            // The start goes on with this process's claim alone, which holds while this process runs.
            return false;
        }
    }

    /// <summary>
    /// Settles a claim whose process has ended with no outcome recorded, which a log from before claims named a process always is.
    /// The process may have ended after it started the task and before it recorded that, so the tasks are searched for one started for
    /// the proposal: where there is one, it is recorded as the proposal's task, and no second is started. Otherwise a claim whose
    /// child process still runs is left, since that process may yet write the task's start, and any other claim is released.
    /// A claim whose process still runs is left.
    /// </summary>
    public static void Settle(ConversationHost host, ConversationSettings settings, TaskArchive archive, string id)
    {
        if (ConversationHost.Read(settings.Directory).Proposals.FirstOrDefault(p => p.Asked.Id == id) is not { Claim: { } stale } proposal
            || stale.Process > 0 && ProcessIdentity.IsAlive(stale.Process, stale.ProcessStarted))
        {
            return;
        }

        bool Stands(ConversationState s) => s.Proposals.Any(p => p.Asked.Id == id && p.Claim == stale);
        if (StartedTask(archive, id) is not { } taskId)
        {
            if (stale.ChildProcess is { } child && ProcessIdentity.IsAlive(child, stale.ChildStarted))
            {
                return;
            }

            host.RecordIf(settings, Stands, new ProposalClaimed { Id = id, Released = true });
            return;
        }

        TaskEvent recorded = proposal.Waiting
            ? new WaitingProposalStarted { Id = id, TaskId = taskId }
            : new ProposalDecided { Id = id, Approved = true, TaskId = taskId };
        host.RecordIf(settings, Stands, recorded, (ConversationState.Salon, $"Proposal {id} was started as task `{taskId}`; the process that started it ended before it was recorded."));
    }

    /// <summary>
    /// The id of the task started for the proposal, which the record of an ended task and else the task's own log says;
    /// null where there is none.
    /// </summary>
    private static string? StartedTask(TaskArchive archive, string id)
    {
        var records = new TaskRecords(archive, mayWrite: false);
        foreach (var taskId in archive.TaskIds())
        {
            try
            {
                var proposal = records.Kept(taskId) is { } record
                    ? record.Proposal
                    : archive.Events(taskId).ReadFrom(0).Events.OfType<TaskStarted>().FirstOrDefault()?.Proposal;
                if (proposal == id)
                {
                    return taskId;
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
            }
        }

        return null;
    }

    /// <summary>
    /// Gives up the mark of <see cref="ClaimOpen"/> or <see cref="ClaimWaiting"/>, because the task did not start, unless the child process recorded on the claim still
    /// runs: it may yet start the task, so the claim stays for <see cref="Settle"/>, and this process gives up its own share of it, since
    /// it may be a server that runs on and <see cref="Settle"/> leaves a claim whose process runs. True where the claim stays for that
    /// child; false where it was released, or was not there to release.
    /// </summary>
    public static bool Release(ConversationHost host, ConversationSettings settings, string id)
    {
        static ProposalClaimed? Standing(ConversationState s, string id) =>
            CanClaim(s, id) && s.Proposals.FirstOrDefault(p => p.Asked.Id == id) is { Claim: { Released: false } c } ? c : null;

        // A write is refused where the claim changed since it was read, and the claim is then read again, so that the loop ends only
        // with the claim released, kept with no process of its own, or no longer there to give up.
        while (true)
        {
            if (Standing(ConversationHost.Read(settings.Directory), id) is not { } claim)
            {
                return false;
            }

            if (claim.ChildProcess is not { } child || !ProcessIdentity.IsAlive(child, claim.ChildStarted))
            {
                if (host.RecordIf(settings, s => Standing(s, id) == claim, new ProposalClaimed { Id = id, Released = true }))
                {
                    return false;
                }

                continue;
            }

            if (claim.Process == 0
                || host.RecordIf(settings, s => Standing(s, id) == claim,
                    new ProposalClaimed { Id = id, Process = 0, ChildProcess = claim.ChildProcess, ChildStarted = claim.ChildStarted }))
            {
                return true;
            }
        }
    }

    /// <summary>
    /// Takes back an open proposal, unless the person has decided it first or an approval is starting its task. The check and the
    /// write are one act under the log's lock, so neither can come between them, in whichever process it runs. It changes nothing
    /// but the log.
    /// </summary>
    /// <param name="checkout">The checkout whose Desk this is; a proposal another checkout's Desk put is not this one's to take back.</param>
    public static (bool Done, string Message) Withdraw(ConversationHost host, ConversationSettings settings, TaskArchive archive, string? checkout, string id)
    {
        id = id.Trim();
        while (true)
        {
            Settle(host, settings, archive, id);
            var state = ConversationHost.Read(settings.Directory);
            if (state.ToldTo(checkout).Proposals.FirstOrDefault(p => p.Asked.Id == id) is not { } proposal)
            {
                return (false, state.Proposals.Any(p => p.Asked.Id == id)
                    ? $"Proposal {Desk.Brief(id)} was put by another checkout's Desk, and is not yours to withdraw."
                    : $"There is no proposal {Desk.Brief(id)} in this conversation.");
            }

            if (proposal.Withdrawn)
            {
                return (false, $"{proposal.Asked.Id} was withdrawn already.");
            }

            if (proposal.Decided is { } decided)
            {
                return (false, $"{proposal.Asked.Id} was {(decided.Approved ? "approved" : "turned down")} by the user, and a decided one is not withdrawn.");
            }

            if (proposal.Claimed)
            {
                return (false, $"{proposal.Asked.Id} is being approved, and its task is starting. It is not withdrawn now.");
            }

            if (host.RecordIf(settings, s => s.Proposals.Any(p => p.Asked.Id == proposal.Asked.Id && p.Withdrawable), new ProposalWithdrawn { Id = proposal.Asked.Id }))
            {
                return (true, "");
            }
        }
    }

    /// <summary>Turns down an open proposal. Refused, with nothing written, as <see cref="RecordUnclaimed"/> says.</summary>
    public static (bool Done, string Message) Decline(ConversationHost host, ConversationSettings settings, string id, string note) =>
        RecordUnclaimed(host, settings, id, p => p.Open, new ProposalDecided { Id = id, Approved = false, Note = note }, "That is not a proposal that waits on you.");

    /// <summary>Drops the wait of a waiting proposal. Refused, with nothing written, as <see cref="RecordUnclaimed"/> says.</summary>
    public static (bool Done, string Message) Drop(ConversationHost host, ConversationSettings settings, string id) =>
        RecordUnclaimed(host, settings, id, p => p.Waiting, new ProposalDropped { Id = id }, "That proposal does not wait.");

    /// <summary>Holds a waiting proposal that is not held. Refused, with nothing written, as <see cref="RecordUnclaimed"/> says.</summary>
    public static (bool Done, string Message) Hold(ConversationHost host, ConversationSettings settings, string id, string awaited, string why) =>
        RecordUnclaimed(host, settings, id, p => p is { Waiting: true, Held: false }, new ProposalHeld { Id = id, Awaited = awaited, Why = why },
            "That is not a proposal that waits and is not held.");

    /// <summary>
    /// Records <paramref name="e"/> only where the proposal is not claimed and <paramref name="stands"/> is true of it. The check and
    /// the write are one act under the log's lock, so that no claim, answer or withdrawal of another process comes between them.
    /// Where refused, the caller tells the agent nothing.
    /// </summary>
    private static (bool Done, string Message) RecordUnclaimed(
        ConversationHost host, ConversationSettings settings, string id, Func<Proposal, bool> stands, TaskEvent e, string refusal)
    {
        var claimed = false;
        var recorded = host.RecordIf(settings, s =>
        {
            var proposal = s.Proposals.FirstOrDefault(p => p.Asked.Id == id);
            claimed = proposal is { Claimed: true };
            return proposal is { Claimed: false } && stands(proposal);
        }, e);
        return recorded ? (true, "") : (false, claimed ? "That proposal's task is starting." : refusal);
    }

    /// <summary>
    /// Approves the proposal, as it was or with the brief the person gives, which starts its task through <paramref name="start"/>; or turns it
    /// down. The Specialist is told as the person's word, which gives it a turn. The caller lets one decision of a conversation run at a time,
    /// so that two approvals of one proposal cannot both start it.
    /// </summary>
    /// <param name="start">Starts the task, given its brief and the proposal.</param>
    /// <param name="posts">Tells the board of the plans an approved task splits or rewrites.</param>
    public static async Task<(bool Done, string Message)> DecideAsync(
        ConversationHost host, ConversationSettings settings, string specialist, string id, bool approve, string? text, Func<string, TaskProposed, Task<ProposalStarted>> start,
        BoardPosts posts)
    {
        if (ConversationHost.Read(settings.Directory).Proposals.FirstOrDefault(p => p.Asked.Id == id && p.Open) is not { Asked: var asked })
        {
            return (false, "That is not a proposal that waits on you.");
        }

        var note = (text ?? "").Trim();
        if (!approve)
        {
            var declined = Decline(host, settings, asked.Id, note);
            if (declined.Done)
            {
                host.Say(settings, ConversationState.Human, $"The user turned down proposal {asked.Id}{(note.Length > 0 ? $", saying: {note.ReplaceLineEndings(" ")}" : "")}.", wordedBy: ConversationState.Salon);
            }

            return declined;
        }

        var changed = note.Length > 0 && note != asked.Description;
        var description = SpecialistAgent.ProposedBrief(asked.Workflow, changed ? note : asked.Description, specialist);
        if (!ClaimOpen(host, settings, asked.Id))
        {
            return (false, "That is not a proposal that waits on you.");
        }

        ProposalStarted started;
        try
        {
            started = await start(description, asked);
        }
        catch
        {
            Release(host, settings, asked.Id);
            throw;
        }

        if (!started.Done)
        {
            return (false, Release(host, settings, asked.Id) ? $"{started.Message} The proposal stays claimed while its task's process runs." : started.Message);
        }

        if (started.WaitsOn is { } on)
        {
            try
            {
                host.Record(settings, new ProposalDecided { Id = asked.Id, Approved = true, Waiting = true, Description = changed ? description : null });
            }
            catch
            {
                Release(host, settings, asked.Id);
                throw;
            }

            host.Say(settings, ConversationState.Human, $"The user approved proposal {asked.Id}{(changed ? ", after changing what it asks" : "")}. It waits on {on}.", wordedBy: ConversationState.Salon);
            return (true, $"Proposal {asked.Id} waits on {on}.");
        }

        if (started.TaskId is { } taskId)
        {
            posts.Approved(settings.WorkingDirectory, asked, taskId, started.Reference);
        }

        // The task is under way whatever becomes of the record of it, and the user must not be told it was refused.
        try
        {
            host.Record(settings, new ProposalDecided { Id = asked.Id, Approved = true, TaskId = started.TaskId, Description = changed ? description : null });
            host.Say(settings, ConversationState.Human, $"The user approved proposal {asked.Id}{(changed ? ", after changing what it asks" : "")}. It is task `{started.Reference ?? started.TaskId}`.", wordedBy: ConversationState.Salon);
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return (true, $"Task {started.TaskId} was started, but the conversation could not be written to, so the proposal may still show as waiting. Do not approve it again. {e.Message}");
        }

        return (true, "");
    }
}

/// <summary>The person's answer to a fork or question that an agent put in its conversation.</summary>
public static class ForkAnswers
{
    private static bool IsOpen(ConversationState state, string id) => state.Forks.Any(f => f.Put.Id == id && f.Open);

    /// <summary>As <see cref="Withdraw(ConversationHost, ConversationSettings, ForkWithdrawn)"/>, for a Desk, which is refused a fork that another checkout's Desk put.</summary>
    /// <param name="checkout">The checkout whose Desk this is.</param>
    public static (bool Done, string Message) Withdraw(ConversationHost host, ConversationSettings settings, string? checkout, ForkWithdrawn withdrawal)
    {
        var id = withdrawal.Id.Trim();
        var state = ConversationHost.Read(settings.Directory);
        // A fork keeps the checkout it was put under, so no other process can change this before the withdrawal is written.
        return state.Forks.Any(f => f.Put.Id == id) && !state.ToldTo(checkout).Forks.Any(f => f.Put.Id == id)
            ? (false, $"{id} was put by another checkout's Desk, and is not yours to withdraw.")
            : Withdraw(host, settings, withdrawal);
    }

    /// <summary>
    /// Withdraws an open fork, unless the person has answered it first. The check and the write are one act under
    /// the log's lock, so an answer in another process cannot come between them.
    /// </summary>
    public static (bool Done, string Message) Withdraw(ConversationHost host, ConversationSettings settings, ForkWithdrawn withdrawal)
    {
        var id = withdrawal.Id.Trim();
        var reason = DraftActs.Clean(withdrawal.Reason);
        if (reason.Length is 0 or > DraftActs.TextLimit)
        {
            return (false, $"Say why you take it back, in at most {DraftActs.TextLimit} characters. The user reads it.");
        }

        while (true)
        {
            if (ConversationHost.Read(settings.Directory).Forks.FirstOrDefault(f => f.Put.Id == id) is not { } fork)
            {
                return (false, $"There is no question or choice {Desk.Brief(id)}.");
            }

            if (fork.Withdrawn)
            {
                return (false, $"{fork.Put.Id} was withdrawn already.");
            }

            if (!fork.Open)
            {
                return (false, $"{fork.Put.Id} is answered, and an answered one is not withdrawn.");
            }

            if (host.RecordIf(settings, s => IsOpen(s, fork.Put.Id), withdrawal with { Id = fork.Put.Id, Reason = reason }))
            {
                return (true, "");
            }
        }
    }

    /// <summary>
    /// Ends an open fork for the person without an answer, with their reason where they give one. Salon's line tells
    /// the agent at its next turn, and asks for none.
    /// </summary>
    public static (bool Done, string Message) Dismiss(ConversationHost host, ConversationSettings settings, string id, string? reason)
    {
        var why = DraftActs.Clean(reason ?? "");
        if (why.Length > DraftActs.TextLimit)
        {
            return (false, $"Give the reason in at most {DraftActs.TextLimit} characters.");
        }

        while (true)
        {
            if (ConversationHost.Read(settings.Directory).Forks.FirstOrDefault(f => f.Put.Id == id) is not { } fork)
            {
                return (false, $"There is no fork {Desk.Brief(id)}.");
            }

            if (!fork.Open)
            {
                return (false, fork.Withdrawn ? $"Fork {fork.Put.Id} was withdrawn." : $"Fork {fork.Put.Id} is already answered.");
            }

            var line = $"The user dismissed your {(fork.IsQuestion ? "question" : "fork")} {fork.Put.Id} without answering it{(why.Length > 0 ? $": {why}" : ".")}";
            var dismissal = new ForkWithdrawn { Id = fork.Put.Id, By = ForkWithdrawn.Person, Reason = why };
            if (host.RecordIf(settings, s => IsOpen(s, fork.Put.Id), dismissal, (ConversationState.Salon, line)))
            {
                return (true, "");
            }
        }
    }

    /// <summary>
    /// Lifts the hold of an answered fork for the person, before the agent has acted on the answer, which still waits
    /// for it. Salon's line tells the agent at its next turn, and asks for none.
    /// </summary>
    public static (bool Done, string Message) Release(ConversationHost host, ConversationSettings settings, string id)
    {
        static bool Holding(ConversationState state, Fork fork) =>
            fork is { Answer: not null, Released: false, Put.Holds.Count: > 0 } && !ForkHolds.Given(state, fork);

        while (true)
        {
            var state = ConversationHost.Read(settings.Directory);
            if (state.Forks.FirstOrDefault(f => f.Put.Id == id) is not { } fork)
            {
                return (false, $"There is no fork {Desk.Brief(id)}.");
            }

            if (!Holding(state, fork))
            {
                return (false, fork.Open ? $"Fork {fork.Put.Id} is not answered: answer or dismiss it." : $"Fork {fork.Put.Id} holds nothing.");
            }

            var line = $"The user released what fork {fork.Put.Id} held, so that work may go on. You have still to act on their answer.";
            if (host.RecordIf(settings, s => s.Forks.Any(f => f.Put.Id == fork.Put.Id && Holding(s, f)), new ForkReleased { Id = fork.Put.Id }, (ConversationState.Salon, line)))
            {
                return (true, "");
            }
        }
    }

    /// <summary>
    /// Records the answer to an open fork and tells the agent of it, as the line <paramref name="saidBy"/> says it:
    /// salon's line waits for the agent's next turn, and the person's asks for one, which the caller has it take.
    /// </summary>
    /// <param name="desk">
    /// The conversation is the Desk's. Its answer to a fork that holds work is then owed a turn that the server gives,
    /// where the caller's own does not come to it. A Specialist is found due by what was said.
    /// </param>
    public static (bool Done, string Message) Record(ConversationHost host, ConversationSettings settings, string id, string? option, string? text, string saidBy, bool desk = false)
    {
        while (true)
        {
            if (ConversationHost.Read(settings.Directory).Forks.FirstOrDefault(f => f.Put.Id == id) is not { } fork)
            {
                return (false, $"There is no fork {Desk.Brief(id)}.");
            }

            if (fork.Withdrawn)
            {
                return (false, $"Fork {fork.Put.Id} was withdrawn.");
            }

            if (!fork.Open)
            {
                return (false, $"Fork {fork.Put.Id} is already answered.");
            }

            var words = (text ?? "").Trim();
            if (option is { Length: > 0 } && fork.Put.Options.All(o => o.Id != option))
            {
                return (false, $"Fork {fork.Put.Id} has no option {Desk.Brief(option)}.");
            }

            if (string.IsNullOrEmpty(option) && words.Length == 0)
            {
                return (false, fork.Put.Options.Count == 0 ? "A question is answered with words." : "A fork is answered with an option, with words, or with both.");
            }

            // The answer and the line that tells it are written together, so that neither is left without the other.
            var answer = new ForkAnswered { Id = fork.Put.Id, Option = string.IsNullOrEmpty(option) ? null : option, Words = words, By = ConversationState.Human };
            if (host.RecordIf(settings, s => IsOpen(s, fork.Put.Id), answer, (saidBy, Desk.ForkAnswerLine(fork.Put, answer)), owed: desk && fork.Put.Holds.Count > 0))
            {
                return (true, "");
            }
        }
    }
}
