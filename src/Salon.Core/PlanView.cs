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

    /// <summary>
    /// The plan as <c>salon plan show</c> reads it. <paramref name="met"/> says of anything else a step comes after
    /// whether it is held; where not given, none is.
    /// </summary>
    public static PlanView Of(PlanDocument document, PlanState state, string title, Func<After, bool>? met = null)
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
        };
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
