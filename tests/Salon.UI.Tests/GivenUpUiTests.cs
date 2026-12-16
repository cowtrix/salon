using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

public class GivenUpUiTests : BunitContext
{
    private readonly FakeFeed _feed = new();

    public GivenUpUiTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddWorld(_feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static TaskView GivenUp(string reason = "no longer wanted") =>
        Samples.Build("20261125-0620-reviewed",
        [
            .. Samples.ToTheGate("20261125-0620-reviewed")[..17],
            new Escalated { StepId = "check", Reason = "Loop limit of 3 used up" },
            new GivenUp { By = "Sean", Reason = reason },
            new TaskFinished { Outcome = TaskOutcome.Escalated },
        ]);

    private IRenderedComponent<TaskPage> Open(TaskView task)
    {
        _feed.With(task);
        return Render<TaskPage>(p => p.Add(x => x.Repository, FakeFeed.Demo).Add(x => x.TaskId, task.TaskId));
    }

    [Fact]
    public void The_format_calls_a_declined_task_declined_and_failed_and_a_waiting_escalation_escalated()
    {
        Assert.Equal(("Declined", "failed"), (Format.Label(GivenUp()), Format.Css(GivenUp())));
        Assert.Equal(("Escalated", "escalated"), (Format.Label(Samples.Escalated()), Format.Css(Samples.Escalated())));
    }

    [Fact]
    public void The_task_page_of_a_declined_task_has_a_failed_badge_and_says_who_declined_it_why_and_where_it_had_stopped()
    {
        var page = Open(GivenUp());

        var badge = page.Find(".task-head .badge");
        Assert.Contains("failed", badge.ClassList);
        Assert.Equal("Declined", badge.TextContent);
        var banner = page.Find(".banner.failed");
        Assert.Contains("By Sean", banner.TextContent);
        Assert.Contains("no longer wanted", banner.TextContent);
        Assert.Contains("Stopped at check · Loop limit of 3 used up", banner.TextContent);
        Assert.Empty(page.FindAll(".banner.escalated"));
        Assert.Empty(banner.QuerySelectorAll("button, input"));
    }

    [Fact]
    public void A_task_declined_after_a_budget_stop_says_how_far_the_budget_had_gone()
    {
        var page = Open(Samples.OverBudgetAndEnded());

        var banner = page.Find(".banner.failed");
        Assert.Contains("By Sean", banner.TextContent);
        Assert.Contains("Over budget", banner.TextContent);
        Assert.Empty(page.FindAll(".banner.escalated"));
    }

    [Fact]
    public void The_graph_draws_the_step_a_given_up_task_stopped_at_as_failed_and_not_as_escalated()
    {
        var page = Open(GivenUp());
        page.FindAll("[role=tab]").Single(t => t.TextContent == "Workflow").Click();

        var check = page.FindAll("g.node").Single(n => n.GetAttribute("aria-label")!.StartsWith("check,", StringComparison.Ordinal));
        Assert.Contains("failed", check.ClassList);
        Assert.Empty(page.FindAll("g.node.escalated"));
    }

    [Fact]
    public void A_task_that_escalated_and_still_waits_is_drawn_as_before()
    {
        var page = Open(Samples.Escalated());

        Assert.Contains("escalated", page.Find(".task-head .badge").ClassList);
        Assert.Equal("Escalated", page.Find(".task-head .badge").TextContent);
        Assert.Contains("At check", page.Find(".banner.escalated").TextContent);
        Assert.Empty(page.FindAll(".banner.failed"));
        page.FindAll("[role=tab]").Single(t => t.TextContent == "Workflow").Click();
        Assert.NotEmpty(page.FindAll("g.node.escalated"));
    }

    [Fact]
    public void The_list_draws_a_given_up_task_failed_and_a_waiting_escalation_escalated()
    {
        _feed.With(GivenUp(), Samples.Escalated());

        var page = Render<TasksPage>();

        var rows = page.FindAll(".row.is-task");
        var given = rows.Single(r => r.GetAttribute("aria-label")!.Contains(GivenUp().TaskId, StringComparison.Ordinal) || r.QuerySelector("a.open")?.GetAttribute("href")?.EndsWith(GivenUp().TaskId, StringComparison.Ordinal) == true);
        var waiting = rows.Single(r => r != given);
        Assert.Contains("failed", given.ClassList);
        Assert.DoesNotContain("escalated", given.ClassList);
        Assert.Contains("escalated", waiting.ClassList);
    }

    private string NodeId(TaskView task) => $"{FakeFeed.Demo}/{task.TaskId}";

    private static string BadgeOf(AngleSharp.Dom.IElement element) => element.QuerySelector(".badge")!.TextContent;

    [Fact]
    public void The_list_row_badge_reads_declined_for_a_task_ended_or_declined_at_its_gate_and_escalated_for_a_waiting_one()
    {
        var (given, rejected, waiting) = (GivenUp(), Samples.Rejected(), Samples.Escalated());
        _feed.With(given, rejected, waiting);

        var page = Render<TasksPage>();

        Assert.Equal("Declined", BadgeOf(page.Find($"[id='row:{NodeId(given)}']")));
        Assert.Equal("Declined", BadgeOf(page.Find($"[id='row:{NodeId(rejected)}']")));
        Assert.Equal("Escalated", BadgeOf(page.Find($"[id='row:{NodeId(waiting)}']")));
    }

    [Fact]
    public async Task The_column_badge_reads_declined_for_a_task_ended_or_declined_at_its_gate_and_escalated_for_a_waiting_one()
    {
        var (given, rejected, waiting) = (GivenUp(), Samples.Rejected(), Samples.Escalated());
        _feed.With(given, rejected, waiting);
        var page = Render<TasksPage>();
        var session = Services.GetRequiredService<WorldSession>();

        foreach (var (task, text) in new[] { (given, "Declined"), (rejected, "Declined"), (waiting, "Escalated") })
        {
            await page.InvokeAsync(() => session.Select(NodeId(task)));
            page.WaitForAssertion(() => Assert.Equal(text, page.Find("aside.column .column-head .badge").TextContent));
        }
    }

    [Fact]
    public void The_spoken_name_of_a_declined_task_says_declined_and_that_of_a_rejected_one_failed()
    {
        var world = WorldView.Of([new(FakeFeed.Demo)], [GivenUp() with { Repository = FakeFeed.Demo }, Samples.Rejected() with { Repository = FakeFeed.Demo }]);
        var tasks = world.Nodes.Where(n => n.Kind == NodeKind.Task).ToList();

        Assert.EndsWith(", declined", WorldSession.SpokenName(tasks[0]));
        Assert.EndsWith(", failed", WorldSession.SpokenName(tasks[1]));
        Assert.Equal("declined", WorldSession.StateName(tasks[0]));
        Assert.Equal(WorldSession.StateName(NodeState.Failed), WorldSession.StateName(tasks[1]));
    }

    [Fact]
    public void A_given_up_task_not_yet_finished_is_not_waiting_on_the_human()
    {
        var task = Samples.Build("20261125-0620-reviewed",
        [
            .. Samples.ToTheGate("20261125-0620-reviewed")[..17],
            new Escalated { StepId = "check", Reason = "r" },
            new GivenUp { By = "Sean" },
        ]);

        Assert.True(task.GivenUp);
        Assert.False(Format.Waiting(task));
        Assert.True(Format.Waiting(Samples.Escalated()));
        Assert.False(Format.Waiting(Samples.OverBudgetAndEnded()));
    }

    [Fact]
    public void The_banner_of_a_task_declined_with_no_name_reads_declined_with_no_by()
    {
        var task = Samples.Build("20261125-0620-reviewed",
        [
            .. Samples.ToTheGate("20261125-0620-reviewed")[..17],
            new Escalated { StepId = "check", Reason = "r" },
            new GivenUp { By = "", Reason = "enough" },
            new TaskFinished { Outcome = TaskOutcome.Escalated },
        ]);

        var banner = Open(task).Find(".banner.failed");

        Assert.StartsWith("enough", banner.TextContent.Trim());
        Assert.Null(banner.QuerySelector("b"));
    }
}
