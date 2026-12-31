namespace Salon.Core.Tests;

public class ApprovalSummaryTests
{
    private static readonly Workflow Reviewed = new()
    {
        Id = "reviewed",
        Steps =
        [
            new Step { Id = "implement", Kind = StepKind.Author },
            new Step { Id = "check", Kind = StepKind.Check, Checks = ["build"] },
            new Step { Id = "review", Kind = StepKind.Verify, Verifies = ["implement"] },
            new Step { Id = "approve", Kind = StepKind.HumanGate },
        ],
    };

    private static ApprovalSummary Summed(params TaskEvent[] since) => ApprovalSummary.Of(TaskView.Build(
        "t",
        Reviewed,
        [
            .. new TaskEvent[]
            {
                new TaskStarted { TaskId = "t", WorkflowId = "reviewed", BaseCommit = "c0", TaskBranch = "salon/t", Description = "Greet" },
            }.Concat(since).Select((e, i) => e with { Seq = i + 1, At = DateTimeOffset.UnixEpoch.AddSeconds(i) }),
        ]));

    private static StepStarted Start(string step, int attempt = 1, string onto = "c1") => new() { StepId = step, Attempt = attempt, BaseCommit = onto };

    private static StepFinished End(string step, bool succeeded = true, int attempt = 1, string? commit = null, string result = "") =>
        new() { StepId = step, Attempt = attempt, Succeeded = succeeded, Commit = commit, Result = result };

    private static ToolCallFinished Looked(string step, params string[] names) => new()
    {
        StepId = step,
        Attempt = 1,
        Call = 0,
        ExitCode = 0,
        End = ToolCallFinished.Completed,
        Pictures = [.. names.Select(name => new LookPicture(name, "/", "", 390, 844, true))],
    };

    private static ReportSent Report(string step, ReportVerdict? verdict = null, string[]? shown = null, params Finding[] findings) =>
        new()
        {
            StepId = step,
            Attempt = 1,
            Verdict = verdict,
            Findings = findings,
            Shown = shown is null ? null : [.. shown.Select(name => new ChosenPicture(name, $"About {name}"))],
        };

    [Fact]
    public void An_ordinary_task_is_summed_up_from_its_latest_attempts()
    {
        var summary = Summed(
            Start("implement", onto: "c0"),
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "look" },
            // The call's number is where its start is recorded.
            Looked("implement", "a.png", "b.png") with { Call = 3 },
            Report(
                "implement",
                ReportVerdict.Done,
                ["a.png"],
                new Finding(FindingKind.FollowUp, "later", ""),
                new Finding(FindingKind.Note, "noted", "")),
            End("implement", commit: "c1", result: "Added it."),
            Start("check"),
            new CheckResult { StepId = "check", Attempt = 1, Name = "build", ExitCode = 0 },
            End("check"),
            Start("review", onto: "c2"),
            Report("review", findings: new Finding(FindingKind.ToFix, "name it", "")),
            End("review", result: "pass"),
            new GateOpened { StepId = "approve" });

        Assert.Equal("Greet", summary.Description);
        Assert.Equal((Judgement.Done, "Added it."), (summary.Work!.Judgement, summary.Work.Result));
        Assert.Equal(Judgement.Passed, Assert.Single(summary.Reviews).Judgement);
        Assert.Equal(new SummaryCheck("build", true), Assert.Single(Assert.Single(summary.Checks).Checks));
        Assert.Equal(["name it", "later"], summary.Unsettled.Select(found => found.Finding.Title));

        var picture = Assert.Single(summary.Pictures);
        Assert.Equal(("implement", 1, "c1", true), (picture.StepId, picture.Attempt, picture.Commit, picture.WorkChanged));
        Assert.Equal(390, picture.Look!.Width);
        Assert.Equal(1, summary.OtherPictures);
    }

    [Fact]
    public void A_task_with_no_pictures_and_no_review_has_neither()
    {
        var summary = Summed(Start("implement", onto: "c0"), End("implement", commit: "c1"), new GateOpened { StepId = "approve" });

        Assert.Empty(summary.Pictures);
        Assert.Equal(0, summary.OtherPictures);
        Assert.Empty(summary.Reviews);
        Assert.Empty(summary.Checks);
    }

    [Fact]
    public void A_reviews_earlier_verdict_is_not_given_as_its_latest()
    {
        var summary = Summed(
            Start("review"),
            Report("review", findings: new Finding(FindingKind.ToFix, "old", "")),
            End("review", succeeded: false),
            Start("review", attempt: 2),
            End("review", attempt: 2));

        var review = Assert.Single(summary.Reviews);
        Assert.Equal((2, Judgement.Passed), (review.Number, review.Judgement));
        Assert.Empty(summary.Unsettled);
    }

    [Fact]
    public void A_held_attempt_says_nothing_until_it_has_run_again()
    {
        TaskEvent[] held =
        [
            Start("review"),
            Report("review", shown: ["a.png"], findings: new Finding(FindingKind.ToFix, "old", "")),
            new StepHeld { StepId = "review", Attempt = 1 },
        ];

        var waiting = Summed(held);
        Assert.Null(Assert.Single(waiting.Reviews).Judgement);
        Assert.Empty(waiting.Unsettled);
        Assert.Empty(waiting.Pictures);

        var again = Summed([.. held, Start("review"), End("review", succeeded: false)]);
        Assert.Equal(Judgement.Failed, Assert.Single(again.Reviews).Judgement);
        Assert.Empty(again.Pictures);
    }

    [Fact]
    public void An_attempt_salon_failed_is_not_done_on_its_authors_word_and_its_pictures_have_no_known_commit()
    {
        var summary = Summed(
            Start("implement", onto: "c0"),
            Looked("implement", "a.png"),
            Report("implement", ReportVerdict.Done, ["a.png"]),
            End("implement", succeeded: false));

        Assert.Equal(Judgement.Failed, summary.Work!.Judgement);
        var picture = Assert.Single(summary.Pictures);
        Assert.Null(picture.Commit);
        Assert.Null(picture.WorkChanged);
    }
}
