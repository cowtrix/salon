using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Pages;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

public class OutlineTests : PlaneContext
{
    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    private static string RowOf(string nodeId) => $"[id='row:{nodeId}']";

    private static IReadOnlyList<string> RowIds(IRenderedComponent<TasksPage> cut) => [.. cut.FindAll(".outline .row:not(.is-link)").Select(r => r.GetAttribute("id")!["row:".Length..])];

    private static string? ParentRowOf(AngleSharp.Dom.IElement row) =>
        row.ParentElement!.ParentElement is { ClassName: "inside" } inside ? inside.ParentElement!.QuerySelector(":scope > .row")!.GetAttribute("id")!["row:".Length..] : null;

    private async Task OpenAll(IRenderedComponent<TasksPage> cut)
    {
        await cut.InvokeAsync(() =>
        {
            foreach (var node in Session.World.Nodes.Where(n => n.Kind != NodeKind.Repository && Session.Children(n.Id).Count > 0))
            {
                Session.Open(node.Id);
            }
        });
    }

    [Fact]
    public void The_list_shows_each_repository_desk_board_and_task_as_rows_under_their_parents_and_nothing_inside_a_task()
    {
        var mock = Open("three-repositories");
        var cut = RenderList();

        var expected = mock.World.Nodes.Where(n => n.Kind is NodeKind.Repository or NodeKind.Desk or NodeKind.Task || (n.Kind == NodeKind.Board && n.Parent == n.Repository)).Select(n => n.Id);

        Assert.Equal(expected.Order(StringComparer.Ordinal), RowIds(cut).Order(StringComparer.Ordinal));
        Assert.Equal(["demo", "atlas", "garden"], cut.FindAll(".outline > .branch > .row").Select(r => r.GetAttribute("id")!["row:".Length..]));
        Assert.All(cut.FindAll(".outline .row"), row =>
        {
            var node = mock.World.Find(row.GetAttribute("id")!["row:".Length..])!;
            Assert.Equal(node.Parent, ParentRowOf(row));
        });
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public async Task With_everything_opened_the_list_has_a_row_for_every_node_of_the_scene_nested_as_the_world_is(string scene)
    {
        var mock = Open(scene);
        var cut = RenderList();

        await OpenAll(cut);

        var rows = cut.FindAll(".outline .row:not(.is-link)");
        Assert.Equal(mock.World.Nodes.Select(n => n.Id).Order(StringComparer.Ordinal), rows.Select(r => r.GetAttribute("id")!["row:".Length..]).Order(StringComparer.Ordinal));
        Assert.All(rows, row => Assert.Equal(mock.World.Find(row.GetAttribute("id")!["row:".Length..])!.Parent, ParentRowOf(row)));
    }

    [Fact]
    public async Task A_tasks_parts_appear_when_it_is_opened_and_an_agents_attempts_when_it_is()
    {
        var mock = Open("review-loop");
        var cut = RenderList();
        var task = mock.World.Nodes.First(n => n.Kind == NodeKind.Task && n.Live);
        var agent = mock.World.Children(task.Id).First(n => n.Kind == NodeKind.Agent && mock.World.Children(n.Id).Any());
        Assert.Empty(cut.FindAll(RowOf(agent.Id)));

        await cut.InvokeAsync(() => Session.Open(task.Id));
        Assert.Equal(mock.World.Children(task.Id).Select(n => n.Id).Order(StringComparer.Ordinal), cut.FindAll(".outline .row:not(.is-link)").Where(r => ParentRowOf(r) == task.Id).Select(r => r.GetAttribute("id")!["row:".Length..]).Order(StringComparer.Ordinal));
        Assert.Empty(cut.FindAll(RowOf(mock.World.Children(agent.Id).First().Id)));

        await cut.InvokeAsync(() => Session.Open(agent.Id));
        Assert.Equal(mock.World.Children(agent.Id).Count(), cut.FindAll(".outline .row:not(.is-link)").Count(r => ParentRowOf(r) == agent.Id));

        await cut.InvokeAsync(() => Session.Open(task.Id, false));
        Assert.Empty(cut.FindAll(RowOf(agent.Id)));
    }

    [Fact]
    public void A_page_about_one_repository_lists_only_what_is_in_it()
    {
        var mock = Open("three-repositories");

        var cut = RenderRepository("atlas");

        var rows = cut.FindAll(".outline .row:not(.is-link)").Select(r => r.GetAttribute("id")!["row:".Length..]).ToList();
        Assert.Equal(["atlas"], cut.FindAll(".outline > .branch > .row").Select(r => r.GetAttribute("id")!["row:".Length..]));
        Assert.All(rows, id => Assert.Equal("atlas", mock.World.Find(id)!.Repository ?? id));
        Assert.Contains("atlas/@desk", rows);
        Assert.Equal(mock.World.Nodes.Count(n => n.Repository == "atlas" && n.Kind is NodeKind.Task or NodeKind.Desk) + 1, rows.Count);
    }

    [Fact]
    public void Tasks_sit_under_a_caption_for_waiting_on_you_under_way_and_finished_in_that_order()
    {
        Open("three-repositories");
        var cut = RenderList();

        var inside = cut.Find(".outline > .branch .inside");
        var sequence = inside.Children.Select(c => c.ClassList.Contains("group-name") ? c.TextContent : c.ClassList.Contains("branch") ? c.QuerySelector(".row")!.GetAttribute("id")! : "?").ToList();

        var captions = sequence.Where(s => !s.StartsWith("row:", StringComparison.Ordinal)).ToList();
        Assert.Equal(["Waiting on you", "Under way", "Finished"], captions);
        var first = sequence.IndexOf("Waiting on you");
        Assert.True(first > 0);
        Assert.True(sequence.IndexOf("Under way") > first && sequence.IndexOf("Finished") > sequence.IndexOf("Under way"));
        Assert.Contains("is-desk", inside.Children[0].QuerySelector(".row")!.ClassList);
        Assert.Equal(NodeState.AwaitingHuman, World.World.Find(sequence[first + 1]["row:".Length..])!.State);
    }

    [Fact]
    public void A_repository_with_nothing_in_it_says_so()
    {
        var feed = new FakeFeed { Repositories = [new("demo", FakeFeed.DemoPath), new("empty", @"C:\work\empty")] }.With(Samples.AtGate());
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddWorld(feed);
        JSInterop.Mode = JSRuntimeMode.Loose;

        var cut = Render<TasksPage>();

        var empty = cut.Find(RowOf("empty")).ParentElement!;
        Assert.Equal("Nothing here yet.", empty.QuerySelector(".none")!.TextContent);
        Assert.Single(cut.FindAll(".none"));
    }

    [Fact]
    public async Task The_twist_opens_and_closes_a_task_without_selecting_it()
    {
        Open("three-repositories");
        var cut = RenderList();
        var task = FirstOf(World.World, NodeKind.Task, n => n.Live);
        var row = () => cut.Find(RowOf(task.Id));

        Assert.Equal("false", row().GetAttribute("aria-expanded"));
        Assert.Equal($"Open {task.Label}", row().QuerySelector("button.twist")!.GetAttribute("aria-label"));
        Assert.Contains("stoppropagation", row().QuerySelector("button.twist")!.OuterHtml, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("stoppropagation", row().QuerySelector("a.open")!.OuterHtml, StringComparison.OrdinalIgnoreCase);

        row().QuerySelector("button.twist")!.Click();

        Assert.Equal("true", row().GetAttribute("aria-expanded"));
        Assert.Equal($"Close {task.Label}", row().QuerySelector("button.twist")!.GetAttribute("aria-label"));
        Assert.NotEmpty(Session.Children(task.Id));
        Assert.All(Session.Children(task.Id), child => Assert.Single(cut.FindAll(RowOf(child.Id))));
        Assert.Null(Session.Selected);

        row().QuerySelector("button.twist")!.Click();

        Assert.Equal("false", row().GetAttribute("aria-expanded"));
        Assert.Empty(cut.FindAll(RowOf(Session.Children(task.Id).First().Id)));
        Assert.Null(Session.Selected);
        await Task.CompletedTask;
    }

    [Fact]
    public void A_row_gives_its_depth_its_selection_its_openness_and_its_spoken_name()
    {
        var mock = Open("three-repositories");
        var cut = RenderList();
        var task = FirstOf(mock.World, NodeKind.Task, n => n.Live);
        cut.Find(RowOf(task.Id)).Click();

        Assert.Equal("1", cut.Find(RowOf("demo")).GetAttribute("aria-level"));
        Assert.Equal("2", cut.Find(RowOf(task.Id)).GetAttribute("aria-level"));
        Assert.Equal("true", cut.Find(RowOf(task.Id)).GetAttribute("aria-selected"));
        Assert.Equal("false", cut.Find(RowOf("demo")).GetAttribute("aria-selected"));
        Assert.Equal("true", cut.Find(RowOf("demo")).GetAttribute("aria-expanded"));
        Assert.Equal(WorldSession.SpokenName(task), cut.Find(RowOf(task.Id)).GetAttribute("aria-label"));
        Assert.Equal("treeitem", cut.Find(RowOf(task.Id)).GetAttribute("role"));
        Assert.Equal("tree", cut.Find(".outline").GetAttribute("role"));
        Assert.Equal("0", cut.Find(".outline").GetAttribute("tabindex"));
        Assert.Single(cut.FindAll(".row.selected"));
        Assert.Contains("is-task", cut.Find(RowOf(task.Id)).ClassList);
    }

    [Fact]
    public void The_outline_names_the_row_that_has_focus()
    {
        Open("three-repositories");
        var cut = RenderList();
        Assert.Null(cut.Find(".outline").GetAttribute("aria-activedescendant"));

        cut.Find(".outline").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });

        Assert.Equal("row:demo", cut.Find(".outline").GetAttribute("aria-activedescendant"));
        Assert.Equal(["row:demo"], cut.FindAll(".row.focused").Select(r => r.GetAttribute("id")));

        cut.Find(".outline").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });

        Assert.Equal("row:atlas", cut.Find(".outline").GetAttribute("aria-activedescendant"));
        Assert.Equal(["row:atlas"], cut.FindAll(".row.focused").Select(r => r.GetAttribute("id")));
    }

    [Fact]
    public void A_task_nothing_drives_is_marked_stalled_and_one_that_is_driven_is_not()
    {
        var mock = Open("three-repositories");
        var cut = RenderList();

        var stalled = mock.World.Nodes.Where(n => n is { Kind: NodeKind.Task, Stalled: true }).Select(n => n.Id).ToList();

        Assert.NotEmpty(stalled);
        Assert.Equal(stalled.Order(StringComparer.Ordinal), cut.FindAll(".row.is-task").Where(r => r.QuerySelector(".problem")?.TextContent == "stalled").Select(r => r.GetAttribute("id")!["row:".Length..]).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_repository_whose_folder_is_missing_is_marked_missing()
    {
        var feed = new FakeFeed { Repositories = [new("demo", FakeFeed.DemoPath), new("gone", @"C:\work\gone", Missing: true)] }.With(Samples.AtGate());
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddWorld(feed);
        JSInterop.Mode = JSRuntimeMode.Loose;

        var cut = Render<TasksPage>();

        Assert.Equal(["", "missing"], cut.FindAll(".row.is-repository").Select(r => r.QuerySelector(".problem")?.TextContent ?? ""));
    }

    [Fact]
    public void A_task_row_links_to_the_tasks_full_width_page_and_a_repository_or_a_desk_does_not()
    {
        var mock = Open("three-repositories");
        var cut = RenderList();

        var withLink = cut.FindAll(".row").Where(r => r.QuerySelector("a.open") is not null).ToList();

        Assert.Equal(mock.World.Nodes.Count(n => n.Kind == NodeKind.Task), withLink.Count);
        Assert.All(withLink, row =>
        {
            var node = mock.World.Find(row.GetAttribute("id")!["row:".Length..])!;
            Assert.Equal(Format.Address(node.Repository!, node.TaskId!), row.QuerySelector("a.open")!.GetAttribute("href"));
        });
    }

    [Fact]
    public void The_earlier_mark_of_a_region_on_the_plane_opens_that_repositorys_outline()
    {
        Open("sixty-finished");
        var page = RenderPage();
        page.WaitForState(() => page.FindAll(".mark").Count > 0);

        page.Find(".rest.earlier").Click();

        Assert.EndsWith("/r/demo", Services.GetRequiredService<NavigationManager>().Uri);
    }

    [Fact]
    public async Task The_more_mark_of_a_region_on_the_plane_opens_that_repositorys_outline()
    {
        var mock = Open("thirty-live");
        for (var n = 0; n < 20; n++)
        {
            await mock.StartAsync("demo", $"Extra {n}", "direct", null);
        }

        Session.Show(mock.World);
        var page = RenderPage();
        page.WaitForState(() => page.FindAll(".mark").Count > 0);

        page.Find(".rest.more").Click();

        Assert.EndsWith("/r/demo", Services.GetRequiredService<NavigationManager>().Uri);
    }

    [Fact]
    public void The_two_task_lists_are_gone()
    {
        var names = typeof(Skins).Assembly.GetTypes().Select(t => t.Name).ToList();

        Assert.DoesNotContain("TaskList", names);
        Assert.DoesNotContain("WaitingTasks", names);
        Assert.Contains("Outline", names);
    }

    [Fact]
    public async Task A_selected_agent_lists_its_outgoing_links_as_rows_and_clicking_one_selects_the_link()
    {
        var mock = Open("swarm");
        var cut = RenderList();
        var plan = mock.World.Nodes.First(n => n is { Kind: NodeKind.Agent, MayBeTalkedTo: true });
        var outgoing = mock.World.Links.Where(l => l.From == plan.Id).ToList();
        Assert.True(outgoing.Count > 1);
        Assert.Empty(cut.FindAll(".row.is-link"));

        await cut.InvokeAsync(() => Session.Open(plan.Parent!));
        await cut.InvokeAsync(() => Session.Open(plan.Id));
        await cut.InvokeAsync(() => Session.Select(plan.Id));

        var rows = cut.FindAll(".row.is-link");
        Assert.Equal(outgoing.Select(Session.SpokenName).Order(), rows.Select(r => r.GetAttribute("aria-label")!).Order());
        Assert.All(rows, r => Assert.Equal("false", r.GetAttribute("aria-selected")));

        rows[0].Click();

        var chosen = outgoing.Single(l => Session.SpokenName(l) == rows[0].GetAttribute("aria-label"));
        Assert.Equal(chosen.Id, Session.Selected);
        Assert.Equal("Link", cut.Find("aside.column .column-head .kind").TextContent);
        Assert.Single(cut.FindAll(".row.is-link.selected"));
    }

    [Fact]
    public void A_repository_level_board_comes_after_the_desk_and_before_the_tasks()
    {
        Open("concept");
        var cut = RenderList();

        var inside = cut.Find(".outline > .branch > .inside");
        var rows = inside.Children.Where(c => c.ClassList.Contains("branch")).Select(c => c.QuerySelector(".row")!).ToList();

        Assert.Equal(["row:demo/@desk", "row:demo/@board/notes"], rows.Take(2).Select(r => r.GetAttribute("id")));
        Assert.Contains("is-board", rows[1].ClassList);
        Assert.Contains("is-task", rows[2].ClassList);
    }
}
