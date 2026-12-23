namespace Salon.Core.Tests;

public class LatestTestsTests
{
    private static readonly DateTimeOffset Noon = new(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);
    private const string Failed = "Failed!  - Failed:     1, Passed:     3, Skipped:     0, Total:     4, Duration: 1 s - X.dll";
    private const string Passed = "Passed!  - Failed:     0, Passed:     4, Skipped:     0, Total:     4, Duration: 1 s - X.dll";

    private static readonly SalonConfig Config = SalonJson.ParseConfig("""{ "checks": { "test": { "run": "dotnet test", "reads": "dotnet-test" } } }""");

    private static TaskView Build(params TaskEvent[] after) =>
        TaskView.Build("r", Workflows.WithLoops(),
        [
            new TaskStarted { TaskId = "r", WorkflowId = "test", BaseCommit = "c0", TaskBranch = "salon/r", Seq = 1, At = Noon },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Seq = 2, At = Noon },
            .. after,
        ], Config);

    private static TaskEvent[] Call(long seq, int minute, string output) =>
    [
        new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "test", Seq = seq, At = Noon.AddMinutes(minute) },
        new ToolCallFinished { StepId = "implement", Attempt = 1, Call = seq, ExitCode = output == Passed ? 0 : 1, Output = output, Seq = seq + 1, At = Noon.AddMinutes(minute) },
    ];

    private static TaskEvent[] Check(long seq, int minute, string output) =>
    [
        new StepStarted { StepId = "check", Attempt = 1, BaseCommit = "c0", Seq = seq, At = Noon.AddMinutes(minute) },
        new CheckResult { StepId = "check", Attempt = 1, Name = "test", ExitCode = output == Passed ? 0 : 1, Output = output, Seq = seq + 1, At = Noon.AddMinutes(minute) },
    ];

    [Fact]
    public void The_latest_tests_of_a_task_are_those_of_a_call_where_only_a_call_ran_tests()
    {
        var task = Build(Call(3, 1, Failed));

        Assert.Equal(ReportEnd.Failed, task.LatestTests!.End);
        Assert.Equal(ReportEnd.Failed, task.Steps.Single(s => s.Step.Id == "implement").Attempts[0].LatestTests!.End);
    }

    [Fact]
    public void The_latest_tests_of_a_task_are_those_of_a_check_where_only_a_check_ran_tests()
    {
        var task = Build(Check(3, 1, Passed));

        Assert.Equal(ReportEnd.Passed, task.LatestTests!.End);
        Assert.Null(task.Steps.Single(s => s.Step.Id == "check").Attempts[0].LatestTests);
    }

    [Fact]
    public void The_latest_tests_of_a_task_are_the_later_of_a_call_and_a_check()
    {
        Assert.Equal(ReportEnd.Passed, Build([.. Call(3, 1, Failed), .. Check(5, 2, Passed)]).LatestTests!.End);
        Assert.Equal(ReportEnd.Failed, Build([.. Call(3, 3, Failed), .. Check(5, 2, Passed)]).LatestTests!.End);
    }

    [Fact]
    public void A_task_that_ran_no_tests_has_no_latest_tests()
    {
        Assert.Null(Build().LatestTests);
    }

    [Fact]
    public void An_attempt_has_a_queued_call_only_while_a_call_waits_for_resources()
    {
        var started = new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "test", Seq = 3, At = Noon };
        var queued = new ResourceQueued { StepId = "implement", Attempt = 1, Call = 3, Place = 1, Total = 2, Seq = 4, At = Noon };
        var granted = new ResourceGranted { StepId = "implement", Attempt = 1, Call = 3, Seq = 5, At = Noon };

        Assert.True(Build(started, queued).Steps.Single(s => s.Step.Id == "implement").Attempts[0].HasQueuedCall);
        Assert.False(Build(started, queued, granted).Steps.Single(s => s.Step.Id == "implement").Attempts[0].HasQueuedCall);
    }
}
