namespace Salon.Core;

/// <summary>Whether a follow-up can be done now.</summary>
public enum FollowUpState
{
    /// <summary>The person's to do.</summary>
    Ready,

    /// <summary>It comes after something not done, so it waits on no one.</summary>
    NotYetDue,

    /// <summary>It has a failure that stands with no mend.</summary>
    Failed,
}

/// <summary>Work left to the person by something that has ended. See SAL-CN-21.</summary>
public sealed record FollowUp
{
    /// <summary>The address of the step or part it was made from, which it keeps.</summary>
    public required string Address { get; init; }

    public required string Title { get; init; }

    public string Text { get; init; } = "";

    /// <summary>What it follows: a landed plan.</summary>
    public required Address Follows { get; init; }

    /// <summary>The letter of the step or part it was made from, in <see cref="Follows"/>.</summary>
    public required string Letter { get; init; }

    /// <summary>Every failure recorded of it, oldest first.</summary>
    public IReadOnlyList<StepFailure> Failures { get; init; } = [];

    /// <summary>The mend of the failure that stands; null where none stands or it has no mend.</summary>
    public StepMended? Mend { get; init; }

    public FollowUpState State { get; init; }

    /// <summary>A failed one waits from the failure on, whoever has the matter.</summary>
    public bool WaitsOnPerson => State is FollowUpState.Ready or FollowUpState.Failed;

    /// <summary>What a ready one says of the mend of its failure; null where it has nothing to say.</summary>
    public string? Said => State == FollowUpState.Ready && Mend is not null ? "Mended, try again" : null;
}

public static class FollowUps
{
    /// <summary>
    /// The follow-ups of a plan, in document order: one for each human step and part that a landed plan leaves open,
    /// as <see cref="PlanView.LeftToYou"/> names them.
    /// </summary>
    public static IReadOnlyList<FollowUp> Of(PlanView plan)
    {
        var steps = plan.Steps.SelectMany(step => step.Parts.Prepend(step)).ToList();
        return
        [
            .. plan.LeftToYou
                .Select(letter => steps.FirstOrDefault(step => step.Letter == letter))
                .OfType<PlanStepView>()
                .Select(step => new FollowUp
                {
                    Address = $"{plan.Address}{step.Letter}",
                    Title = step.Title,
                    Text = step.Text,
                    Follows = plan.Address,
                    Letter = step.Letter,
                    Failures = step.Failures,
                    Mend = step.Mend,
                    State = step.Failed ? FollowUpState.Failed : step.MayMark ? FollowUpState.Ready : FollowUpState.NotYetDue,
                }),
        ];
    }
}
