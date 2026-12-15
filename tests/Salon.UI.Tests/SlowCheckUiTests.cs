using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class SlowCheckUiTests : BunitContext
{
    private const string Passing = "Passed!  - Failed:     0, Passed:    88, Skipped:     0, Total:     88, Duration: 7 m - Demo.Tests.dll (net10.0)";

    private static readonly SalonConfig Config = new()
    {
        Checks = new Dictionary<string, string> { ["test"] = "dotnet test" },
        CheckReaders = new Dictionary<string, string?> { ["test"] = "dotnet-test" },
    };

    public SlowCheckUiTests() => Services.AddSingleton<ITaskFeed>(new FakeFeed());

    private IRenderedComponent<StepDetail> Open(string output, bool runTwice, SlowCheck? slower)
    {
        var task = TaskView.Build(
            "r",
            Samples.Reviewed,
            [
                new TaskStarted { TaskId = "r", WorkflowId = "reviewed", BaseCommit = "c0", TaskBranch = "salon/r", Seq = 1 },
                new StepStarted { StepId = "check", Attempt = 1, BaseCommit = "c0", Seq = 2 },
                new CheckResult
                {
                    StepId = "check", Attempt = 1, Name = "test", ExitCode = 0, Output = output, Seq = 3, Slower = slower,
                    Commit = runTwice ? "c1" : null,
                    Rerun = runTwice ? new CheckRerun { Check = "test", First = "failed", Second = "passed" } : null,
                },
                new StepFinished { StepId = "check", Attempt = 1, Succeeded = true, Result = "checks passed", Seq = 4 },
            ],
            Config);
        return Render<StepDetail>(parameters => parameters.Add(p => p.Step, task.FindStep("check")!));
    }

    [Theory]
    [InlineData(Passing, false)]
    [InlineData(Passing, true)]
    [InlineData("no report here", false)]
    [InlineData("no report here", true)]
    public void A_slower_check_shows_the_time_taken_and_the_usual_time_while_closed(string output, bool runTwice)
    {
        var detail = Open(output, runTwice, new SlowCheck(431_000, 45_000, []));

        var check = detail.Find("details.check");
        Assert.False(check.HasAttribute("open"));
        var line = check.QuerySelector("summary .slower")!.TextContent;
        Assert.Contains("7m 11s", line);
        Assert.Contains("45s", line);
        Assert.Single(detail.FindAll(".slower"));
    }

    [Theory]
    [InlineData(Passing)]
    [InlineData("no report here")]
    public void A_check_that_is_not_slower_has_no_line_of_times(string output)
    {
        var detail = Open(output, runTwice: false, slower: null);

        Assert.Empty(detail.FindAll(".slower"));
        Assert.DoesNotContain("usually", detail.Markup);
    }
}
