using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

// Each needs a real command: one that outlasts a real timeout, or one that prints what its process was given.
[Trait("Tier", "process")]
public class ToolsShellTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    private static readonly string Slow = OperatingSystem.IsWindows() ? "ping -n 61 127.0.0.1 > nul" : "sleep 60";

    [Fact]
    public async Task A_call_past_the_longest_time_is_stopped_and_says_so()
    {
        using var repo = new SimulatedTestRepo(DefaultConfig with { Tools = new ToolsConfig { Test = new ToolCommand { Command = Slow } } });
        var attempt = Passing with { ToolCalls = [new FakeToolCall { Tool = "test" }] };
        var driver = repo.Driver(new FakeProvider(Script(attempt)));
        driver.ToolTimeout = TimeSpan.FromSeconds(1);

        var result = await driver.StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        var finished = Assert.Single(events.OfType<ToolCallFinished>());
        Assert.Equal(ToolCallFinished.TimedOut, finished.End);
        Assert.InRange(finished.DurationMs, 900, 45_000);
        Assert.Contains(
            events.OfType<AgentOutput>().Where(o => o.Kind == "text").Select(o => o.Text),
            t => t.Contains("the longest a tool call may run"));
    }

    [Fact]
    public async Task A_check_does_not_inherit_salons_own_switches_either()
    {
        var config = DefaultConfig with
        {
            Checks = new Dictionary<string, string>
            {
                ["build"] = OperatingSystem.IsWindows() ? "echo [%SALON_CHECK_TEST%]" : "echo [$SALON_CHECK_TEST]",
                ["test"] = PassingTest,
            },
        };
        using var repo = new SimulatedTestRepo(config);
        Environment.SetEnvironmentVariable("SALON_CHECK_TEST", "leaked");
        try
        {
            var result = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());

            Assert.DoesNotContain("leaked", repo.Events(result.TaskId).OfType<CheckResult>().First().Output);
        }
        finally
        {
            Environment.SetEnvironmentVariable("SALON_CHECK_TEST", null);
        }
    }
}
