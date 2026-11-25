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

        Assert.Equal(["r"], drawn);
        Assert.Equal("1", cut.Find(".mark.repository .waiting-count text").TextContent);

        drawn.Clear();
        var two = Tiny(waiting: 2);
        Session.Show(two);
        cut.Render(p => p.Add(x => x.World, two));

        Assert.Equal(["r"], drawn);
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

        Session.Select(task.Id);
        cut.Render(p => p.Add(x => x.World, World.World));

        var marks = Marks(cut);
        Assert.Equal("true", marks[task.Id].GetAttribute("aria-pressed"));
        Assert.All(marks.Where(m => m.Key != task.Id), m => Assert.Equal("false", m.Value.GetAttribute("aria-pressed")));
    }

    [Fact]
    public void A_repository_level_board_sits_between_the_desk_and_the_first_ring_and_is_not_drawn_over_anything()
    {
        Open("concept");
        var cut = RenderPlane();
        var layout = cut.Instance.Layout;
        var board = World.World.Nodes.Single(n => n.Kind == NodeKind.Board);

        var mark = layout.Find(board.Id)!;
        var desk = layout.Find(WorldView.DeskNodeId("demo"))!;
        var apart = Math.Sqrt(Math.Pow(mark.X - desk.X, 2) + Math.Pow(mark.Y - desk.Y, 2));

        Assert.False(mark.Over);
        Assert.True(apart > desk.R + mark.R);
        Assert.True(apart + mark.R < 330 - PlaneLayout.SlotRadius);
        Assert.All(layout.Marks.Where(m => m.Id != board.Id && !m.Over && !m.Id.EndsWith("@earlier", StringComparison.Ordinal) && !m.Id.EndsWith("@more", StringComparison.Ordinal) && m.Id != desk.Id),
            other => Assert.True(Math.Sqrt(Math.Pow(mark.X - other.X, 2) + Math.Pow(mark.Y - other.Y, 2)) >= mark.R + other.R, other.Id));
    }

    [Fact]
    public async Task A_repository_level_board_is_drawn_in_the_near_band_and_in_the_middle_band_only_when_held()
    {
        Open("concept");
        var cut = RenderPlane();
        var board = World.World.Nodes.Single(n => n.Kind == NodeKind.Board);

        await Settle(cut, 1, "demo");
        Assert.Contains(board.Id, Marks(cut).Keys);
        Assert.Contains("board", Marks(cut)[board.Id].ClassList);

        await Settle(cut, 0.4, "demo");
        Assert.DoesNotContain(board.Id, Marks(cut).Keys);

        Session.Select(board.Id);
        cut.Render(p => p.Add(x => x.World, World.World));
        Assert.Contains(board.Id, Marks(cut).Keys);

        Session.Clear();
        cut.Render(p => p.Add(x => x.World, World.World));
        Assert.Equal(board.Id, Session.Focus);
        Assert.Contains(board.Id, Marks(cut).Keys);
    }

    [Fact]
    public async Task The_repository_under_the_middle_of_the_view_is_the_current_one_not_the_one_under_its_corner()
    {
        Open("three-repositories");
        var cut = RenderPlane();
        var demo = cut.Instance.Layout.RegionOf("demo")!.Box;
        var atlas = cut.Instance.Layout.RegionOf("atlas")!.Box;
        Assert.True(demo.Holds(1000, 400));
        Assert.True(atlas.Holds(3000, 1200));

        await cut.InvokeAsync(() => cut.Instance.ViewSettled(1000, 400, 4000, 1600, 0.4));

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
    public async Task A_task_behind_earlier_is_stood_for_by_its_region_and_the_module_is_asked_to_go_there()
    {
        var mock = Open("sixty-finished");
        var page = LivePage();
        var plane = page.FindComponent<SkinPlane>().Instance;
        var hidden = mock.World.Nodes.First(n => n.Kind == NodeKind.Task && plane.Layout.Find(n.Id) is null);

        await page.InvokeAsync(() => Session.Select(hidden.Id));

        var region = plane.Layout.RegionOf("demo")!.Box;
        page.WaitForAssertion(() => Assert.Equal("region:demo", page.Find(".plane").GetAttribute("aria-activedescendant")));
        Assert.NotNull(page.Find("[id='region:demo']"));
        page.WaitForAssertion(() => Assert.Contains(Script.Of("moveTo"), call => region.Equals(call[1])));
    }

    [Fact]
    public void An_address_naming_a_task_behind_earlier_opens_the_plane_on_its_region()
    {
        var mock = Open("sixty-finished");
        var hidden = mock.World.Nodes.First(n => n.Kind == NodeKind.Task && PlaneLayout.Of(mock.World).Find(n.Id) is null);
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/plane?at={Uri.EscapeDataString(hidden.Id)}");

        var page = LivePage();

        var region = page.FindComponent<SkinPlane>().Instance.Layout.RegionOf("demo")!.Box;
        var start = Assert.Single(Script.Of("start"));
        Assert.Equal(region, start[2]!.GetType().GetProperty("show")!.GetValue(start[2]));
        Assert.Equal("region:demo", page.Find(".plane").GetAttribute("aria-activedescendant"));
    }

    [Fact]
    public async Task A_region_has_an_id_of_its_own_whether_or_not_its_repository_mark_is_drawn()
    {
        Open("three-repositories");
        var cut = RenderPlane();

        await Settle(cut, 0.4, "demo");
        Assert.Equal(["region:demo", "region:atlas", "region:garden"], cut.FindAll(".region").Select(r => r.GetAttribute("id")));
        Assert.Empty(cut.FindAll(".mark.repository"));

        await Settle(cut, 0.05, "demo");
        Assert.Equal(["region:demo", "region:atlas", "region:garden"], cut.FindAll(".region").Select(r => r.GetAttribute("id")));
        Assert.Equal(["mark:demo", "mark:atlas", "mark:garden"], cut.FindAll(".mark.repository").Select(r => r.GetAttribute("id")));
    }

    [Fact]
    public async Task A_selection_made_outside_the_plane_moves_the_view_when_it_is_out_of_view_and_not_when_it_is_in_view()
    {
        Open("three-repositories");
        var page = LivePage();
        var plane = page.FindComponent<SkinPlane>().Instance;
        var tasks = World.World.Nodes.Where(n => n is { Kind: NodeKind.Task, Live: true, Repository: "demo" }).ToList();
        var task = tasks[0];
        var atlas = plane.Layout.RegionOf("atlas")!.Box;
        await page.InvokeAsync(() => plane.ViewSettled(atlas.CentreX - 500, atlas.CentreY - 500, 1000, 1000, 0.4));
        Assert.Empty(Script.Of("moveTo"));

        await page.InvokeAsync(() => Session.Select(task.Id));

        var mark = plane.Layout.Find(task.Id)!;
        var reach = Math.Max(mark.R * 2.2, 240);
        page.WaitForAssertion(() => Assert.Equal(new Box(mark.X - reach, mark.Y - reach, reach * 2, reach * 2), Assert.Single(Script.Of("moveTo"))[1]));

        await page.InvokeAsync(() => plane.ViewSettled(mark.X - 500, mark.Y - 500, 1000, 1000, 0.4));
        await page.InvokeAsync(() => Session.Clear());
        await page.InvokeAsync(() => Session.Select(task.Id));

        Assert.Single(Script.Of("moveTo"));
    }

    [Fact]
    public async Task A_selection_in_view_but_out_of_the_band_moves_the_view_too()
    {
        Open("three-repositories");
        var page = LivePage();
        var plane = page.FindComponent<SkinPlane>().Instance;
        var task = FirstOf(World.World, NodeKind.Task, n => n is { Live: true, Repository: "demo" });
        var mark = plane.Layout.Find(task.Id)!;
        await page.InvokeAsync(() => plane.ViewSettled(mark.X - 500, mark.Y - 500, 1000, 1000, 0.05));

        await page.InvokeAsync(() => Session.Select(task.Id));

        page.WaitForAssertion(() => Assert.Single(Script.Of("moveTo")));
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
        Assert.Contains("new ResizeObserver(", Script);
        Assert.Contains("clearTimeout(state.settle)", Script[Script.IndexOf("export function stop", StringComparison.Ordinal)..]);
    }

    [Fact]
    public void An_element_with_no_size_never_has_a_view_worked_out_for_it()
    {
        Assert.Contains("const sized = () => element.clientWidth > 0 && element.clientHeight > 0", Script);
        Assert.Contains("!sized()", After("const report = () =>"));
        Assert.Contains("!sized()", After("const set = (x, y, zoom) =>"));
        Assert.Contains("!sized()", After("state.fit = (box) =>"));
        Assert.Contains("Number.isFinite(x)", After("const set = (x, y, zoom) =>", 220));
    }

    [Fact]
    public void A_fit_asked_for_before_the_element_has_a_size_is_kept_and_made_when_it_has_one()
    {
        var fit = After("state.fit = (box) =>", 200);
        var resize = After("state.onResize = () =>", 160);

        Assert.Contains("state.wanted = box", fit);
        Assert.Contains("state.fit(state.wanted)", resize);
    }
}
