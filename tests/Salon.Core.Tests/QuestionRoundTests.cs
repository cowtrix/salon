using Salon.Core;

namespace Salon.Core.Tests;

public class QuestionRoundTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private static readonly Step Plan = new() { Id = "plan", Kind = StepKind.Author, Role = "Write the plan.", WriteScope = ["docs/salon/plans/**"] };

    private static readonly string[] Tools = [CannotDo.Tool, Questions.Ask, Questions.Choose];

    private static readonly IReadOnlyList<ForkOption> Two = [new("a", "One table", "here", "little"), new("b", "Two tables", "there", "much")];

    private static TaskState State(params TaskEvent[] events) =>
        TaskState.Fold([new TaskStarted { TaskId = "t", WorkflowId = Plans.Workflow, BaseCommit = "c", TaskBranch = "sal/tk-1", Seq = 1 }, .. events]);

    private static QuestionAsked Asked(long seq, int attempt, string step = "plan") =>
        new() { Seq = seq, At = At, StepId = step, Attempt = attempt, Question = $"Question at {seq}?", Background = "Some background.", Blocks = "Step b" };

    private static string Prompt(TaskState state, int attempt, Step? step = null) => PromptBuilder.Build(step ?? Plan, attempt, state, [], tools: Tools);

    [Fact]
    public void A_move_kept_and_not_recorded_counts_against_a_later_one_and_once_recorded_is_not_kept()
    {
        var state = State(Asked(4, 1));
        var kept = new QuestionWithdrawn { Question = 4, By = "sean", At = At, KeptAs = "one" };
        Assert.Null(Questions.ReplyRefusal(state, 4, "Me.", null));

        var counted = state.WithKept([kept]);

        Assert.NotNull(Questions.ReplyRefusal(counted, 4, "Me.", null));
        Assert.NotNull(Questions.WithdrawRefusal(counted, 4));
        Assert.Empty(state.Apply(kept with { Seq = 5 }).NotRecordedOf([kept]));
    }

    [Fact]
    public void A_step_that_has_asked_in_two_attempts_is_still_told_it_may_ask()
    {
        Assert.Contains("## Asking the person", Prompt(State(Asked(2, 1), Asked(3, 2)), 3), StringComparison.Ordinal);
    }

    [Fact]
    public void A_step_that_runs_again_is_given_each_of_its_questions_with_what_the_person_said_who_said_it_and_when()
    {
        var state = State(
            Asked(2, 1),
            new ChoicesOffered { Seq = 3, At = At, StepId = "plan", Attempt = 1, Fork = "Which tables?", Options = Two, Elevated = "a", Why = "smaller" },
            Asked(4, 1),
            Asked(5, 1),
            Asked(6, 1, step: "other"),
            new QuestionReplied { Seq = 7, At = At.AddDays(1), Question = 2, Text = "The team,\nand me.", By = "sean" },
            new QuestionReplied { Seq = 8, At = At.AddDays(1), Question = 2, Text = "Also the auditors.", By = "sean" },
            new QuestionReplied { Seq = 9, At = At.AddDays(1), Question = 3, Option = "b", Text = "Keep history apart.", By = "sean" },
            new QuestionWithdrawn { Seq = 10, At = At.AddDays(1), Question = 4, By = "sean" });

        var prompt = Prompt(state, 2);

        Assert.Contains("## What you asked, and what the person said", prompt, StringComparison.Ordinal);
        Assert.Contains("### Question 2\n\n~~~\nQuestion at 2?\n~~~", prompt, StringComparison.Ordinal);
        Assert.Contains("sean, 2026-12-02, said:\n~~~\nThe team,\nand me.\n~~~", prompt, StringComparison.Ordinal);
        Assert.Contains("Also the auditors.", prompt, StringComparison.Ordinal);
        Assert.Contains("- a: One table. Leads to: here. To undo: little. You elevated it.", prompt, StringComparison.Ordinal);
        Assert.Contains("sean, 2026-12-02, took option b, Two tables, and said:\n~~~\nKeep history apart.\n~~~", prompt, StringComparison.Ordinal);
        Assert.Contains("sean withdrew it, 2026-12-02.", prompt, StringComparison.Ordinal);
        Assert.Contains("### Question 5", prompt, StringComparison.Ordinal);
        Assert.Contains("No answer yet.", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("Question 6", prompt, StringComparison.Ordinal);
        Assert.True(prompt.IndexOf("### Question 2", StringComparison.Ordinal) < prompt.IndexOf("### Question 3", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(2026, 12, 3, 8, 10, "2026-12-03")]
    [InlineData(2026, 12, 2, 18, -8, "2026-12-02")]
    public void An_answer_is_dated_by_the_offset_it_was_recorded_with_to_the_planner_and_to_its_reviewer(int year, int month, int day, int hour, int offset, string date)
    {
        var at = new DateTimeOffset(year, month, day, hour, 30, 0, TimeSpan.FromHours(offset));
        Assert.NotEqual(at.Day, at.UtcDateTime.Day);
        var state = State(
            Asked(2, 1),
            Asked(3, 1),
            new QuestionReplied { Seq = 4, At = at, Question = 2, Text = "The team.", By = "sean" },
            new QuestionWithdrawn { Seq = 5, At = at, Question = 3, By = "sean" });
        var review = new Step { Id = "review", Kind = StepKind.Verify, Role = "Review.", Verifies = ["plan"] };

        foreach (var prompt in new[] { Prompt(state, 2), PromptBuilder.Build(review, 1, state, [], "change.diff") })
        {
            Assert.Contains($"sean, {date}, said:", prompt, StringComparison.Ordinal);
            Assert.Contains($"sean withdrew it, {date}.", prompt, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("SAL-PL-1", "", true)]
    [InlineData("SAL-PL-1", Desk.Dispatcher, false)]
    [InlineData(null, "", false)]
    public void The_request_is_dated_only_for_a_planning_task_the_person_started_themselves(string? writes, string dispatchedBy, bool dated)
    {
        var state = TaskState.Fold([new TaskStarted { TaskId = "t", WorkflowId = Plans.Workflow, BaseCommit = "c", TaskBranch = "sal/tk-1", Description = "Plan it.", WritesPlan = writes, DispatchedBy = dispatchedBy, At = At, Seq = 1 }]);

        Assert.Equal(dated, Prompt(state, 1).Contains("2026-12-01:\n\n> Plan it.\n", StringComparison.Ordinal));
        Assert.Equal(dated, Prompt(state, 1).Contains("2026-12-01", StringComparison.Ordinal));
    }

    [Fact]
    public void A_first_attempt_and_a_step_that_never_asked_are_told_of_no_answers()
    {
        Assert.DoesNotContain("## What you asked", Prompt(State(), 1), StringComparison.Ordinal);
        Assert.DoesNotContain("## What you asked", Prompt(State(Asked(2, 2)), 2), StringComparison.Ordinal);
    }
}
