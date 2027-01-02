namespace Salon.Core;

/// <summary>What kind of quiet a plan's line of what it is doing tells of.</summary>
public enum PlanDoingKind
{
    /// <summary>A check of the plan's branch runs now.</summary>
    Checking,

    /// <summary>It goes on by itself.</summary>
    Waiting,

    /// <summary>It goes on once someone acts.</summary>
    Stopped,
}

/// <summary>What something that is quiet waits on, in a form code can read.</summary>
public enum WaitCause
{
    ChecksTurn,
    ChecksDue,
    Owner,
    Specialist,
    Desk,
    OwnerBrief,
    FreePlace,
    UsageLimit,
    Fork,
    Plan,
    Task,
    MergeTurn,
    StalledTask,
    PausedTask,
    Resources,
    PlaceToStart,

    /// <summary>A wait that only the person can end. It is not said after "waiting on you".</summary>
    Person,

    /// <summary>Salon's merge of an approved landing, which is work under way and no wait.</summary>
    Merging,
}

/// <summary>A step or part that starts next.</summary>
public sealed record PlanNextStep(string Letter, string Title);

/// <summary>
/// What a plan that runs no task is doing, why, and what comes next; of one that runs a task, only that its owner waits
/// for the usage limit, that its branch is in a conflict salon is still to mend, that it mends its branch, or that the
/// task started on a branch that lacked part of the repository's.
/// Derived, never stored.
/// </summary>
/// <param name="What">What it does and why, in a few words.</param>
public sealed record PlanDoing(PlanDoingKind Kind, string What)
{
    /// <summary>
    /// The state in a word or two, where <see cref="What"/> adds only a routine cause, such as a branch that moved:
    /// the page shows this and tells the cause on request. Null where <see cref="What"/> must stay in sight.
    /// </summary>
    public string? State { get; init; }

    /// <summary>The plan's owner has a turn to take and the provider's usage limit holds it.</summary>
    public bool OwnerAtLimit { get; init; }

    /// <summary>It stopped on a failure that the plan's owner mends, so no one need act. False where the person is to act.</summary>
    public bool OwnerMends { get; init; }

    /// <summary>When it should go on by itself, where that is known.</summary>
    public DateTimeOffset? Resumes { get; init; }

    public const string UsageLimit = "Usage limit";

    /// <summary>What a plan's mark says of a plan that waits; null where it does not wait, or only its checks run.</summary>
    public PlanWait? Wait => Kind == PlanDoingKind.Waiting && (State ?? (OwnerAtLimit ? UsageLimit : null)) is { } state
        ? new PlanWait(state, Tip is null ? What : $"{What}. {Tip}", Resumes) { Tells = Cause }
        : null;

    /// <summary>
    /// What <see cref="What"/> says it waits on, for the state the plan is shown in. Null where nothing says, and
    /// where the matter goes to whoever holds the plan's escalation.
    /// </summary>
    public WaitCause? Cause { get; init; }

    /// <summary>What the plan stopped on, where <see cref="What"/> tells a wait to mend it as well.</summary>
    public string? StoppedOn { get; init; }

    /// <summary>
    /// What is still said of a plan that a pause holds: a check under way, which the pause lets finish, and what the
    /// plan stopped on. Null where this tells only of another wait. Nothing is said to be next, as a held plan starts
    /// nothing; only a landing's own check keeps the gate it checks.
    /// </summary>
    public PlanDoing? UnderPause() => Check is not null || Kind == PlanDoingKind.Stopped ? this with { Next = [], Gate = ChecksLanding ? Gate : null }
        : StoppedOn is { } stopped ? new(PlanDoingKind.Stopped, stopped) { OwnerMends = true }
        : null;

    /// <summary>
    /// What is still said of a plan while its owner takes a turn, which ends the wait this told of: what the plan
    /// stopped on and what starts next. Null where nothing of that is known.
    /// </summary>
    public PlanDoing? UnderTurn() => Kind == PlanDoingKind.Stopped ? this with { Check = null, Resumes = null }
        : StoppedOn is { } stopped ? new(PlanDoingKind.Stopped, stopped) { OwnerMends = true, UpToDateAsOf = UpToDateAsOf, Next = Next, Gate = Gate }
        : UpToDateAsOf is not null || Next.Count > 0 || Gate is not null ? new(PlanDoingKind.Waiting, "") { UpToDateAsOf = UpToDateAsOf, Next = Next, Gate = Gate }
        : null;

    /// <summary>The check the run is at.</summary>
    public string? Check { get; init; }

    /// <summary>Whether <see cref="Check"/> has not begun, as another run of it is under way.</summary>
    public bool AwaitsTurn { get; init; }

    /// <summary>Whether <see cref="Check"/> is a check of the landing at <see cref="Gate"/>.</summary>
    public bool ChecksLanding { get; init; }

    /// <summary>When that check began to run, or to wait its turn.</summary>
    public DateTimeOffset? Since { get; init; }

    /// <summary>
    /// Where a step under way started without taking the repository's branch in: the time since which the plan's branch
    /// has held that branch as it then was (<see cref="PlanState.HeldSince"/>).
    /// </summary>
    public DateTimeOffset? UpToDateAsOf { get; init; }

    /// <summary>The steps that start next; empty where none does, or where <see cref="Gate"/> is next.</summary>
    public IReadOnlyList<PlanNextStep> Next { get; init; } = [];

    /// <summary>The gate that is next.</summary>
    public string? Gate { get; init; }

    /// <summary>The commit checked, or what else is told only when asked for.</summary>
    public string? Tip { get; init; }

    /// <summary>Whether two say the same, their next steps compared one by one.</summary>
    public bool Same(PlanDoing other) => this with { Next = [] } == other with { Next = [] } && Next.SequenceEqual(other.Next);

    public static string Ran(TimeSpan span) => span switch
    {
        { TotalMinutes: < 1 } => "under 1 min",
        { TotalHours: < 1 } => $"{(int)span.TotalMinutes} min",
        _ => $"{(int)span.TotalHours} h {span.Minutes} min",
    };

    /// <param name="ran">How long the check has been at it, as the reader is told a length of time.</param>
    /// <param name="clock">A time of day, as the reader is told one.</param>
    public string Said(Func<DateTimeOffset, string> ran, Func<DateTimeOffset, string> clock)
    {
        var check = Check is null || !AwaitsTurn ? Check : $"{Check} waiting its turn";
        var next = Gate is not null ? $"gate {Gate}"
            : Next.Count == 0 ? null
            : Next.Count == 1 ? $"{Next[0].Letter} {Next[0].Title}".TrimEnd()
            : string.Join(", ", Next.Select(step => step.Letter));
        return string.Join(" · ", new[]
        {
            What,
            UpToDateAsOf is { } held ? $"up to date as of {clock(held)}" : null,
            Resumes is { } resumes ? $"resets {clock(resumes)}" : null,
            check is null ? null : Since is { } since ? $"{check}, {ran(since)}" : check,
            next is null ? null : $"next: {next}",
        }.OfType<string>());
    }
}

/// <summary>What a plan waits on, as said of it where it is listed.</summary>
/// <param name="State">The wait in a word or two.</param>
/// <param name="Resumes">When it should go on by itself, where that is known.</param>
public sealed record PlanWait(string State, string Cause, DateTimeOffset? Resumes)
{
    /// <summary>What <see cref="Cause"/> says is waited on. A node's own cause may be another.</summary>
    public WaitCause? Tells { get; init; }
}

/// <summary>The provider's usage limit holding a turn.</summary>
/// <param name="Until">When the provider said it resets; null where it did not say.</param>
public sealed record OwnerLimit(DateTimeOffset? Until);

/// <summary>What holds a plan that is known from outside its log. All false, null or empty where nothing does.</summary>
public sealed record PlanHeldBy
{
    /// <summary>Set while the plan's owner has a turn to take and the provider's usage limit holds it.</summary>
    public OwnerLimit? OwnerLimit { get; init; }

    /// <summary>The letters of the ready steps and parts whose brief the plan's owner has yet to give.</summary>
    public IReadOnlySet<string> Unbriefed { get; init; } = new HashSet<string>();

    /// <summary>As many tasks of the repository run as may: how many that is.</summary>
    public int? Full { get; init; }

    public bool SpentOut { get; init; }

    /// <summary>The plan's branch is checked out and lacks what the repository's branch holds, so it cannot take that in.</summary>
    public bool CheckedOut { get; init; }

    /// <summary>Why the plan's branch cannot take in what the repository's branch holds while <c>sharedSubmodules</c> does not resolve.</summary>
    public string? Unshared { get; init; }

    /// <summary>The forks that hold each unticked step and part that one holds, by its letter.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<ForkWait>> Forked { get; init; } = new Dictionary<string, IReadOnlyList<ForkWait>>();

    /// <summary>The forks that hold the landing that waits for the person.</summary>
    public IReadOnlyList<ForkWait> Landing { get; init; } = [];
}

public static class PlanActivity
{
    public const string Next = "Next";

    // What holds a ready step back, as its Next says it.
    public const string BudgetUsedUp = "Budget used up";
    public const string CheckedOutHolds = "Branch checked out";
    public const string UnsharedHolds = "Shared setting";
    public const string BriefHolds = "Owner's brief";
    public const string FullHolds = "No free place";

    /// <summary>
    /// The view with what the plan is doing and with each step that starts next marked. <paramref name="state"/> has no
    /// checks under way where what ran them is gone. Where a task of the plan is under way, which its
    /// steps show, only what <see cref="PlanDoing"/> names is said; nothing where nothing known says why the plan is quiet.
    /// </summary>
    public static PlanView Told(PlanView view, PlanDocument document, PlanState state, Func<After, bool> met, PlanHeldBy held, string? tip = null)
    {
        if (!view.Runs)
        {
            return view;
        }

        document = HumanSteps.Ticked(document, state);

        var ready = PlanSchedule.Ready(state, document, met)
            .Where(step => state.Stranded.All(stranded => stranded.Letter != step.Letter))
            .ToList();
        var next = ready.Where(step => !held.Forked.ContainsKey(step.Letter)).ToList();
        var forks = ready.SelectMany(step => held.Forked.GetValueOrDefault(step.Letter) ?? []).Select(wait => wait.Fork).Distinct().ToList();
        var doing = Of(view, document, state, met, held, next, forks, tip);

        var marked = next.Select(step => step.Letter).ToHashSet();
        string? Holding(string letter) => !marked.Contains(letter) ? null
            : held.SpentOut ? BudgetUsedUp
            : held.CheckedOut ? CheckedOutHolds
            : held.Unshared is not null ? UnsharedHolds
            : held.Unbriefed.Contains(letter) ? BriefHolds
            : held.Full is not null ? FullHolds
            : Next;

        PlanStepView Mark(PlanStepView step)
        {
            var parts = step.Parts.Select(Mark).ToList();
            return step with { Next = Holding(step.Letter) ?? parts.FirstOrDefault(part => part.Next is not null)?.Next, Forks = held.Forked.GetValueOrDefault(step.Letter) ?? [], Parts = parts };
        }

        var landing = view.Landing is { } shown ? shown with { Forks = held.Landing } : null;
        return view with { Doing = doing, HeadDoing = HeadDoing(view, state), Steps = [.. view.Steps.Select(Mark)], Landing = landing };
    }

    private static string? HeadDoing(PlanView view, PlanState state) =>
        state.Checking is { Running: not null, AwaitsTurn: false } ? "checking"
        : state.Tasks.Any(task => task is { Dropped: false, Discarded: false, Merged: null, Mend: not null }) ? "mending"
        : state.Conflict is not null ? $"taking {state.Into ?? "main"} in"
        : view.Landing is { Approved: true } ? "merging"
        : null;

    /// <summary>
    /// The view of a plan that waits behind the head of a merge queue: it says so, whatever else it would be said to
    /// do, as it takes nothing in, mends nothing and checks no landing. A check that really runs is still said, and a
    /// landing that is shown to the person has given its place up. A merge the checkout refused is no longer refused:
    /// the plan takes a place again only once nothing would refuse it.
    /// </summary>
    public static PlanView Queued(PlanView view, MergeWait place)
    {
        if (!view.Runs || view.Landing is { Approved: false })
        {
            return view;
        }

        var waits = view.Landing is { Refused: not null } landing ? view with { Landing = landing with { Refused = null } } : view;
        return view.Doing is { Check: not null, AwaitsTurn: false }
            ? waits
            : waits with { Doing = new PlanDoing(PlanDoingKind.Waiting, $"{MergeWait.Waiting} {place.Said}") { State = MergeWait.Waiting, Cause = WaitCause.MergeTurn } };
    }

    private static PlanDoing? Of(PlanView view, PlanDocument document, PlanState state, Func<After, bool> met, PlanHeldBy held, IReadOnlyList<PlanStep> next, IReadOnlyList<string> forks, string? tip)
    {
        var into = state.Into ?? "main";
        var gate = PlanSchedule.Reached(state, document, met)?.Letter;
        PlanDoing Starting(PlanDoing doing) => next.Count == 0
            ? doing with { Gate = gate }
            : doing with { Next = [.. next.Select(step => new PlanNextStep(step.Letter, StepTitles.Of(step.Text)))] };

        if (state.Checking is { Running: { } check } checking)
        {
            var cause = checking.Why switch
            {
                BranchFailure.ForLanding => $"Checking the landing at {checking.Gate}",
                BranchFailure.AfterTakingIn => $"Checking after {into} moved",
                _ => state.Tasks.LastOrDefault(task => task.TaskId == checking.TaskId) is { Steps.Count: > 0 } merged
                    ? $"Checking after {string.Join(", ", merged.Steps)} merged"
                    : "Checking after a merge",
            };
            var told = new PlanDoing(checking.AwaitsTurn ? PlanDoingKind.Waiting : PlanDoingKind.Checking, cause)
            {
                State = checking.AwaitsTurn ? "Waiting its turn" : "Checking",
                Check = check,
                AwaitsTurn = checking.AwaitsTurn,
                Cause = checking.AwaitsTurn ? WaitCause.ChecksTurn : null,
                Since = checking.At,
                Tip = $"Commit {PlanChecksText.Short(checking.Commit)}",
            };
            return checking.Why == BranchFailure.ForLanding ? told with { Gate = checking.Gate, ChecksLanding = true } : Starting(told);
        }

        static PlanDoing Waits(string what, string? said = null, WaitCause? cause = null) => new(PlanDoingKind.Waiting, what) { State = said, Cause = cause };
        static PlanDoing Stops(string what) => new(PlanDoingKind.Stopped, what) { Cause = WaitCause.Person };
        PlanDoing Unshared() => Stops($"sharedSubmodules does not resolve, {into} not taken in") with { Tip = held.Unshared };

        // Where the plan waits on its owner's turn and the limit holds that, the limit is what it waits on.
        PlanDoing OnOwner(PlanDoing doing) => held.OwnerLimit is not { } limit ? doing : doing with
        {
            Kind = PlanDoingKind.Waiting,
            What = "The owner waits for the usage limit",
            State = PlanDoing.UsageLimit,
            Cause = WaitCause.UsageLimit,
            Tip = null,
            OwnerAtLimit = true,
            Resumes = limit.Until,
        };

        // A failure stays in sight: the limit is only why the owner has not yet mended it.
        PlanDoing Mended(string what) => held.OwnerLimit is not { } limit ? Stops(what) with { OwnerMends = true, Cause = null } : new(PlanDoingKind.Waiting, $"{what}. The owner waits for the usage limit")
        {
            Cause = WaitCause.UsageLimit,
            StoppedOn = what,
            OwnerAtLimit = true,
            Resumes = limit.Until,
        };

        // A task under way is what the plan is doing. A mend is for no step, so no step shows it.
        var under = state.Tasks.Where(task => task is { Dropped: false, Discarded: false, Merged: null }).ToList();
        if (under.Count > 0)
        {
            if (held.OwnerLimit is not null && view.Escalations.Any(e => e.Open && e.With == Escalations.Owner))
            {
                return OnOwner(Waits(""));
            }

            // A conflict that salon's mend is still to start for is no escalation, so this line is what says it.
            if (state.MendToCome)
            {
                var conflicts = $"{into} conflicts with the plan's branch";
                return Waits(conflicts) with { StoppedOn = conflicts };
            }

            if (under.All(task => task.Steps.Count == 0))
            {
                return Waits("Mending the branch", "Mending");
            }

            // A taking in or a landing since the task started moves the plan's time, so the line no longer holds.
            return state.HeldSince is { } since && under.Any(task => task.HeldSince == since)
                ? Waits($"{into} not taken in") with { UpToDateAsOf = since }
                : null;
        }

        if (state.Rejected is { } rejected)
        {
            return Mended($"Landing at {rejected.Gate} reverted");
        }

        var checkedOut = $"Plan's branch is checked out, {into} not taken in";

        if (state.Conflict is not null)
        {
            return Mended($"{into} conflicts with the plan's branch");
        }

        if ((state.TaskEscalation ?? state.TookInEscalation) is { } failed)
        {
            return Mended($"{failed.Check} failed on the plan's branch");
        }

        // What ran them is gone, or they have not begun. They hold no step, so where something does hold what is next,
        // that is said instead.
        if ((state.Owed ?? state.HeldChecks.LastOrDefault()?.Commit) is { } owed && !(next.Count > 0 && (held.SpentOut || held.CheckedOut || held.Unshared is not null || held.Full is not null || next.All(step => held.Unbriefed.Contains(step.Letter)))))
        {
            var due = state.Owed is null ? "Checks due after a task's merge" : $"Checks due after {into} moved";
            return Starting(Waits(due) with { State = "Checks due", Cause = WaitCause.ChecksDue, Tip = $"Commit {PlanChecksText.Short(owed)}" });
        }

        if (view.Landing is { } landing)
        {
            return !landing.Approved ? Stops($"Gate {landing.Gate} waits on you")
                : held.CheckedOut ? Stops(checkedOut)
                : held.Unshared is not null ? Unshared()
                : landing.Refused is { } refused ? Stops($"Landing at {landing.Gate} approved, not merged. {refused.Clears}")
                : Waits($"Landing at {landing.Gate} approved, not merged", "Merge pending", WaitCause.Merging);
        }

        if (state.Revising is { } revising)
        {
            return Mended($"Landing at {revising.Gate} sent back, no mend yet");
        }

        if (state.Change is { } change && next.Count == 0)
        {
            return Stops($"Change {change.Number} waits on you");
        }

        if (gate is not null)
        {
            return state.HeldGate?.Gate == gate ? OnOwner(Waits($"Gate {gate} held for the owner", "Owner's turn", WaitCause.Owner))
                : state.LandingEscalation is { } landingFailed && landingFailed.Commit == tip ? Mended($"{landingFailed.Check} failed for the landing at {gate}")
                : held.CheckedOut ? Starting(Stops(checkedOut))
                : held.Unshared is not null ? Starting(Unshared())
                : tip is not null && state.LandingDue(gate, tip) ? Waits($"Checks due for the landing at {gate}", "Checks due", WaitCause.ChecksDue)
                : null;
        }

        if (next.Count > 0)
        {
            // A used-up budget holds only what would start: a landing and owed checks go on.
            return held.SpentOut ? Starting(Stops(BudgetUsedUp) with { Cause = null })
                : held.CheckedOut ? Starting(Stops(checkedOut))
                : held.Unshared is not null ? Starting(Unshared())
                : next.All(step => held.Unbriefed.Contains(step.Letter)) ? Starting(OnOwner(Waits("Waiting for the owner's brief", "Owner's brief", WaitCause.OwnerBrief)))
                : held.Full is { } most ? Starting(Waits("Waiting for a free place", "No free place", WaitCause.FreePlace) with { Tip = most == 1 ? "1 task may run at once" : $"{most} tasks may run at once" })
                : null;
        }

        var yours = view.Steps.SelectMany(step => step.Parts.Prepend(step)).Where(step => step.YourTurn).Select(step => step.Letter).ToList();
        if (yours.Count > 0)
        {
            return Stops($"Your step {string.Join(", ", yours)} is next");
        }

        if (view.AskedOfYou is { Count: > 0 } asked)
        {
            return Stops($"Choice {string.Join(", ", asked)} waits on you");
        }

        if (forks.Count > 0)
        {
            return Waits($"Held by {string.Join(", ", forks)}", "Held by a fork", WaitCause.Fork);
        }

        var elsewhere = document.Steps
            .Where(step => step is { Ticked: false, Dropped: false, Gate: false, Choice: false })
            .SelectMany(step => step.After)
            .Where(after => after.Thing != document.Address && !met(after))
            .ToList();
        var named = elsewhere.Select(after => after.Step?.ToString() ?? after.Thing.ToString()).Distinct().ToList();
        return elsewhere.Count > 0 ? Waits($"Waiting for {string.Join(", ", named)}", "Waits on a plan", elsewhere.All(after => after.Thing.Kind != Addresses.Plan) ? WaitCause.Task : WaitCause.Plan)
            : held.OwnerLimit is not null ? OnOwner(Waits(""))
            : null;
    }
}
