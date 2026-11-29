using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

public class RightsGrantDriverTests
{
    private static readonly StepRight WebRead = new() { Name = "web-read", Hosts = ["docs.example.com"] };

    private static Workflow With(Workflow flow, string stepId, params StepRight[] rights) =>
        flow with { Steps = [.. flow.Steps.Select(s => s.Id == stepId ? s with { Rights = rights } : s)] };

    private static Driver DriverOver(SimulatedTestRepo repo)
    {
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        driver.Commands = new TableCommandRunner().Answers("echo ok", 0, "ok").Answers(SimulatedTestRepo.PassingTest, 0, "pass");
        return driver;
    }

    [Fact]
    public async Task A_step_holding_rights_appends_the_grant_once_at_its_start_and_other_steps_append_nothing()
    {
        using var repo = new SimulatedTestRepo(SimulatedTestRepo.DefaultConfig with { Rights = new RightsConfig { WebRead = new WebReadConfig { Hosts = ["docs.example.com"] } } });
        var flow = With(Templates.Load("direct"), "implement", WebRead);

        var result = await DriverOver(repo).StartAsync(flow, new TaskOptions());

        var events = repo.Events(result.TaskId);
        var granted = Assert.Single(events.OfType<RightsGranted>());
        Assert.Equal(("implement", 1), (granted.StepId, granted.Attempt));
        var right = Assert.Single(granted.Rights);
        Assert.Equal("web-read", right.Name);
        Assert.Equal(WebRead.Hosts, right.Hosts);
        var started = events.Last(e => e is StepStarted s && s.StepId == "implement" && s.Attempt == 1);
        Assert.True(started.Seq < granted.Seq);
    }

    [Fact]
    public async Task A_workflow_with_no_rights_appends_no_grant()
    {
        using var repo = new SimulatedTestRepo();

        var result = await DriverOver(repo).StartAsync(Templates.Load("direct"), new TaskOptions());

        Assert.Empty(repo.Events(result.TaskId).OfType<RightsGranted>());
    }
}
