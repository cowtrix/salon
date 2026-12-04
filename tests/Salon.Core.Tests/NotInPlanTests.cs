namespace Salon.Core.Tests;

public class NotInPlanTests
{
    private static TaskState Fold(string? plan, params TaskEvent[] events) => TaskState.Fold(
        new TaskEvent[] { new TaskStarted { TaskId = "t", WorkflowId = "plan", BaseCommit = "base", TaskBranch = "salon/t", WritesPlan = plan } }
            .Concat(events)
            .Select((e, i) => e with { Seq = i + 1 }));

    private static StepStarted Started(int attempt) => new() { StepId = "plan", Attempt = attempt, BaseCommit = "base" };

    private static StepFinished Finished(int attempt, bool succeeded = true) => new() { StepId = "plan", Attempt = attempt, Succeeded = succeeded };

    // The question is the third event, and so number 3.
    private static QuestionAsked Asked => new() { StepId = "plan", Attempt = 1, Question = "Who?", Blocks = "b" };

    private static QuestionReplied Reply(string text) => new() { Question = 3, Text = text };

    [Fact]
    public void A_reply_is_not_in_the_plan_until_an_attempt_that_began_after_it_succeeds()
    {
        TaskEvent[] before = [Started(1), Asked, Finished(1), Reply("The team.")];

        Assert.Single(Fold("TST-PL-1", before).NotInPlan);
        Assert.Single(Fold("TST-PL-1", [.. before, Started(2)]).NotInPlan);
        Assert.Single(Fold("TST-PL-1", [.. before, Started(2), Finished(2, succeeded: false)]).NotInPlan);
        Assert.Empty(Fold("TST-PL-1", [.. before, Started(2), Finished(2)]).NotInPlan);
    }

    [Fact]
    public void A_reply_made_while_an_attempt_runs_is_not_in_the_plan_when_it_succeeds()
    {
        Assert.Single(Fold("TST-PL-1", Started(1), Asked, Finished(1), Started(2), Reply("Late."), Finished(2)).NotInPlan);
    }

    [Fact]
    public void A_recorded_reply_is_in_the_plan_and_its_commit_is_the_head_and_a_follow_up_is_not()
    {
        var state = Fold("TST-PL-1", Started(1), Asked, Finished(1), Reply("The team."), new QuestionRecorded { Question = 3, Commit = "written" }, Reply("And more."));

        Assert.Equal("written", state.Head);
        Assert.Equal("And more.", Assert.IsType<QuestionReplied>(Assert.Single(state.NotInPlan)).Text);
    }

    [Fact]
    public void A_task_that_writes_no_plan_has_nothing_that_is_not_in_it()
    {
        Assert.Empty(Fold(null, Started(1), Asked, Finished(1), Reply("The team.")).NotInPlan);
    }
}
