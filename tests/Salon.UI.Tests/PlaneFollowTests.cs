using System.Reflection;
using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

public class PlaneFollowTests : PlaneContext
{
    private static int Listeners(WorldSession session) =>
        ((Delegate?)typeof(WorldSession).GetField("Wanted", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session))?.GetInvocationList().Length ?? 0;

    /// <summary>One repository "r" with tasks t0.., the first <paramref name="waiting"/> of them waiting on the human.</summary>
    private static WorldView Tiny(int waiting, int tasks = 3, bool missing = false) => new(
        [
            new WorldNode { Id = "r", Kind = NodeKind.Repository, Label = "r", State = missing ? NodeState.Failed : NodeState.Waiting, Repository = "r" },
            .. Enumerable.Range(0, tasks).Select(i => new WorldNode
            {
                Id = $"r/t{i}",
                Kind = NodeKind.Task,
                Label = $"t{i}",
                Parent = "r",
                Repository = "r",
                TaskId = $"t{i}",
                Live = true,
                WaitsOnHuman = i < waiting,
                State = i < waiting ? NodeState.AwaitingHuman : NodeState.Running,
            }),
        ],
        []);

    private IRenderedComponent<SkinPlane> RenderOver(WorldView world, Action<string>? drawn = null)
    {
        Session.Show(world);
        return Render<SkinPlane>(p =>
        {
            p.Add(x => x.World, world).Add(x => x.Session, Session);
            if (drawn is not null)
            {
                p.Add(x => x.OnMarkDrawn, drawn);
            }
        });
    }

    private IRenderedComponent<Pages.PlanePage> LivePage()
    {
        var page = RenderPage();
        page.WaitForState(() => page.FindAll(".mark").Count > 0);
        return page;
    }

    [Fact]
    public async Task The_plane_stops_listening_to_the_session_when_it_goes()
    {
        Open("three-repositories");
        Assert.Equal(0, Listeners(Session));

        RenderPlane();
        Assert.Equal(1, Listeners(Session));

        await DisposeComponentsAsync();

        Assert.Equal(0, Listeners(Session));
    }

    [Fact]
    public async Task A_repository_mark_is_drawn_again_when_only_what_waits_on_the_human_changes()
    {
        Open("quiet-task");
        var drawn = new List<string>();
        var cut = RenderOver(Tiny(waiting: 0), drawn.Add);
        await Settle(cut, 0.05, "r");
        Assert.Empty(cut.FindAll(".waiting-count"));
        drawn.Clear();

        var one = Tiny(waiting: 1);
        Session.Show(one);
        cut.Render(p => p.Add(x => x.World, one));

        Assert.Equal(["r", "r/t0"], drawn.Order());
        Assert.Equal("1", cut.Find(".mark.repository .waiting-count text").TextContent);

        drawn.Clear();
        var two = Tiny(waiting: 2);
        Session.Show(two);
        cut.Render(p => p.Add(x => x.World, two));

        Assert.Equal(["r", "r/t1"], drawn.Order());
        Assert.Equal("2", cut.Find(".mark.repository .waiting-count text").TextContent);
    }

    [Fact]
    public async Task A_mark_is_pressed_when_it_is_selected_and_no_other_is()
    {
        Open("swarm");
        var cut = RenderPlane();
        await Settle(cut, 1, "demo");
        Assert.All(Marks(cut).Values, m => Assert.Equal("false", m.GetAttribute("aria-pressed")));
        var task = FirstOf(World.World, NodeKind.Task);
        var part = World.World.Children(task.Id).First();

        Enter(cut, task.Id);
        Assert.NotEmpty(Marks(cut));
        Assert.All(Marks(cut).Values, m => Assert.Equal("false", m.GetAttribute("aria-pressed")));

        Enter(cut, part.Id);

        var marks = Marks(cut);
        Assert.Equal("true", marks[part.Id].GetAttribute("aria-pressed"));
        Assert.All(marks.Where(m => m.Key != part.Id), m => Assert.Equal("false", m.Value.GetAttribute("aria-pressed")));
    }

    [Fact]
    public void A_repository_level_board_sits_between_the_desk_and_the_first_ring_and_lies_on_no_other_mark()
    {
        Open("concept");
        var cut = RenderPlane();
        var layout = cut.Instance.Layout;
        var board = World.World.Nodes.Single(n => n.Kind == NodeKind.Board);

        var mark = layout.Find(board.Id)!;
        var desk = layout.Find(WorldView.DeskNodeId("demo"))!;
        var apart = Math.Sqrt(Math.Pow(mark.X - desk.X, 2) + Math.Pow(mark.Y - desk.Y, 2));

        Assert.True(apart > desk.R + mark.R);
        Assert.True(apart + mark.R < PlaneLayout.FirstRing - PlaneLayout.TaskRadius);
        Assert.All(layout.Marks.Where(m => m.Id != board.Id && !m.Id.EndsWith("@earlier", StringComparison.Ordinal) && m.Id != desk.Id && m.Id != "demo"),
            other => Assert.True(Math.Sqrt(Math.Pow(mark.X - other.X, 2) + Math.Pow(mark.Y - other.Y, 2)) >= mark.R + other.R, other.Id));
    }

    [Theory]
    [InlineData(0.05)]
    [InlineData(1)]
    public async Task A_repository_level_board_is_drawn_whatever_the_zoom(double zoom)
    {
        Open("concept");
        var cut = RenderPlane();
        var board = World.World.Nodes.Single(n => n.Kind == NodeKind.Board);

        await Settle(cut, zoom, "demo");

        Assert.Contains("board", Marks(cut)[board.Id].ClassList);
        Assert.Contains(At(cut.Instance.Layout.Find(board.Id)!), Marks(cut)[board.Id].GetAttribute("style"));
    }

    [Fact]
    public async Task The_repository_under_the_middle_of_the_view_is_the_current_one_not_the_one_under_its_corner()
    {
        Open("three-repositories");
        var cut = RenderPlane();
        var demo = cut.Instance.Layout.RegionOf("demo")!.Box;
        var atlas = cut.Instance.Layout.RegionOf("atlas")!.Box;
        var (x, y) = (demo.CentreX, demo.CentreY);

        await cut.InvokeAsync(() => cut.Instance.ViewSettled(x, y, 2 * (atlas.CentreX - x), 2 * (atlas.CentreY - y), 0.4));

        Assert.Equal("atlas", Session.Repository);
    }

    [Fact]
    public async Task A_missing_repository_has_the_failed_sign_and_a_healthy_one_has_none()
    {
        Open("quiet-task");
        var world = new WorldView(
            [
                new WorldNode { Id = "ok", Kind = NodeKind.Repository, Label = "ok", State = NodeState.Waiting, Repository = "ok" },
                new WorldNode { Id = "gone", Kind = NodeKind.Repository, Label = "gone", State = NodeState.Failed, Repository = "gone" },
            ],
            []);
        var cut = RenderOver(world);
        await Settle(cut, 0.05, "ok");

        var marks = Marks(cut);

        var failed = PlaneIcons.Sign(NodeState.Failed);
        var sign = marks["gone"].Children.Single(c => c.ClassList.Contains("sign"));
        Assert.Contains("sign-failed", sign.ClassList);
        Assert.Equal(failed.Path, sign.QuerySelector("path")!.GetAttribute("d"));
        Assert.Contains("failed", marks["gone"].ClassList);
        Assert.DoesNotContain(marks["ok"].Children, c => c.ClassList.Contains("sign"));
    }

    [Fact]
    public async Task A_task_behind_earlier_that_has_focus_is_stood_for_by_its_region_and_gone_to_the_module_is_asked_to_go_there()
    {
        var mock = Open("sixty-finished");
        var page = LivePage();
        var plane = page.FindComponent<SkinPlane>().Instance;
        var hidden = mock.World.Nodes.First(n => n.Kind == NodeKind.Task && plane.Layout.Find(n.Id) is null);

        await page.InvokeAsync(() => Session.ClearTo(hidden.Id));

        var region = plane.Layout.RegionOf("demo")!.Box;
        page.WaitForAssertion(() => Assert.Equal("region:demo", page.Find(".plane").GetAttribute("aria-activedescendant")));
        Assert.NotNull(page.Find("[id='region:demo']"));

        await page.InvokeAsync(() => Session.GoTo(hidden.Id));

        page.WaitForAssertion(() => Assert.Contains(Script.Of("moveTo"), call => region.Equals(call[1])));
    }

    [Fact]
    public async Task A_task_behind_earlier_that_is_selected_is_shown_by_its_scene_and_the_plane_stands_on_the_bound()
    {
        var mock = Open("sixty-finished");
        var page = LivePage();
        var plane = page.FindComponent<SkinPlane>().Instance;
        var hidden = mock.World.Nodes.First(n => n.Kind == NodeKind.Task && plane.Layout.Find(n.Id) is null && mock.World.Children(n.Id).Any());

        await page.InvokeAsync(() => Session.Select(hidden.Id));

        page.WaitForAssertion(() => Assert.Equal(SkinPlane.BoundId, page.Find(".plane").GetAttribute("aria-activedescendant")));
        Assert.Equal(hidden.Id, page.Find($"[id='{SkinPlane.BoundId}']").GetAttribute("data-of"));
        Assert.Equal(mock.World.Children(hidden.Id).Select(n => n.Id).Order(StringComparer.Ordinal), Marks(page).Keys.Order(StringComparer.Ordinal));
        page.WaitForAssertion(() => Assert.Equal(1, Passage(page).Number));
        AssertShowsScene(Passage(page).To, plane.Layout);
        Assert.Empty(Script.Of("moveTo"));
    }

    [Fact]
    public void An_address_naming_a_task_behind_earlier_opens_the_plane_on_its_scene()
    {
        var mock = Open("sixty-finished");
        var hidden = mock.World.Nodes.First(n => n.Kind == NodeKind.Task && PlaneLayout.Of(mock.World).Find(n.Id) is null && mock.World.Children(n.Id).Any());
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/plane?at={Uri.EscapeDataString(hidden.Id)}");

        var page = LivePage();

        var layout = page.FindComponent<SkinPlane>().Instance.Layout;
        var start = Assert.Single(Script.Of("start"));
        var shown = Assert.IsType<Box>(start[2]!.GetType().GetProperty("show")!.GetValue(start[2]));
        Assert.Equal(hidden.Id, layout.Scope);
        Assert.True(shown.X <= layout.Bound!.Box.X && shown.Y <= layout.Bound.Box.Y && shown.X + shown.Width >= layout.Bound.Box.X + layout.Bound.Box.Width && shown.Y + shown.Height >= layout.Bound.Box.Y + layout.Bound.Box.Height);
        Assert.Equal(SkinPlane.BoundId, page.Find(".plane").GetAttribute("aria-activedescendant"));
        Assert.Empty(page.FindAll(".region"));
        Assert.Equal(0, Passage(page).Number);
    }

    [Fact]
    public void An_address_naming_a_part_of_a_step_selects_nothing_and_one_naming_the_step_opens_its_scene()
    {
        var mock = Open("plans");
        var step = mock.World.Nodes.Single(n => n.Kind == NodeKind.PlanStep && n.Parts.Count > 0);
        var navigation = Services.GetRequiredService<NavigationManager>();

        navigation.NavigateTo($"/plane?at={Uri.EscapeDataString($"{step.Id}.1")}");
        var page = LivePage();
        Assert.Null(Session.Selected);
        page.Dispose();

        navigation.NavigateTo($"/plane?at={Uri.EscapeDataString(step.Id)}");
        var layout = LivePage().FindComponent<SkinPlane>().Instance.Layout;
        Assert.Equal(step.Id, layout.Scope);
    }

    [Theory]
    [InlineData(0.05)]
    [InlineData(1)]
    public async Task A_region_has_an_id_of_its_own_and_the_repository_mark_is_drawn_only_where_there_is_no_desk(double zoom)
    {
        Open("three-repositories");
        var cut = RenderPlane();

        await Settle(cut, zoom, "demo");

        Assert.Equal(["region:demo", "region:atlas", "region:garden"], cut.FindAll(".region").Select(r => r.GetAttribute("id")));
        Assert.Equal(
            World.World.Children(null).Where(r => World.World.Find(WorldView.DeskNodeId(r.Id)) is null).Select(r => $"mark:{r.Id}").Order(),
            cut.FindAll(".mark.repository").Select(r => r.GetAttribute("id")!).Order());
    }

    [Fact]
    public async Task A_task_selected_outside_the_plane_is_shown_by_its_scene_wherever_the_view_was_and_cleared_the_top_is_shown_where_it_stands()
    {
        Open("three-repositories");
        var page = LivePage();
        var plane = page.FindComponent<SkinPlane>().Instance;
        var task = FirstOf(World.World, NodeKind.Task, n => n is { Live: true, Repository: "demo" });
        var atlas = plane.Layout.RegionOf("atlas")!.Box;
        var demo = plane.Layout.RegionOf("demo")!.Box;
        await page.InvokeAsync(() => plane.ViewSettled(atlas.CentreX - 500, atlas.CentreY - 500, 1000, 1000, 0.4));
        Assert.Empty(Script.Of("moveTo"));
        Assert.Equal(0, Passage(page).Number);

        await page.InvokeAsync(() => Session.Select(task.Id));

        page.WaitForAssertion(() => Assert.Equal(1, Passage(page).Number));
        Assert.Equal(task.Id, plane.Layout.Scope);
        AssertShowsScene(Passage(page).To, plane.Layout);

        await page.InvokeAsync(() => Session.Clear());

        page.WaitForAssertion(() => Assert.Equal(2, Passage(page).Number));
        Assert.Null(plane.Layout.Scope);
        AssertSame(demo, Passage(page).To);

        await page.InvokeAsync(() => Session.Select(task.Id));

        page.WaitForAssertion(() => Assert.Equal(3, Passage(page).Number));
        Assert.Empty(Script.Of("moveTo"));
        Assert.Empty(Script.Of("show"));
    }

    [Fact]
    public async Task A_part_selected_outside_the_plane_shows_its_tasks_scene_and_in_that_scene_moves_the_view_only_when_it_is_out_of_it()
    {
        Open("three-repositories");
        var page = LivePage();
        var plane = page.FindComponent<SkinPlane>().Instance;
        var part = FirstOf(World.World, NodeKind.Agent, n => n is { Repository: "demo" } && World.World.Find(n.Parent!)!.Live);
        var other = World.World.Children(part.Parent).First(n => n.Id != part.Id);
        var bounds = plane.Layout.Bounds;
        await page.InvokeAsync(() => plane.ViewSettled(bounds.X, bounds.Y, bounds.Width, bounds.Height, 0.1));

        await page.InvokeAsync(() => Session.Select(part.Id));

        page.WaitForAssertion(() => Assert.Equal(1, Passage(page).Number));
        AssertShowsScene(Passage(page).To, plane.Layout);
        Assert.Equal(part.Parent, plane.Layout.Scope);
        Assert.NotNull(plane.Layout.Find(part.Id));
        Assert.Empty(Script.Of("moveTo"));

        var scene = plane.Layout.Bounds;
        await page.InvokeAsync(() => plane.ViewSettled(scene.X, scene.Y, scene.Width, scene.Height, 0.5));
        await page.InvokeAsync(() => Session.Select(other.Id));
        await page.InvokeAsync(() => { });
        Assert.Empty(Script.Of("moveTo"));

        await page.InvokeAsync(() => plane.ViewSettled(scene.X - 9000, scene.Y - 9000, 200, 200, 2));
        await page.InvokeAsync(() => Session.Select(part.Id));

        page.WaitForAssertion(() => Assert.Equal(SkinPlane.Frame(plane.Layout.Picture), Assert.Single(Script.Of("moveTo"))[1]));
        Assert.Equal(1, Passage(page).Number);
    }
}

public class PlaneScriptTests
{
    private static readonly string Script = Read();

    private static string Read()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(dir!.FullName, "Salon.slnx")))
        {
            dir = dir.Parent;
        }

        return File.ReadAllText(Path.Combine(dir.FullName, "src", "Salon.UI", "wwwroot", "plane.js"));
    }

    private static string[] Names(string verb) => [.. Regex.Matches(Script, verb + @"\('([a-z]+)'").Select(m => m.Groups[1].Value).Order()];

    private static string After(string start, int length = 160) => Script[Script.IndexOf(start, StringComparison.Ordinal)..][..length];

    [Fact]
    public void Stopping_removes_every_listener_starting_adds_and_disconnects_the_resize_observer()
    {
        var added = Names("addEventListener");
        var removed = Names("removeEventListener");

        Assert.NotEmpty(added);
        Assert.Equal(added, removed);
        Assert.Contains("state.resize.disconnect()", Script);
        Assert.Contains("state.passing.disconnect()", Script[Script.IndexOf("export function stop", StringComparison.Ordinal)..]);
        Assert.Contains("new ResizeObserver(", Script);
        Assert.Contains("clearTimeout(state.settle)", Script[Script.IndexOf("export function stop", StringComparison.Ordinal)..]);
    }

    [Fact]
    public void An_element_with_no_size_never_has_a_view_worked_out_for_it()
    {
        Assert.Contains("const sized = () => element.clientWidth > 0 && element.clientHeight > 0", Script);
        Assert.Contains("!sized()", After("const report = () =>"));
        Assert.Contains("!sized()", After("const set = (x, y, zoom) =>"));
        Assert.Contains("!sized()", After("state.fit = (box, moving, free) =>"));
        Assert.Contains("Number.isFinite(x)", After("const set = (x, y, zoom) =>", 220));
    }

    [Fact]
    public void A_fit_asked_for_before_the_element_has_a_size_is_kept_and_made_when_it_has_one()
    {
        var fit = After("state.fit = (box, moving, free) =>", 200);
        var resize = After("state.onResize = () =>", 160);

        Assert.Contains("state.wanted = box", fit);
        Assert.Contains("state.fit(state.wanted)", resize);
    }
}
