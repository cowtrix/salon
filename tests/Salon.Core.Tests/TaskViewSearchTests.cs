namespace Salon.Core.Tests;

public class TaskViewSearchTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 25, 9, 0, 0, TimeSpan.Zero);

    private static readonly Workflow Reviewed = new()
    {
        Id = "w",
        Steps =
        [
            new Step { Id = "implement", Kind = StepKind.Author },
            new Step { Id = "check", Kind = StepKind.Check, Checks = ["test"] },
            new Step { Id = "review", Kind = StepKind.Verify },
            new Step { Id = "approve", Kind = StepKind.HumanGate },
        ],
    };

    // Each row is how a search that was sent ended; null is one whose end was never recorded.
    [Theory]
    [InlineData(ToolCallFinished.Completed)]
    [InlineData(ToolCallFinished.Failed)]
    [InlineData(ToolCallFinished.Stopped)]
    [InlineData(null)]
    public void A_search_that_was_sent_is_counted_however_it_ended(string? end)
    {
        // The search is record 3, which its end names.
        TaskEvent[] ended = end is null ? [] : [new ToolCallFinished { StepId = "implement", Attempt = 1, Call = 3, ExitCode = 0, End = end }];

        var view = Build([Started("implement", 1, "base"), Sent("implement", 1), .. ended]);

        Assert.Single(view.Searches);
    }

    [Fact]
    public void A_refused_search_and_another_tools_call_are_not_counted()
    {
        var view = Build(
        [
            Started("implement", 1, "base"),
            new ToolCallRefused { StepId = "implement", Attempt = 1, Tool = Rights.SearchTool, Reason = "No search key is set." },
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = Rights.FetchTool, Select = ["https://example.com/"] },
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "build" },
        ]);

        Assert.Empty(view.Searches);
    }

    [Fact]
    public void The_searches_of_every_attempt_are_counted_each_at_the_time_it_was_sent_and_stay_without_the_logs()
    {
        var view = Build(
        [
            Started("implement", 1, "base"),
            Sent("implement", 1),
            Finished("implement", 1, true, "aaa"),
            Started("review", 1, "aaa"),
            Finished("review", 1, false),
            Started("implement", 2, "aaa"),
            Sent("implement", 2),
            Sent("implement", 2),
        ]);

        // The task's start is at the scene's start, and each record a minute after the one before.
        DateTimeOffset[] sent = [Start.AddMinutes(2), Start.AddMinutes(7), Start.AddMinutes(8)];
        Assert.Equal(sent, view.Searches);
        Assert.Equal(sent, view.WithoutLogs().Searches);
    }

    private static StepStarted Started(string step, int attempt, string commit) =>
        new() { StepId = step, Attempt = attempt, BaseCommit = commit };

    private static StepFinished Finished(string step, int attempt, bool succeeded, string? commit = null) =>
        new() { StepId = step, Attempt = attempt, Succeeded = succeeded, Commit = commit };

    private static ToolCallStarted Sent(string step, int attempt) =>
        new() { StepId = step, Attempt = attempt, Tool = Rights.SearchTool, Select = ["a query"] };

    // The task's start is record 1, and the events given are numbered from 2.
    private static TaskView Build(TaskEvent[] events)
    {
        TaskEvent[] log =
        [
            new TaskStarted { TaskId = "t1", WorkflowId = "w", BaseCommit = "base", TaskBranch = "salon/t1", Address = "TST-TK-1" },
            .. events,
        ];
        return TaskView.Build("t1", Reviewed, [.. log.Select((e, at) => e with { Seq = at + 1, At = Start.AddMinutes(at) })]);
    }
}
