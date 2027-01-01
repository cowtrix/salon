namespace Salon.Core;

/// <summary>Whether a follow-up can be done now.</summary>
public enum FollowUpState
{
    /// <summary>The person's to do.</summary>
    Ready,

    /// <summary>It comes after something not done, or its days have not passed, so it waits on no one.</summary>
    NotYetDue,

    /// <summary>It has a failure that stands with no mend.</summary>
    Failed,
}

/// <summary>Work left to the person by something that has ended. See SAL-CN-21.</summary>
public sealed record FollowUp
{
    /// <summary>Its record's address, or that of the step or part it was made from, which it keeps.</summary>
    public required string Address { get; init; }

    public required string Title { get; init; }

    public string Text { get; init; } = "";

    /// <summary>What it follows: a landed plan, or the task or plan its record names.</summary>
    public required Address Follows { get; init; }

    /// <summary>The letter of the step or part it was made from, in <see cref="Follows"/>; null for a record's.</summary>
    public string? Letter { get; init; }

    /// <summary>The record it is read from; null for one read from a plan's step.</summary>
    public FollowUpRecord? Record { get; init; }

    /// <summary>When a record's is due; null where its work has not reached the repository's branch, and for a step.</summary>
    public DateTimeOffset? Due { get; init; }

    /// <summary>Every failure recorded of it, oldest first.</summary>
    public IReadOnlyList<StepFailure> Failures { get; init; } = [];

    /// <summary>The mend of the failure that stands; null where none stands or it has no mend.</summary>
    public StepMended? Mend { get; init; }

    /// <summary>
    /// The task, by id, of an open proposal that mends a failed record's failure; null where none was started. It and
    /// <see cref="Line"/> are read from the repository's Desk, and <see cref="Build"/> from the running build, by who
    /// reads follow-ups; a step's are said of its plan instead.
    /// </summary>
    public string? Mending { get; init; }

    /// <summary>What the Desk said to the person of a failed record's failure; empty where it said nothing.</summary>
    public string Line { get; init; } = "";

    /// <summary>Whether the running build holds the work of a record that is to be tried; null where nothing is said.</summary>
    public BuildHolding? Build { get; init; }

    public FollowUpState State { get; init; }

    /// <summary>A failed one waits from the failure on, whoever has the matter.</summary>
    public bool WaitsOnPerson => State is FollowUpState.Ready or FollowUpState.Failed;

    /// <summary>What a ready one says of the mend of its failure; null where it has nothing to say.</summary>
    public string? Said => State == FollowUpState.Ready && Mend is not null ? "Mended, try again" : null;
}

/// <summary>A follow-up record's follow-up, of the repository that holds it.</summary>
public sealed record RepositoryFollowUp(string Repository, FollowUp FollowUp);

public static class FollowUps
{
    /// <summary>
    /// What a record is to the person at <paramref name="now"/>; null once it is done or dropped.
    /// </summary>
    /// <param name="arrived">When the commit that brought the record to the repository's branch was made; null where none did.</param>
    public static FollowUp? Of(FollowUpRecord record, DateTimeOffset? arrived, DateTimeOffset now)
    {
        if (record.Ended is not null)
        {
            return null;
        }

        DateTimeOffset? due = arrived is { } at ? at.AddDays(record.Days) : null;
        var mend = record.Standing is { } standing ? record.MendOf(standing) : null;
        return new FollowUp
        {
            Address = record.Address.ToString(),
            Title = record.Title,
            Text = $"**What to try or measure**\n\n{record.Try}\n\n**How to tell good from bad**\n\n{record.Judge}",
            Follows = record.Follows,
            Record = record,
            Due = due,
            Failures = [.. record.Marks.Select((mark, i) => new StepFailure("", mark.Note, mark.By, mark.How, i, mark.At))],
            Mend = mend is null ? null : new StepMended { Step = record.Address.ToString(), Failure = mend.Failure, Task = mend.Task, Commit = mend.Commit, At = mend.At },
            // A mended one is to be tried again at once, whatever its days say.
            State = mend is not null ? FollowUpState.Ready
                : record.Failing ? FollowUpState.Failed
                : due <= now ? FollowUpState.Ready
                : FollowUpState.NotYetDue,
        };
    }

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
