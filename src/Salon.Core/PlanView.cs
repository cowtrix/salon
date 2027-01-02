using System.Globalization;

namespace Salon.Core;

/// <summary>Where a step of a plan stands.</summary>
public enum PlanStepState
{
    /// <summary>Ticked in the plan's document, or a gate whose landing was merged.</summary>
    Done,

    /// <summary>A task of the plan has it and is not merged, or it is a gate whose landing is approved and not yet merged.</summary>
    Running,

    /// <summary>Salon would start it now.</summary>
    Ready,

    /// <summary>Not done and not startable: it waits on something, or is the person's, or is held.</summary>
    Waiting,

    /// <summary>A gate whose landing is shown and not approved.</summary>
    AtGate,

    Dropped,

    /// <summary>Salon would start it were no gate reached.</summary>
    Held,

    /// <summary>A human step or part with a failure that stands and is not mended, or a split step with such a part. For the view only: see <see cref="HumanSteps.MendOf"/>.</summary>
    Failed,
}

/// <summary>Whether a build holds the work a human step is to try.</summary>
/// <param name="Build">The name the build goes by.</param>
public sealed record BuildHolding(string Build, bool Holds)
{
    /// <summary>The line the page and <c>salon plan show</c> say.</summary>
    public string Said => Holds
        ? $"Build {Build} holds this work."
        : $"Build {Build} lacks this work: install first.";
}

/// <summary>A step of a plan as the page shows it.</summary>
public sealed record PlanStepView
{
    public required string Letter { get; init; }
    public string Text { get; init; } = "";

    /// <summary>The title written first in <see cref="Text"/>, or its first words: see <see cref="StepTitles"/>.</summary>
    public string Title => StepTitles.Of(Text);

    public bool Human { get; init; }

    /// <summary>A human step or part whose turn has come, and that is not <see cref="Failed"/>: it waits on the person.</summary>
    public bool YourTurn { get; init; }

    /// <summary>A human step or part whose turn has come: it may be marked done or failed, a failed one too.</summary>
    public bool MayMark { get; init; }

    /// <summary>
    /// For one that is <see cref="YourTurn"/>: whether the running build holds the work it is to try; null where that
    /// is not known or has no meaning. <see cref="PlanView.Of"/> asks no repository, so leaves it null.
    /// </summary>
    public BuildHolding? Build { get; init; }

    /// <summary>The failure of the step or part that stands; null where none does.</summary>
    public StepFailure? Standing { get; init; }

    /// <summary>The mend of <see cref="Standing"/>; null where it has none.</summary>
    public StepMended? Mend { get; init; }

    /// <summary>The step or part has a failure that stands with no mend, and is drawn as failed.</summary>
    public bool Failed => Standing is not null && Mend is null;

    /// <summary>Every failure recorded of the step or part, the standing one among them, oldest first.</summary>
    public IReadOnlyList<StepFailure> Failures { get; init; } = [];
    public bool Spends { get; init; }
    public bool Gate { get; init; }
    public bool Planning { get; init; }
    public bool Dropped { get; init; }
    public bool Small { get; init; }
    public bool Large { get; init; }

    /// <summary>The tasks of the plan that cover the step or one of its parts, not dropped, in the order started.</summary>
    public IReadOnlyList<string> TaskIds { get; init; } = [];

    /// <summary>
    /// For a part, as <see cref="WorldView"/> gives it: a task that covers it waits on the person.
    /// <see cref="PlanView.Of"/> reads no task, so leaves it false.
    /// </summary>
    public bool WaitsInside { get; init; }

    /// <summary>For a part, as <see cref="WorldView"/> gives it: what is under way on it has stalled.</summary>
    public bool Stalled { get; init; }

    /// <summary>
    /// For a part, as <see cref="WorldView"/> gives it: Paused or Pausing where every task of it that has not ended is
    /// paused.
    /// </summary>
    public NodeState? Pause { get; init; }

    /// <summary>
    /// For a part under way, as <see cref="WorldView"/> gives it: Quiet or AwaitingHuman where nothing of it happens.
    /// </summary>
    public NodeState? QuietAs { get; init; }

    /// <summary>For a quiet part, as <see cref="WorldView"/> gives it: what it waits on, where known.</summary>
    public WaitCause? Cause { get; init; }

    /// <summary>
    /// For a step, as <see cref="WorldView"/> gives it: the most that any one of its tasks is past its estimate, in
    /// weighted tokens; null where none is.
    /// </summary>
    public long? OverEstimate { get; init; }

    /// <summary>The letters of the steps and parts of its own plan it is written after.</summary>
    public IReadOnlyList<string> After { get; init; } = [];

    /// <summary>The steps and parts of other plans it is written after.</summary>
    public IReadOnlyList<StepAddress> AfterElsewhere { get; init; } = [];

    /// <summary>The tasks and whole plans it is written after.</summary>
    public IReadOnlyList<Address> AfterWhole { get; init; } = [];

    /// <summary>Those of <see cref="After"/> that are choices, which are no steps.</summary>
    public IReadOnlyList<string> AfterChoices { get; init; } = [];

    /// <summary>
    /// The letters of the steps and parts it waits on through <see cref="AfterChoices"/>: what a choice waits on, and
    /// the gate a choice is written at. Not written on it, so the order of the list reads it and no row says it.
    /// </summary>
    public IReadOnlyList<string> AfterThroughChoices { get; init; } = [];

    /// <summary>The letter of the gate whose landing brings it: see <see cref="PlanDocument.GateCarrying"/>. Null where none does.</summary>
    public string? LandsAt { get; init; }

    /// <summary>
    /// For one that no gate lands: the last gate that it or a part of it waits on, through other steps too; null where
    /// it waits on none.
    /// </summary>
    public string? Follows { get; init; }

    public PlanStepState State { get; init; }

    /// <summary>For a step or part that starts next: <see cref="PlanActivity.Next"/>, or what holds it. See <see cref="PlanActivity"/>.</summary>
    public string? Next { get; init; }

    /// <summary>The letter of the reached gate that holds the step or part, or one of its parts; null where none does.</summary>
    public string? HeldBy { get; init; }

    /// <summary>The forks that hold an unticked step or part.</summary>
    public IReadOnlyList<ForkWait> Forks { get; init; } = [];

    /// <summary>The task that ticked it, where its tick names one.</summary>
    public Address? By { get; init; }

    /// <summary>The parts it is split into, in document order; a part has none.</summary>
    public IReadOnlyList<PlanStepView> Parts { get; init; } = [];

    /// <summary>Whether two say the same, their lists compared item by item.</summary>
    public bool Same(PlanStepView other) =>
        this with { Failures = [], TaskIds = [], After = [], AfterElsewhere = [], AfterWhole = [], AfterChoices = [], AfterThroughChoices = [], Parts = [], Forks = [] }
            == other with { Failures = [], TaskIds = [], After = [], AfterElsewhere = [], AfterWhole = [], AfterChoices = [], AfterThroughChoices = [], Parts = [], Forks = [] }
        && Forks.SequenceEqual(other.Forks)
        && Failures.SequenceEqual(other.Failures)
        && TaskIds.SequenceEqual(other.TaskIds)
        && After.SequenceEqual(other.After)
        && AfterElsewhere.SequenceEqual(other.AfterElsewhere)
        && AfterWhole.SequenceEqual(other.AfterWhole)
        && AfterChoices.SequenceEqual(other.AfterChoices)
        && AfterThroughChoices.SequenceEqual(other.AfterThroughChoices)
        && Parts.Count == other.Parts.Count
        && Parts.Zip(other.Parts).All(p => p.First.Same(p.Second));
}

/// <summary>A fork that holds a step or a proposal, as a page says it.</summary>
/// <param name="Agent">The node of the Desk or Specialist that put it, whose conversation holds it.</param>
/// <param name="Still">Empty while the fork is open; once answered, what is still to happen.</param>
public sealed record ForkWait(string Fork, string Agent, string Still);

/// <summary>A choice a plan asks of the person: one of the gate that waits, or one asked away from any gate.</summary>
/// <param name="Answer">The answer that still fits the choice; null where it has none.</param>
/// <param name="MayAnswer">An answer may be given, or changed, as <c>salon plan answer</c> allows.</param>
public sealed record PlanChoiceView(GateChoice Choice, ChoiceAnswered? Answer, bool MayAnswer)
{
    /// <summary>For a choice away from a gate: the letters of the unticked steps and parts that wait on it.</summary>
    public IReadOnlyList<string> Holds { get; init; } = [];

    /// <summary>For an ended choice that a gate asked: the gate's letter. Null for any other.</summary>
    public string? Gate { get; init; }

    /// <summary>When <see cref="Gate"/> last recorded asking the choice; null where <see cref="Gate"/> is.</summary>
    public DateTimeOffset? QuotedAt { get; init; }

    /// <summary>Whether two show the same.</summary>
    public bool Same(PlanChoiceView other) =>
        MayAnswer == other.MayAnswer && Gate == other.Gate && QuotedAt == other.QuotedAt && Choice.Fits(other.Choice) && Choice.Why == other.Choice.Why
        && Choice.Options.SequenceEqual(other.Choice.Options) && Choice.Ticks.SequenceEqual(other.Choice.Ticks) && Holds.SequenceEqual(other.Holds)
        && Answer?.Option == other.Answer?.Option && Answer?.Words == other.Answer?.Words && Answer?.By == other.Answer?.By
        && PickedOf(Answer) == PickedOf(other.Answer);

    private static string? PickedOf(ChoiceAnswered? answer) => answer?.Picked is { } picked ? string.Join(',', picked) : null;

    public static bool Same(IReadOnlyList<PlanChoiceView> one, IReadOnlyList<PlanChoiceView> other) =>
        one.Count == other.Count && one.Zip(other).All(p => p.First.Same(p.Second));
}

/// <summary>A task whose work a landing brings, and the step it built.</summary>
/// <param name="Step">The step's address.</param>
/// <param name="Task">The task's address, or its id where it has none.</param>
public sealed record LandingTask(string Step, string Task, string TaskId);

/// <summary>The difference a landing brings.</summary>
/// <param name="Size">Counted on the whole of it.</param>
/// <param name="Text">Cut where it is long, and saying how much was cut.</param>
public sealed record LandingDiff(ChangeSize Size, string Text);

/// <summary>A landing of a plan that the person has been asked about, or has approved and that is not merged.</summary>
/// <param name="Text">The line of the gate's step.</param>
/// <param name="Commit">The commit of the plan's branch it is of.</param>
/// <param name="Waits">The gate is shown and the plan's branch stands at that commit, so the landing may be acted on.</param>
/// <param name="Approved">The person approved it, and it is not merged.</param>
public sealed record PlanLandingView(string Gate, string Text, string Commit, bool Waits, bool Approved)
{
    /// <summary><see cref="PlanState.LandingSince"/>.</summary>
    public long Since { get; init; }

    /// <summary>What the landing's checks carried to the commit or skipped there; null where neither.</summary>
    public CarriedRun? Carried { get; init; }

    /// <summary><see cref="PlanState.LeftOutAt"/> of the commit.</summary>
    public IReadOnlyList<string> LeftOut { get; init; } = [];

    /// <summary>Why the checkout refused the merge of the landing approved, and so what the person is to clear; null where it did not.</summary>
    public LandingRefusal? Refused { get; init; }

    /// <summary>What the gate quotes, in the order it names them; none where it names nothing.</summary>
    public IReadOnlyList<GateQuote> Quotes { get; init; } = [];

    /// <summary>The record <see cref="Quotes"/> are from; null where there is none.</summary>
    public QuoteRecord? Record { get; init; }

    /// <summary>Which checkout the plan was read from, as <see cref="QuoteReference.Checkout"/>. <see cref="PlanView.Of"/> leaves it to whoever read it.</summary>
    public string? Checkout { get; init; }

    /// <summary>The identity of the plan's log the landing was read from, left to whoever read it as <see cref="Checkout"/> is.</summary>
    public string? Log { get; init; }

    /// <summary>The landing the person has approved and salon has not yet merged, which may be of the same gate at an earlier commit.</summary>
    public PlanLanding? Approving { get; init; }

    /// <summary>Names the quotation at a place in <see cref="Quotes"/>; null where it cannot be named.</summary>
    public QuoteReference? ReferenceTo(string repository, Address plan, int position) =>
        Record is { } record && Checkout is { } checkout && position >= 0 && position < Quotes.Count
            ? new QuoteReference(repository, checkout, plan, Gate, record.Commit, record.Seq, position, Log)
            : null;

    /// <summary>The choices the gate asks, in the order written.</summary>
    public IReadOnlyList<PlanChoiceView> Choices { get; init; } = [];

    /// <summary>When what the gate shows, <see cref="Choices"/> among it, was recorded; null where there is no record. An answer leaves it.</summary>
    public DateTimeOffset? QuotedAt { get; init; }

    /// <summary>What the plan's owner found, in the owner's own words.</summary>
    public IReadOnlyList<string> Findings { get; init; } = [];

    /// <summary>The forks that hold the landing while it waits for the person, so that it cannot be approved.</summary>
    public IReadOnlyList<ForkWait> Forks { get; init; } = [];

    /// <summary>How many steps and parts lose their ticks, or the person's drops of them, if the landing is reverted.</summary>
    public int Unticks { get; init; }

    /// <summary>Whether two say the same, what was carried and skipped compared check by check, and what is quoted, found and asked one by one.</summary>
    public bool Same(PlanLandingView other) =>
        this with { Carried = null, LeftOut = [], Refused = null, Quotes = [], Choices = [], Findings = [], Forks = [] } == other with { Carried = null, LeftOut = [], Refused = null, Quotes = [], Choices = [], Findings = [], Forks = [] }
        && Forks.SequenceEqual(other.Forks)
        && LeftOut.SequenceEqual(other.LeftOut)
        && Refused?.Gate == other.Refused?.Gate && Refused?.Reason == other.Refused?.Reason
        && (Refused?.Paths ?? []).SequenceEqual(other.Refused?.Paths ?? [])
        && Findings.SequenceEqual(other.Findings)
        && Quotes.SequenceEqual(other.Quotes)
        && PlanChoiceView.Same(Choices, other.Choices)
        && (Carried is null
            ? other.Carried is null
            : other.Carried is { } theirs && Carried.NoneRan == theirs.NoneRan && Carried.Checks.SequenceEqual(theirs.Checks) && Carried.Skipped.SequenceEqual(theirs.Skipped));
}

/// <summary>A change to a plan that waits on the person.</summary>
/// <param name="Why">The owner's line for the person.</param>
/// <param name="Difference">How the plan would differ from what was approved, each difference a line.</param>
public sealed record PlanChangeView(int Number, string Why, IReadOnlyList<string> Difference)
{
    /// <summary>The tokens that approving it adds to the plan's budget.</summary>
    public long Budget { get; init; }

    /// <summary>When it was proposed.</summary>
    public DateTimeOffset Put { get; init; }

    /// <summary><see cref="ChangeProposed.Ask"/>.</summary>
    public long Ask { get; init; }

    /// <summary>Why it can no longer be approved as the plan now stands, each reason a line; empty where it can.</summary>
    public IReadOnlyList<string> Refusals { get; init; } = [];
}

/// <summary>A check that failed on a plan's branch or for its landing, and still stands.</summary>
public sealed record PlanFailedCheckView(BranchFailure Of, string Check, string Commit, bool Twice = false);

/// <summary>A check of the plan's branch that failed, then passed unchanged.</summary>
/// <param name="Tests">The tests run again alone, joined; empty where the whole check was.</param>
public sealed record PlanPassedCheckView(string Check, string Commit, string Tests);

/// <summary>Something of a plan that stands and waits on someone above its tasks, as the page shows it.</summary>
/// <param name="Key">The engine's key of it.</param>
/// <param name="About">What an agent names it by: <c>budget</c>, <c>branch</c>, <c>conflict</c>, a task's reference or a step's address.</param>
/// <param name="With">Who has it now: <see cref="Escalations.Owner"/>, <see cref="Escalations.Desk"/> or <see cref="Escalations.User"/>.</param>
public sealed record PlanEscalationView(string Key, string About, string Text, string With)
{
    /// <summary>Each passing of it, first to last, as <c>salon plan show</c> says it.</summary>
    public IReadOnlyList<string> Passes { get; init; } = [];

    /// <summary>What the last agent to name it called it; empty where none did, and it is then named by what it is about.</summary>
    public string Title { get; init; } = "";

    /// <summary>The act the last agent to suggest one named; only a suggestion.</summary>
    public SuggestedAct? Suggestion { get; init; }

    /// <summary>The id of the task it is about; null where it is about none.</summary>
    public string? TaskId { get; init; }

    /// <summary>The letter of the step it is about; null where it is about none.</summary>
    public string? Step { get; init; }

    /// <summary>The plan is neither finished nor declined.</summary>
    public bool Open { get; init; }

    /// <summary>It has come to the user, of a plan that goes on.</summary>
    public bool WaitsOnYou => Open && With == Escalations.User;

    /// <summary>Whether two say the same, their passings compared one by one.</summary>
    public bool Same(PlanEscalationView other) =>
        this with { Passes = [] } == other with { Passes = [] } && Passes.SequenceEqual(other.Passes);
}

/// <summary>A plan as the page shows it, made by a pure function of its document and its state.</summary>
public sealed record PlanView
{
    public required Address Address { get; init; }

    /// <summary>What the plan is called where it is listed: its display title, or its heading where it has none.</summary>
    public string Title { get; init; } = "";

    /// <summary>The emoji its document gives for it; null where it gives none.</summary>
    public string? Icon { get; init; }

    /// <summary>The heading of its document, which says the whole of what the plan is for.</summary>
    public string Heading { get; init; } = "";

    /// <summary>The plan is approved, not declined, and its last gate has not landed.</summary>
    public bool Runs { get; init; }

    /// <summary>Its last gate has landed, whatever still waits on the person.</summary>
    public bool Landed { get; init; }

    /// <summary>Its last gate has landed, and no human step is left neither ticked nor dropped.</summary>
    public bool Finished { get; init; }

    /// <summary>For a landed plan that is not declined: the letters of the human steps and parts not yet marked done.</summary>
    public IReadOnlyList<string> LeftToYou { get; init; } = [];

    /// <summary>Those of <see cref="LeftToYou"/> that are <see cref="PlanStepView.Failed"/>, which the page names apart.</summary>
    public IReadOnlyList<string> LeftFailed => [.. LeftToYou.Where(letter => Steps.SelectMany(step => step.Parts.Prepend(step)).Any(step => step.Letter == letter && step.Failed))];

    /// <summary>The choices written away from a gate that are asked, answered or not, in the order written.</summary>
    public IReadOnlyList<PlanChoiceView> Choices { get; init; } = [];

    /// <summary>
    /// The choices that have ended: dropped, or of a plan that landed or was declined, whether written at a gate or
    /// away from one; and, of a plan that was rejected, those written away from a gate. None may be answered.
    /// </summary>
    public IReadOnlyList<PlanChoiceView> EndedChoices { get; init; } = [];

    /// <summary>The letters of the choices written away from a gate that are asked and wait on the person's answer.</summary>
    public IReadOnlyList<string> AskedOfYou => [.. Choices.Where(choice => choice.Answer is null).Select(choice => choice.Choice.Step)];

    public bool Declined { get; init; }

    /// <summary>
    /// For a plan whose last gate has landed: when it landed, also where it was declined afterwards. For one declined
    /// before that: when it was declined. Null for any other, and where it is not known.
    /// </summary>
    public DateTimeOffset? EndedAt { get; init; }

    /// <summary>A plan with an address that has never been approved, read from the checkout.</summary>
    public bool Unapproved { get; init; }

    /// <summary>Whether an owner stands for the plan, which may be taking a turn.</summary>
    public bool Owned => !(Landed || Declined || Unapproved);

    /// <summary>
    /// For a plan not approved: what a recommendation of it would hold for, by <see cref="Recommendable.Plan"/>.
    /// <see cref="Of"/> leaves it to whoever has the checkout's text.
    /// </summary>
    public string? ApprovalHolds { get; init; }

    /// <summary>Whom the document's <c>Specialist:</c> line names; null where it has none. Left to whoever has the text.</summary>
    public string? Specialist { get; init; }

    /// <summary>For a plan not approved: what approving it would be refused for as it stands; empty where nothing would.</summary>
    public IReadOnlyList<string> Refusals { get; init; } = [];

    /// <summary>For a plan not approved: the tokens its document asks for; null where it names none.</summary>
    public long? Budget { get; init; }

    /// <summary>For a plan not approved: the budget worked out from its steps, or why there is none.</summary>
    public PlanBudget? WorkedOut { get; init; }

    /// <summary>The paths its tasks may write, or for a plan not approved those its document asks for; empty where there are none.</summary>
    public IReadOnlyList<string> Territory { get; init; } = [];

    public IReadOnlyList<PlanStepView> Steps { get; init; } = [];

    /// <summary>
    /// For a plan that runs: what it has used and its budget. Counted from logs, so <see cref="Of"/> leaves it to
    /// whoever reads them; null where not known.
    /// </summary>
    public PlanSpent? Spent { get; init; }

    /// <summary>The landing that waits, or is approved and not merged; null when there is neither.</summary>
    public PlanLandingView? Landing { get; init; }

    /// <summary><see cref="PlanState.AsksAgain"/>, whether or not <see cref="Landing"/> is there; null for a plan that has ended.</summary>
    public WithdrawnApproval? AsksAgain { get; init; }

    /// <summary>The checks under way, and why a landing went round again; null where there is neither, and for a plan that has ended.</summary>
    public PlanChecksView? Checks { get; init; }

    /// <summary>The plan's latest run of checks of any kind, each check as it stands; null where none has run, and for a declined plan.</summary>
    public PlanChecksRun? ChecksRun { get; init; }

    /// <summary>What the plan does while no task shows it. <see cref="Of"/> leaves it to <see cref="PlanActivity"/>.</summary>
    public PlanDoing? Doing { get; init; }

    /// <summary>What the plan would be said to be doing at the head of a merge queue; null where its state does not tell. Set with <see cref="Doing"/>.</summary>
    public string? HeadDoing { get; init; }

    /// <summary>The change that waits on the person; null when none does, and for a plan that has ended.</summary>
    public PlanChangeView? Change { get; init; }

    /// <summary>The changes that wait no more, in the order ended; none for a plan that has ended.</summary>
    public IReadOnlyList<PastChange> PastChanges { get; init; } = [];

    /// <summary>The failed checks that may be run again; none for a plan that has ended.</summary>
    public IReadOnlyList<PlanFailedCheckView> FailedChecks { get; init; } = [];

    /// <summary>The last checks of the plan's branch that failed, then passed unchanged, the newest last.</summary>
    public IReadOnlyList<PlanPassedCheckView> PassedUnchanged { get; init; } = [];

    /// <summary>How many tasks of the plan have neither merged nor been dropped: declining the plan ends them.</summary>
    public int TasksUnderWay { get; init; }

    /// <summary>The gates whose landing was merged. A gate's step may be done with its landing still to come.</summary>
    public IReadOnlyList<string> LandedGates { get; init; } = [];

    /// <summary>Every landing the person sent back or reverted, from the plan's log, whatever became of the plan since.</summary>
    public IReadOnlyList<PlanLanding> LandingsSentBack { get; init; } = [];

    /// <summary>Each escalation of the plan that stands, with whoever has it now.</summary>
    public IReadOnlyList<PlanEscalationView> Escalations { get; init; } = [];

    /// <summary>Whether <see cref="Escalations"/> was read in full: false before a reading, where one failed or where a task's log could not be read.</summary>
    public bool EscalationsRead { get; init; }

    /// <summary>
    /// The escalations that stand, as the engine gives them, each with who has it and what was said in passing it,
    /// from the plan's state.
    /// </summary>
    public static IReadOnlyList<PlanEscalationView> EscalationsOf(PlanDocument document, PlanState state, IReadOnlyList<PlanEscalation> standing)
    {
        var goesOn = state.Approved && state.Declined is null;
        var landed = HumanSteps.HasLanded(document, state);
        return
        [
            .. standing.Select(escalation => new PlanEscalationView(
                escalation.Key, escalation.About, escalation.Text, Core.Escalations.With(state.Passes, escalation.Key))
            {
                Passes = [.. state.Passes.Where(pass => pass.Key == escalation.Key).Select(Core.Escalations.Passing)],
                Title = state.Passes.LastOrDefault(pass => pass.Key == escalation.Key && pass.Title.Length > 0)?.Title ?? "",
                Suggestion = state.Passes.LastOrDefault(pass => pass.Key == escalation.Key && pass.Suggestion is not null)?.Suggestion,
                TaskId = state.Tasks.FirstOrDefault(task => escalation.Key.StartsWith($"task:{task.TaskId}:", StringComparison.Ordinal))?.TaskId,
                Step = escalation.Key.StartsWith("stranded:", StringComparison.Ordinal) ? escalation.Key.Split(':')[1]
                    : Core.Escalations.FailureKeyed(escalation.Key) ? Core.Escalations.FailedLetter(escalation.Key)
                    : null,
                // A failed step is still to be done once the plan has landed, so it alone stays open then.
                Open = goesOn && (!landed || Core.Escalations.FailureKeyed(escalation.Key)),
            }),
        ];
    }

    /// <summary>
    /// The plan as <c>salon plan show</c> reads it. <paramref name="met"/> says of anything else a step comes after
    /// whether it is held; where not given, none is. <paramref name="tip"/> is the commit the plan's branch is at;
    /// where not given, no landing is known to wait. <paramref name="escalations"/> are those that stand.
    /// </summary>
    public static PlanView Of(PlanDocument document, PlanState state, string title, Func<After, bool>? met = null, string? tip = null, IReadOnlyList<PlanEscalation>? escalations = null, PlanDocument? onInto = null)
    {
        met ??= _ => false;
        document = HumanSteps.Ticked(document, state, onInto);
        var declined = state.Declined is not null;
        var landed = HumanSteps.HasLanded(document, state);
        var left = landed && !declined ? HumanSteps.Unticked(document, state) : [];
        var finished = landed && left.Count == 0;
        var ready = state.Approved
            ? PlanSchedule.Ready(state, document, met).Select(s => s.Letter).ToHashSet()
            : [];
        var stranded = state.Stranded.Select(s => s.Letter).ToHashSet();
        var reached = PlanSchedule.Held(state, document, met);
        var held = reached?.Steps.Select(s => s.Letter).Where(letter => !stranded.Contains(letter)).ToHashSet() ?? [];

        var standing = HumanSteps.Standing(document, state).ToDictionary(failure => failure.Letter);

        PlanStepView View(PlanStep step, IReadOnlyList<PlanStepView> parts)
        {
            var stands = standing.GetValueOrDefault(step.Letter);
            var mend = stands is null ? null : HumanSteps.MendOf(state, stands);
            var failed = stands is not null && mend is null;
            var turn = HumanSteps.Refusal(document, state, step.Letter, met) is null;
            return new()
            {
                Letter = step.Letter,
                Text = step.Text,
                Human = step.Human,
                YourTurn = turn && !failed,
                MayMark = turn,
                Standing = stands,
                Mend = mend,
                Failures = [.. state.Failures.Where(failure => failure.Letter == step.Letter)],
                Spends = step.Spends,
                Gate = step.Gate,
                Planning = step.Planning,
                Dropped = step.Dropped,
                Small = step.Small,
                Large = step.Large,
                TaskIds = [.. state.Tasks
                    .Where(t => !t.Dropped && (t.Steps.Contains(step.Letter) || t.Steps.Any(s => parts.Any(p => p.Letter == s))))
                    .Select(t => t.TaskId)],
                After = [.. step.After.Where(a => a.Thing == document.Address && a.Letter is not null).Select(a => a.Letter!)],
                AfterElsewhere = [.. step.After.Where(a => a.Thing != document.Address && a.Letter is not null).Select(a => a.Step!.Value)],
                AfterWhole = [.. step.After.Where(a => a.Letter is null).Select(a => a.Thing)],
                AfterChoices = [.. step.After.Where(a => a.Thing == document.Address && a.Letter is not null && document.Find(a.Letter) is { Choice: true }).Select(a => a.Letter!)],
                AfterThroughChoices = WaitedThroughChoices(document, step),
                LandsAt = document.GateCarrying(step.Letter)?.Letter,
                Follows = GateFollowed(document, step),
                State = parts.Count > 0 ? StateOfSplit(step, state, parts, failed, HumanSteps.GivenUp(document, step)) : StateOf(step, state, ready, held, stranded, failed),
                HeldBy = held.Contains(step.Letter) || parts.Any(p => p.HeldBy is not null) ? reached!.Value.Gate.Letter : null,
                By = step.By,
                Parts = parts,
            };
        }

        var steps = document.Steps
            .Where(step => step.Of is null && !step.Choice)
            .Select(step => View(step, [.. document.PartsOf(step.Letter).Select(part => View(part, []))]))
            .ToList();

        return new PlanView
        {
            Address = document.Address,
            Title = WithoutAddress(document.DisplayTitle ?? title, document.Address),
            Heading = WithoutAddress(title, document.Address),
            Icon = document.Icon,
            Runs = state.Approved && !declined && !landed,
            Landed = landed,
            Finished = finished,
            LeftToYou = [.. left.Select(step => step.Letter)],
            Choices = landed ? [] : [.. PlanSchedule.Asked(state, document, met).Select(choice => Asked(document, state, choice))],
            EndedChoices = [.. document.Steps
                .Where(step => step is { Choice: true, Of: null }
                    && state.Steps.FirstOrDefault(approved => approved.Letter == step.Letter) is { } approved
                    && (step.Dropped || approved.Dropped || landed || declined || (state.Rejected is not null && document.GateOfChoice(step) is null)))
                .Select(step => Ended(document, state, step))],
            Declined = declined,
            EndedAt = landed ? state.LandedAt : declined ? state.DeclinedAt : null,
            Territory = state.Territory,
            Steps = steps,
            Landing = declined || landed || LandingOf(document, state, tip) is not { } waits ? null : waits with { Unticks = Unticks(document, state, onInto) },
            AsksAgain = declined || landed ? null : state.AsksAgain,
            Checks = declined || landed ? null : PlanChecksView.Of(state),
            ChecksRun = declined ? null : state.LatestRun,
            Change = !declined && !landed && state.Change is { } change ? new PlanChangeView(change.Number, change.Why, change.Difference) { Budget = change.Budget, Put = change.Put, Ask = change.Ask } : null,
            PastChanges = declined || landed ? [] : state.PastChanges,
            FailedChecks = declined || landed
                ? []
                : [.. Enum.GetValues<BranchFailure>()
                    .Where(of => state.FailureOf(of) is not null)
                    .Select(of => new PlanFailedCheckView(of, state.FailureOf(of)!.Check, state.FailureOf(of)!.Commit, state.FailureOf(of)!.Rerun is not null))],
            PassedUnchanged = [.. state.PassedUnchanged.TakeLast(3).Select(passed => new PlanPassedCheckView(passed.Rerun.Check, passed.Commit, string.Join(", ", passed.Rerun.Tests)))],
            TasksUnderWay = state.Tasks.Count(task => !task.Dropped && task.Merged is null),
            LandedGates = [.. state.Landed.Select(landing => landing.Gate)],
            LandingsSentBack = state.LandingsSentBack,
            Escalations = EscalationsOf(document, state, escalations ?? []),
        };
    }

    /// <summary>What <see cref="PlanStepView.AfterThroughChoices"/> is of a step.</summary>
    private static IReadOnlyList<string> WaitedThroughChoices(PlanDocument document, PlanStep step)
    {
        var found = new List<string>();
        var seen = new HashSet<string>();

        // The gate a choice is written at does not wait on it.
        var next = new Queue<string>(step.After
            .Where(a => a.Thing == document.Address && a.Letter is not null && document.Find(a.Letter) is { Choice: true } choice && choice.At != step.Letter)
            .Select(a => a.Letter!));
        while (next.TryDequeue(out var letter))
        {
            if (!seen.Add(letter) || document.Find(letter) is not { } on)
            {
                continue;
            }

            if (!on.Choice)
            {
                found.Add(letter);
            }
            else if (document.GateOfChoice(on) is { } gate)
            {
                // What the gate waits on is waited on through the gate.
                found.Add(gate.Letter);
            }
            else
            {
                foreach (var waited in document.WaitsOn(on))
                {
                    next.Enqueue(waited);
                }
            }
        }

        return [.. found.Distinct()];
    }

    /// <summary>What <see cref="PlanStepView.Follows"/> is of a step.</summary>
    public static string? GateFollowed(PlanDocument document, PlanStep step)
    {
        if (document.GateCarrying(step.Letter) is not null)
        {
            return null;
        }

        var before = document.PartsOf(step.Letter).Prepend(step).SelectMany(document.ComesAfter).ToHashSet();
        var gates = document.Steps.Where(s => s is { Gate: true, Choice: false, Dropped: false } && before.Contains(s.Letter)).ToList();
        // The last of them is one that no other of them comes after.
        return gates.LastOrDefault(gate => !gates.Any(other => other.Letter != gate.Letter && document.ComesAfter(other).Contains(gate.Letter)))?.Letter;
    }

    /// <summary>
    /// How many steps and parts a revert takes back, where the plan's branch is set back to the repository's: those
    /// ticked here and not there, and those the person dropped here and not there. A drop an approved change made
    /// stays, since the log holds it. A split step is counted by its parts. None where the other document is not read.
    /// </summary>
    private static int Unticks(PlanDocument document, PlanState state, PlanDocument? onInto) => onInto is null
        ? 0
        : document.Steps.Count(step => !step.Choice && document.PartsOf(step.Letter).Count == 0
            && ((step.Ticked && onInto.Find(step.Letter) is not { Ticked: true })
                || (step.Dropped && onInto.Find(step.Letter) is not { Dropped: true }
                    && !state.Steps.Any(approved => approved.Letter == step.Letter && approved.Dropped))));

    /// <summary>
    /// A plan with an address that was never approved, as its document stands in the checkout, with what approving it would be
    /// refused for. <paramref name="plans"/> is every plan of the repository, an approved one that has not ended as its
    /// branch has it. A budget is not asked of the document, since one may be given at the approval or worked out.
    /// <paramref name="uncommitted"/>: the document differs from what is committed, which is what is approved.
    /// </summary>
    public static PlanView OfUnapproved(PlanDocument document, IReadOnlyList<PlanDocument> plans, string title, IReadOnlyList<string> protectedPaths, bool uncommitted, PlanBudget? workedOut = null, int tasksUnderWay = 0, IReadOnlySet<Address>? drafted = null)
    {
        var refusals = PlanRuns.Refusals(document.Address, plans, document.Budget ?? 1, document.Territory ?? [], protectedPaths, drafted).ToList();
        if (uncommitted)
        {
            refusals.Add("Its document has changes that are not committed.");
        }

        return Of(document, PlanState.Initial, title) with
        {
            Unapproved = true,
            TasksUnderWay = tasksUnderWay,
            Refusals = refusals,
            Budget = document.Budget,
            WorkedOut = workedOut,
            Territory = document.Territory ?? [],
        };
    }

    /// <summary>An asked choice away from a gate: its answer may be changed until a task has begun on a step that waits on it.</summary>
    private static PlanChoiceView Asked(PlanDocument document, PlanState state, PlanStep choice)
    {
        var asked = GateChoice.Of(choice);
        var answer = state.AnswerTo(asked);
        var held = document.Steps
            .Where(step => step is { Choice: false, Dropped: false, Ticked: false } && document.ChoicesBefore(step).Contains(choice))
            .ToList();
        return new PlanChoiceView(asked, answer, answer is null || PlanSchedule.BegunAfter(state, document, choice.Letter) is null)
        {
            // A part is left out where its whole step is held.
            Holds = [.. held.Where(step => held.All(whole => whole.Letter != step.Of)).Select(step => step.Letter)],
        };
    }

    /// <summary>A choice that has ended, with its gate and the gate's time where a record of that gate asks it.</summary>
    private static PlanChoiceView Ended(PlanDocument document, PlanState state, PlanStep choice)
    {
        var asked = GateChoice.Of(choice);
        var record = document.GateOfChoice(choice) is { } gate
            ? state.Quoted.LastOrDefault(q => q.Gate == gate.Letter && q.Choices.Any(c => c.Step == choice.Letter))
            : null;
        return new PlanChoiceView(asked, state.AnswerTo(asked), false) { Gate = record?.Gate, QuotedAt = record?.At };
    }

    private static PlanLandingView? LandingOf(PlanDocument document, PlanState state, string? tip)
    {
        if (state.DisplayedAt(tip) is not { } landing)
        {
            return null;
        }

        var waits = state.Landing is { } shown && shown.Commit == tip;
        var record = state.ShownAt(landing);
        var open = waits && state.Approving?.Gate != landing.Gate;
        return new PlanLandingView(landing.Gate, document.Find(landing.Gate)?.Text ?? "", landing.Commit, waits, !waits || state.Approving == landing)
        {
            Since = state.LandingSince,
            Approving = state.Approving,
            Carried = state.CarriedAt(BranchFailure.ForLanding, landing.Commit),
            LeftOut = state.LeftOutAt(landing.Commit),
            Refused = state.Approving == landing && state.Refusal is { } refusal && refusal.Gate == landing.Gate ? refusal : null,
            Quotes = record?.Quotes ?? [],
            Record = record is null ? null : new QuoteRecord(record.Seq, record.Commit),
            QuotedAt = record?.At,
            Findings = state.FindingsOf(landing),
            Choices = [.. state.ChoicesOf(landing).Select(choice => new PlanChoiceView(choice, state.AnswerTo(choice), open)
            {
                Holds = [.. document.Steps
                    .Where(step => step is { Choice: false, Dropped: false, Ticked: false } && document.Find(choice.Step) is { } asked && document.ChoicesBefore(step).Contains(asked))
                    .Select(step => step.Letter)],
            })],
        };
    }

    private static PlanStepState StateOf(PlanStep step, PlanState state, HashSet<string> ready, HashSet<string> held, HashSet<string> stranded, bool failed)
    {
        if (step.Dropped)
        {
            return PlanStepState.Dropped;
        }

        if (step.Ticked || (step.Gate && state.Landed.Any(l => l.Gate == step.Letter)))
        {
            return PlanStepState.Done;
        }

        if (failed)
        {
            return PlanStepState.Failed;
        }

        // A landing shown that is not the one approved is still the person's to decide.
        if (step.Gate && state.Landing is { } shown && shown.Gate == step.Letter && shown != state.Approving)
        {
            return PlanStepState.AtGate;
        }

        // A landing's checks that run or wait their turn end with a result, so a failed landing is not under way.
        if ((step.Gate && state.Approving?.Gate == step.Letter)
            || (step.Gate && state.Checking is { Why: BranchFailure.ForLanding } checking && checking.Gate == step.Letter)
            || state.TaskOf(step.Letter) is { Merged: null })
        {
            return PlanStepState.Running;
        }

        return ready.Contains(step.Letter) && !stranded.Contains(step.Letter) ? PlanStepState.Ready
            : held.Contains(step.Letter) ? PlanStepState.Held
            : PlanStepState.Waiting;
    }

    /// <summary>
    /// A split step stands where its parts do: running while its own task or a part's runs, else failed where a part is
    /// and none is the person's turn, else ready where a part is, else held where one is. One the person gave a part of
    /// up, with every other part done, is done, or dropped where no part is done.
    /// </summary>
    private static PlanStepState StateOfSplit(PlanStep step, PlanState state, IReadOnlyList<PlanStepView> parts, bool failed, bool givenUp) =>
        step.Ticked ? PlanStepState.Done
        : givenUp ? parts.All(p => p.State == PlanStepState.Dropped) ? PlanStepState.Dropped : PlanStepState.Done
        : state.TaskOf(step.Letter) is { Merged: null } || parts.Any(p => p.State == PlanStepState.Running) ? PlanStepState.Running
        : (failed || parts.Any(p => p.State == PlanStepState.Failed)) && !parts.Any(p => p.YourTurn) ? PlanStepState.Failed
        : parts.Any(p => p.State == PlanStepState.Ready) ? PlanStepState.Ready
        : parts.Any(p => p.State == PlanStepState.Held) ? PlanStepState.Held
        : PlanStepState.Waiting;

    /// <summary>The text of a plan document's first <c>#</c> heading; empty where it has none. Fenced lines are skipped.</summary>
    public static string TitleOf(string text)
    {
        var fenced = false;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal) || line.TrimStart().StartsWith("~~~", StringComparison.Ordinal))
            {
                fenced = !fenced;
            }
            else if (!fenced && line.StartsWith("# ", StringComparison.Ordinal))
            {
                return line[2..].Trim();
            }
        }

        return "";
    }

    /// <summary>
    /// <paramref name="title"/> without <paramref name="plan"/>'s own address where it opens with that and then a colon or
    /// a dash, since the page writes the address before the title. Another plan's address stays.
    /// </summary>
    private static string WithoutAddress(string title, Address plan)
    {
        var address = plan.ToString();
        if (!title.StartsWith(address, StringComparison.Ordinal))
        {
            return title;
        }

        var rest = title[address.Length..].TrimStart();
        var separator = rest.StartsWith(':') ? 1 : rest.TakeWhile(c => char.GetUnicodeCategory(c) == UnicodeCategory.DashPunctuation).Count();
        return separator > 0 ? rest[separator..].TrimStart() : title;
    }
}
