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

/// <summary>What a plan that runs no task is doing, why, and what comes next. Derived, never stored.</summary>
/// <param name="What">What it does and why, in a few words.</param>
public sealed record PlanDoing(PlanDoingKind Kind, string What)
{
    /// <summary>The check the run is at.</summary>
    public string? Check { get; init; }

    /// <summary>When that check began to run, or to wait its turn.</summary>
    public DateTimeOffset? Since { get; init; }

    public string? Next { get; init; }

    /// <summary>The commit checked, or what else is told only when asked for.</summary>
    public string? Tip { get; init; }

    public static string Ran(TimeSpan span) => span switch
    {
        { TotalMinutes: < 1 } => "under 1 min",
        { TotalHours: < 1 } => $"{(int)span.TotalMinutes} min",
        _ => $"{(int)span.TotalHours} h {span.Minutes} min",
    };

    /// <param name="ran">How long the check has been at it, as the reader is told a length of time.</param>
    public string Said(Func<DateTimeOffset, string> ran) => string.Join(" · ", new[]
    {
        What,
        Check is null ? null : Since is { } since ? $"{Check}, {ran(since)}" : Check,
        Next is null ? null : $"next: {Next}",
    }.OfType<string>());
}

/// <summary>What holds a plan that is known from outside its log. All false or empty where nothing does.</summary>
public sealed record PlanHeldBy
{
    /// <summary>The letters of the ready steps and parts whose brief the plan's owner has yet to give.</summary>
    public IReadOnlySet<string> Unbriefed { get; init; } = new HashSet<string>();

    /// <summary>As many tasks of the repository run as may: how many that is.</summary>
    public int? Full { get; init; }

    public bool SpentOut { get; init; }

    /// <summary>The plan's branch is checked out and lacks what the repository's branch holds, so it cannot take that in.</summary>
    public bool CheckedOut { get; init; }
}

public static class PlanActivity
{
    public const string Next = "Next";

    /// <summary>
    /// The view with what the plan is doing and with each step that starts next marked. <paramref name="state"/> has no
    /// checks under way where what ran them is gone. Nothing is said where a task of the plan is under way, which its
    /// steps show, nor where nothing known says why the plan is quiet.
    /// </summary>
    public static PlanView Told(PlanView view, PlanDocument document, PlanState state, Func<After, bool> met, PlanHeldBy held, string? tip = null)
    {
        if (!view.Runs)
        {
            return view;
        }

        document = HumanSteps.Ticked(document, state);

        // Checks owed since a taking in hold what starts only until they pass.
        var next = PlanSchedule.Ready(state with { Owed = null }, document, met)
            .Where(step => state.Stranded.All(stranded => stranded.Letter != step.Letter))
            .ToList();
        var doing = Of(view, document, state, met, held, next, tip);

        var marked = next.Select(step => step.Letter).ToHashSet();
        string? Holding(string letter) => !marked.Contains(letter) ? null
            : held.SpentOut ? "Budget used up"
            : held.CheckedOut ? "Branch checked out"
            : held.Unbriefed.Contains(letter) ? "Owner's brief"
            : held.Full is not null ? "No free place"
            : Next;

        PlanStepView Mark(PlanStepView step)
        {
            var parts = step.Parts.Select(Mark).ToList();
            return step with { Next = Holding(step.Letter) ?? parts.FirstOrDefault(part => part.Next is not null)?.Next, Parts = parts };
        }

        return view with { Doing = doing, Steps = [.. view.Steps.Select(Mark)] };
    }

    private static PlanDoing? Of(PlanView view, PlanDocument document, PlanState state, Func<After, bool> met, PlanHeldBy held, IReadOnlyList<PlanStep> next, string? tip)
    {
        var into = state.Into ?? "main";
        var gate = PlanSchedule.Reached(state, document, met)?.Letter;
        string? Starts() => next.Count == 0 ? gate is null ? null : $"gate {gate}"
            : next.Count == 1 ? $"{next[0].Letter} {StepTitles.Of(next[0].Text)}".TrimEnd()
            : string.Join(", ", next.Select(step => step.Letter));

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
            return new PlanDoing(checking.AwaitsTurn ? PlanDoingKind.Waiting : PlanDoingKind.Checking, cause)
            {
                Check = checking.AwaitsTurn ? $"{check} waiting its turn" : check,
                Since = checking.At,
                Next = checking.Why == BranchFailure.ForLanding ? $"gate {checking.Gate}" : Starts(),
                Tip = $"Commit {PlanChecksText.Short(checking.Commit)}",
            };
        }

        static PlanDoing Waits(string what, string? then = null) => new(PlanDoingKind.Waiting, what) { Next = then };
        static PlanDoing Stops(string what, string? then = null) => new(PlanDoingKind.Stopped, what) { Next = then };

        // A task under way is what the plan is doing. A mend is for no step, so no step shows it.
        if (state.Tasks.LastOrDefault(task => task is { Dropped: false, Discarded: false, Merged: null }) is not null)
        {
            return state.Tasks.Any(task => task is { Dropped: false, Discarded: false, Merged: null, Steps.Count: > 0 })
                ? null
                : Waits("Mending the branch");
        }

        if (state.Rejected is { } rejected)
        {
            return Stops($"Landing at {rejected.Gate} reverted");
        }

        var checkedOut = $"Plan's branch is checked out, {into} not taken in";

        if (state.Conflict is not null)
        {
            return Stops($"{into} conflicts with the plan's branch");
        }

        if ((state.TaskEscalation ?? state.TookInEscalation) is { } failed)
        {
            return Stops($"{failed.Check} failed on the plan's branch");
        }

        // What ran them is gone, or they have not begun.
        if (state.Owed is not null)
        {
            return Waits($"Checks due after {into} moved", Starts()) with { Tip = $"Commit {PlanChecksText.Short(state.Owed)}" };
        }

        if (view.Landing is { } landing)
        {
            return !landing.Approved ? Stops($"Gate {landing.Gate} waits on you")
                : held.CheckedOut ? Stops(checkedOut)
                : Waits($"Landing at {landing.Gate} approved, not merged");
        }

        if (state.Revising is { } revising)
        {
            return Stops($"Landing at {revising.Gate} sent back, no mend yet");
        }

        if (state.Change is { } change && next.Count == 0)
        {
            return Stops($"Change {change.Number} waits on you");
        }

        if (gate is not null)
        {
            return state.HeldGate?.Gate == gate ? Waits($"Gate {gate} held for the owner")
                : state.LandingEscalation is { } landingFailed && landingFailed.Commit == tip ? Stops($"{landingFailed.Check} failed for the landing at {gate}")
                : held.CheckedOut ? Stops(checkedOut, Starts())
                : tip is not null && state.LandingDue(gate, tip) ? Waits($"Checks due for the landing at {gate}")
                : null;
        }

        if (next.Count > 0)
        {
            // A used-up budget holds only what would start: a landing and owed checks go on.
            return held.SpentOut ? Stops("Budget used up", Starts())
                : held.CheckedOut ? Stops(checkedOut, Starts())
                : next.All(step => held.Unbriefed.Contains(step.Letter)) ? Waits("Waiting for the owner's brief", Starts())
                : held.Full is { } most ? Waits("Waiting for a free place", Starts()) with { Tip = most == 1 ? "1 task may run at once" : $"{most} tasks may run at once" }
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

        var elsewhere = document.Steps
            .Where(step => step is { Ticked: false, Dropped: false, Gate: false, Choice: false })
            .SelectMany(step => step.After)
            .Where(after => after.Thing != document.Address && !met(after))
            .Select(after => after.Step?.ToString() ?? after.Thing.ToString())
            .Distinct()
            .ToList();
        return elsewhere.Count > 0 ? Waits($"Waiting for {string.Join(", ", elsewhere)}") : null;
    }
}
