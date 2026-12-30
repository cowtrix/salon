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

    private static int Count(string text, string part) => text.Split(part).Length - 1;

    private IRenderedComponent<TaskFacts> RenderFacts(TaskView task) =>
        Render<TaskFacts>(p => p.Add(x => x.Task, task).Add(x => x.Folder, FakeFeed.DemoPath));

    [Fact]
    public void A_long_branch_is_clipped_in_the_closed_summary_and_shown_once_and_whole_when_open()
    {
        var branch = "salon/" + new string('b', 120) + "-end";
        var task = Samples.AtGate("t-1") with { TaskBranch = branch };
        var cut = RenderFacts(task);
        Assert.Equal(branch, cut.Find("summary code").TextContent);

        cut.Find("summary").Click();

        Assert.Equal(1, Count(cut.Markup, branch));
        Assert.Equal(branch, cut.Find("code.branch").TextContent);
        Assert.Empty(cut.FindAll("summary code"));
        Assert.Equal("Collapse task facts", cut.Find("summary").GetAttribute("aria-label"));
        Assert.Equal(1, Count(cut.Markup, task.WorkflowId));
        Assert.Equal(1, Count(cut.Markup, "Started"));
    }

    [Fact]
    public void A_waiting_tasks_place_and_branch_are_in_the_closed_line_and_shown_once_when_open()
    {
        var cut = RenderFacts(Samples.AtGate("t-1") with { Queued = new MergeWait("release-9", 2, 3) });
        Assert.Contains("2 of 3", cut.Find("summary").TextContent);
        Assert.Contains("release-9", cut.Find("summary").TextContent);

        cut.Find("summary").Click();

        Assert.Equal(1, Count(cut.Markup, "2 of 3"));
        Assert.Equal(1, Count(cut.Markup, "release-9"));
    }

    [Fact]
    public void A_task_with_no_branch_shows_no_value_once_for_it_when_open()
    {
        var cut = RenderFacts(Samples.AtGate("t-1") with { TaskBranch = null });
        cut.Find("summary").Click();

        Assert.Equal(Format.NoValue, cut.Find("code.branch").TextContent);
        Assert.Single(cut.FindAll("code.branch"));
    }

    [Fact]
    public void Facts_updated_by_the_feed_while_open_stay_open_with_each_value_once()
    {
        var task = Samples.AtGate("t-1");
        var cut = RenderFacts(task);
        cut.Find("summary").Click();

        cut.Render(p => p.Add(x => x.Task, task with { EventCount = task.EventCount + 1 }));

        Assert.True(IsOpen(cut));
        Assert.Equal(1, Count(cut.Markup, task.TaskBranch!));
        Assert.Equal(1, Count(cut.Markup, "Started"));
    }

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
