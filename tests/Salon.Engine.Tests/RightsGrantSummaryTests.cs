using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

public class RightsGrantSummaryTests
{
    private static IReadOnlyList<TaskEvent> Log(params TaskEvent[] events)
    {
        var at = new DateTimeOffset(2026, 11, 29, 9, 0, 0, TimeSpan.Zero);
        TaskEvent[] all = [new TaskStarted { TaskId = "r", WorkflowId = "w", BaseCommit = "1111111111", TaskBranch = "salon/r", Budget = 1000 }, .. events];
        return [.. all.Select((e, i) => e with { Seq = i + 1, At = at.AddSeconds(i) })];
    }

    [Fact]
    public void The_summary_names_each_grant_with_its_parameters()
    {
        var summary = SummaryWriter.Write(Log(
            new StepStarted { StepId = "write", Attempt = 1, BaseCommit = "c" },
            new RightsGranted { StepId = "write", Attempt = 1, Rights = [new StepRight { Name = "web-read", Hosts = ["a.example", "b.example"] }, new StepRight { Name = "search" }, new StepRight { Name = "web-read", Any = true }] },
            new StepFinished { StepId = "write", Attempt = 1, Succeeded = true, Result = "r" }), Templates.Load("direct"), new SalonConfig());

        Assert.Contains("## Rights granted\n\n- write attempt 1: `web-read` (a.example, b.example), `search`, `web-read` (any host)\n", summary);
    }

    [Fact]
    public void A_task_with_no_grant_has_no_such_section()
    {
        var summary = SummaryWriter.Write(Log(new StepFinished { StepId = "write", Attempt = 1, Succeeded = true, Result = "r" }), Templates.Load("direct"), new SalonConfig());

        Assert.DoesNotContain("Rights granted", summary);
    }
}
