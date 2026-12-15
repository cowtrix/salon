using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class SendReportRunTests
{
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private const string ToFix = """[{ "kind": "to fix", "title": "The total is wrong", "detail": "a.txt line 1\nrounds down." }]""";

    private static FakeAttempt Reporting(FakeAttempt attempt, string findings) =>
        attempt with { ToolCalls = [new FakeToolCall { Tool = AgentReports.Tool, Select = [findings] }] };

    [Fact]
    public async Task The_findings_of_a_failed_review_reach_the_author_that_is_sent_back()
    {
        using var repo = new SimulatedTestRepo();
        var script = Script(Passing);
        script.Steps["review"] = [Reporting(new FakeAttempt { Succeeded = false, Result = "not this" }, ToFix), Reporting(new FakeAttempt(), "[]")];
        var provider = new FakeProvider(script);

        await repo.DriverWithChecks(provider).StartAsync(Reviewed, new TaskOptions { TaskId = "task" });

        var again = provider.Requests.Where(r => r.StepId == "implement").ElementAt(1);
        Assert.Contains("- to fix: The total is wrong\n  a.txt line 1\n  rounds down.", again.Prompt);
        Assert.DoesNotContain("not this", again.Prompt);
        // A pass with nothing found is one that has nothing to say.
        Assert.Equal("pass", repo.Events("task").OfType<StepFinished>().Last(f => f.StepId == "review").Result);
    }
}
