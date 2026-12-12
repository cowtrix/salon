using Salon.Core;

namespace Salon.SourceControl;

/// <summary>A commit message that does not hold together. Its message says what is wrong and the right form.</summary>
public sealed class CommitMessageException(string message) : SourceControlException(message);

/// <summary>
/// What a commit says, as fields: its kind, what it serves, and what changed. <see cref="Line"/> is one line of what
/// changed, without a prefix. <see cref="Attempt"/> is the attempt that made an author's commit of salon's.
/// </summary>
public sealed record CommitMessage(CommitKind Kind, string Line)
{
    public const int LineLimit = 72;
    public const int BodyWordLimit = 100;

    /// <summary>What begins each trailer, and so no line of a body.</summary>
    internal const string TrailerStart = "Salon-";

    public Address? Task { get; init; }

    public Address? Plan { get; init; }

    public IReadOnlyList<StepAddress> Steps { get; init; } = [];

    public int? Attempt { get; init; }

    public string? Body { get; init; }

    /// <summary>The body as it is written: no blank lines before or after it, and null where nothing is left.</summary>
    internal string? BodyText => Body?.ReplaceLineEndings("\n").TrimStart('\n').TrimEnd() is { Length: > 0 } text ? text : null;

    /// <summary>Throws <see cref="CommitMessageException"/> where the message does not hold together as a commit of <paramref name="by"/>'s.</summary>
    public void Check(CommitBy by)
    {
        if (!CommitKinds.Of(by).Contains(Kind))
        {
            throw CommitKinds.Unknown(Kind.Name(), by);
        }

        CheckLine();
        CheckBody();
        CheckAttempt(by);
        CheckAddresses();
    }

    private void CheckLine()
    {
        const string Example = "as in `Say how commits are written`";
        if (string.IsNullOrWhiteSpace(Line))
        {
            throw Refused($"The line of what changed is empty. Say what changed in one line, {Example}.");
        }

        if (Line.ReplaceLineEndings("\n").Contains('\n'))
        {
            throw Refused($"The line of what changed is more than one line. Give one line, {Example}, and put the rest in the body.");
        }

        if (Line.Length > LineLimit)
        {
            throw Refused($"The line of what changed is {Line.Length} characters. Say it in at most {LineLimit}, {Example}.");
        }

        foreach (var start in new[] { "[", "salon:" })
        {
            if (Line.StartsWith(start, StringComparison.Ordinal))
            {
                throw Refused($"The line of what changed begins `{start}`. Give only what changed, {Example}: the prefix is written for you.");
            }
        }
    }

    private void CheckBody()
    {
        if (BodyText is not { } body)
        {
            return;
        }

        var words = body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        if (words > BodyWordLimit)
        {
            throw Refused($"The body is {words} words. Say it in at most {BodyWordLimit}.");
        }

        if (body.Split('\n').Any(line => line.StartsWith(TrailerStart, StringComparison.Ordinal)))
        {
            throw Refused($"A line of the body begins `{TrailerStart}`, which only the trailers do. Begin that line another way.");
        }
    }

    private void CheckAttempt(CommitBy by)
    {
        var name = Kind.Name();
        if (by == CommitBy.Hand)
        {
            if (Attempt is not null)
            {
                throw Refused("A commit by hand has no attempt. Leave the attempt out.");
            }
        }
        else if (!Kind.IsWork())
        {
            if (Attempt is not null)
            {
                throw Refused($"A commit of kind `{name}` has no attempt. Leave the attempt out: only implement, write, plan and work have one.");
            }
        }
        // A plan's commit that serves no task is salon's own for a person's command, which no attempt made.
        else if (Attempt is null && !(Kind == CommitKind.Plan && Task is null))
        {
            throw Refused($"A commit of kind `{name}` needs its attempt. Give the number of the attempt, from 1.");
        }
        else if (Attempt < 1)
        {
            throw Refused($"{Attempt} is not an attempt. Give the number of the attempt, from 1.");
        }
    }

    private void CheckAddresses()
    {
        if (Task is { } task && task.Kind != Addresses.Task)
        {
            throw Refused($"`{task}` is not a task's address. Name a task as in `SAL-TK-136`.");
        }

        if (Plan is { } plan && plan.Kind != Addresses.Plan)
        {
            throw Refused($"`{plan}` is not a plan's address. Name a plan as in `SAL-PL-13`.");
        }

        for (var i = 0; i < Steps.Count; i++)
        {
            var step = Steps[i];
            if (step.Plan.Kind != Addresses.Plan)
            {
                throw Refused($"`{step.Plan}` is not a plan's address. Name a step as in `SAL-PL-13a`.");
            }

            if (step.Plan == Plan)
            {
                throw Refused($"`{Plan}` is said twice, by the plan and by its step `{step}`. Name the step and leave the plan out.");
            }

            if (step.Plan != Steps[0].Plan)
            {
                throw Refused($"`{Steps[0]}` and `{step}` are steps of two plans. Name steps of one plan.");
            }

            if (Steps.Take(i).Contains(step))
            {
                throw Refused($"`{step}` is named twice. Name each step once.");
            }
        }
    }

    private static CommitMessageException Refused(string message) => new(message);
}
