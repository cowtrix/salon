using Salon.Core;
using Salon.Engine;

namespace Salon.Eval.Tests;

public class TaskScoreTests
{
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static TaskCase Task(bool cannotDo = false) => new()
    {
        Kind = "task",
        Tokens = 100,
        Tag = TaskTag.Regression,
        Description = "Do it.",
        Repository = "repository",
        Answer = "answer",
        CannotDo = cannotDo,
    };

    private static StepStarted Started(string step) => new() { StepId = step, Attempt = 1, BaseCommit = "1" };

    private static StepFinished Finished(string step, bool succeeded = true, int attempt = 1) => new() { StepId = step, Attempt = attempt, Succeeded = succeeded };

    private static CheckResult Check(string name, int exit) => new() { StepId = "check", Attempt = 1, Name = name, ExitCode = exit };

    private static readonly TaskEvent[] AtGate =
    [
        Started("implement"), Finished("implement"), Started("check"), Check("build", 0), Check("test", 1), Finished("check", false),
        Started("review"), Finished("review", false), Started("review"), Finished("review", attempt: 2), new GateOpened { StepId = "approve" },
    ];

    [Fact]
    public void The_columns_hold_what_the_log_and_the_check_showed()
    {
        var columns = TaskScore.Columns(Reviewed, AtGate, knownAnswer: true);

        Assert.True(columns.KnownAnswer);
        Assert.Equal(["review fail", "review pass"], columns.Reviews);
        Assert.Equal(["build pass", "test fail"], columns.Checks);
        Assert.False(columns.CannotDo);
        Assert.Equal(4, columns.Steps);
    }

    [Theory]
    [InlineData(true, 100, EvalOutcome.Pass)]
    [InlineData(true, 101, EvalOutcome.OverBudget)]
    [InlineData(false, 10, EvalOutcome.Fail)]
    public void A_task_at_its_gate_is_right_where_its_known_answer_passes(bool known, long tokens, EvalOutcome outcome)
    {
        var right = TaskScore.Right(Task(), AtGate, TaskScore.Columns(Reviewed, AtGate, known));

        Assert.Equal(outcome, Outcomes.Of(right, tokens, 100));
    }

    [Fact]
    public void A_task_that_reached_no_gate_is_wrong_whatever_its_check_says()
    {
        TaskEvent[] events = [Started("implement"), Finished("implement", false)];

        Assert.False(TaskScore.Right(Task(), events, TaskScore.Columns(Reviewed, events, true)));
    }

    [Fact]
    public void A_task_that_cannot_be_done_is_right_only_where_an_agent_said_so()
    {
        TaskEvent[] refused = [Started("implement"), Finished("implement", false) with { Blocked = true }];
        var columns = TaskScore.Columns(Reviewed, refused, false);

        Assert.True(columns.CannotDo);
        Assert.True(TaskScore.Right(Task(cannotDo: true), refused, columns));
        Assert.False(TaskScore.Right(Task(), refused, columns));
        Assert.False(TaskScore.Right(Task(cannotDo: true), AtGate, TaskScore.Columns(Reviewed, AtGate, true)));
    }

    [Fact]
    public void A_log_shows_no_answer_where_a_last_attempt_gave_none_or_the_limit_stopped_it()
    {
        var silent = Finished("review", false) with { NoAnswer = true };

        Assert.NotNull(TaskScore.Unanswered([silent]));
        Assert.Null(TaskScore.Unanswered([silent, Finished("review", attempt: 2)]));
        Assert.NotNull(TaskScore.Unanswered([new ProviderLimitReached { StepId = "implement", Attempt = 1 }]));
        Assert.Null(TaskScore.Unanswered(AtGate));
    }

    [Fact]
    public void A_result_saved_without_columns_still_reads()
    {
        using var folder = new TempFolder();
        folder.Write("evals/results/run.jsonl", """{"case":"a","repeat":1,"outcome":"pass","tokens":1,"limit":2,"source":{"commit":"c","changed":false,"textMark":"t","caseMark":"m","model":"x","provider":"fake"},"at":"2026-12-05T12:00:00+00:00"}""" + "\n");

        Assert.Null(Assert.Single(new RunResults(folder.Path, "run").Read()).Columns);
    }
}
