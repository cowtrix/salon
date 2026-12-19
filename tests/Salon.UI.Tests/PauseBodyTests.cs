using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class PauseBodyTests : BunitContext
{
    public PauseBodyTests()
    {
        var feed = new FakeFeed();
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddWorld(feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<TaskDetail> Held(TaskView task)
    {
        var world = WorldView.Of([new WorldRepository(task.Repository) { Paused = [PauseNode.Repository] }], [task]);
        return Render<TaskDetail>(p => p.Add(x => x.Task, task).Add(x => x.Node, world.Find(WorldView.TaskNodeId(task.Repository, task.TaskId))));
    }

    [Fact]
    public void The_body_of_a_held_task_that_nothing_drives_does_not_call_it_stalled()
    {
        const string Id = "20261219-0900-reviewed";
        var task = Samples.Build(Id, [.. Samples.ToTheGate(Id)[..3]]) with { DrivenBy = null };
        Assert.True(task.Stalled);

        var body = Held(task);

        Assert.Contains("Paused", body.Markup);
        Assert.DoesNotContain("Stalled", body.Markup);
    }

    [Fact]
    public void The_body_of_a_held_task_over_budget_does_not_say_so()
    {
        var body = Held(Samples.OverBudget());

        Assert.Contains("Paused", body.Markup);
        Assert.DoesNotContain("Over budget", body.Markup);
        Assert.Empty(body.FindAll(".banner.escalated"));
    }
}
