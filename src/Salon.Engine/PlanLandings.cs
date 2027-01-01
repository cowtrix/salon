using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>What became of landing an approved stretch of a plan.</summary>
/// <param name="Commit">Where the repository's branch stands with the landing in it; null when it was not merged.</param>
/// <param name="Held">Why it was not merged though it could be tried again as things stand; null otherwise.</param>
/// <param name="Waits">It was not merged because the repository's branch has moved, or the landing's checks are not yet recorded: the server sees to both.</param>
public sealed record Landed(string? Commit, string? Held, bool Waits)
{
    /// <summary>Why each step of another plan picked at this landing was not ticked, and why the catalogue its follow-ups were addressed in was left uncommitted.</summary>
    public IReadOnlyList<string> NotTicked { get; init; } = [];

    /// <summary>Why the plan is finished by this landing and was not moved to <c>done/</c>; empty otherwise.</summary>
    public IReadOnlyList<string> NotFinished { get; init; } = [];

    /// <summary>Why libraries' branches were not set to what this landing left. The landing stands all the same.</summary>
    public IReadOnlyList<string> LibraryBranchesLeft { get; init; } = [];

    /// <summary>It waits for its turn in the queue of the repository's branch.</summary>
    public bool Queued { get; init; }
}

/// <summary>The person's decision at a plan's gate, and the merge it brings.</summary>
public sealed class PlanLandings(
    TimeProvider time, OutsideMet outside, PlanBranchesFactory branches, PlanSummaries summaries, LandedWork landedWork,
    BoardPosts posts, LookSweep looks, ForkHoldsFactory forks, MergeQueuesMaker mergeQueues, CatalogueFactory catalogues)
{
    /// <summary>The repository a folder is in. Throws <see cref="SalonSetupException"/> when it is in none.</summary>
    public static IRepository Open(string folder, ISourceControl sourceControl) =>
        SourceRepositories.OpenOrThrow(sourceControl, folder);

    /// <summary>The file in the plan's folder that holds the difference a landing shows, for <c>salon plan show</c> to name.</summary>
    public static string DiffOf(PlanLog log, string gate) => Path.Combine(log.Directory, $"landing-{gate}.diff");

    /// <summary>
    /// Records that the person approves the landing that waits, takes a place in the repository's branch's queue, and
    /// merges it where that is the head and the branch has not moved since. Throws <see cref="SalonSetupException"/> when no landing waits, a choice of the gate has
    /// no answer, or a fork holds the plan or a step the landing carries. A landing already approved is merged.
    /// </summary>
    /// <param name="dataFolder">Where the conversations that hold forks are; null where there are none.</param>
    /// <param name="shown">The commit of the landing the decision was made on; null where the decision names none.</param>
    /// <param name="server">
    /// The running server, which the place is to name where the approving process ends before the merge; null where
    /// this process is it, or none runs.
    /// </param>
    public Landed Approve(IRepository repository, Address plan, SpendingLimit spending, string? dataFolder, (int Id, DateTimeOffset? StartedAt)? server, string? shown = null)
    {
        var log = new PlanLog(repository.MainRootFolder, plan);
        log.Append(time, state =>
        {
            RequireShown(state.Landing?.Commit, shown);
            var landing = Waiting(repository, plan, state);
            if (state.Approving == landing)
            {
                return null;
            }

            if (Unanswered(state, plan, landing) is { } open)
            {
                throw Refused($"The landing of {plan} at gate {landing.Gate} is not approved. {open}");
            }

            if (dataFolder is not null && Forked(repository, plan, state, landing, dataFolder) is { } held)
            {
                throw Refused($"The landing of {plan} at gate {landing.Gate} is not approved. {held} It can still be sent back or rejected.");
            }

            return new LandingApproved { Gate = landing.Gate, Commit = landing.Commit, By = repository.UserName() };
        });

        var queues = dataFolder is null ? null : mergeQueues(dataFolder);
        var landed = Land(repository, log, spending, queues, dataFolder);
        if (queues is not null && landed is { Commit: null, Held: null } && log.State() is { Approving: { } approved, Into: { } into })
        {
            var head = queues.AtHeadAsLogged(repository, into, log, approved.Gate);
            try
            {
                if (server is { } named)
                {
                    queues.Name(repository, place => string.Equals(place.Holder, plan.ToString(), StringComparison.OrdinalIgnoreCase), named.Id, named.StartedAt);
                }
            }
            // The place names this process until the server's next look takes it.
            catch (MergeQueueUnavailableException)
            {
            }

            landed = landed with { Queued = !head };
        }

        return landed;
    }

    /// <summary>What says which forks hold the landing; null where none does.</summary>
    private string? Forked(IRepository repository, Address plan, PlanState state, PlanLanding landing, string dataFolder) =>
        forks.OfListed(dataFolder, repository.MainRootFolder) is not { } conversations ? null
        : Holding(repository, plan, state, landing, conversations.Look(stalls: true)) switch
        {
            null => "Whether a fork holds it cannot be read.",
            { Count: > 0 } holds => ForkHoldWords.HeldBy(holds),
            _ => null,
        };

    /// <summary>
    /// The forks that hold the plan, the gate or a step the landing carries: it carries the steps ticked at its commit
    /// and not yet on the branch it lands in. Null where the conversations cannot be read.
    /// </summary>
    internal static IReadOnlyList<ForkHold>? Holding(IRepository repository, Address plan, PlanState state, PlanLanding landing, ForkLook look)
    {
        IEnumerable<string> Ticked(string commit) => repository.ReadFileAt(commit, state.Document!) is { } text
            ? Plans.Read(plan, state.WithAdded(text)).Steps.Where(step => step.Ticked).Select(step => step.Letter)
            : [];
        var carried = Ticked(landing.Commit).Except(Ticked(repository.ResolveBranch(state.Into!))).Append(landing.Gate);
        var addresses = carried.Select(letter => new StepAddress(plan, letter).ToString()).Prepend(plan.ToString()).ToList();
        if (!addresses.Any(look.Holds))
        {
            return [];
        }

        var holds = addresses.SelectMany(look.On).DistinctBy(hold => (hold.Specialist, hold.Fork.Put.Id)).ToList();
        return holds.Count > 0 ? holds : null;
    }

    /// <summary>What says which choices of a landing's gate have no answer; null where each has one.</summary>
    private static string? Unanswered(PlanState state, Address plan, PlanLanding landing)
    {
        var unanswered = state.ChoicesOf(landing).Where(choice => state.AnswerTo(choice) is null).ToList();
        var open = unanswered.Select(choice => $"{plan}{choice.Step} ({choice.Title})").ToList();
        return open.Count == 0 ? null
            : $"{(open.Count == 1 ? "A choice has" : "Choices have")} no answer: {string.Join(", ", open)}. Answer each with `salon plan answer <choice address> <letter or words>`."
                + (unanswered.Any(choice => choice.Does.Count > 0) ? " A choice of ticks takes the letters of what is done, or `none`." : "");
    }

    /// <summary>
    /// Records the person's answer to a choice, in place of any given before: one of the gate that waits, or one
    /// written away from a gate that is asked. The first of <paramref name="said"/> is taken as an option where it
    /// is one's letter, and the rest as words. Only the plan's log is written. Throws
    /// <see cref="SalonSetupException"/> when the choice is not asked, its gate's landing is approved, a task began
    /// on a step that waits on an answered choice away from a gate, or the answer is empty, too long or a letter of
    /// no option. A choice of ticks takes several options' letters, or <c>none</c>, before any words, and not words
    /// alone. Words given as <paramref name="apart"/> follow <paramref name="said"/>, and are never read as picks
    /// of a choice of ticks.
    /// </summary>
    public ChoiceAnswered Answer(IRepository repository, Address plan, string choice, IReadOnlyList<string> said, string? apart = null)
    {
        var log = new PlanLog(repository.MainRootFolder, plan);
        log.Append(time, state =>
        {
            var (asked, gate) = AwayFromGate(repository, plan, state, choice) is { } away
                ? (away, (string?)null)
                : AtGate(repository, plan, state, choice);
            var ticks = asked.Does.Count > 0;
            var (picked, taken) = ticks ? PickedOf($"{plan}{choice}", asked, said) : (null, 0);
            IReadOnlyList<string> all = apart is null ? said : [.. said, apart];
            var option = !ticks && all.Count > 0 ? asked.Options.FirstOrDefault(o => o.Letter == all[0].Trim())?.Letter : null;
            var words = string.Join(' ', all.Skip(option is null ? taken : 1)).ReplaceLineEndings("\n").Trim();
            if (option is null && picked is null && words.Length == 0)
            {
                throw Refused("An answer is an option's letter, words, or both.");
            }

            if (option is null && picked is null && words.Length == 1 && char.IsAsciiLetter(words[0]))
            {
                throw Refused($"{plan}{choice} has no option {words}. Its options are {string.Join(", ", asked.Options.Select(o => o.Letter))}.");
            }

            if (words.Length > NoteLimit)
            {
                throw Refused($"The answer is {words.Length} characters, and may be at most {NoteLimit}.");
            }

            return new ChoiceAnswered { Gate = gate, Choice = asked, Option = option, Picked = picked, Words = words, By = repository.UserName() };
        });
        return log.State().Answers.Single(a => a.Choice.Step == choice);
    }

    /// <summary>
    /// What is picked of a choice of ticks, and how many of <paramref name="said"/> say it: letters, apart or with
    /// commas between, or <c>none</c>. What follows them is words.
    /// </summary>
    private static (IReadOnlyList<string> Picked, int Taken) PickedOf(string address, GateChoice asked, IReadOnlyList<string> said)
    {
        var letters = asked.Ticks.Select(t => t.Letter).ToList();
        var picked = new List<string>();
        var taken = 0;
        var none = false;
        bool Offered(string part) => part == "none" || letters.Contains(part);
        for (; taken < said.Count; taken++)
        {
            var parts = said[taken].Split([',', ' '], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0 || !parts.All(Offered))
            {
                break;
            }

            none |= parts.Contains("none");
            picked.AddRange(parts.Where(part => part != "none"));
        }

        var takes = $"Its options are {string.Join(", ", letters)}: give the letters of those that are done, or `none`.";
        // A list of letters with a wrong one in it is not words: kept as words, none of its letters would be ticked.
        var longest = letters.Select(letter => letter.Length).DefaultIfEmpty(1).Max();
        var next = said.Skip(taken).FirstOrDefault()?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];
        if (!next.Any(part => part.Any(char.IsWhiteSpace))
            && (next.Any(Offered) || next.All(part => part.Length <= longest && part.All(char.IsAsciiLetter)))
            && next.FirstOrDefault(part => !Offered(part)) is { } stray)
        {
            throw Refused($"{address} has no option {stray}. {takes}");
        }

        if (none && picked.Count > 0)
        {
            throw Refused($"`none` is given with no letter. {takes}");
        }

        return none || picked.Count > 0
            ? ([.. letters.Where(picked.Contains)], taken)
            : throw Refused($"{address} is a choice of ticks. {takes}");
    }

    /// <summary>The choices written away from a gate that a plan asks, as its branch stands.</summary>
    public IReadOnlyList<PlanStep> Asked(IRepository repository, PlanState state, PlanDocument onBranch)
    {
        if (state is not { Approved: true, Branch: { } branch, Into: { } into } || !onBranch.Steps.Any(step => step.Choice))
        {
            return [];
        }

        var tip = repository.ResolveBranch(branch);
        var from = repository.ResolveBranch(into);
        var unmet = false;
        return PlanSchedule.Asked(state, onBranch, after => outside.Holds(repository, tip, after, ref unmet)
            || outside.Holds(repository, from, after, ref unmet));
    }

    /// <summary>
    /// A plan's view with what each choice of ticks offers: as the landing's commit has it at a gate, and as
    /// <paramref name="tip"/> has it away from one. A choice quoted already is left as it was.
    /// </summary>
    public static PlanView WithTicks(IRepository repository, string tip, PlanView view)
    {
        IReadOnlyList<PlanChoiceView> Quoted(string commit, IReadOnlyList<PlanChoiceView> choices) =>
            [.. choices.Select(shown => shown with { Choice = OtherPlansTicks.Quoted(repository, commit, shown.Choice) })];

        return view with
        {
            Choices = Quoted(tip, view.Choices),
            Landing = view.Landing is { } landing ? landing with { Choices = Quoted(landing.Commit, landing.Choices) } : null,
        };
    }

    /// <summary>A choice written away from a gate as it is asked at a commit.</summary>
    public static GateChoice AsAsked(IRepository repository, string commit, PlanStep choice) =>
        OtherPlansTicks.Quoted(repository, commit, GateChoice.Of(choice));

    /// <summary>A choice written away from a gate, where it may be answered; null where the choice is not such a one.</summary>
    private GateChoice? AwayFromGate(IRepository repository, Address plan, PlanState state, string choice)
    {
        if (state is not { Approved: true, Declined: null, Rejected: null, Branch: { } branch, Document: { } document }
            || repository.ReadFileAt(repository.ResolveBranch(branch), document) is not { } text)
        {
            return null;
        }

        var onBranch = Plans.Read(plan, state.WithAdded(text));
        if (onBranch.Find(choice) is not { Choice: true } written || onBranch.GateOfChoice(written) is not null)
        {
            return null;
        }

        if (written.Ticked)
        {
            throw Refused($"{plan}{choice} is answered and has landed, and can no longer be changed.");
        }

        var asked = OtherPlansTicks.Quoted(repository, repository.ResolveBranch(branch), GateChoice.Of(written));
        // A choice changed since it was answered has no answer, so it is answered again whatever began.
        if (state.AnswerTo(asked) is not null && PlanSchedule.BegunAfter(state, onBranch, choice) is { } begun)
        {
            throw Refused($"Task {(begun.Address.Length > 0 ? begun.Address : begun.TaskId)} has begun on a step that waits on {plan}{choice}, so its answer can no longer be changed.");
        }

        return Asked(repository, state, onBranch).Any(step => step.Letter == choice)
            ? asked
            : throw Refused($"{plan}{choice} is not asked. A choice is asked once everything it waits on is done.");
    }

    private static (GateChoice Choice, string? Gate) AtGate(IRepository repository, Address plan, PlanState state, string choice)
    {
        var landing = Waiting(repository, plan, state);
        if (state.Approving?.Gate == landing.Gate)
        {
            throw Refused($"The landing of {plan} at gate {landing.Gate} is approved, and its answers can no longer be changed.");
        }

        return state.ChoicesOf(landing).FirstOrDefault(c => c.Step == choice) is { } asked
            // A gate shown before its ticks were quoted has them quoted now.
            ? (OtherPlansTicks.Quoted(repository, landing.Commit, asked), landing.Gate)
            : throw Refused($"Gate {landing.Gate} of {plan} does not ask a choice {plan}{choice}.");
    }

    /// <summary>The longest a note or a reason at a plan's gate may be, in characters.</summary>
    public const int NoteLimit = 2_000;

    /// <summary>
    /// Records that the person sends the landing that waits back with a note. The plan's branch is kept as it is,
    /// and no gate is shown until a mend is merged into it. Throws <see cref="SalonSetupException"/> when no
    /// landing waits or the note is empty or too long.
    /// </summary>
    /// <param name="shown">The commit of the landing the decision was made on; null where the decision names none.</param>
    public LandingRevision Revise(IRepository repository, Address plan, string note, DraftActs.Send? draft = null, string? shown = null)
    {
        note = note.ReplaceLineEndings("\n").Trim();
        if (note.Length == 0)
        {
            throw Refused("A landing is sent back with a note saying what is to change.");
        }

        if (note.Length > NoteLimit)
        {
            throw Refused($"The note is {note.Length} characters, and may be at most {NoteLimit}.");
        }

        var log = new PlanLog(repository.MainRootFolder, plan);
        log.Append(time, state =>
        {
            RequireShown(state.Landing?.Commit, shown);
            var landing = Waiting(repository, plan, state);
            if (draft is not null && DraftActs.LandingSubject(landing.Gate, landing.Commit) != draft.Subject)
            {
                throw Refused("The landing that waits is not the one the draft was written for, so it is not sent.");
            }

            return new LandingRevised { Gate = landing.Gate, Commit = landing.Commit, Note = note, By = repository.UserName(), Draft = draft?.Id, Edited = draft?.Edited ?? false };
        });
        return log.State().Revising!;
    }

    /// <summary>
    /// Reverts the landing that waits: the plan's branch is tagged where it stands and set back to the
    /// repository's branch, so the steps of the stretch are unticked on it, and the plan starts nothing while
    /// that stands. A revert cut off after the branch was set back is recorded when asked again. Throws
    /// <see cref="SalonSetupException"/> when no landing waits or the plan's branch is checked out.
    /// </summary>
    /// <param name="shown">The commit of the landing the decision was made on; null where the decision names none.</param>
    public LandingRejection Reject(IRepository repository, Address plan, string? reason, string? shown = null)
    {
        reason = (reason ?? "").ReplaceLineEndings("\n").Trim();
        if (reason.Length > NoteLimit)
        {
            throw Refused($"The reason is {reason.Length} characters, and may be at most {NoteLimit}.");
        }

        var log = new PlanLog(repository.MainRootFolder, plan);
        log.Append(time, state =>
        {
            // Before the branch is tagged or moved; a revert already recorded is answered for its own landing only.
            RequireShown(state.Rejected?.Commit ?? state.Landing?.Commit, shown);
            if (state.Rejected is not null)
            {
                return null;
            }

            var landing = Waiting(repository, plan, state, setBack: true);
            if (state.Tasks.FirstOrDefault(task => task is { Dropped: false, Merged: null }) is { } running)
            {
                throw Refused($"Task {(running.Address.Length > 0 ? running.Address : running.TaskId)} of {plan} is still under way. A landing is reverted once it has ended.");
            }

            var branch = state.Branch!;
            var at = repository.ResolveBranch(branch);
            var to = at == landing.Commit ? repository.ResolveBranch(state.Into!) : at;
            if (at == landing.Commit && repository.CheckedOutBranch() == branch)
            {
                throw Refused($"Branch {branch} is checked out, and salon moves a plan's branch only where no checkout holds it. Switch to {state.Into}.");
            }

            var tag = repository.Tag($"{BranchTagged.Rejected}{branch}", landing.Commit);
            if (at == landing.Commit)
            {
                repository.AdvanceBranch(branch, to, at);
            }

            return new LandingRejected { Gate = landing.Gate, Commit = landing.Commit, Tag = tag, To = to, Reason = reason, By = repository.UserName() };
        });
        return log.State().Rejected!;
    }

    /// <summary>
    /// Refuses a decision that names the commit of the landing it was made on, where the plan's landing is another or
    /// none. Run inside the append that records the decision, so no other record comes between.
    /// </summary>
    private static void RequireShown(string? stands, string? shown)
    {
        if (shown is not null && shown != stands)
        {
            throw Refused(SalonSetupException.WorkChanged);
        }
    }

    /// <summary>The landing that waits on the person now, or null with why none does.</summary>
    public static (PlanLanding? Landing, string? Why) WaitingNow(IRepository repository, Address plan, PlanState state)
    {
        try
        {
            return (Waiting(repository, plan, state), null);
        }
        catch (SalonSetupException e)
        {
            return (null, e.Message);
        }
    }

    /// <summary>
    /// The landing that waits on the person, the plan's branch standing where the gate showed it; throws when
    /// none does.
    /// </summary>
    /// <param name="setBack">
    /// The plan's branch no longer holding the landing, and standing at or behind the repository's branch, counts
    /// too: a rejection was cut off there.
    /// </param>
    private static PlanLanding Waiting(IRepository repository, Address plan, PlanState state, bool setBack = false)
    {
        if (state is not { Approved: true, Branch: { } branch, Into: { } into })
        {
            throw Refused($"Plan {plan} is not approved.");
        }

        if (state.Declined is not null)
        {
            throw Refused($"Plan {plan} was declined, and nothing of it lands.");
        }

        if (state.Rejected is { } rejected)
        {
            throw Refused($"The landing of {plan} at gate {rejected.Gate} was reverted.");
        }

        var at = repository.ResolveBranch(branch);
        var onto = repository.ResolveBranch(into);

        // A squash on the branch has landed though no ancestry of the plan's branch shows it.
        if (state.Squashing is { } squash && repository.IsAncestor(squash.Commit, onto))
        {
            throw Refused($"The landing of {plan} at gate {squash.Gate} was approved, and {into} holds it already.");
        }

        if (state.Landing is not { } landing
            || (at != landing.Commit && !(setBack && !repository.IsAncestor(landing.Commit, at) && repository.IsAncestor(at, onto))))
        {
            throw Refused($"No landing of {plan} waits. A gate is shown once every step it waits on is done and the landing's checks have passed.");
        }

        // A merge cut off before it was recorded is the server's to find, and is not undone here.
        if (state.Approving is not null && repository.IsAncestor(landing.Commit, onto))
        {
            throw Refused($"The landing of {plan} at gate {landing.Gate} was approved, and {into} holds it already.");
        }

        return landing;
    }

    /// <summary>
    /// Merges the landing the person approved into the repository's branch, where the plan's branch holds that
    /// branch and stands as the landing's checks passed it. The gate is ticked in a commit on top, the repository's
    /// branch is moved to it and then the plan's, so a merge cut off is found by the plan's branch being behind.
    /// An approval is withdrawn where the plan's branch is no longer the commit it was for. The plan's last gate
    /// lands with the plan's summary in a commit of its own. It also writes a record for each follow-up, in a commit
    /// each on top of the tick, and ticks those steps.
    /// <para>
    /// Where landings are squashed, the repository's branch instead takes one commit of those files, and the plan's
    /// branch a join of the two. The log records all three before a branch moves (<see cref="LandingSquashed"/>),
    /// and a landing cut off after the repository's branch moved is finished here.
    /// </para>
    /// </summary>
    /// <param name="spending">What counts what the plan has used, for its summary.</param>
    /// <param name="queues">Only the head of the repository's branch's queue is merged; null where there are no queues.</param>
    /// <param name="dataFolder">Where a slow landing is recorded; null where there is none.</param>
    public Landed Land(IRepository repository, PlanLog log, SpendingLimit spending, IMergeQueues? queues, string? dataFolder)
    {
        using var timing = SlowTiming.Landing(dataFolder, time, repository.MainRootFolder, log.Plan);
        var landed = new Landed(null, null, true);
        (string Gate, string Reason, string From, string Tick)? refused = null;
        LandingSquashed? squashed = null;
        var recorded = log.Append(time, state =>
        {
            if (PlanSquashes.CutOff(repository, state))
            {
                return Finished(repository, log, state, ref landed);
            }

            if (state is not { Approved: true, Declined: null, Branch: { } branch, Into: { } into, Document: { } document, Approving: { Gate: var gate } approving })
            {
                return null;
            }

            var at = repository.ResolveBranch(branch);
            var from = repository.ResolveBranch(into);
            if (repository.ReadFileAt(at, document) is not { } text)
            {
                landed = new Landed(null, $"The plan's document, {document}, is not on {branch}.", false);
                return null;
            }

            // What the owner added at gates is written by this landing's commit.
            text = state.WithAdded(text);

            // Ticked and in the repository's branch: the merge was made and cut off before it was recorded.
            var ticked = Plans.Read(log.Plan, text).Find(gate) is { Ticked: true };
            if (ticked && repository.IsAncestor(at, from))
            {
                landed = new Landed(from, null, false);
                return new LandingMerged { Gate = gate, Commit = at, From = from };
            }

            // A gate ticked by anything but its landing leaves nothing to approve.
            if (ticked)
            {
                landed = new Landed(null, $"Gate {gate} is ticked on {branch}, and not by its landing.", false);
                return new LandingWithdrawn { Gate = gate, Reason = $"Gate {gate} is ticked on {branch} at {at}, which {into} does not hold.", Why = AsksAgainWhy.Ticked };
            }

            if (approving.Commit != at)
            {
                landed = new Landed(null, $"Branch {branch} was moved after the landing was approved. The gate is shown again once the checks have passed on it.", false);
                return new LandingWithdrawn { Gate = gate, Reason = $"{branch} is at {at}, and what was approved is {approving.Commit}.", Why = AsksAgainWhy.MovedByHand };
            }

            if (state.Landing != approving || !branches.For(repository, resources: null, dataFolder: null).HoldsAllOf(at, from))
            {
                return null;
            }

            // Before a place is taken: a landing that cannot be merged here holds no queue up.
            if (repository.CheckedOutBranch() is var checkedOut && checkedOut == branch)
            {
                landed = new Landed(null, $"Branch {branch} is checked out, and salon moves a plan's branch only where no checkout holds it. Switch to {into}.", false);
                return null;
            }

            if (!queues.AtHead(repository, into, log.Plan, PlanPlace.GateAsLogged(state, gate)))
            {
                return null;
            }

            // What was approved on one commit may be asked otherwise on the one that taking in left.
            if (Unanswered(state, log.Plan, approving) is { } open)
            {
                landed = new Landed(null, open, false);
                return new LandingWithdrawn { Gate = gate, Reason = open, Shown = true, Why = AsksAgainWhy.Unanswered };
            }

            var carried = Carried(repository, state, at, from);

            // A Specialist's grant may have narrowed since its task was merged into the plan's branch.
            if (Unauthorised(repository, state, spending, carried) is { } barred)
            {
                landed = new Landed(null, barred, false);
                return new LandingWithdrawn { Gate = gate, Reason = barred, Shown = true, Why = AsksAgainWhy.Unauthorised };
            }

            var squash = ConfigLoader.Load(repository.MainRootFolder).SquashesLandings;
            if (squash && checkedOut == into && repository.Head() != from)
            {
                return null;
            }

            // Commits recorded for this very landing are tried again, so that a refused move records nothing new.
            if (squash && state.Squashing is { } made && made.Gate == gate && made.Approved == at && made.From == from
                && state.Answers.All(answer => answer.Seq < made.Seq))
            {
                squashed = made;
                return null;
            }

            // With the gate's own go the choices answered away from a gate, which are only in the log until now.
            var onBranch = Plans.Read(log.Plan, text);
            var unmet = false;
            var away = onBranch.Steps
                .Where(step => step is { Choice: true, Ticked: false, Dropped: false } && onBranch.GateOfChoice(step) is null
                    && PlanSchedule.Done(state, onBranch, step, after => outside.Holds(repository, at, after, ref unmet)))
                .Select(GateChoice.Of);
            var answers = state.ChoicesOf(approving).Concat(away).Select(state.AnswerTo).OfType<ChoiceAnswered>().ToList();
            var marked = PlanQuestions.Answered(Plans.Tick(log.Plan, text, [gate, .. answers.Select(a => a.Choice.Step)]), log.Plan, answers);

            // Only the last gate hands follow-ups over. One with no Tell: is of a plan approved before they had one,
            // and stays the person's.
            var last = onBranch.LastGate?.Letter == gate;
            var standing = HumanSteps.Ticked(Plans.Read(log.Plan, marked), state);
            var followUps = last ? standing.Steps.Where(step => !step.Ticked && step.Tell is not null && standing.IsFollowUp(step)).ToList() : [];
            List<FollowUpRecord> records = [];
            string? catalogueLeft = null;
            if (followUps.Count > 0)
            {
                bool Met(After wait) => outside.Holds(repository, at, wait, ref unmet);
                var catalogue = catalogues.For(repository.MainRootFolder, log.Plan.Prefix);
                foreach (var step in followUps)
                {
                    // Claimed by the step, so a landing tried again or cut off writes the same record.
                    Address address;
                    try
                    {
                        address = FollowUpRecords.Mint(catalogue, repository, $"{log.Plan}{step.Letter}/{Addresses.FollowUp}");
                    }
                    catch (CatalogueException e)
                    {
                        // Nothing of the landing is written, and the approval stands for a later try.
                        landed = new Landed(null, e.Message, false);
                        return null;
                    }

                    catalogueLeft ??= catalogue.LeftUncommitted;
                    var (steps, waits) = PlanSchedule.StillBefore(state, standing, step, Met);
                    string[] undone = [.. steps.Select(before => $"{log.Plan}{before.Letter} ({before.Title})"), .. waits.Select(wait => wait.ToString())];
                    records.Add(new FollowUpRecord
                    {
                        Address = address,
                        Title = step.Title,
                        Follows = log.Plan,
                        Commits = [at],
                        Try = undone.Length == 0 ? step.Text : $"{step.Text}\n\nStill to be done first: {string.Join(", ", undone)}.",
                        Judge = step.Tell!,
                        Days = step.Due ?? 0,
                    });
                }

                marked = Plans.Tick(log.Plan, marked, [.. followUps.Select(step => step.Letter)]);
                // The mint commits the catalogue on the branch that is checked out, which may be this one.
                from = repository.ResolveBranch(into);
            }

            var tick = Written(repository, log.Plan, at, document, marked, CommitLines.Message(CommitKind.Tick, $"gate {gate}") with { Plan = log.Plan });
            timing.Ticked();
            (tick, var notTicked) = OtherPlansTicks.Tick(repository, log.Plan, tick, [.. answers.SelectMany(a => a.PickedTicks)]);
            if (catalogueLeft is not null)
            {
                notTicked = [.. notTicked, catalogueLeft];
            }

            foreach (var record in records)
            {
                tick = Written(repository, log.Plan, tick, FollowUpRecord.PathOf(record.Address), record.Write(), CommitLines.Message(CommitKind.Tick, $"{record.Address} left") with { Plan = log.Plan });
            }

            if (last)
            {
                var summary = summaries.Text(repository, log, state, marked, spending,
                    new LandingMerged { Gate = gate, Commit = "", From = from, Seq = state.LastSeq + 1, At = time.GetUtcNow() });
                tick = Written(repository, log.Plan, tick, PlanSummary.PathOf(log.Plan), summary, PlanSummaries.Message(log.Plan, marked));
            }

            if (squash)
            {
                squashed = Squashed(repository, log.Plan, carried, gate, marked, at, from, tick);
                return squashed is null ? null : squashed with { NotTicked = notTicked.Count > 0 ? notTicked : null };
            }

            if (checkedOut != into)
            {
                // Where the repository's branch is ahead by the catalogue alone, that is kept by a merge.
                if (!repository.IsAncestor(from, tick))
                {
                    if (repository.MergeCommits(tick, from, CommitLines.Message(CommitKind.Land, $"gate {gate}") with { Plan = log.Plan }) is not { } kept)
                    {
                        return null;
                    }

                    tick = kept;
                }

                repository.AdvanceBranch(into, tick, from);
            }
            else if (repository.Head() != from)
            {
                return null;
            }
            else if (repository.Merge(tick, CommitLines.Message(CommitKind.Land, $"gate {gate}") with { Plan = log.Plan }) is { } said)
            {
                landed = NotMerged(into, said);
                refused = (gate, Cut(said), from, tick);
                return null;
            }

            // A checkout set never to move a branch up makes a commit of the merge, and both branches stand there.
            var stands = repository.ResolveBranch(into);
            repository.AdvanceBranch(branch, stands, at);
            landed = new Landed(stands, null, false) { NotTicked = notTicked };
            return new LandingMerged { Gate = gate, Commit = stands, From = from, NotTicked = notTicked.Count > 0 ? notTicked : null };
        });

        if (squashed is { } squashing)
        {
            // A second append: the record is in the log before a branch moves.
            recorded = log.Append(time, state =>
            {
                if (state is not { Approved: true, Declined: null, Branch: { } branch, Into: { } into, Approving: { } approving, Squashing: { } made }
                    || made.Commit != squashing.Commit || approving.Gate != made.Gate || approving.Commit != made.Approved
                    || repository.ResolveBranch(branch) != made.Approved || repository.ResolveBranch(into) != made.From)
                {
                    return null;
                }

                if (repository.CheckedOutBranch() != into)
                {
                    repository.AdvanceBranch(into, made.Commit, made.From);
                }
                else if (repository.FastForward(made.Commit) is { } said)
                {
                    landed = NotMerged(into, said);
                    refused = (made.Gate, Cut(said), made.From, made.Commit);
                    return null;
                }

                return Finished(repository, log, state, ref landed);
            });
        }

        if (refused is { } refusal)
        {
            Refuse(repository, log, refusal);
        }

        // A landing merged, withdrawn, refused or held needs the branch no longer.
        if ((recorded is LandingMerged or LandingWithdrawn || landed.Held is not null) && log.State().Into is { } branchFreed)
        {
            queues.GiveUp(repository, branchFreed, log.Plan);
        }

        if (recorded is LandingMerged merged)
        {
            var left = LibraryBranches.OfLanding(repository, log, time, log.State().Into!);
            posts.Landed(repository, log.Plan, merged);
            landed = landed with { NotFinished = PlanFinishing.OfItself(repository, log.Plan, landedWork), LibraryBranchesLeft = left };
            looks.Sweep(repository.MainRootFolder);
        }

        return landed;
    }

    private static string Cut(string said) => (said.Length > 400 ? $"{said[..400]}…" : said).ReplaceLineEndings(" ").Trim();

    private static Landed NotMerged(string into, string said) => new(null, $"It was not merged into {into}: {Cut(said)}", false);

    /// <summary>Finishes a squashed landing that is on the repository's branch, and says what became of it.</summary>
    private static LandingMerged? Finished(IRepository repository, PlanLog log, PlanState state, ref Landed landed)
    {
        var merged = PlanSquashes.Finish(repository, log.Plan, state, out var blocked);
        landed = merged is null
            ? new Landed(null, blocked, false)
            : new Landed(merged.Commit, null, false) { NotTicked = merged.NotTicked ?? [] };
        return merged;
    }

    /// <summary>
    /// The commits of a squashed landing of the stretch at <paramref name="tick"/>: one on top of
    /// <paramref name="from"/> alone, and the join of the two for the plan's branch. No branch moves. Null where the
    /// repository's branch, ahead by the catalogue, cannot be merged with the stretch.
    /// </summary>
    private static LandingSquashed? Squashed(
        IRepository repository, Address plan, IReadOnlyList<PlanTask> carried, string gate, string document, string at, string from, string tick)
    {
        var message = CommitLines.Message(CommitKind.Land, $"gate {gate}") with { Plan = plan };
        var files = repository.IsAncestor(from, tick) ? tick : repository.MergeCommits(tick, from, message);
        if (files is null)
        {
            return null;
        }

        var title = Plans.Read(plan, document).Find(gate) is { } step ? StepTitles.Of(step.Text) : "";
        var names = carried.Select(task => task.Address.Length > 0 ? task.Address : task.TaskId).ToList();
        // As many as the body of a commit has words for.
        const int Named = CommitMessage.BodyWordLimit - 5;
        var body = names.Count == 0 ? null
            : names.Count <= Named ? string.Join('\n', names)
            : $"{string.Join('\n', names.Take(Named))}\nand {names.Count - Named} more";
        var commit = repository.CommitAs(files, [from], CommitLines.Message(CommitKind.Land, $"{title}\ngate {gate}") with { Plan = plan, Body = body });
        var join = repository.CommitAs(commit, [tick, commit], CommitLines.Message(CommitKind.Land, $"join gate {gate}") with { Plan = plan });
        return new LandingSquashed { Gate = gate, Approved = at, Stretch = tick, Commit = commit, Join = join, From = from };
    }

    /// <summary>
    /// Records that the checkout refused the merge, with the files of its uncommitted changes that the landing also
    /// changes: what git would overwrite. Done once the log's lock is let go, as the checkout is read. Not recorded
    /// again while the same files stand.
    /// </summary>
    private void Refuse(IRepository repository, PlanLog log, (string Gate, string Reason, string From, string Tick) refusal)
    {
        var changing = repository.PathsChanged(refusal.From, refusal.Tick);
        string[] paths = [.. repository.UncommittedPaths().Where(path => changing.Contains(path)).Order(StringComparer.Ordinal)];
        log.Append(time, state =>
            state.Approving?.Gate != refusal.Gate
            || (state.Refusal is { } known && known.Gate == refusal.Gate && known.Paths.SequenceEqual(paths) && (paths.Length > 0 || known.Reason == refusal.Reason))
                ? null
                : new LandingRefused { Gate = refusal.Gate, Reason = refusal.Reason, Paths = paths });
    }

    /// <summary>
    /// The tasks whose work a landing carries: merged into the plan's branch at <paramref name="at"/> and not yet in
    /// <paramref name="from"/>. Asked of git in the same few questions however many tasks and squashes there are.
    /// Throws <see cref="SourceControlException"/> where it is not known of one: taken for not landed, a narrowed
    /// grant could withdraw the person's approval, and taken for landed, work a grant no longer allows could land.
    /// </summary>
    private List<PlanTask> Carried(IRepository repository, PlanState state, string at, string from)
    {
        var behind = repository.Behind([at]);
        var merged = state.Tasks.Where(task => task.Merged is { } commit && behind.Contains(commit)).ToList();
        var landed = landedWork.Judge(repository, [.. merged.Select(task => task.Merged!)], from);
        return landed.Values.Any(isIn => isIn is null)
            ? throw new SourceControlException("What of the plan's work has landed could not be read, so nothing was landed.")
            : [.. merged.Where(task => landed[task.Merged!] is false)];
    }

    /// <summary>
    /// Why the work a landing would carry may not land: that of a delegated task among <paramref name="carried"/> is
    /// beyond its Specialist's authority now. Null when all of it may.
    /// </summary>
    private string? Unauthorised(IRepository repository, PlanState state, SpendingLimit spending, IReadOnlyList<PlanTask> carried)
    {
        var problems = new List<string>();
        foreach (var task in carried)
        {
            var folder = Path.Combine(Driver.TasksDirectory(repository.MainRootFolder), task.TaskId);
            var done = TaskState.Fold(new EventStore(Path.Combine(folder, "events.jsonl")).ReadFrom(0).Events);
            if (done.Specialist is not { } specialist)
            {
                continue;
            }

            var workflow = SalonJson.ParseWorkflow(File.ReadAllText(Path.Combine(folder, "workflow.json")));
            var protectedPaths = SpecialistDrafting.Guarding(
                Policy.ProtectedPaths(ConfigLoader.Load(repository.MainRootFolder)), SpecialistDrafting.Is(workflow));
            if (DelegatedWork.Refusal(spending, repository, specialist, task.TaskId, done, workflow, protectedPaths, state.Document) is { } refused)
            {
                problems.Add($"Task {(task.Address.Length > 0 ? task.Address : task.TaskId)}: {refused}");
            }
        }

        return problems.Count == 0 ? null : string.Join(" ", problems);
    }

    /// <summary>
    /// Writes what a landing shows, the difference of the plan's branch from the repository's as the plan's branch
    /// last held it, into the plan's folder. False when it could not be written.
    /// </summary>
    public static bool WriteDiff(IRepository repository, PlanLog log)
    {
        try
        {
            if (log.State() is not { Landing: { } landing, Holds: { } holds })
            {
                return false;
            }

            repository.WriteDiff(holds, landing.Commit, DiffOf(log, landing.Gate));
            return true;
        }
        catch (Exception e) when (e is SourceControlException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// The difference a landing shows, read from the repository: its size, counted on the whole text, and the text as
    /// <see cref="TaskArchive.Change"/> cuts one. Null where the log has no such landing, shown or approved, or the
    /// difference cannot be read.
    /// </summary>
    internal static LandingDiff? ReadDiff(IRepository repository, PlanLog log, PlanLanding landing)
    {
        try
        {
            var state = log.State();
            if ((state.Landing != landing && state.Approving != landing) || state.Holds is not { } holds
                || repository.ReadDiff(holds, landing.Commit) is not { } whole)
            {
                return null;
            }

            return new LandingDiff(ChangeSize.Of(whole), TaskArchive.Cut(whole));
        }
        // Json gives NotSupportedException for a line that names no kind of event.
        catch (Exception e) when (e is SourceControlException or IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>A commit on top of <paramref name="commit"/> that holds one file as given. No branch moves.</summary>
    internal static string Written(IRepository repository, Address plan, string commit, string document, string text, CommitMessage message)
    {
        var folder = Path.Combine(Driver.WorktreeRootOf(repository.MainRootFolder, $"{plan}-landing"), $"tick-{Guid.NewGuid():N}"[..13]);
        var worktree = repository.AddWorkingCopy(folder, commit);
        try
        {
            var file = Path.Combine(worktree.Folder, document);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, text);
            return repository.CommitFile(worktree, document, message);
        }
        finally
        {
            repository.RemoveWorkingCopy(worktree.Folder);
        }
    }

    private static SalonSetupException Refused(string why) => new(SetupError.NothingToActOn, why);
}
