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

/// <summary>Entering the list with a selection, and what the reader does after.</summary>
public class OutlineRevealTests : PlaneContext
{
    /// <summary>A feed whose world lacks some things until they arrive.</summary>
    private sealed class LateFeed(IWorldFeed inner, Func<string, bool> late) : IWorldFeed
    {
        private bool _arrived;

        public WorldView World => _arrived ? inner.World : new WorldView(inner.World.Nodes.Where(n => !late(n.Id)), []);

        public string? Notice => null;

        public DeskDetail? Desk(string nodeId) => inner.Desk(nodeId);

        public BoardDetail? Board(string nodeId) => inner.Board(nodeId);

        public Conversation? Conversation(string id) => inner.Conversation(id);

        public event Action? Changed;

        public void Arrive()
        {
            _arrived = true;
            Changed?.Invoke();
        }

        public void Refresh() => Changed?.Invoke();
    }

    private const string Plan = "demo/@plan/DEM-PL-30";
    private const string History = "[id='history:demo/@desk']";

    private static string RowOf(string nodeId) => $"[id='row:{nodeId}']";

    /// <summary>The finished task of the last finished plan, and the step it is in.</summary>
    private (string Task, string Step) Nested()
    {
        var step = Session.World.Children(Plan).Single().Id;
        return (Session.World.Children(step).Single().Id, step);
    }

    private IRenderedComponent<TasksPage> EnterAt(string id)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo($"list?at={Uri.EscapeDataString(id)}");
        return RenderList();
    }

    private IEnumerable<object?> Revealed() => Script.Of("reveal").Select(a => a[0]);

    [Fact]
    public async Task A_nested_finished_selection_is_shown_on_entry_and_brought_into_view_once()
    {
        Open("long-history");
        var (task, _) = Nested();

        var cut = EnterAt(task);

        cut.WaitForAssertion(() => Assert.Equal([$"row:{task}"], Revealed()));
        Assert.Equal("true", cut.Find(RowOf(task)).GetAttribute("aria-selected"));
        await cut.InvokeAsync(() => Session.Show(World.World));
        Assert.Single(Revealed());
    }

    [Fact]
    public async Task What_the_reader_folds_about_the_selection_stays_folded_when_the_feed_changes()
    {
        LateFeed feed = null!;
        Open("long-history", w => feed = new LateFeed(w, _ => false));
        var (task, step) = Nested();
        var cut = EnterAt(task);

        cut.Find(RowOf(Plan)).QuerySelector("button.twist")!.Click();
        await cut.InvokeAsync(feed.Refresh);

        Assert.Empty(cut.FindAll(RowOf(step)));
        Assert.Equal(task, Session.Selected);
        Assert.Equal($"row:{Plan}", cut.Find(".outline").GetAttribute("aria-activedescendant"));

        cut.Find(History).Click();
        await cut.InvokeAsync(feed.Refresh);

        Assert.Empty(cut.FindAll(RowOf(Plan)));
        Assert.Single(Revealed());
    }

    [Fact]
    public async Task A_link_opened_before_its_row_has_arrived_brings_it_into_view_when_it_does_and_only_then()
    {
        LateFeed feed = null!;
        var task = "";
        Open("long-history", w =>
        {
            task = w.World.Children(w.World.Children(Plan).Single().Id).Single().Id;
            return feed = new LateFeed(w, id => id == task || id.StartsWith(Plan, StringComparison.Ordinal));
        }, show: false);
        var cut = EnterAt(task);
        Assert.Empty(Revealed());

        await cut.InvokeAsync(feed.Arrive);

        cut.WaitForAssertion(() => Assert.Equal([$"row:{task}"], Revealed()));
        Assert.Equal(task, Session.Selected);
        await cut.InvokeAsync(feed.Refresh);
        Assert.Single(Revealed());
    }
}

public class OutlineTests : PlaneContext
{
    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    private static string RowOf(string nodeId) => $"[id='row:{nodeId}']";

    private static IReadOnlyList<string> RowIds(IRenderedComponent<TasksPage> cut) => [.. cut.FindAll(".outline .row:not(.is-link):not(.is-fold)").Select(r => r.GetAttribute("id")!["row:".Length..])];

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

            foreach (var holder in Session.World.Nodes.Where(n => Session.Children(n.Id).Any(c => Session.GroupOf(c) == PlanGroup.History) && !Session.HistoryShown(n.Id)))
            {
                Session.ToggleHistory(holder.Id);
            }
        });
    }

    private const string Desk = "demo/@desk";

    private const string History = $"[id='history:{Desk}']";

    private static IReadOnlyList<string> InDesk(IRenderedComponent<TasksPage> cut) =>
    [
        .. cut.Find(RowOf(Desk)).ParentElement!.QuerySelector(":scope > .inside")!.Children.Select(c =>
            c.ClassList.Contains("branch") ? c.QuerySelector(":scope > .row")!.GetAttribute("id")!["row:".Length..] : c.TextContent.Trim().TrimStart('▸', '▾').Trim()),
    ];

    private static string Plan(int number) => $"{Desk.Split('/')[0]}/@plan/DEM-PL-{number}";

    private static void Press(IRenderedComponent<TasksPage> cut, params string[] keys)
    {
        foreach (var key in keys)
        {
            cut.Find(".outline").KeyDown(new KeyboardEventArgs { Key = key });
        }
    }

    private static string? Active(IRenderedComponent<TasksPage> cut) => cut.Find(".outline").GetAttribute("aria-activedescendant");

    [Fact]
    public void Plans_are_listed_by_attention_then_work_then_history_which_is_folded_with_a_count()
    {
        Open("plan-groups");
        var cut = RenderList();

        // The two under way have no task at work, so the heading does not call them running.
        Assert.Equal(["Needs attention", Plan(5), "Waiting", Plan(3), Plan(4), "Finished (2)"], InDesk(cut));
        Assert.DoesNotContain("running", cut.Find(RowOf(Plan(3))).TextContent);

        cut.Find(History).Click();

        Assert.Equal(["Needs attention", Plan(5), "Waiting", Plan(3), Plan(4), "Finished (2)", Plan(1), Plan(2)], InDesk(cut));
        Assert.DoesNotContain("finished", cut.Find(RowOf(Plan(1))).TextContent.Replace("Plan", ""));
        Assert.Contains("declined", cut.Find(RowOf(Plan(2))).TextContent, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void The_arrows_follow_the_rows_as_shown_and_open_and_close_the_finished_plans()
    {
        Open("plan-groups");
        var cut = RenderList();
        Press(cut, "ArrowDown", "Enter", "Enter");
        Assert.Equal($"row:{Plan(5)}", Active(cut));

        Press(cut, "ArrowDown", "ArrowDown", "ArrowDown", "ArrowDown");
        Assert.Equal($"history:{Desk}", Active(cut));
        Assert.Empty(cut.FindAll(RowOf(Plan(1))));

        Press(cut, "Enter", "ArrowDown");
        Assert.Equal($"row:{Plan(1)}", Active(cut));

        Press(cut, "ArrowUp", " ");
        Assert.Equal($"history:{Desk}", Active(cut));
        Assert.Empty(cut.FindAll(RowOf(Plan(1))));

        Press(cut, "ArrowUp");
        Assert.Equal($"row:{Plan(4)}", Active(cut));

        Press(cut, "ArrowDown", "Escape");
        Assert.Equal($"row:{Desk}", Active(cut));
    }

    [Fact]
    public void A_repository_whose_plans_are_all_finished_shows_their_count_and_the_keys_reach_them()
    {
        Open("finished-plans");
        var cut = RenderList();
        Assert.Equal(["Finished (3)"], InDesk(cut));

        Press(cut, "ArrowDown", "Enter", "Enter");
        Assert.Equal($"history:{Desk}", Active(cut));
        Press(cut, "Enter", "ArrowDown", "ArrowDown");

        Assert.Equal($"row:{Plan(2)}", Active(cut));
        Assert.Equal(["Finished (3)", Plan(1), Plan(2), Plan(3)], InDesk(cut));
    }

    [Fact]
    public async Task A_plan_that_finishes_while_its_row_has_focus_keeps_the_row_in_view()
    {
        var world = Open("plan-groups").World;
        var cut = RenderList();
        Press(cut, "ArrowDown", "Enter", "Enter", "ArrowDown");
        Assert.Equal($"row:{Plan(3)}", Active(cut));

        var after = new WorldView(world.Nodes.Select(n => n.Id == Plan(3) ? n with { Live = false, State = NodeState.Passed } : n), world.Links);
        await cut.InvokeAsync(() => Session.Show(after));
        cut.Render(p => { });

        Assert.Equal($"row:{Plan(3)}", Active(cut));
        Assert.Single(cut.FindAll(RowOf(Plan(3))));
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

        var rows = cut.FindAll(".outline .row:not(.is-link):not(.is-fold)");
        // Where there are no follow-ups there is no row for them.
        var listed = mock.World.Nodes.Where(n => n.Kind != NodeKind.FollowUps || mock.World.Children(n.Id).Any());
        Assert.Equal(listed.Select(n => n.Id).Order(StringComparer.Ordinal), rows.Select(r => r.GetAttribute("id")!["row:".Length..]).Order(StringComparer.Ordinal));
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
        Assert.Equal(mock.World.Nodes.Count(n => n.Repository == "atlas" && n.Kind is NodeKind.Task or NodeKind.Desk or NodeKind.Board) + 1, rows.Count);
    }

    [Fact]
    public void Tasks_sit_under_a_caption_for_waiting_on_you_under_way_and_finished_in_that_order()
    {
        Open("three-repositories");
        var cut = RenderList();

        var inside = cut.Find(".outline > .branch .inside");
        var sequence = inside.Children.Select(c => c.ClassList.Contains("group-name") ? c.TextContent : c.ClassList.Contains("branch") ? c.QuerySelector(".row")!.GetAttribute("id")! : "?").ToList();

        var captions = sequence.Where(s => !s.StartsWith("row:", StringComparison.Ordinal)).ToList();
        Assert.Equal(["Waiting on you", "Running", "Finished"], captions);
        var first = sequence.IndexOf("Waiting on you");
        Assert.True(first > 0);
        Assert.True(sequence.IndexOf("Running") > first && sequence.IndexOf("Finished") > sequence.IndexOf("Running"));
        Assert.Contains("is-desk", inside.Children[0].QuerySelector(".row")!.ClassList);
        Assert.Equal(NodeState.AwaitingHuman, World.World.Find(sequence[first + 1]["row:".Length..])!.State);
    }

    [Fact]
    public void A_task_that_waits_for_its_turn_to_merge_is_listed_under_waiting_and_not_running()
    {
        Open("merge-queue");
        var cut = RenderList();

        var task = Assert.Single(World.World.Nodes, n => n is { Kind: NodeKind.Task, WaitsToMerge: true });
        var rows = cut.Find(RowOf(task.Id)).ParentElement!.ParentElement!.Children.ToList();
        var at = rows.FindIndex(c => c.QuerySelector(":scope > .row")?.GetAttribute("id") == $"row:{task.Id}");

        Assert.Equal("Waiting", rows.Take(at).Last(c => c.ClassList.Contains("group-name")).TextContent);
        Assert.Contains("waiting: a turn to merge", rows[at].TextContent, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_repository_with_no_tasks_holds_only_its_desk()
    {
        var feed = new FakeFeed { Repositories = [new("demo", FakeFeed.DemoPath), new("empty", @"C:\work\empty")] }.With(Samples.AtGate());
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddWorld(feed);
        JSInterop.Mode = JSRuntimeMode.Loose;

        var cut = Render<TasksPage>();

        var empty = cut.Find(RowOf("empty")).ParentElement!;
        Assert.Equal([WorldView.DeskNodeId("empty")], empty.QuerySelectorAll(".inside .row").Select(r => r.GetAttribute("id")!["row:".Length..]));
        Assert.Contains("is-desk", empty.QuerySelector(".inside .row")!.ClassList);
        Assert.Empty(empty.QuerySelectorAll(".row.is-task"));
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
        Assert.Equal(stalled.Order(StringComparer.Ordinal), cut.FindAll(".row.is-task").Where(r => r.GetAttribute("aria-label")!.Contains("stalled", StringComparison.Ordinal)).Select(r => r.GetAttribute("id")!["row:".Length..]).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_repository_whose_folder_is_missing_is_marked_missing()
    {
        var feed = new FakeFeed { Repositories = [new("demo", FakeFeed.DemoPath), new("gone", @"C:\work\gone", Missing: true)] }.With(Samples.AtGate());
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddWorld(feed);
        JSInterop.Mode = JSRuntimeMode.Loose;

        var cut = Render<TasksPage>();

        Assert.Equal(["", "Missing"], cut.FindAll(".row.is-repository").Select(r => r.QuerySelector(".problem")?.TextContent ?? ""));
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
