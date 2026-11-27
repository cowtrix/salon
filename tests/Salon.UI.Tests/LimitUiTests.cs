using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;
using Salon.UI.Layout;

namespace Salon.UI.Tests;

internal static class LimitSamples
{
    public static readonly DateTimeOffset Until = new(2026, 11, 25, 16, 0, 0, TimeSpan.Zero);

    public static TaskView AtLimit(string taskId = "20261125-0520-reviewed") => Samples.Build(taskId,
    [
        .. Samples.ToTheGate(taskId, budget: 500)[..18],
        new BudgetExceeded { Used = 5750, Budget = 5000, Until = Until },
    ]);

    public static TaskView AtLimitAndEnded(string taskId = "20261125-0530-reviewed") => Samples.Build(taskId,
    [
        .. Samples.ToTheGate(taskId, budget: 500)[..18],
        new BudgetExceeded { Used = 5750, Budget = 5000, Until = Until },
        new GivenUp { By = "Sean" },
        new TaskFinished { Outcome = TaskOutcome.BudgetExceeded },
    ]);
}

public class LimitUiTests : BunitContext
{
    private readonly FakeCommands _commands = new();

    public LimitUiTests()
    {
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<InterveneCommands> Open(TaskView task) =>
        Render<InterveneCommands>(p => p.Add(x => x.Task, task).Add(x => x.Folder, FakeFeed.DemoPath));

    [Fact]
    public void A_task_stopped_at_the_limit_with_commands_offers_to_go_on_or_give_up_and_has_no_budget_input()
    {
        Services.AddSingleton<ITaskCommands>(_commands);
        var task = LimitSamples.AtLimit() with { Repository = "other" };

        var cut = Open(task);

        Assert.Equal(["Go on", "Give up"], cut.FindAll("button").Select(b => b.TextContent));
        Assert.Empty(cut.FindAll("input"));
    }

    [Fact]
    public void Going_on_sends_resume_with_no_tokens()
    {
        Services.AddSingleton<ITaskCommands>(_commands);
        var task = LimitSamples.AtLimit() with { Repository = "other" };
        var cut = Open(task);

        cut.FindAll("button").Single(b => b.TextContent == "Go on").Click();

        Assert.Equal([("other", task.TaskId, Intervention.Resume, "", 0L)], _commands.Intervened);
        Assert.Contains("Resumed.", cut.Markup);
    }

    [Fact]
    public void Giving_up_a_task_stopped_at_the_limit_sends_that_move()
    {
        Services.AddSingleton<ITaskCommands>(_commands);
        var task = LimitSamples.AtLimit() with { Repository = "other" };
        var cut = Open(task);

        cut.FindAll("button").Single(b => b.TextContent == "Give up").Click();

        Assert.Equal([("other", task.TaskId, Intervention.GiveUp, "", 0L)], _commands.Intervened);
    }

    [Fact]
    public void A_task_stopped_at_the_limit_with_no_commands_says_to_resume_allow_or_abandon()
    {
        var task = LimitSamples.AtLimit();

        var cut = Open(task);

        Assert.Empty(cut.FindAll("button"));
        Assert.Equal([$"salon resume {task.TaskId}", "salon allow <tokens>", $"salon abandon {task.TaskId}"], cut.FindAll("code").Select(c => c.TextContent));
    }

    [Fact]
    public void A_task_over_its_own_budget_still_offers_the_budget_input_and_the_budget_commands()
    {
        Services.AddSingleton<ITaskCommands>(_commands);
        var withCommands = Open(Samples.OverBudget() with { Repository = "other" });

        Assert.Single(withCommands.FindAll("input[type=number]"));
        Assert.Equal(["Add to the budget and go on", "Give up"], withCommands.FindAll("button").Select(b => b.TextContent));
    }

    [Fact]
    public void A_task_over_its_own_budget_with_no_commands_says_to_raise_the_budget()
    {
        var task = Samples.OverBudget();

        var cut = Open(task);

        Assert.Equal([$"salon budget {task.TaskId} <tokens to add>", $"salon abandon {task.TaskId}"], cut.FindAll("code").Select(c => c.TextContent));
        Assert.DoesNotContain("salon allow", cut.Markup);
    }

    [Fact]
    public void The_label_tells_a_stop_at_the_limit_from_a_stop_for_budget()
    {
        Assert.Equal("At the limit", Format.Label(LimitSamples.AtLimit()));
        Assert.Equal("Over budget", Format.Label(Samples.OverBudget()));
    }

    [Fact]
    public void A_task_stopped_at_the_limit_still_waits_on_the_person()
    {
        Assert.True(Format.Waiting(LimitSamples.AtLimit()));
        Assert.False(Format.Waiting(LimitSamples.AtLimitAndEnded()));
    }

    [Fact]
    public void The_sidebar_links_to_spending()
    {
        var link = Render<Sidebar>().FindAll(".side-nav > a.side-link").Single(a => a.QuerySelector(".name")!.TextContent == "Spending");

        Assert.Equal("usage", link.GetAttribute("href"));
        Assert.DoesNotContain("active", link.ClassList);
    }

    [Fact]
    public void The_spending_link_is_marked_active_at_its_address()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(Usage.Address);

        var link = Render<Sidebar>().FindAll(".side-nav > a.side-link").Single(a => a.QuerySelector(".name")!.TextContent == "Spending");

        Assert.Contains("active", link.ClassList);
        Assert.Equal("page", link.GetAttribute("aria-current"));
    }
}

public class LimitBannerTests : BunitContext
{
    public LimitBannerTests()
    {
        var feed = new FakeFeed();
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddWorld(feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<TaskDetail> Detail(TaskView task) => Render<TaskDetail>(p => p.Add(x => x.Task, task));

    [Fact]
    public void A_stop_at_the_limit_says_so_and_what_was_spent_in_the_period()
    {
        var banner = Detail(LimitSamples.AtLimit()).Find(".banner.escalated");

        Assert.Contains("Stopped at the repository's limit.", banner.TextContent);
        Assert.Contains("5,750 of 5,000 weighted tokens", banner.TextContent);
        Assert.DoesNotContain("Stopped for budget.", banner.TextContent);
    }

    [Fact]
    public void A_stop_for_the_tasks_own_budget_says_so()
    {
        var banner = Detail(Samples.OverBudget()).Find(".banner.escalated");

        Assert.Contains("Stopped for budget.", banner.TextContent);
        Assert.Contains("Used 575 of 500 tokens.", banner.TextContent);
        Assert.DoesNotContain("limit", banner.TextContent);
    }

    [Fact]
    public void A_task_given_up_at_the_limit_says_it_had_stopped_there()
    {
        var banner = Detail(LimitSamples.AtLimitAndEnded()).Find(".banner.failed");

        Assert.Contains("It had stopped at the repository's limit", banner.TextContent);
    }

    [Fact]
    public void A_task_given_up_over_its_own_budget_says_it_had_stopped_for_budget()
    {
        var banner = Detail(Samples.OverBudgetAndEnded()).Find(".banner.failed");

        Assert.Contains("It had stopped for budget", banner.TextContent);
    }
}
