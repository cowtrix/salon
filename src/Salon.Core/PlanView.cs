namespace Salon.Core;

/// <summary>Where a step of a plan stands.</summary>
public enum PlanStepState
{
    /// <summary>Ticked in the plan's document, or a gate whose landing was merged.</summary>
    Done,

    /// <summary>A task of the plan has it and is not merged.</summary>
    Running,

    /// <summary>Salon would start it now.</summary>
    Ready,

    /// <summary>Not done and not startable: it waits on something, or is the person's, or is held.</summary>
    Waiting,

    /// <summary>A gate whose landing is shown, or approved and not yet merged.</summary>
    AtGate,

    Dropped,
}

/// <summary>A step of a plan as the page shows it.</summary>
public sealed record PlanStepView
{
    public required string Letter { get; init; }
    public string Text { get; init; } = "";
    public bool Human { get; init; }
    public bool Spends { get; init; }
    public bool Gate { get; init; }
    public bool Planning { get; init; }
    public bool Dropped { get; init; }

    /// <summary>The tasks of the plan that cover the step, not dropped, in the order started.</summary>
    public IReadOnlyList<string> TaskIds { get; init; } = [];

    public PlanStepState State { get; init; }
}

/// <summary>A landing of a plan that the person has been asked about, or has approved and that is not merged.</summary>
/// <param name="Text">The line of the gate's step.</param>
/// <param name="Commit">The commit of the plan's branch it is of.</param>
/// <param name="Waits">The gate is shown and the plan's branch stands at that commit, so the landing may be acted on.</param>
/// <param name="Approved">The person approved it, and it is not merged.</param>
public sealed record PlanLandingView(string Gate, string Text, string Commit, bool Waits, bool Approved);

/// <summary>A change to a plan that waits on the person.</summary>
/// <param name="Why">The owner's line for the person.</param>
/// <param name="Difference">How the plan would differ from what was approved, each difference a line.</param>
public sealed record PlanChangeView(int Number, string Why, IReadOnlyList<string> Difference);

/// <summary>A plan as the page shows it, made by a pure function of its document and its state.</summary>
public sealed record PlanView
{
    public required Address Address { get; init; }
    public string Title { get; init; } = "";

    /// <summary>The plan is approved and neither finished nor declined.</summary>
    public bool Runs { get; init; }

    /// <summary>Its last gate has landed.</summary>
    public bool Finished { get; init; }

    public bool Declined { get; init; }

    public IReadOnlyList<PlanStepView> Steps { get; init; } = [];

    /// <summary>The landing that waits, or is approved and not merged; null when there is neither.</summary>
    public PlanLandingView? Landing { get; init; }

    /// <summary>The change that waits on the person; null when none does, and for a plan that has ended.</summary>
    public PlanChangeView? Change { get; init; }

    /// <summary>A task of the plan has neither merged nor been dropped: declining the plan ends it.</summary>
    public bool TasksUnderWay { get; init; }

    /// <summary>
    /// The plan as <c>salon plan show</c> reads it. <paramref name="met"/> says of anything else a step comes after
    /// whether it is held; where not given, none is. <paramref name="tip"/> is the commit the plan's branch is at;
    /// where not given, no landing is known to wait.
    /// </summary>
    public static PlanView Of(PlanDocument document, PlanState state, string title, Func<After, bool>? met = null, string? tip = null)
    {
        met ??= _ => false;
        var declined = state.Declined is not null;
        var finished = state.Approved && document.LastGate is { } last && state.Landed.Any(landed => landed.Gate == last.Letter);
        var ready = state.Approved
            ? PlanSchedule.Ready(state, document, met).Select(s => s.Letter).ToHashSet()
            : [];
        var stranded = state.Stranded.Select(s => s.Letter).ToHashSet();

        var steps = state.Approved
            ? document.Steps.Select(step => new PlanStepView
            {
                Letter = step.Letter,
                Text = step.Text,
                Human = step.Human,
                Spends = step.Spends,
                Gate = step.Gate,
                Planning = step.Planning,
                Dropped = step.Dropped,
                TaskIds = [.. state.Tasks.Where(t => !t.Dropped && t.Steps.Contains(step.Letter)).Select(t => t.TaskId)],
                State = StateOf(step, state, ready, stranded),
            }).ToList()
            : [];

        return new PlanView
        {
            Address = document.Address,
            Title = title,
            Runs = state.Approved && !declined && !finished,
            Finished = finished,
            Declined = declined,
            Steps = steps,
            Landing = declined || finished ? null : LandingOf(document, state, tip),
            Change = !declined && !finished && state.Change is { } change ? new PlanChangeView(change.Number, change.Why, change.Difference) : null,
            TasksUnderWay = state.Tasks.Any(task => !task.Dropped && task.Merged is null),
        };
    }

    private static PlanLandingView? LandingOf(PlanDocument document, PlanState state, string? tip)
    {
        var waits = state.Landing is { } shown && shown.Commit == tip;
        return (waits ? state.Landing : state.Approving) is { } landing
            ? new PlanLandingView(landing.Gate, document.Find(landing.Gate)?.Text ?? "", landing.Commit, waits, !waits || state.Approving == landing)
            : null;
    }

    private static PlanStepState StateOf(PlanStep step, PlanState state, HashSet<string> ready, HashSet<string> stranded)
    {
        if (step.Dropped)
        {
            return PlanStepState.Dropped;
        }

        if (step.Ticked || (step.Gate && state.Landed.Any(l => l.Gate == step.Letter)))
        {
            return PlanStepState.Done;
        }

        if (step.Gate && (state.Landing?.Gate == step.Letter || state.Approving?.Gate == step.Letter))
        {
            return PlanStepState.AtGate;
        }

        if (state.TaskOf(step.Letter) is { Merged: null })
        {
            return PlanStepState.Running;
        }

        return ready.Contains(step.Letter) && !stranded.Contains(step.Letter) ? PlanStepState.Ready : PlanStepState.Waiting;
    }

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
}
