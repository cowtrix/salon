using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

[Trait("Tier", "process")]
public class RightsGrantDriverTests
{
    private static readonly StepRight WebRead = new() { Name = "web-read", Hosts = ["docs.example.com"] };

    private static Workflow With(Workflow flow, string stepId, params StepRight[] rights) =>
        flow with { Steps = [.. flow.Steps.Select(s => s.Id == stepId ? s with { Rights = rights } : s)] };

    [Fact]
    public async Task A_step_holding_rights_appends_the_grant_at_each_start_and_other_steps_append_nothing()
    {
        using var repo = new TestRepo(TestRepo.DefaultConfig with { Rights = new RightsConfig { WebRead = new WebReadConfig { Hosts = ["docs.example.com"] } } });
        var flow = With(Templates.Load("reviewed"), "implement", WebRead);

        var result = await repo.Driver(new FakeProvider(Script(Failing, Passing))).StartAsync(flow, new TaskOptions());

        var events = repo.Events(result.TaskId);
        var granted = events.OfType<RightsGranted>().ToList();
        Assert.Equal([("implement", 1), ("implement", 2)], granted.Select(g => (g.StepId, g.Attempt)));
        Assert.All(granted, g =>
        {
            var right = Assert.Single(g.Rights);
            Assert.Equal("web-read", right.Name);
            Assert.Equal(WebRead.Hosts, right.Hosts);
        });
        foreach (var g in granted)
        {
            var before = events.Last(e => e is StepStarted s && s.StepId == g.StepId && s.Attempt == g.Attempt);
            Assert.True(before.Seq < g.Seq);
        }
    }

    [Fact]
    public async Task A_workflow_with_no_rights_appends_no_grant()
    {
        using var repo = new TestRepo();

        var result = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("direct"), new TaskOptions());

        Assert.Empty(repo.Events(result.TaskId).OfType<RightsGranted>());
    }
}
