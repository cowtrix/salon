using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;
using Salon.UI.World;

namespace Salon.UI.Tests;

public class TaskFactsTests : PlaneContext
{
    [Theory]
    [InlineData(NodeKind.Task)]
    [InlineData(NodeKind.Agent)]
    [InlineData(NodeKind.Attempt)]
    public void The_column_shows_the_summary_once_for_a_task_a_step_and_an_attempt(NodeKind kind)
    {
        Open("review-loop");
        WithCommands();
        Session.Select(World.World.Nodes.First(n => n.Kind == kind).Id);

        var cut = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        Assert.Single(cut.FindAll("details.task-facts > summary"));
    }
}

public class TaskFactsOpenTests : BunitContext
{
    private static bool IsOpen(IRenderedComponent<TaskFacts> cut) => cut.Find("details.task-facts").HasAttribute("open");

    [Fact]
    public void Opened_facts_stay_open_when_the_feed_brings_the_task_again_and_are_closed_for_another_task()
    {
        var task = Samples.AtGate("t-1");
        var cut = Render<TaskFacts>(p => p.Add(x => x.Task, task).Add(x => x.Folder, FakeFeed.DemoPath));

        // A key that works a summary clicks it.
        cut.Find("summary").Click();
        cut.Render(p => p.Add(x => x.Task, task with { EventCount = task.EventCount + 1 }));
        Assert.True(IsOpen(cut));

        cut.Render(p => p.Add(x => x.Task, Samples.AtGate("t-2")));
        Assert.False(IsOpen(cut));
    }
}
