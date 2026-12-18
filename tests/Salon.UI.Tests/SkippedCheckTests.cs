using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class SkippedCheckTests : BunitContext
{
    public SkippedCheckTests() => Services.AddSingleton<ITaskFeed>(new FakeFeed());

    [Fact]
    public void A_skipped_check_is_shown_as_skipped_with_its_reason_and_not_as_passed()
    {
        TaskEvent[] events =
        [
            new TaskStarted { TaskId = "r", WorkflowId = "reviewed", BaseCommit = "c0", TaskBranch = "salon/r" },
            new StepStarted { StepId = "check", Attempt = 1, BaseCommit = "c0" },
            new CheckSkipped { StepId = "check", Attempt = 1, Name = "build" },
            new StepFinished { StepId = "check", Attempt = 1, Succeeded = true },
        ];
        var task = TaskView.Build("r", Samples.Reviewed, [.. events.Select((e, i) => e with { Seq = i + 1 })]);

        var detail = Render<StepDetail>(parameters => parameters.Add(p => p.Step, task.FindStep("check")!));

        var line = detail.Find("p.check");
        Assert.Contains("build", line.TextContent);
        Assert.Contains("skipped: nothing it reads changed", line.TextContent);
        Assert.DoesNotContain("passed", line.ClassList);
    }
}
