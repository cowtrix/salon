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
    public void A_round_is_an_attempt_that_asked_and_a_step_asks_in_two_unless_its_limit_says_otherwise()
    {
        var state = State(Asked(2, 1), Asked(3, 1), Asked(4, 3));

        Assert.Equal([1, 2, 2, 3], new[] { 1, 2, 3, 4 }.Select(a => Questions.Round(state, Plan, a)));
        Assert.Null(Questions.NoMore(state, Plan, 2));
        Assert.Null(Questions.NoMore(state, Plan, 3));
        Assert.Contains("asked in 2 rounds", Questions.NoMore(state, Plan, 4), StringComparison.Ordinal);
        Assert.Contains("\"Open\"", Questions.NoMore(state, Plan, 4), StringComparison.Ordinal);
        Assert.NotNull(Questions.NoMore(state, Plan with { Limit = 1 }, 2));
        Assert.Null(Questions.NoMore(state, Plan with { Limit = 3 }, 4));
        Assert.Null(Questions.NoMore(State(Asked(2, 1, step: "other"), Asked(3, 2, step: "other")), Plan, 3));
    }

    [Fact]
    public void The_text_on_asking_says_which_round_this_is_and_how_many_there_are()
    {
<<<<<<< c0b7520c09f9242fa6829f139fe50e18d43b2d7a
        Assert.Contains("2 rounds", Prompt(State(), 1), StringComparison.Ordinal);
        Assert.Contains("round 1", Prompt(State(), 1), StringComparison.Ordinal);
        Assert.Contains("round 2", Prompt(State(Asked(2, 1)), 2), StringComparison.Ordinal);
=======
        string Told(string round) => Texts.Fill("questions", new Dictionary<string, string> { ["ask"] = Questions.Ask, ["choose"] = Questions.Choose, ["rounds"] = "2", ["round"] = round });

        Assert.Contains(Told("1"), Prompt(State(), 1), StringComparison.Ordinal);
        Assert.Contains(Told("2"), Prompt(State(Asked(2, 1)), 2), StringComparison.Ordinal);
>>>>>>> da11826de4bef06257d4efbd3ec230dfbe02f37e
    }

    [Fact]
    public void Once_its_rounds_are_used_the_step_is_told_to_ask_nothing_more_and_put_what_is_undecided_under_open()
    {
        var prompt = Prompt(State(Asked(2, 1), Asked(3, 2)), 3);

        Assert.Contains("## No more questions", prompt, StringComparison.Ordinal);
        Assert.Contains("2 rounds", prompt, StringComparison.Ordinal);
        // The heading of the plan's document an undecided thing goes under.
        Assert.Contains("\"Open\"", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("## Asking the person", prompt, StringComparison.Ordinal);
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

    [Fact]
    public void A_limit_of_rounds_is_for_an_author_and_is_at_least_one()
    {
        Workflow Of(Step step) => new()
        {
            Id = Plans.Workflow,
            Steps = [step, new Step { Id = "review", Kind = StepKind.Verify, Role = "r", Model = "other", Verifies = [step.Id] }, new Step { Id = "approve", Kind = StepKind.HumanGate }],
        };

        Assert.DoesNotContain(Validator.Validate(Of(Plan with { Limit = 3 })), v => v.Message.Contains("limit", StringComparison.Ordinal));
        Assert.Contains(Validator.Validate(Of(Plan with { Limit = 0 })), v => v.Code == Validator.Structure && v.Message.Contains("at least 1", StringComparison.Ordinal));
        Assert.Contains(Validator.Validate(Of(Plan) with { Steps = [Plan, new Step { Id = "review", Kind = StepKind.Verify, Role = "r", Verifies = ["plan"], Limit = 2 }, new Step { Id = "approve", Kind = StepKind.HumanGate }] }),
            v => v.Code == Validator.Structure && v.Message.Contains("only an author may", StringComparison.Ordinal));
        Assert.Equal(3, SalonJson.ParseWorkflow(SalonJson.Serialize(Of(Plan with { Limit = 3 }))).Steps[0].Limit);
        Assert.DoesNotContain("limit", SalonJson.Serialize(Of(Plan)), StringComparison.OrdinalIgnoreCase);
    }
}
