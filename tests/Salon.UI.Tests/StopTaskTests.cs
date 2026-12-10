using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;
using Salon.UI.Layout;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

public class StopTaskCommandsTests : BunitContext
{
    private readonly FakeCommands _commands = new();

    public StopTaskCommandsTests()
    {
        Services.AddSingleton<ITaskCommands>(_commands);
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<InterveneCommands> Open(TaskView task) =>
        Render<InterveneCommands>(p => p.Add(x => x.Task, task with { Repository = "other" }).Add(x => x.Folder, FakeFeed.DemoPath));

    [Fact]
    public void A_running_task_that_is_being_driven_offers_to_stop_it_and_not_to_resume_it()
    {
        var cut = Open(Samples.Running() with { DrivenBy = 4242 });

        Assert.Equal(["Decline"], cut.FindAll("button").Select(b => b.TextContent));
        Assert.Empty(cut.FindAll("input"));
    }

    [Fact]
    public void Stopping_a_running_task_sends_the_decline_move_with_no_note_and_says_it_was_declined()
    {
        var task = Samples.Running() with { DrivenBy = 4242, Repository = "other" };
        var cut = Open(task);

        cut.Find("button").Click();

        Assert.Equal([("other", task.TaskId, Intervention.GiveUp, "", 0L)], _commands.Intervened);
        Assert.Contains("Declined", cut.Markup);
        Assert.Empty(cut.FindAll("button"));
    }

    [Fact]
    public void Stopping_a_task_that_stalled_sends_the_same_move()
    {
        var task = Samples.Running() with { Repository = "other" };
        var cut = Open(task);

        cut.FindAll("button").Single(b => b.TextContent == "Decline").Click();

        Assert.Equal([("other", task.TaskId, Intervention.GiveUp, "", 0L)], _commands.Intervened);
        Assert.Contains("Declined", cut.Markup);
    }

    [Fact]
    public void Stopping_marks_the_button_as_the_dangerous_one_and_says_what_it_does()
    {
        var cut = Open(Samples.Running() with { DrivenBy = 4242 });

        var button = cut.Find("button");
        Assert.Contains("danger", button.ClassList);
        Assert.NotEmpty(button.GetAttribute("data-tip")!);
    }

    [Fact]
    public void A_stop_that_is_refused_says_why_and_leaves_the_button()
    {
        _commands.Answer = new CommandOutcome(false, "Task 'x' is being driven by process 1.", "");
        var cut = Open(Samples.Running() with { DrivenBy = 4242 });

        cut.Find("button").Click();

        Assert.Contains("is being driven by process 1.", cut.Find(".banner.failed").TextContent);
        Assert.Equal(["Decline"], cut.FindAll("button").Select(b => b.TextContent));
    }

    [Fact]
    public void Declining_an_escalated_task_says_declined()
    {
        var cut = Open(Samples.Escalated());

        cut.FindAll("button").Single(b => b.TextContent == "Decline").Click();

        Assert.Contains("Declined", cut.Markup);
    }
}

public class StopTaskWithoutCommandsTests : BunitContext
{
    public StopTaskWithoutCommandsTests()
    {
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void A_running_task_that_is_being_driven_says_to_abandon_it_and_not_to_resume_it()
    {
        var task = Samples.Running() with { DrivenBy = 4242 };

        var cut = Render<InterveneCommands>(p => p.Add(x => x.Task, task).Add(x => x.Folder, FakeFeed.DemoPath));

        Assert.Empty(cut.FindAll("button"));
        // The person types these.
        Assert.Equal([$"salon abandon {task.TaskId}"], cut.FindAll("code").Select(c => c.TextContent));
    }

    [Fact]
    public void A_task_nothing_drives_says_to_resume_it_or_abandon_it()
    {
        var task = Samples.Running();

        var cut = Render<InterveneCommands>(p => p.Add(x => x.Task, task).Add(x => x.Folder, FakeFeed.DemoPath));

        // The person types these.
        Assert.Equal([$"salon resume {task.TaskId}",$"salon abandon {task.TaskId}"], cut.FindAll("code").Select(c => c.TextContent));
    }
}

public class StopTaskInTheTaskPageTests : BunitContext
{
    private readonly FakeFeed _feed = new();
    private readonly FakeCommands _commands = new();

    public StopTaskInTheTaskPageTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddWorld(_feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<TaskPage> Open(TaskView task, bool commands = true)
    {
        if (commands)
        {
            Services.AddSingleton<ITaskCommands>(_commands);
        }

        _feed.With(task);
        return Render<TaskPage>(p => p.Add(x => x.Repository, FakeFeed.Demo).Add(x => x.TaskId, task.TaskId));
    }

    [Fact]
    public void A_driven_task_shows_the_folder_it_works_in()
    {
        var page = Open(Samples.Running() with { DrivenBy = 4242, Worktree = "/tmp/w" });

        Assert.Contains("<dt>Worktree</dt><dd><code>/tmp/w</code></dd>", page.Markup);
    }

    [Fact]
    public void A_task_that_is_being_driven_says_so_and_offers_to_stop_it()
    {
        var page = Open(Samples.Running() with { DrivenBy = 4242 });

        Assert.Contains("<dt>Process</dt><dd><code>4242</code></dd>", page.Markup);
        Assert.DoesNotContain("<dt>Worktree</dt>", page.Markup);
        Assert.Equal(["Decline"], page.FindAll("button").Where(b => b.TextContent is "Decline" or "Resume").Select(b => b.TextContent));
        Assert.DoesNotContain("Stalled", page.Markup);
    }

    [Fact]
    public void Stopping_a_driven_task_from_the_page_reaches_the_commands_with_the_tasks_repository_and_id()
    {
        var task = Samples.Running() with { DrivenBy = 4242 };
        var page = Open(task);

        page.FindAll("button").Single(b => b.TextContent == "Decline").Click();

        Assert.Equal([(FakeFeed.Demo, task.TaskId, Intervention.GiveUp, "", 0L)], _commands.Intervened.Select(i => (i.Repository, i.TaskId, i.What, i.Note, i.Tokens)));
    }

    [Fact]
    public void A_task_nothing_drives_offers_to_resume_it_and_to_stop_it_in_the_banner_that_says_so()
    {
        var page = Open(Samples.Running());

        var banner = page.Find(".banner.failed");
        Assert.Equal(["Resume", "Decline"], banner.QuerySelectorAll("button").Select(b => b.TextContent));
    }

    [Fact]
    public void A_page_with_no_commands_says_to_abandon_a_driven_task()
    {
        var task = Samples.Running() with { DrivenBy = 4242 };

        var page = Open(task, commands: false);

        // The person types it.
        Assert.Contains($"salon abandon {task.TaskId}", page.Markup);
        Assert.DoesNotContain($"salon resume {task.TaskId}", page.Markup);
    }

    [Fact]
    public void A_task_at_a_gate_does_not_offer_to_stop_it()
    {
        Assert.DoesNotContain(Open(Samples.AtGate()).FindAll("button"), b => b.TextContent == "Decline");
    }

    [Fact]
    public void A_task_that_finished_does_not_offer_to_stop_it()
    {
        Assert.DoesNotContain(Open(Samples.Approved()).FindAll("button"), b => b.TextContent == "Decline");
    }
}
