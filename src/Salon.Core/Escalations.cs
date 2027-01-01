namespace Salon.Core;

/// <summary>Something of a plan that waits on someone above its tasks.</summary>
/// <param name="Key">What tells it from every other, and one time it came about from the next.</param>
/// <param name="About">What an agent names it by when it passes it up.</param>
public sealed record PlanEscalation(string Key, string About, string Text)
{
    /// <summary>The Specialist that commissioned what stopped; null where none did.</summary>
    public string? Specialist { get; init; }
}

/// <summary>An agent's passing of an escalation to the one above it, as the plan's log has it.</summary>
/// <param name="From">Who passed it: <see cref="Escalations.Owner"/> or <see cref="Escalations.Desk"/>.</param>
/// <param name="Line">What the agent said of it. Empty where it said nothing.</param>
/// <param name="How">Whether the agent passed it, ended its turn with nothing done, or had no turn that ended well.</param>
public sealed record EscalationPass(string Key, string About, string Text, string From, string Line, string How)
{
    /// <summary>What the agent named it: short. Empty where it gave none, as in every passing logged before titles.</summary>
    public string Title { get; init; } = "";

    /// <summary>The act the agent suggests, only a suggestion; null where it suggested none.</summary>
    public SuggestedAct? Suggestion { get; init; }

    /// <summary><see cref="Escalations.Specialist"/> where the plan's owner passed it to a Specialist; else empty.</summary>
    public string To { get; init; } = "";
}

/// <summary>What an agent gave with a passing besides its line, as the conversation keeps it.</summary>
public sealed record PassedNote(string Title, SuggestedAct? Suggestion);

/// <summary>How a matter told to the Desk stands.</summary>
public enum MatterState
{
    Waiting,
    BeingAnswered,
    Answered,
    NotAnswered,
}

/// <param name="Turn">The turn that answered; null unless <see cref="MatterState.Answered"/>.</param>
/// <param name="Reason">Why the latest try failed; null unless <see cref="MatterState.NotAnswered"/>.</param>
public sealed record MatterStanding(MatterState State, int? Turn = null, string? Reason = null);

/// <summary>A press of the person's that a Desk offered them: approving a gate's landing, or completing a step of theirs.</summary>
/// <param name="Letter">The gate, or the step or part.</param>
/// <param name="Commit">The landing's commit, for a gate; null for a step.</param>
/// <param name="Failure">The number of the event of the step's last failure when the offer was made; null where it had none, and for a gate.</param>
public sealed record PassedOffer(Address Plan, string Letter, string? Commit, long? Failure = null)
{
    private const string AtLanding = "landing";
    private const string AtFailure = "failure";
    private const string Untried = "none";

    /// <summary>What the Desk's conversation keeps the offer under: another for another landing, or a newer failure.</summary>
    public string Key => Commit is { } commit
        ? $"{Escalations.OfferKeys}{Plan}:{Letter}:{AtLanding}:{commit}"
        : $"{Escalations.OfferKeys}{Plan}:{Letter}:{AtFailure}:{Failure?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? Untried}";

    /// <summary>The offer a key is of; null for a key of anything else.</summary>
    public static PassedOffer? Read(string key)
    {
        if (!key.StartsWith(Escalations.OfferKeys, StringComparison.Ordinal)
            || key[Escalations.OfferKeys.Length..].Split(':') is not [var address, var letter, var kind, var at]
            || Addresses.Parse(address) is not { Kind: Addresses.Plan } plan)
        {
            return null;
        }

        return kind switch
        {
            AtLanding => new(plan, letter, at),
            AtFailure when at == Untried => new(plan, letter, null),
            AtFailure when long.TryParse(at, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var seq) => new(plan, letter, null, seq),
            _ => null,
        };
    }
}

/// <summary>Whether the matter of an offer still stands, and if not what became of it.</summary>
public enum OfferState
{
    Stands,
    Landed,
    AnotherLandingWaits,
    SentBack,
    StepDone,
    StepFailed,
    StepDropped,
    PlanDeclined,
    NoLongerWaiting,
}

/// <summary>
/// How an escalation goes up: its plan's owner where it has a plan, then the Specialist that commissioned the work
/// where one did, then the repository's Desk, then the user. No I/O.
/// </summary>
public static class Escalations
{
    /// <summary>The tool by which an agent passes an escalation to the one above it.</summary>
    public const string Tool = "pass_up";

    public const string Owner = "owner";
    public const string Specialist = "specialist";
    public const string Desk = "desk";
    public const string User = "user";

    public const string Said = "said";
    public const string Unanswered = "unanswered";
    public const string Failed = "failed";

    /// <summary>The longest line an agent may pass an escalation up with, in characters.</summary>
    public const int LineLimit = 600;

    /// <summary>The longest title an agent may give an escalation, in characters: as long as a finding's.</summary>
    public const int LongestTitle = AgentReports.LongestTitle;

    /// <summary>
    /// What an agent gave with <see cref="Tool"/> beyond its line: the title, which may be left out, and the act as JSON,
    /// under the rules of <see cref="AgentReports.Suggested"/>; or why they are not taken.
    /// </summary>
    /// <param name="budget">The plan's budget as it stands.</param>
    public static (PassedNote? Note, string? Refusal) Noted(string title, string act, long? budget)
    {
        title = OneLine(title);
        if (title.Length > LongestTitle)
        {
            return (null, $"The title is {title.Length} characters long, and the most is {LongestTitle}. Say the rest in the line.");
        }

        var (suggestion, refused) = AgentReports.Suggested(["", "", act], budget);
        return refused is not null ? (null, refused) : (new PassedNote(title, suggestion), null);
    }

    /// <summary>What an agent is told of the title and the act it may give with <see cref="Tool"/>, as the tool's text holds it.</summary>
    public static string Suggesting() => Texts.Fill("pass-up-suggest", new Dictionary<string, string>
    {
        ["acts"] = string.Join(", ", AgentReports.Suggestible.Select(act => $"`{act}`")),
        ["longestReason"] = $"{AgentReports.LongestReason}",
    }).TrimEnd('\n');

    /// <summary>What the key of a <see cref="PassedOffer"/> begins with. It wakes no one: the Desk itself made the offer.</summary>
    public const string OfferKeys = "offer:";

    /// <summary>Whether an offer's matter still stands, by its plan as it is now, and if not what became of it.</summary>
    public static OfferState Offered(PlanView plan, PassedOffer offer) =>
        offer.Commit is { } commit ? OfferedLanding(plan, offer.Letter, commit) : OfferedStep(plan, offer.Letter, offer.Failure);

    private static OfferState OfferedLanding(PlanView plan, string gate, string commit)
    {
        var waits = plan.Landing is { Waits: true, Approved: false } landing ? landing : null;

        if (waits is not null && waits.Gate == gate && waits.Commit == commit)
        {
            return OfferState.Stands;
        }

        return plan.LandingsSentBack.Contains(new PlanLanding(gate, commit)) ? OfferState.SentBack
            : plan.LandedGates.Contains(gate) ? OfferState.Landed
            : plan.Declined ? OfferState.PlanDeclined
            : waits is not null ? OfferState.AnotherLandingWaits
            : OfferState.NoLongerWaiting;
    }

    private static OfferState OfferedStep(PlanView plan, string letter, long? failure)
    {
        var (whole, step) = plan.Steps
            .SelectMany(top => top.Parts.Prepend(top).Select(one => (Whole: top, Step: one)))
            .FirstOrDefault(found => found.Step.Letter == letter);
        return step is null ? (plan.Declined ? OfferState.PlanDeclined : OfferState.NoLongerWaiting)
            : step.Dropped || whole.Dropped ? OfferState.StepDropped
            : step.State == PlanStepState.Done ? OfferState.StepDone
            : plan.Declined ? OfferState.PlanDeclined
            : step.Failures.Count > 0 && step.Failures[^1].Seq > (failure ?? 0) ? OfferState.StepFailed
            : step.MayMark ? OfferState.Stands
            : OfferState.NoLongerWaiting;
    }

    /// <summary>What the key of a failed step's escalation begins with.</summary>
    private const string FailureKeys = "failed:";

    /// <summary>The key of a failed step's escalation: another for each time the step is failed.</summary>
    public static string FailureKey(StepFailure failure) => $"{FailureKeys}{failure.Letter}:{failure.Seq}";

    public static bool FailureKeyed(string key) => key.StartsWith(FailureKeys, StringComparison.Ordinal);

    /// <summary>The letter of the step or part that a failure's key is of.</summary>
    public static string FailedLetter(string key) => key.Split(':')[1];

    /// <summary>The number of the event that recorded the failure a key is of.</summary>
    public static long FailedSeq(string key) => long.Parse(key.Split(':')[2], System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>What an agent names the failure of a step or part by.</summary>
    public static string FailureAbout(string letter) => $"failed-{letter}";

    /// <summary>What a failure's escalation says.</summary>
    /// <param name="step">The step's address.</param>
    /// <param name="words">The step as its line has it.</param>
    /// <param name="earlier">The failures of the step before the one that stands.</param>
    public static string FailureText(string step, string words, StepFailure standing, IReadOnlyList<StepFailure> earlier)
    {
        static string Quoted(string text) => $"\"{OneLine(text).Replace('"', '\'')}\"";
        return $"The user marked step {step} failed. Its line: {Quoted(words)}. The user's note: {Quoted(standing.Note)}."
            + (earlier.Count == 0 ? "" : $" Earlier notes of its failing: {string.Join(", ", earlier.Select(failure => Quoted(failure.Note)))}.");
    }

    /// <summary>What a Desk is told of a failed step.</summary>
    public static string FailureDeskText(Address plan, PlanEscalation failure) =>
        $"A step of plan {plan} failed. {failure.Text} "
        + $"Propose a task that mends the fault, and give `mends` `{plan}{FailedLetter(failure.Key)}`: it is a task of no plan, and its work goes into the repository's branch. "
        + "You cannot pass or fail the step. Say what you make of it, "
        + $"and call `{Tool}` with `about` `{DeskAbout(plan, failure.About)}` and a line for the user. It goes to the user when your turn ends, with your line or without. "
        + "While a mend of the failure is open, the user is not asked: it goes to them only where the proposal is declined or its task ends without merging.";

    /// <summary>What the key begins with that a Desk is told of a failed follow-up record under: <c>record:{address}:{failure}</c>.</summary>
    public const string RecordKeys = "record:";

    /// <param name="failure">The failure's place among the record's marks.</param>
    public static string RecordKey(Address record, int failure) => $"{RecordKeys}{record}:{failure}";

    /// <summary>What a Desk is told of a failed follow-up record, whose failure stands.</summary>
    public static string RecordDeskText(FollowUpRecord record)
    {
        static string Quoted(string text) => $"\"{OneLine(text).Replace('"', '\'')}\"";
        var failure = record.Standing!.Value;
        var earlier = record.Marks.Take(failure).Select(mark => Quoted(mark.Note)).ToList();
        return $"The user marked follow-up {record.Address} failed. Its title: {Quoted(record.Title)}. The user's note: {Quoted(record.Marks[failure].Note)}."
            + (earlier.Count == 0 ? "" : $" Earlier notes of its failing: {string.Join(", ", earlier)}.")
            + $" It follows {record.Follows}, and `{FollowUpRecord.PathOf(record.Address)}` says what was to be tried."
            + $" Propose a task that mends the fault, and give `mends` `{record.Address}`: its work goes into the repository's branch. "
            + "You cannot mark the follow-up. Say what you make of it, "
            + $"and call `{Tool}` with `about` `{record.Address}` and a line for the user. "
            + "The follow-up already waits on the user, who reads your line with it.";
    }

    /// <summary>Who has an escalation now. A failed step has no owner to settle it, and begins with the Desk.</summary>
    public static string With(IReadOnlyList<EscalationPass> passes, string key) =>
        passes.Any(pass => pass.Key == key && pass.From == Desk) ? User
        : FailureKeyed(key) || passes.Any(pass => pass.Key == key && pass.From == Specialist) ? Desk
        : passes.FirstOrDefault(pass => pass.Key == key && pass.From == Owner) is { } owners ? (owners.To == Specialist ? Specialist : Desk)
        : Owner;

    /// <summary>The key a Desk is told of a plan's escalation under.</summary>
    public static string DeskKey(Address plan, string key) => $"plan:{plan}:{key}";

    /// <summary>Whether what a Desk was told under a key is something it is given a turn for. What it is only told of is not.</summary>
    public static bool Wakes(string key) =>
        key.StartsWith("plan:", StringComparison.Ordinal) || key.StartsWith(RecordKeys, StringComparison.Ordinal)
        || key.StartsWith(SpecialistKeys, StringComparison.Ordinal)
        || key.StartsWith(HeldKeys, StringComparison.Ordinal) || key.StartsWith(ForkKeys, StringComparison.Ordinal);

    /// <summary>
    /// What the key begins with that a Desk or a Specialist is told under that work an open fork is about has landed or
    /// ended: <c>fork:{fork}:{address}</c>.
    /// </summary>
    public const string ForkKeys = "fork:";

    /// <summary>The same for advice, which gives no turn: <c>advice:{fork}:{address}</c>.</summary>
    public const string AdviceKeys = "advice:";

    /// <summary>
    /// What the key begins with that records a line of the Desk's that the server is to give a turn on: what the person
    /// said where a pause held that turn, what was pending where an abort cut one, and an answer to a fork that holds
    /// work, so that the work is not held for a turn nobody gives.
    /// </summary>
    public const string HeldKeys = "held:";

    /// <summary>What the key begins with that a Desk is told of a Specialist's task of no plan under.</summary>
    public const string SpecialistKeys = "specialist:";

    /// <summary>What a Specialist's own matter, raised with no task, is kept under in its conversation: <c>gap:1</c>, <c>gap:2</c>.</summary>
    public const string GapKeys = "gap:";

    /// <summary>The key of a Specialist's <paramref name="number"/>th own matter in its conversation.</summary>
    public static string GapKey(int number) => $"{GapKeys}{number}";

    /// <summary>The key a Desk is told of a Specialist's own matter under; it gives the Desk a turn.</summary>
    public static string GapDeskKey(string specialist, string key) => $"{SpecialistKeys}{specialist}:{key}";

    /// <summary>Whether a key a Desk was told under is of a Specialist's own matter, and not of its task.</summary>
    public static bool GapKeyed(string key) =>
        key.StartsWith(SpecialistKeys, StringComparison.Ordinal) && key.Split(':') is [_, _, "gap", _];

    /// <summary>How many tries at answering a gap may fail before it waits on the person.</summary>
    public const int GapTries = 2;

    /// <summary>
    /// Whether what a Desk was told under a key still waits on a turn of its own: a gap until a turn told of it ends
    /// well or <see cref="GapTries"/> tries have failed, anything else as <see cref="Core.Owner.Waits"/> has it.
    /// </summary>
    public static bool Waits(ConversationState desk, string key) => !GapKeyed(key)
        ? Core.Owner.Waits(desk, key)
        : desk.Told.TryGetValue(key, out var line) && line > desk.AnsweredUpTo && desk.FailedTries.Count(t => t.Reaches(line)) < GapTries;

    /// <summary>How the matter a Desk is told of under a key stands. One it is not told of yet waits for it.</summary>
    /// <param name="held">A process holds the conversation.</param>
    public static MatterStanding Standing(ConversationState desk, string key, bool held)
    {
        if (!desk.Told.TryGetValue(key, out var line))
        {
            return new(MatterState.Waiting);
        }

        // The first such turn, so that a later one that fails takes no answer back.
        if (desk.EndedWell.Find(turn => turn.UpTo >= line) is { } answered)
        {
            return new(MatterState.Answered, answered.Turn);
        }

        if (held && desk.OpenTurn is not null && desk.OpenUpTo >= line)
        {
            return new(MatterState.BeingAnswered);
        }

        return Waits(desk, key)
            ? new(MatterState.Waiting)
            : new(MatterState.NotAnswered, Reason: desk.FailedTries.FindLast(t => t.Reaches(line))?.Problem ?? desk.LastProblem);
    }

    /// <summary>What a Desk is told of a matter a Specialist raised itself, with no task behind it.</summary>
    public static string GapDeskText(string specialist, string line, string title) =>
        $"The Specialist {specialist} raised a matter of its own, with no task behind it{(title.Length == 0 ? "" : $", titled \"{title.Replace('"', '\'')}\"")}, saying: \"{line.Replace('"', '\'')}\" "
        + "It is work or a decision that its grant does not cover. No tool of yours settles it, and nothing is passed up with `pass_up`. "
        + "Where work or a wider definition of the Specialist would meet it, you may propose that. Say what you make of it for the user, who reads your reply here.";

    /// <summary>What a Desk names a Specialist's task of no plan by.</summary>
    public static string SpecialistAbout(string task) => $"{Specialist}/{task}";

    /// <summary>What a Specialist is told of work it commissioned that stopped and waits on it.</summary>
    /// <param name="about">What it names the matter by.</param>
    /// <param name="passed">The plan owner's passing; null for work of no plan.</param>
    public static string SpecialistText(string about, string text, EscalationPass? passed) =>
        $"Work you commissioned stopped and waits on you. {text} {(passed is null ? "" : Passing(passed) + " ")}"
        + $"Name it `{about}`. Settle it within your grant, or call `{Tool}` with that `about`: it then goes to the repository's Desk, and from there to the user. "
        + "If your turn ends with nothing done about it, it goes up without your line.";

    /// <summary>What a Desk is told of a Specialist's task of no plan that the Specialist did not settle.</summary>
    public static string SpecialistDeskText(string task, string text, EscalationPass passed) =>
        $"A Specialist's task stopped and its Specialist did not settle it. {text} {Passing(passed)} "
        + "You have no tool that acts on this task. Say what you make of it, "
        + $"and call `{Tool}` with `about` `{SpecialistAbout(task)}` and a line for the user. The task already waits on the user.";

    /// <summary>Marks a Desk's conversation as one that has begun to be told of its repository's plans.</summary>
    public const string NewsBegun = "news:begun";

    /// <summary>What an owner names its plan's budget being used up by.</summary>
    public const string Budget = "budget";

    /// <summary>The most a Desk may add to a plan's budget: that part of the budget, rounded down.</summary>
    public static long TopUp(long budget, double part) => (long)Math.Floor(budget * part);

    /// <summary>
    /// What a Desk is told of a plan in one line, each with the key it is told once under: a landing merged, a
    /// landing shown to the user, the plan declined. It is given no turn for these.
    /// </summary>
    public static IReadOnlyList<(string Key, string Text)> DeskNews(Address plan, PlanState state)
    {
        var news = new List<(string, string)>();
        foreach (var landed in state.Landed)
        {
            news.Add(($"news:{plan}:landed:{landed.Gate}", $"Plan {plan} landed at gate {landed.Gate}: the user approved it, and it is merged into the repository's branch."));
        }

        if (state.Landing is { } shown && shown != state.Approving)
        {
            news.Add(($"news:{plan}:gate:{shown.Gate}:{shown.Commit}", $"Plan {plan} waits at gate {shown.Gate} for the user to approve its landing."));
        }

        if (state.Declined is not null)
        {
            news.Add(($"news:{plan}:declined", $"Plan {plan} was declined by the user, and has ended."));
        }

        return news;
    }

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

    /// <summary>What an owner names a check failed on its plan's branch by, and a conflict of it.</summary>
    public const string Branch = "branch";

    public const string Conflict = "conflict";

    /// <summary>
    /// Whether an escalation stays with the plan's owner for something it asked for: for a task, what it asked
    /// that is still to be done or was done; for the plan's branch, a mend it asked for or one under way.
    /// </summary>
    public static bool Held(ConversationState owner, PlanState state, PlanEscalation escalation) =>
        escalation.About is Branch or Conflict
            ? owner.Asks.Any(ask => ask.Kind == Core.Owner.Mend) || state.Fixing is not null || state.Mending is { Merged: null }
            : owner.ActedOn.Contains(escalation.Key);

    /// <summary>How long a failing check stays with the owner after a mend is merged, for the checks to be run on it again.</summary>
    public static readonly TimeSpan Rechecked = TimeSpan.FromMinutes(60);

    /// <summary>
    /// Whether a check that fails on the plan's branch failed before the last mend was merged, and that merge is
    /// no older than <see cref="Rechecked"/>: the checks run again on the merge end it or fail under another key.
    /// </summary>
    public static bool Rechecking(PlanState state, PlanEscalation escalation, DateTimeOffset now) =>
        state.Mended is { } mended && now - mended.At < Rechecked
        && ((mended.Task is { } task && escalation.Key == $"branch:task:{task}")
            || (mended.TookIn is { } tookIn && escalation.Key == $"branch:took-in:{tookIn}")
            || (mended.Landing is { } landing && escalation.Key == $"branch:landing:{landing}"));

    /// <summary>What an owner is told after an escalation.</summary>
    public static string OwnerEnding(string about) =>
        $" If you cannot settle this, call `{Tool}` with `about` `{about}` and a line saying why: it then goes to the repository's Desk, and from there to the user. "
        + "If your turn ends with nothing done about it, it goes up without your line.";

    /// <summary>One passing, as a sentence.</summary>
    public static string Passing(EscalationPass pass)
    {
        var who = pass.From == Owner ? "The plan's owner" : pass.From == Specialist ? "The Specialist" : "The Desk";
        return pass.How switch
        {
            Said => $"{who} passed it up, saying: \"{pass.Line.Replace('"', '\'')}\"",
            Failed => $"{who} had no turn on it that ended well, so it went up by itself.",
            _ => $"{who} ended its turn with nothing done about it and nothing said of it, so it went up by itself.",
        };
    }

    /// <summary>What a Desk is told of an escalation that a plan's owner did not settle.</summary>
    /// <param name="mayAdd">The most the Desk may add to the plan's budget for this; null where it may add nothing.</param>
    /// <param name="before">The owner's passing, where <paramref name="passed"/> is the Specialist's.</param>
    /// <param name="change">The change to the plan that waits on the person, given whole so that the Desk need not ask for it.</param>
    public static string DeskText(Address plan, PlanEscalation escalation, EscalationPass passed, long? mayAdd = null, EscalationPass? before = null, PlanChange? change = null) =>
        (before is null
            ? $"Plan {plan} has something its owner did not settle. {escalation.Text} "
            : $"Plan {plan} has something that neither its owner nor its Specialist settled. {escalation.Text} {Passing(before)} ")
        + $"{Passing(passed)} "
        + (mayAdd is { } most
            ? $"You may add to this plan's budget once, by at most {most} weighted tokens and no more than the repository may still spend: call `{Core.Desk.AddPlanBudget}` with `plan` `{plan}` and `tokens`. Salon then has its stopped tasks go on. You have no other tool that acts on a plan or its tasks. If you do not add, say what you make of it, "
            : "You have no tool that acts on a plan or its tasks. Say what you make of it, above all a cause that lies outside the plan, ")
        + $"and call `{Tool}` with `about` `{DeskAbout(plan, escalation.About)}` and a line for the user. It goes to the user when your turn ends, with your line or without."
        + (change is null ? "" : $"\n\nHere is the change to the plan that waited when salon wrote this. `{Core.Desk.ReadPlanChanges}` gives what waits now.\n"
            + Core.Desk.Cut(Core.Desk.ChangeText(plan, change), Core.Desk.ChangesLimit, $"Call `{Core.Desk.ReadPlanChanges}` with `plan` `{plan}` to read more of it."));

    /// <summary>A line as it is kept: on one line, its ends trimmed.</summary>
    public static string OneLine(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
