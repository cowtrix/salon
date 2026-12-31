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

    private static void ArchivedOnly(IRenderedComponent<PlanePage> page) => page.Find(".archive-only input").Change(true);

    private static void Type(IRenderedComponent<PlanePage> page, string type) => page.Find(".archive-types").Change(type);

    private static void Result(IRenderedComponent<PlanePage> page, string result) => page.Find(".archive-results").Change(result);

    private static void Search(IRenderedComponent<PlanePage> page, string words) => page.Find(".archive-find input[type=search]").Input(words);

    private static List<string> Texts(IRenderedComponent<PlanePage> page, string selector) => [.. page.FindAll(selector).Select(e => e.TextContent)];

    private async Task<TaskView> Archive(IRenderedComponent<PlanePage> page, Func<TaskView, bool> which)
    {
        var task = World.Tasks.First(which);
        await page.InvokeAsync(() => World.ArchiveAsync(task.Repository, task.TaskId, true));
        return World.Archived.Single(t => t.Repository == task.Repository && t.TaskId == task.TaskId);
    }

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
        return [.. page.FindAll(".archive-name, .archive-facts span").SelectMany(s => s.TextContent.Split(' '))];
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
    public async Task Plans_tasks_and_archived_tasks_stand_in_one_list_the_newest_end_first()
    {
        var page = Page("plans");
        var archived = await Archive(page, t => t.Finished);

        OpenDialog(page);

        var ends = Ended(Demo).ToDictionary(n => n.Address!, n => n.ChangedAt);
        ends[archived.Reference] = archived.LastEventAt;
        var plan = World.World.Nodes.Single(n => n.Kind == NodeKind.Plan && !n.Live);
        var shown = Texts(page, ".archive-address");
        Assert.Equal(shown.OrderByDescending(address => ends[address]), shown);
        Assert.Contains(archived.Reference, shown);
        Assert.InRange(shown.IndexOf(plan.Address!), 1, shown.Count - 2);
        var row = page.FindAll(".archive-body li")[shown.IndexOf(plan.Address!)];
        Assert.Equal(plan.ChangedAt!.Value.ToLocalTime().ToString("yyyy-MM-dd"), row.QuerySelector(".archive-date")!.TextContent);
    }

    [Fact]
    public async Task Each_filter_narrows_the_list_and_two_work_together()
    {
        var page = Page("plans");
        var archived = await Archive(page, t => t.Finished && Format.Label(t) == "Merged");
        OpenDialog(page);
        var types = () => Texts(page, ".archive-type");
        var all = types().Count;

        Type(page, "Plan");
        Assert.Equal(["Plan"], types());
        Type(page, "Task");
        Assert.Equal(all - 1, types().Count);
        Assert.DoesNotContain("Plan", types());
        Type(page, "");

        Result(page, "Landed");
        Assert.Equal(["Plan"], types());
        Result(page, "Merged");
        Assert.NotEmpty(types());
        Assert.All(Texts(page, ".archive-result"), result => Assert.Equal("Merged", result));

        ArchivedOnly(page);
        Assert.Equal([archived.Reference!], Texts(page, ".archive-address"));
        Type(page, "Plan");
        Assert.Equal("Nothing matches.", page.Find(".archive-none").TextContent);
    }

    [Fact]
    public async Task An_archived_task_that_has_not_ended_is_listed_with_its_own_result_and_the_result_filter_reaches_it()
    {
        var page = Page("failing-checks");
        var task = await Archive(page, t => !t.Finished && ITaskCommands.MayArchive(t));
        OpenDialog(page, task.Repository);

        Assert.Contains(Format.Label(task), Texts(page, ".archive-results option"));
        Result(page, Format.Label(task));

        Assert.Equal([task.Reference!], Texts(page, ".archive-address"));
        Assert.Equal([Format.Label(task)], Texts(page, ".archive-result"));
        Assert.Single(page.FindAll(".archive-mark"));
    }

    [Fact]
    public async Task The_list_draws_fifty_rows_and_more_when_asked_and_a_filter_starts_again_at_fifty()
    {
        var page = Page("sixty-finished");
        OpenDialog(page);
        var rows = () => page.FindAll(".archive-row").Count;

        Assert.Equal(50, rows());
        page.Find(".archive-more").Click();
        Assert.Equal(64, rows());

        // A task both finished and archived has one row, and the rows drawn stay as the feed changes.
        await Archive(page, t => t.Finished);
        page.WaitForAssertion(() => Assert.Equal(5, page.FindAll(".archive-mark").Count));
        Assert.Equal(64, rows());

        Type(page, "Task");
        Assert.Equal(50, rows());
    }

    [Fact]
    public void The_search_narrows_the_list_together_with_a_filter_and_says_when_nothing_matches()
    {
        var page = Page("sixty-finished");
        OpenDialog(page);
        var one = Ended(Demo).Last(n => n.Kind == NodeKind.Task);

        Search(page, one.Address!);
        Assert.Equal([one.Address!], Texts(page, ".archive-address"));

        Type(page, "Plan");
        Assert.Equal("Nothing matches.", page.Find(".archive-none").TextContent);
    }

    [Fact]
    public async Task A_task_archived_while_the_dialog_is_open_shows_at_once_and_the_search_and_the_filter_stay()
    {
        var page = Page("sixty-finished");
        OpenDialog(page);
        var task = World.Tasks.First(t => t.Finished);
        Search(page, task.TaskId);
        ArchivedOnly(page);
        Assert.Empty(page.FindAll(".archive-row"));

        await page.InvokeAsync(() => World.ArchiveAsync(Demo, task.TaskId, true));

        page.WaitForAssertion(() => Assert.Single(page.FindAll(".archive-row")));
        Assert.Equal(task.TaskId, page.Find(".archive-find input[type=search]").GetAttribute("value"));
        Assert.True(page.Find(".archive-only input").HasAttribute("checked"));
    }

    [Fact]
    public void A_press_on_a_finished_task_closes_the_dialog_and_opens_its_column()
    {
        var page = Page("sixty-finished");
        OpenDialog(page);
        var newest = Ended(Demo).Where(n => n.Kind == NodeKind.Task).MaxBy(n => n.ChangedAt)!;

        page.Find(".archive-row").Click();

        Assert.Empty(page.FindAll(".archive-backdrop"));
        Assert.Equal(newest.Id, Session.Selected);
        Assert.True(Session.ColumnOpen);
        page.WaitForAssertion(() => Assert.NotNull(page.Find("aside.column")));
    }

    [Fact]
    public void A_press_on_an_archived_task_closes_the_dialog_and_opens_its_page()
    {
        var page = Page("sixty-finished");
        OpenDialog(page);
        ArchivedOnly(page);
        var newest = World.Archived.Where(t => t.Repository == Demo).MaxBy(t => t.LastEventAt)!;

        page.Find(".archive-row").Click();

        Assert.Empty(page.FindAll(".archive-backdrop"));
        Assert.EndsWith("/" + Format.Address(Demo, newest.TaskId), Services.GetRequiredService<NavigationManager>().Uri);
    }

    [Fact]
    public void An_archived_task_is_marked_and_Unarchive_takes_the_mark_away_and_leaves_its_row()
    {
        var page = Page("sixty-finished", commands: true);
        OpenDialog(page);
        ShowAll(page);
        var newest = World.Archived.MaxBy(t => t.LastEventAt)!;
        var row = () => page.FindAll(".archive-body li").Single(li => li.QuerySelector(".archive-address")!.TextContent == newest.Reference);
        Assert.NotNull(row().QuerySelector(".archive-mark"));

        row().QuerySelector(".unarchive")!.Click();

        page.WaitForAssertion(() => Assert.Null(row().QuerySelector(".archive-mark")));
        Assert.Null(row().QuerySelector(".unarchive"));
        Assert.Contains(World.Tasks, t => t.TaskId == newest.TaskId);
    }

    [Fact]
    public void A_refusal_to_bring_a_task_back_is_said_in_the_dialog()
    {
        var commands = new RecordingCommands { Reply = new(false, "The task's folder is gone.") };
        var page = Page("sixty-finished", with: commands);
        OpenDialog(page);
        ArchivedOnly(page);
        var newest = World.Archived.MaxBy(t => t.LastEventAt)!;

        page.Find(".unarchive").Click();

        Assert.Equal("The task's folder is gone.", page.Find(".archive-modal [role=alert]").TextContent);
        Assert.Equal([(Demo, newest.TaskId, false)], commands.Archives);
    }

    [Fact]
    public void A_server_with_no_commands_offers_no_Unarchive()
    {
        var page = Page("sixty-finished");
        OpenDialog(page);

        ArchivedOnly(page);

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
