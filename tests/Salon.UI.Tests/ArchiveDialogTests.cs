using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Pages;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

public class ArchiveDialogTests : PlaneContext
{
    private const string Demo = "demo";

    private IRenderedComponent<PlanePage> Page(string scene, bool commands = false, ITaskCommands? with = null)
    {
        Open(scene);
        if (commands || with is not null)
        {
            WithCommands(with);
        }

        var page = RenderPage();
        page.WaitForState(() => page.FindAll(".mark").Count > 0);
        return page;
    }

    private static void OpenDialog(IRenderedComponent<PlanePage> page, string repository = Demo) =>
        page.Find($"[id='archive:{repository}']").Click();

    private static void PutAway(IRenderedComponent<PlanePage> page) => page.Find(".put-away").Click();

    private static void Search(IRenderedComponent<PlanePage> page, string words) => page.Find(".archive-find input").Input(words);

    private static void ShowAll(IRenderedComponent<PlanePage> page)
    {
        while (page.FindAll(".archive-more") is [var more, ..])
        {
            more.Click();
        }
    }

    // Every word of every row: a task's row has its address apart, and a plan's name begins with its own.
    private static HashSet<string> Listed(IRenderedComponent<PlanePage> page)
    {
        ShowAll(page);
        return [.. page.FindAll(".archive-row span").SelectMany(s => s.TextContent.Split(' '))];
    }

    private IEnumerable<WorldNode> Ended(string repository) =>
        World.World.Nodes.Where(n => n.Repository == repository && n.Kind is NodeKind.Task or NodeKind.Plan && !n.Live);

    [Theory]
    [InlineData("plans")]
    [InlineData("sixty-finished")]
    [InlineData("three-repositories")]
    public void Every_finished_task_and_ended_plan_that_is_not_on_the_plane_is_listed_in_its_repositorys_Archive_dialog(string scene)
    {
        var page = Page(scene);
        var layout = page.FindComponent<SkinPlane>().Instance.Layout;

        foreach (var repository in World.World.Nodes.Where(n => n.Kind == NodeKind.Repository).Select(n => n.Id).ToList())
        {
            OpenDialog(page, repository);
            var listed = Listed(page);

            Assert.NotEmpty(Ended(repository));
            Assert.All(Ended(repository), n => Assert.True(layout.Find(n.Id) is not null || listed.Contains(n.Address!), $"{n.Address} is in neither."));
            page.Find(".archive-close").Click();
        }
    }

    [Fact]
    public void A_finished_task_of_a_plan_that_is_still_on_the_plane_is_listed_too()
    {
        var page = Page("plans");
        var layout = page.FindComponent<SkinPlane>().Instance.Layout;
        var plan = World.World.Nodes.Single(n => n.Kind == NodeKind.Plan && n.Live);
        var held = World.World.Children(plan.Id).SelectMany(step => World.World.Children(step.Id).Prepend(step))
            .Where(n => n.Kind == NodeKind.Task && !World.World.Stays(n))
            .ToList();

        OpenDialog(page);

        Assert.NotNull(layout.Find(plan.Id));
        Assert.NotEmpty(held);
        var listed = Listed(page);
        Assert.All(held, n => Assert.Contains(n.Address!, listed));
    }

    [Fact]
    public void The_Archive_dialog_holds_nothing_of_another_repository()
    {
        var page = Page("three-repositories");

        OpenDialog(page, "atlas");

        var listed = Listed(page);
        var others = World.World.Nodes.Where(n => n.Repository != "atlas" && n.Kind == NodeKind.Task).Select(n => n.Address!).ToList();
        Assert.NotEmpty(listed);
        Assert.NotEmpty(others);
        Assert.Empty(listed.Intersect(others));
    }

    [Fact]
    public async Task A_group_draws_fifty_rows_and_more_when_asked_and_keeps_them_as_the_feed_changes()
    {
        var page = Page("sixty-finished");
        OpenDialog(page);
        var rows = () => page.FindAll(".archive-row").Count;

        Assert.Equal(50, rows());
        page.Find(".archive-more").Click();
        Assert.Equal(60, rows());

        var task = World.Tasks.First(t => t.Finished);
        await page.InvokeAsync(() => World.ArchiveAsync(Demo, task.TaskId, true));

        page.WaitForAssertion(() => Assert.Equal(59, rows()));
    }

    [Fact]
    public void The_search_narrows_the_list_and_a_group_with_nothing_says_so()
    {
        var page = Page("sixty-finished");
        OpenDialog(page);
        var one = Ended(Demo).Last(n => n.Kind == NodeKind.Task);
        var none = () => page.FindAll(".archive-none").Select(p => p.TextContent).ToList();

        Assert.Equal(["No ended plans."], none());
        Search(page, one.Address!);
        Assert.Contains(one.Address!, Assert.Single(page.FindAll(".archive-row")).TextContent);

        Search(page, "no such thing");
        Assert.Equal(["No ended plan matches.", "No finished task matches."], none());

        PutAway(page);
        Assert.Equal(["No task put away matches."], none());
    }

    [Fact]
    public void A_repository_with_no_task_put_away_says_so()
    {
        var page = Page("plan-among-finished");
        OpenDialog(page);

        PutAway(page);

        Assert.Equal("No task is put away.", page.Find(".archive-none").TextContent);
    }

    [Fact]
    public async Task A_task_put_away_while_the_dialog_is_open_shows_at_once_and_the_search_and_the_filter_stay()
    {
        var page = Page("sixty-finished");
        OpenDialog(page);
        var task = World.Tasks.First(t => t.Finished);
        Search(page, task.TaskId);
        PutAway(page);
        Assert.Empty(page.FindAll(".archive-row"));

        await page.InvokeAsync(() => World.ArchiveAsync(Demo, task.TaskId, true));

        page.WaitForAssertion(() => Assert.Single(page.FindAll(".archive-row")));
        Assert.Equal(task.TaskId, page.Find(".archive-find input").GetAttribute("value"));
        Assert.Equal("true", page.Find(".put-away").GetAttribute("aria-pressed"));
    }

    [Fact]
    public void A_press_on_a_finished_task_closes_the_dialog_and_opens_its_column()
    {
        var page = Page("sixty-finished");
        OpenDialog(page);
        var newest = Ended(Demo).First(n => n.Kind == NodeKind.Task);

        page.Find(".archive-row").Click();

        Assert.Empty(page.FindAll(".archive-backdrop"));
        Assert.Equal(newest.Id, Session.Selected);
        Assert.True(Session.ColumnOpen);
        page.WaitForAssertion(() => Assert.NotNull(page.Find("aside.column")));
    }

    [Fact]
    public void A_press_on_a_task_put_away_closes_the_dialog_and_opens_its_page()
    {
        var page = Page("sixty-finished");
        OpenDialog(page);
        PutAway(page);
        var newest = World.Archived.First(t => t.Repository == Demo);

        page.Find(".archive-row").Click();

        Assert.Empty(page.FindAll(".archive-backdrop"));
        Assert.EndsWith("/" + Format.Address(Demo, newest.TaskId), Services.GetRequiredService<NavigationManager>().Uri);
    }

    [Fact]
    public void A_task_brought_back_leaves_the_put_away_list()
    {
        var page = Page("sixty-finished", commands: true);
        OpenDialog(page);
        PutAway(page);
        var held = World.Archived.Count;
        var newest = World.Archived[0];

        page.Find(".unarchive").Click();

        page.WaitForAssertion(() => Assert.Equal(held - 1, page.FindAll(".archive-row").Count));
        Assert.Contains(World.Tasks, t => t.TaskId == newest.TaskId);
    }

    [Fact]
    public void A_refusal_to_bring_a_task_back_is_said_in_the_dialog()
    {
        var commands = new RecordingCommands { Reply = new(false, "The task's folder is gone.") };
        var page = Page("sixty-finished", with: commands);
        OpenDialog(page);
        PutAway(page);
        var newest = World.Archived[0];

        page.Find(".unarchive").Click();

        Assert.Equal("The task's folder is gone.", page.Find(".archive-modal [role=alert]").TextContent);
        Assert.Equal([(Demo, newest.TaskId, false)], commands.Archives);
    }

    [Fact]
    public void A_server_with_no_commands_offers_no_Unarchive()
    {
        var page = Page("sixty-finished");
        OpenDialog(page);

        PutAway(page);

        Assert.NotEmpty(page.FindAll(".archive-row"));
        Assert.DoesNotContain(page.FindAll(".archive-modal button"), b => b.TextContent == "Unarchive");
    }

    [Theory]
    [InlineData("Escape")]
    [InlineData("Close")]
    public async Task A_closed_dialog_leaves_the_focus_on_the_Archive_control_where_Enter_opens_it_again(string by)
    {
        var page = Page("sixty-finished");
        var live = World.World.Nodes.First(n => n is { Kind: NodeKind.Task, Live: true });
        await page.InvokeAsync(() => Session.ClearTo(live.Id));
        OpenDialog(page);

        if (by == "Escape")
        {
            page.Find(".archive-modal").KeyDown("Escape");
        }
        else
        {
            page.Find(".archive-close").Click();
        }

        Assert.Empty(page.FindAll(".archive-backdrop"));
        Assert.Equal("archive:demo", page.Find(".plane").GetAttribute("aria-activedescendant"));
        Assert.Empty(page.FindAll(".mark.focused"));

        page.Find(".plane").KeyDown("Enter");

        Assert.NotEmpty(page.FindAll(".archive-backdrop"));
        Assert.Null(Session.Selected);
    }
}
