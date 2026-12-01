using Salon.Core;

namespace Salon.Core.Tests;

public class QuestionThreadTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private static readonly IReadOnlyList<ForkOption> Two = [new("a", "One", "here", "little"), new("b", "Two", "there", "much")];

    private static TaskState State(params TaskEvent[] events) =>
        TaskState.Fold([new TaskStarted { TaskId = "t", WorkflowId = Plans.Workflow, BaseCommit = "c", TaskBranch = "sal/tk-1", Seq = 1 }, .. events]);

    private static QuestionAsked Asked(long seq) => new() { Seq = seq, At = At, StepId = "plan", Attempt = 1, Question = "Who?", Blocks = "Step b" };

    private static ChoicesOffered Offered(long seq, bool meanwhile = false) =>
        new() { Seq = seq, At = At, StepId = "plan", Attempt = 1, Fork = "Which?", Options = Two, Elevated = meanwhile ? "a" : null, Why = meanwhile ? "smaller" : "", ProceedsMeanwhile = meanwhile };

    private static QuestionReplied Reply(long question, string text, string? option = null) => new() { Question = question, Text = text, Option = option, By = "sean", At = At.AddMinutes(1) };

    [Fact]
    public void A_question_answered_or_withdrawn_no_longer_blocks_and_its_thread_holds_what_was_said()
    {
        var state = State(Asked(2), Offered(3), Asked(4), Reply(2, "Me."), Reply(2, "And you."), new QuestionWithdrawn { Question = 4, By = "sean" });

        Assert.Equal([3L], state.Unanswered.Select(q => q.Seq));
        var threads = state.Threads;
        Assert.Equal([2L, 3L, 4L], threads.Select(t => t.Number));
        Assert.Equal((false, 2, (QuestionWithdrawn?)null), (threads[0].Open, threads[0].Replies.Count, threads[0].Withdrawn));
        Assert.True(threads[1].Open);
        Assert.Equal((false, 0), (threads[2].Open, threads[2].Replies.Count));
        Assert.NotNull(threads[2].Withdrawn);
    }

    [Fact]
    public void The_option_taken_is_the_first_reply_that_took_one()
    {
        var thread = State(Offered(2), Reply(2, "", "b"), Reply(2, "Because it is smaller.")).Threads.Single();

        Assert.Equal("b", thread.Taken);
        Assert.Null(State(Offered(2), Reply(2, "Neither.")).Threads.Single().Taken);
    }

    [Theory]
    [InlineData(9, "Me.", null, "no question 9")]
    [InlineData(2, "", null, "Reply in words.")]
    [InlineData(3, "", null, "Take an option, or reply in words.")]
    [InlineData(2, "Me.", "a", "has no options")]
    [InlineData(3, "", "z", "no option 'z'. Its options are a, b")]
    [InlineData(2, "Me.\u0007", null, "control character")]
    public void A_reply_without_what_it_needs_is_refused(long number, string text, string? option, string why)
    {
        var refusal = Questions.ReplyRefusal(State(Asked(2), Offered(3)), number, text, option);

        Assert.NotNull(refusal);
        Assert.Contains(why, refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void A_reply_may_not_be_longer_than_any_text_of_a_question()
    {
        var state = State(Asked(2));

        Assert.Null(Questions.ReplyRefusal(state, 2, new string('x', Questions.Longest), null));
        Assert.Contains("at most", Questions.ReplyRefusal(state, 2, new string('x', Questions.Longest + 1), null), StringComparison.Ordinal);
    }

    [Fact]
    public void An_answered_question_takes_words_that_follow_it_up_and_no_option()
    {
        var state = State(Offered(3), Reply(3, "", "a"));

        Assert.Null(Questions.ReplyRefusal(state, 3, "And quickly.", null));
        Assert.Contains("is answered. Follow it up in words.", Questions.ReplyRefusal(state, 3, "", "b"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_withdrawn_question_takes_no_reply_and_only_an_open_one_is_withdrawn()
    {
        var state = State(Asked(2), Asked(3), Asked(4), new QuestionWithdrawn { Question = 2 }, Reply(3, "Me."));

        Assert.Contains("was withdrawn", Questions.ReplyRefusal(state, 2, "Late.", null), StringComparison.Ordinal);
        Assert.Contains("withdrawn already", Questions.WithdrawRefusal(state, 2), StringComparison.Ordinal);
        Assert.Contains("is answered", Questions.WithdrawRefusal(state, 3), StringComparison.Ordinal);
        Assert.Contains("no question 5", Questions.WithdrawRefusal(state, 5), StringComparison.Ordinal);
        Assert.Null(Questions.WithdrawRefusal(state, 4));
    }

    [Fact]
    public void The_questions_of_a_task_that_has_ended_are_closed()
    {
        var state = State(Asked(2), new TaskFinished { Outcome = TaskOutcome.Escalated });

        Assert.Contains("has ended", Questions.ReplyRefusal(state, 2, "Me.", null), StringComparison.Ordinal);
        Assert.Contains("has ended", Questions.WithdrawRefusal(state, 2), StringComparison.Ordinal);
    }

    [Fact]
    public void Replies_and_withdrawals_are_read_back_from_the_log_as_written()
    {
        TaskEvent[] written = [Reply(2, "Me.", "a"), new QuestionWithdrawn { Question = 3, By = "sean", At = At }];

        var read = written.Select(e => SalonJson.ParseEvent(SalonJson.SerializeEvent(e))).ToList();

        Assert.Equal(written, read);
        Assert.DoesNotContain("option", SalonJson.SerializeEvent(Reply(2, "Me.")), StringComparison.Ordinal);
    }
}
