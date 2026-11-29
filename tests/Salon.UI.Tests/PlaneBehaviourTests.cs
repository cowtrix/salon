using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Pages;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

public class PlaneModuleTests() : PlaneContext(importOpen: false)
{
    private static object? Option(object?[] start, string name)
    {
        var options = start[2]!;
        return options.GetType().GetProperty(name)!.GetValue(options);
    }

    private static string Source(string name)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(dir!.FullName, "Salon.slnx")))
        {
            dir = dir.Parent;
        }

        return File.ReadAllText(Path.Combine(dir.FullName, "src", "Salon.UI", "wwwroot", name));
    }

    [Fact]
    public void Nothing_is_drawn_and_the_module_is_not_started_until_it_has_been_imported()
    {
        Open("swarm");

        var cut = RenderPlane();

        Assert.Equal([ModulePath], Script.Imports);
        Assert.Empty(Script.Calls);
        Assert.Empty(cut.FindAll(".mark"));
        Assert.Empty(cut.FindAll(".region"));
        Assert.Empty(cut.Find(".plane-view").Children);
        Assert.Equal("0", cut.Find(".plane").GetAttribute("tabindex"));
    }

    [Fact]
    public void Once_the_module_is_imported_it_is_started_with_the_plane_and_then_the_plane_is_drawn()
    {
        Open("three-repositories");
        var cut = RenderPlane();

        Script.Open();
        cut.WaitForState(() => cut.FindAll(".mark").Count > 0);

        var start = Assert.Single(Script.Of("start"));
        var layout = cut.Instance.Layout;
        Assert.Equal([ModulePath], Script.Imports);
        Assert.Equal("start", Script.Calls[0].Name);
        Assert.IsType<ElementReference>(start[0]);
        Assert.NotNull(((ElementReference)start[0]!).Id);
        Assert.IsType<Microsoft.JSInterop.DotNetObjectReference<SkinPlane>>(start[1]);
        Assert.Equal(layout.Bounds, Option(start, "bounds"));
        Assert.Equal(2d, Option(start, "maxZoom"));
        Assert.Equal("salon.plane.view", Option(start, "key"));
        Assert.Null(Option(start, "show"));
        Assert.Equal(layout.RegionOf("demo")!.Box, Option(start, "first"));
    }

    [Fact]
    public void A_selection_the_page_opens_with_is_what_the_module_is_asked_to_show_first()
    {
        Open("three-repositories");
        var task = FirstOf(World.World, NodeKind.Task, n => n.Live);
        Session.Select(task.Id);
        var cut = RenderPlane();

        Script.Open();
        cut.WaitForState(() => cut.FindAll(".mark").Count > 0);

        Assert.Equal(cut.Instance.Layout.Reach(World.World, task.Id), Option(Assert.Single(Script.Of("start")), "show"));
    }

    [Fact]
    public async Task The_module_is_imported_once_whatever_happens_to_the_plane_afterwards()
    {
        Open("three-repositories");
        var cut = RenderPlane();
        Script.Open();
        cut.WaitForState(() => cut.FindAll(".mark").Count > 0);

        await Settle(cut, 1, "atlas");
        Session.Select(FirstOf(World.World, NodeKind.Task).Id);
        cut.Render(p => p.Add(x => x.World, World.World));
        await Settle(cut, 0.05, "garden");

        Assert.Equal([ModulePath], Script.Imports);
        Assert.Single(Script.Of("start"));
    }

    [Fact]
    public async Task Disposing_the_plane_stops_the_module()
    {
        Open("three-repositories");
        var cut = RenderPlane();
        Script.Open();
        cut.WaitForState(() => cut.FindAll(".mark").Count > 0);

        await DisposeComponentsAsync();

        var stop = Assert.Single(Script.Of("stop"));
        Assert.IsType<ElementReference>(stop[0]);
    }

    [Fact]
    public async Task A_change_of_the_worlds_size_tells_the_module_the_new_bounds_and_nothing_else_does()
    {
        Open("thirty-live");
        var cut = RenderPlane();
        Script.Open();
        cut.WaitForState(() => cut.FindAll(".mark").Count > 0);
        Assert.Empty(Script.Of("resize"));

        await World.StartAsync("demo", "More", "direct", null);
        cut.Render(p => p.Add(x => x.World, World.World));
        Assert.Empty(Script.Of("resize"));

        var third = new WorldView([.. World.World.Nodes, new WorldNode { Id = "extra", Kind = NodeKind.Repository, Label = "extra" }, new WorldNode { Id = "extra2", Kind = NodeKind.Repository, Label = "extra2" }], World.World.Links);
        Session.Show(third);
        cut.Render(p => p.Add(x => x.World, third));

        var resize = Assert.Single(Script.Of("resize"));
        Assert.Equal(cut.Instance.Layout.Bounds, resize[1]);
    }

    [Fact]
    public async Task The_component_writes_no_position_or_scale_on_the_group_the_module_moves_and_never_changes_a_class_of_the_plane()
    {
        Open("three-repositories");
        Script.Open();
        var cut = RenderPlane();
        cut.WaitForState(() => cut.FindAll(".mark").Count > 0);

        string[] Attributes(string selector) => [.. cut.Find(selector).Attributes.Where(a => a.Name != "aria-activedescendant").Select(a => $"{a.Name}={a.Value}")];
        var plane = Attributes(".plane");
        var view = Attributes(".plane-view");

        void Same()
        {
            Assert.Equal(plane, Attributes(".plane"));
            Assert.Equal(view, Attributes(".plane-view"));
            Assert.Equal(["class=plane-view"], Attributes(".plane-view"));
            Assert.DoesNotContain(Attributes(".plane"), a => a.StartsWith("style=", StringComparison.Ordinal));
        }

        Same();
        await Settle(cut, 0.05, "atlas");
        Same();
        await Settle(cut, 1, "garden");
        Same();
        Session.Select(FirstOf(World.World, NodeKind.Task).Id);
        cut.Render(p => p.Add(x => x.World, World.World));
        Same();
        cut.Find(".plane").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        Same();
        await World.StartAsync("demo", "Another", "direct", null);
        Session.Show(World.World);
        cut.Render(p => p.Add(x => x.World, World.World));
        Same();
        Assert.Contains("plane", plane.Single(a => a.StartsWith("class=", StringComparison.Ordinal)));
        Assert.DoesNotContain(cut.FindAll(".plane, .plane-view, .plane-svg"), e => e.HasAttribute("transform") || e.HasAttribute("style"));
    }

    [Fact]
    public void The_module_zooms_about_the_pointer_and_keeps_the_zoom_within_bounds()
    {
        var script = Source("plane.js");

        Assert.Contains("addEventListener('wheel', state.onWheel, { passive: false })", script);
        Assert.Contains("Math.exp(-turn", script);
        Assert.Contains("clamp(aim * Math.exp(", script);
        Assert.Contains("set(wx - px / z, wy - py / z, z)", script);
        Assert.Contains("state.zoom = clamp(zoom, minZoom(), state.maxZoom)", script);
        Assert.Contains("const OUT = 3;", script);
        Assert.Contains("state.bounds.width * OUT", script);
        Assert.Contains("state.bounds.height * OUT", script);
        Assert.DoesNotContain("* 1.1", script);
    }

    [Fact]
    public void The_module_keeps_the_view_in_the_tabs_storage_and_reports_where_it_comes_to_rest()
    {
        var script = Source("plane.js");

        Assert.Contains("sessionStorage.setItem(state.key", script);
        Assert.Contains("sessionStorage.getItem(state.key", script);
        Assert.DoesNotContain("localStorage", script);
        Assert.Contains("page.invokeMethodAsync('ViewSettled'", script);
    }

    [Fact]
    public void The_module_swallows_the_click_that_ends_a_drag()
    {
        var script = Source("plane.js");

        Assert.Contains("element.addEventListener('click', state.onClick, true)", script);
        Assert.Contains("element.removeEventListener('click', state.onClick, true)", script);
        var handler = script[script.IndexOf("state.onClick = ", StringComparison.Ordinal)..];
        handler = handler[..handler.IndexOf("};", StringComparison.Ordinal)];
        Assert.Contains("if (state.dragged)", handler);
        Assert.Contains("e.stopPropagation()", handler);
    }
}

public class PlaneNavigationTests : PlaneContext
{
    private IRenderedComponent<PlanePage> Page()
    {
        var cut = RenderPage();
        cut.WaitForState(() => cut.FindAll(".mark").Count > 0);
        return cut;
    }

    private static SkinPlane Skin(IRenderedComponent<PlanePage> page) => page.FindComponent<SkinPlane>().Instance;

    [Fact]
    public async Task Going_to_a_repository_asks_the_module_to_move_to_that_regions_rectangle()
    {
        Open("three-repositories");
        var cut = RenderPlane();

        Session.GoTo("atlas");

        cut.WaitForAssertion(() => Assert.Single(Script.Of("moveTo")));
        var move = Script.Of("moveTo").Single();
        Assert.IsType<ElementReference>(move[0]);
        Assert.Equal(cut.Instance.Layout.RegionOf("atlas")!.Box, move[1]);
        Assert.Equal("atlas", Session.Repository);

        Session.GoTo("garden");

        cut.WaitForAssertion(() => Assert.Equal(2, Script.Of("moveTo").Count()));
        Assert.Equal(cut.Instance.Layout.RegionOf("garden")!.Box, Script.Of("moveTo").Last()[1]);
        await Task.CompletedTask;
    }

    [Fact]
    public void Going_to_a_task_asks_the_module_to_show_it_with_its_parts_and_room_about_them()
    {
        Open("three-repositories");
        var cut = RenderPlane();
        var task = FirstOf(World.World, NodeKind.Task, n => n.Live);

        Session.GoTo(task.Id);

        cut.WaitForAssertion(() => Assert.Single(Script.Of("moveTo")));
        Assert.Equal(cut.Instance.Layout.Reach(World.World, task.Id), Script.Of("moveTo").Single()[1]);
    }

    [Fact]
    public void Going_to_something_that_is_not_in_the_world_asks_the_module_for_nothing()
    {
        Open("three-repositories");
        var cut = RenderPlane();

        Session.GoTo("nowhere");

        Assert.Empty(Script.Of("moveTo"));
        Assert.Empty(cut.FindAll(".nothing"));
    }

    [Fact]
    public async Task A_disposed_plane_no_longer_hears_that_someone_wants_to_go_somewhere()
    {
        Open("three-repositories");
        RenderPlane();
        await DisposeComponentsAsync();

        Session.GoTo("atlas");

        Assert.Empty(Script.Of("moveTo"));
    }

    [Fact]
    public async Task Selecting_an_agent_with_several_attempts_shows_them_over_the_picture_and_clearing_hides_them()
    {
        Open("review-loop");
        var agent = World.World.Nodes.First(n => n.Kind == NodeKind.Agent && World.World.Children(n.Id).Count() > 1);
        var attempts = World.World.Children(agent.Id).Select(a => a.Id).ToList();
        var cut = Page();
        Assert.DoesNotContain(Marks(cut).Values, m => Kind(m) == "attempt");

        await cut.InvokeAsync(() => Session.Select(agent.Id));

        cut.WaitForAssertion(() => Assert.Equal(attempts.Order(StringComparer.Ordinal), Marks(cut).Where(m => Kind(m.Value) == "attempt").Select(m => m.Key).Order(StringComparer.Ordinal)));
        var during = Marks(cut);
        Assert.All(attempts, a => Assert.Contains("over", during[a].ClassList));
        Assert.Contains("selected", during[agent.Id].ClassList);

        await cut.InvokeAsync(() => Session.Clear());

        cut.WaitForAssertion(() => Assert.DoesNotContain(Marks(cut).Values, m => Kind(m) == "attempt"));
        Assert.Contains(agent.Id, Marks(cut).Keys);
    }

    [Fact]
    public async Task A_change_in_the_feed_keeps_the_selection_and_asks_the_module_for_nothing()
    {
        Open("thirty-live");
        var cut = Page();
        var chosen = FirstOf(World.World, NodeKind.Task, n => n.Live && !n.WaitsOnHuman);
        await cut.InvokeAsync(() => Session.Select(chosen.Id));
        cut.WaitForAssertion(() => Assert.Contains("selected", Marks(cut)[chosen.Id].ClassList));
        var calls = Script.Calls.Count;
        var before = World.World;

        World.Advance(MockWorld.Start);
        World.Advance(MockWorld.Start + TimeSpan.FromSeconds(30));

        cut.WaitForAssertion(() => Assert.NotSame(before, Session.World));
        Assert.Equal(chosen.Id, Session.Selected);
        cut.WaitForAssertion(() => Assert.Contains("selected", Marks(cut)[chosen.Id].ClassList));
        Assert.Equal(calls, Script.Calls.Count);
    }

    [Fact]
    public async Task A_task_that_finishes_keeps_its_element_and_is_given_its_new_place_by_a_style()
    {
        Open("thirty-live");
        var cut = Page();
        var waiting = AtGate();
        var kept = FirstOf(World.World, NodeKind.Task, n => n.Live && !n.WaitsOnHuman);
        await cut.InvokeAsync(() => Session.Select(kept.Id));
        cut.WaitForAssertion(() => Assert.Contains("selected", Marks(cut)[kept.Id].ClassList));
        var element = cut.FindComponents<PlaneMark>().Single(m => m.Instance.Node.Id == waiting.Id).Instance;
        var style = Marks(cut)[waiting.Id].GetAttribute("style");
        var calls = Script.Calls.Count;
        var boundsBefore = Skin(cut).Layout.Bounds;

        var decided = await World.DecideAsync(waiting.Repository!, waiting.TaskId!, approve: true, "");

        Assert.True(decided.Done);
        cut.WaitForAssertion(() => Assert.NotEqual(style, Marks(cut)[waiting.Id].GetAttribute("style")));
        var mark = Marks(cut)[waiting.Id];
        Assert.Equal($"mark:{waiting.Id}", mark.GetAttribute("id"));
        Assert.Same(element, cut.FindComponents<PlaneMark>().Single(m => m.Instance.Node.Id == waiting.Id).Instance);
        Assert.Contains(At(Skin(cut).Layout.Find(waiting.Id)!), mark.GetAttribute("style"));
        Assert.False(Session.World.Find(waiting.Id)!.Live);
        Assert.Equal(kept.Id, Session.Selected);
        var since = Script.Calls.Skip(calls).ToList();
        // A region is sized from the world's largest possible fan, not from what stands where, so a task that
        // finishes may leave the whole picture the size it was: the plane is told of a new size only if it changed.
        if (Skin(cut).Layout.Bounds == boundsBefore)
            Assert.Empty(since);
        else
        {
            var resize = Assert.Single(since);
            Assert.Equal("resize", resize.Name);
            Assert.Equal(Skin(cut).Layout.Bounds, resize.Arguments[1]);
        }
    }

    [Fact]
    public async Task A_change_that_moves_nothing_draws_nothing_and_a_task_that_finishes_draws_again_only_what_moved_or_changed()
    {
        Open("thirty-live");
        var drawn = new List<string>();
        var cut = RenderPlane(drawn.Add);
        await Settle(cut, 1, "demo");
        var waiting = AtGate();
        var before = Marks(cut).ToDictionary(m => m.Key, m => m.Value.GetAttribute("style"));
        Assert.True(before.Count > 30);
        drawn.Clear();

        cut.Render(p => p.Add(x => x.World, World.World));
        Assert.Empty(drawn);

        await World.DecideAsync(waiting.Repository!, waiting.TaskId!, approve: true, "");
        Session.Show(World.World);
        cut.Render(p => p.Add(x => x.World, World.World));

        var after = Marks(cut).ToDictionary(m => m.Key, m => m.Value.GetAttribute("style"));
        var moved = after.Where(m => before[m.Key] != m.Value).Select(m => m.Key).ToList();
        Assert.Contains(waiting.Id, drawn);
        Assert.Contains(waiting.Id, moved);
        Assert.Equal(drawn.Count, drawn.Distinct().Count());
        Assert.All(moved, id => Assert.Contains(id, drawn));
        Assert.All(drawn, id =>
        {
            var node = World.World.Find(id)!;
            Assert.True(moved.Contains(id) || node.Kind == NodeKind.Desk || (node.TaskId == waiting.TaskId && node.Repository == waiting.Repository), $"{id} was drawn again though it neither moved nor changed");
        });
    }

    [Fact]
    public async Task The_page_listens_to_the_feed_once_and_stops_when_it_is_disposed()
    {
        CountingFeed? counting = null;
        Open("swarm", world => counting = new CountingFeed(world));
        Assert.Equal(0, counting!.Listeners);

        var cut = Page();
        Assert.Equal(1, counting.Listeners);

        cut.Render();
        Session.Select(FirstOf(World.World, NodeKind.Task).Id);
        World.Advance(MockWorld.Start);
        World.Advance(MockWorld.Start + TimeSpan.FromSeconds(30));
        Assert.Equal(1, counting.Listeners);

        await DisposeComponentsAsync();
        Assert.Equal(0, counting.Listeners);
    }

    [Fact]
    public async Task The_plane_is_one_tab_stop_and_no_mark_is_another()
    {
        Open("swarm");
        var cut = RenderPlane();
        await Settle(cut, 1, "demo");

        Assert.Equal("0", cut.Find(".plane").GetAttribute("tabindex"));
        Assert.NotEmpty(cut.FindAll(".mark"));
        Assert.Empty(cut.FindAll(".plane [tabindex]"));
    }

    private static void Press(IRenderedComponent<SkinPlane> cut, string key) => cut.Find(".plane").KeyDown(new KeyboardEventArgs { Key = key });

    [Fact]
    public async Task Arrow_keys_move_focus_between_siblings_and_the_plane_names_the_mark_that_has_it()
    {
        Open("three-repositories");
        var cut = RenderPlane();
        await SettleOver(cut, 0.05);

        void At(string expected)
        {
            var drawn = Marks(cut).ContainsKey(expected);
            Assert.Equal(expected, Session.Focus);
            Assert.Equal(drawn ? $"mark:{expected}" : $"region:{expected}", cut.Find(".plane").GetAttribute("aria-activedescendant"));
            Assert.Equal(drawn ? [expected] : [], cut.FindAll(".mark.focused").Select(NodeId));
        }

        Assert.Null(cut.Find(".plane").GetAttribute("aria-activedescendant"));
        Press(cut, "ArrowRight");
        At("demo");
        Press(cut, "ArrowRight");
        At("atlas");
        Press(cut, "ArrowDown");
        At("garden");
        Press(cut, "ArrowRight");
        At("garden");
        Press(cut, "ArrowLeft");
        At("atlas");
        Press(cut, "ArrowUp");
        At("demo");
        Press(cut, "ArrowUp");
        At("demo");
        Press(cut, "a");
        At("demo");
        Assert.Empty(Script.Of("moveTo"));
    }

    [Fact]
    public async Task Enter_goes_into_what_a_mark_holds_or_selects_when_it_holds_nothing_and_space_selects()
    {
        Open("three-repositories");
        var cut = RenderPlane();
        await SettleOver(cut, 0.05);
        Press(cut, "ArrowRight");
        var children = Session.Children("demo");

        Press(cut, "Enter");

        Assert.Equal(children[0].Id, Session.Focus);
        Assert.Equal(NodeKind.Desk, children[0].Kind);
        Assert.Null(Session.Selected);

        Press(cut, "Enter");

        Assert.Equal(children[0].Id, Session.Selected);

        Press(cut, "Escape");
        Press(cut, "Escape");
        Assert.Equal("demo", Session.Focus);
        Assert.Null(Session.Selected);

        Press(cut, " ");

        Assert.Equal("demo", Session.Selected);
        Assert.Contains("focused", cut.Find("[id='region:demo'] .region-box").ClassList);
    }

    [Fact]
    public async Task Escape_clears_a_selection_first_and_otherwise_goes_out_to_the_parent()
    {
        Open("three-repositories");
        var cut = RenderPlane();
        await SettleOver(cut, 0.4);
        var task = FirstOf(World.World, NodeKind.Task, n => n.Live);
        Session.Select(task.Id);
        cut.Render(p => p.Add(x => x.World, World.World));
        Assert.Equal(task.Id, Session.Focus);

        Press(cut, "Escape");

        Assert.Null(Session.Selected);
        Assert.Equal(task.Id, Session.Focus);
        Assert.DoesNotContain("selected", Marks(cut)[task.Id].ClassList);

        Press(cut, "Escape");

        Assert.Equal(task.Repository, Session.Focus);
        Press(cut, "Escape");
        Assert.Equal(task.Repository, Session.Focus);
    }

    [Fact]
    public async Task Entering_a_repository_focuses_its_desk_on_the_plane_and_a_mark_in_view_is_not_moved_to()
    {
        Open("three-repositories");
        var cut = RenderPlane();
        await SettleOver(cut, 0.05);
        Press(cut, "ArrowRight");
        var desk = WorldView.DeskNodeId("demo");
        Assert.Equal($"region:demo", cut.Find(".plane").GetAttribute("aria-activedescendant"));

        Press(cut, "Enter");

        Assert.Equal(desk, Session.Focus);
        Assert.Contains("focused", Marks(cut)[desk].ClassList);
        Assert.Equal($"mark:{desk}", cut.Find(".plane").GetAttribute("aria-activedescendant"));
        Assert.Empty(Script.Of("moveTo"));
    }

    [Fact]
    public async Task Focus_on_a_mark_out_of_view_asks_the_module_to_move_to_it_and_one_in_view_does_not()
    {
        Open("three-repositories");
        var cut = RenderPlane();
        await Settle(cut, 0.05, "demo");

        Press(cut, "ArrowRight");
        Assert.Equal("demo", Session.Focus);
        Assert.Empty(Script.Of("moveTo"));

        Press(cut, "ArrowRight");
        Assert.Equal("atlas", Session.Focus);
        Assert.Equal(cut.Instance.Layout.RegionOf("atlas")!.Box, Assert.Single(Script.Of("moveTo"))[1]);

        await Settle(cut, 0.05, "atlas");
        Press(cut, "ArrowLeft");
        Assert.Equal("demo", Session.Focus);
        Assert.Equal(2, Script.Of("moveTo").Count());
        Assert.Equal(cut.Instance.Layout.RegionOf("demo")!.Box, Script.Of("moveTo").Last()[1]);
    }

    [Fact]
    public async Task Every_mark_and_every_link_has_a_spoken_name_of_kind_label_and_state()
    {
        var mock = Open("swarm");
        OpenEveryTask();
        var cut = RenderPlane();
        await Settle(cut, 1, "demo");

        var marks = Marks(cut);

        Assert.NotEmpty(marks);
        Assert.All(marks, pair =>
        {
            var name = WorldSession.SpokenName(mock.World.Find(pair.Key)!, mock.World);
            Assert.Equal(name, pair.Value.GetAttribute("aria-label"));
            Assert.Equal(name, pair.Value.QuerySelector("title")!.TextContent);
        });
        var drawn = mock.World.Links.Where(l => marks.ContainsKey(l.From) && marks.ContainsKey(l.To)).Select(Session.SpokenName).Order().ToList();
        Assert.NotEmpty(drawn);
        Assert.Equal(drawn, cut.FindAll("path.link").Select(p => p.GetAttribute("aria-label")!).Order());
        Assert.Contains(marks.Values, m => m.GetAttribute("aria-label")!.StartsWith("Agent ", StringComparison.Ordinal));
    }

    [Fact]
    public void A_mark_that_waits_on_you_says_so_in_its_name()
    {
        var node = new WorldNode { Id = "a/b", Kind = NodeKind.Gate, Label = "approve", State = NodeState.AwaitingHuman, WaitsOnHuman = true };

        Assert.Equal("Gate approve, waiting on you", WorldSession.SpokenName(node));
    }
}
