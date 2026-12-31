namespace Salon.Core;

/// <summary>What an attempt is taken to have said: <see cref="AttemptView.Judged"/>.</summary>
public enum Judgement
{
    Done,
    PartlyDone,
    NeedsYou,
    NoVerdict,
    Asked,
    Passed,
    Failed,
}

/// <summary>The latest attempt of an author's or a reviewer's step.</summary>
/// <param name="Number">The attempt's place among its step's, from 1.</param>
/// <param name="Judgement">Null where it says nothing: held, interrupted or not finished.</param>
public sealed record SummaryAttempt(string StepId, int Number, Judgement? Judgement, string Result, IReadOnlyList<Finding> Findings);

/// <summary>The latest run of a check step.</summary>
/// <param name="Judgement">Null where it has no result: held, interrupted or not finished. It then lists no checks.</param>
public sealed record SummaryChecks(string StepId, Judgement? Judgement, IReadOnlyList<SummaryCheck> Checks, IReadOnlyList<string> Skipped);

public sealed record SummaryCheck(string Name, bool Passed);

/// <summary>A finding nothing has settled.</summary>
public sealed record SummaryFinding(string StepId, Finding Finding);

/// <summary>A picture an agent chose to show. It is no check.</summary>
/// <param name="Look">As the attempt's <c>look</c> call recorded it; null where no call of it has the name.</param>
/// <param name="Commit">The commit the picture shows; null where it is not known.</param>
/// <param name="WorkChanged">Whether the work ends elsewhere than at <paramref name="Commit"/>; null where that is not known.</param>
public sealed record SummaryPicture(
    string StepId, int Attempt, string Name, string Caption, LookPicture? Look, string? Commit, bool? WorkChanged);

/// <summary>What a person is told before approving a task, worked out from what its log records.</summary>
public sealed record ApprovalSummary
{
    public string Description { get; init; } = "";

    /// <summary>The latest attempt of any author step.</summary>
    public SummaryAttempt? Work { get; init; }

    public IReadOnlyList<SummaryAttempt> Reviews { get; init; } = [];
    public IReadOnlyList<SummaryChecks> Checks { get; init; } = [];

    /// <summary>The findings to fix, unverified and to follow up of <see cref="Work"/> and <see cref="Reviews"/>, in that order of kind.</summary>
    public IReadOnlyList<SummaryFinding> Unsettled { get; init; } = [];

    public IReadOnlyList<QuestionThread> OpenQuestions { get; init; } = [];

    /// <summary>Those chosen by <see cref="Work"/> and by each of <see cref="Reviews"/>.</summary>
    public IReadOnlyList<SummaryPicture> Pictures { get; init; } = [];

    public int OtherPictures { get; init; }

    /// <param name="task">The whole task: a stripped one has neither the texts nor the pictures.</param>
    public static ApprovalSummary Of(TaskView task)
    {
        var author = task.Steps
            .Where(step => step.Step.Kind == StepKind.Author && step.Attempts.Count > 0)
            .OrderBy(step => step.Attempts[^1].StartedAt)
            .LastOrDefault();
        StepView[] reviewers = [.. task.Steps.Where(step => step.Step.Kind == StepKind.Verify && step.Attempts.Count > 0)];
        SummaryAttempt? work = author is null ? null : Latest(author);
        SummaryAttempt[] reviews = [.. reviewers.Select(Latest)];
        SummaryAttempt[] current = work is null ? reviews : [work, .. reviews];
        SummaryPicture[] pictures =
        [
            .. (author is null ? reviewers : [author, .. reviewers]).SelectMany(step => Chosen(task, step)),
        ];
        var kept = task.Steps
            .SelectMany(step => step.Attempts)
            .SelectMany(Taken)
            .Where(picture => picture.NotKept is null)
            .Select(picture => picture.Name)
            .ToHashSet(StringComparer.Ordinal);
        var others = Math.Min(kept.Count, LookPicture.MostKept) - pictures.Count(picture => kept.Contains(picture.Name));

        return new ApprovalSummary
        {
            Description = task.Description,
            Work = work,
            Reviews = reviews,
            Checks = [.. task.Steps.Where(step => step.Step.Kind == StepKind.Check && step.Attempts.Count > 0).Select(Run)],
            Unsettled =
            [
                .. current
                    .SelectMany(attempt => attempt.Findings.Select(finding => new SummaryFinding(attempt.StepId, finding)))
                    .Where(found => found.Finding.Kind is FindingKind.ToFix or FindingKind.Unverified or FindingKind.FollowUp)
                    .OrderBy(found => found.Finding.Kind),
            ],
            OpenQuestions = [.. task.Questions.Where(question => question.Open)],
            Pictures = pictures,
            OtherPictures = Math.Max(0, others),
        };
    }

    private static SummaryAttempt Latest(StepView step)
    {
        var attempt = step.Attempts[^1];
        return new SummaryAttempt(step.Step.Id, step.Attempts.Count, Said(step), attempt.Result, attempt.Report ?? []);
    }

    private static Judgement? Said(StepView step) =>
        step.Attempts[^1] is { FinishedAt: not null } finished ? finished.Judged(step.Step.Kind) : null;

    private static SummaryChecks Run(StepView step)
    {
        var attempt = step.Attempts[^1];
        var judged = Said(step);
        return judged is null
            ? new SummaryChecks(step.Step.Id, null, [], [])
            : new SummaryChecks(
                step.Step.Id,
                judged,
                [.. attempt.Checks.Select(check => new SummaryCheck(check.Name, check.ExitCode == 0))],
                attempt.SkippedChecks);
    }

    private static IEnumerable<LookPicture> Taken(AttemptView attempt) =>
        attempt.Transcript.SelectMany(item => item.Call?.Pictures ?? []);

    private static IEnumerable<SummaryPicture> Chosen(TaskView task, StepView step)
    {
        var attempt = step.Attempts[^1];
        // A reviewer writes nothing, so it saw what it began on. An author that failed or was stopped without a
        // commit may have looked at changes nothing holds.
        var commit = attempt.Commit
            ?? (step.Step.Kind == StepKind.Verify || attempt.Succeeded == true || attempt.Asked ? attempt.BaseCommit : null);
        bool? changed = commit is null || task.WorkHead is null ? null : commit != task.WorkHead;
        return attempt.Shown.Select(chosen => new SummaryPicture(
            step.Step.Id,
            step.Attempts.Count,
            chosen.Name,
            chosen.Caption,
            Taken(attempt).LastOrDefault(picture => picture.Name == chosen.Name),
            commit,
            changed));
    }
}
