using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

public class PlaneRegionCircleTests
{
    private const double Rounding = 0.05;

    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    public static TheoryData<int, int, int, string> Shapes()
    {
        var data = new TheoryData<int, int, int, string>();
        foreach (var live in new[] { 0, 1, 7, 30, 50 })
        {
            foreach (var finished in new[] { 0, 4, 25 })
            {
                foreach (var parts in new[] { 0, 3 })
                {
                    foreach (var opened in new[] { "none", "first", "all" })
                    {
                        data.Add(live, finished, parts, opened);
                    }
                }
            }
        }

        return data;
    }

    private static List<Mark> Drawn(WorldView world, PlaneLayout layout, Region region)
    {
        var marks = layout.Marks.Where(m => Made.RepositoryOf(m.Id) == region.Repository).ToList();
        if (world.Find(WorldView.DeskNodeId(region.Repository)) is not null)
        {
            marks.RemoveAll(m => m.Id == region.Repository);
        }

        if (region.Earlier is { } earlier)
        {
            marks.Add(earlier);
        }

        return marks;
    }

    private static void AssertCircle(WorldView world, PlaneLayout layout, string what)
    {
        foreach (var region in layout.Regions)
        {
            var (cx, cy, radius) = (region.Box.CentreX, region.Box.CentreY, region.Box.Width / 2);
            var marks = Drawn(world, layout, region);
            Assert.NotEmpty(marks);
            Assert.All(marks, m => Assert.True(
                Math.Sqrt(Math.Pow(m.X - cx, 2) + Math.Pow(m.Y - cy, 2)) + m.R <= radius + Rounding,
                $"{what}: {m.Id} leaves the circle of {region.Repository}"));

            // The name is set at 64px, about 0.6em a character, centred on the anchor, with its baseline at the anchor.
            var (nx, ny) = (cx, region.Box.Y + PlaneLayout.RegionNameDepth);
            var half = 0.6 * 64 * Math.Min(region.Repository.Length, 16) / 2;
            Box text = new(nx - half, ny - 64, 2 * half, 64 * 1.2);
            Assert.All(marks, m =>
            {
                var dx = Math.Max(Math.Max(text.X - m.X, m.X - (text.X + text.Width)), 0);
                var dy = Math.Max(Math.Max(text.Y - m.Y, m.Y - (text.Y + text.Height)), 0);
                Assert.True(Math.Sqrt((dx * dx) + (dy * dy)) > m.R, $"{what}: the name of {region.Repository} is on {m.Id}");
            });
        }
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void Every_mark_of_a_scene_lies_in_the_circle_of_its_repository_and_the_name_is_clear_of_marks(string scene)
    {
        var world = Scenes.Load(scene)!.World;
        var everyTask = world.Nodes.Where(n => n.Kind is NodeKind.Task or NodeKind.Agent).Select(n => n.Id).ToHashSet();

        AssertCircle(world, PlaneLayout.Of(world), $"{scene} shut");
        AssertCircle(world, PlaneLayout.Of(world, everyTask.Contains), $"{scene} opened");
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void Every_mark_of_a_made_up_repository_lies_in_its_circle_and_the_name_is_clear_of_marks(int live, int finished, int parts, string opened)
    {
        var world = Made.World(new Shape("r", live, finished, parts, Attempts: parts > 0 ? 2 : 0), new Shape("s", 3, 2, parts), new Shape("t", 1, 0, parts, Desk: false), new Shape("a-repository-with-a-long-name", 2, 1, parts));
        Func<string, bool>? open = opened switch
        {
            "first" => id => id == Made.TaskId("r", live > 0 ? "L00" : "F00"),
            "all" => _ => true,
            _ => null,
        };

        AssertCircle(world, PlaneLayout.Of(world, open), $"{live}/{finished}/{parts}/{opened}");
    }

    [Fact]
    public void A_repository_with_a_single_open_task_and_parts_fits_the_circle()
    {
        var world = Made.World(new Shape("r", 1, 0, Parts: 12, Attempts: 6));
        var task = Made.TaskId("r", "L00");

        AssertCircle(world, PlaneLayout.Of(world, id => id == task || id.StartsWith(task + "/", StringComparison.Ordinal)), "twelve parts");
    }
}

public class PlaneRegionDrawingTests : PlaneContext
{
    [Fact]
    public void A_region_is_drawn_as_a_circle_about_the_centre_of_its_box_and_never_a_rectangle()
    {
        Open("three-repositories");
        var cut = RenderPlane();

        var circles = cut.FindAll("circle.region-box");

        Assert.Equal(cut.Instance.Layout.Regions.Count, circles.Count);
        Assert.Empty(cut.FindAll("rect.region-box"));
        foreach (var region in cut.Instance.Layout.Regions)
        {
            var circle = cut.Find($"[id='region:{region.Repository}'] circle.region-box");
            Assert.Equal(PlaneIcons.N(region.Box.CentreX), circle.GetAttribute("cx"));
            Assert.Equal(PlaneIcons.N(region.Box.CentreY), circle.GetAttribute("cy"));
            Assert.Equal(PlaneIcons.N(region.Box.Width / 2), circle.GetAttribute("r"));
        }
    }

    [Fact]
    public void A_repository_name_is_written_at_the_middle_of_the_top_of_its_circle()
    {
        Open("three-repositories");
        var cut = RenderPlane();

        foreach (var region in cut.Instance.Layout.Regions)
        {
            var name = cut.Find($"[id='region:{region.Repository}'] .region-name");
            var text = name.QuerySelector("text") ?? name;
            Assert.Contains(region.Repository, name.TextContent);
            Assert.Contains(PlaneIcons.N(region.Box.CentreX), name.OuterHtml);
            Assert.Contains(PlaneIcons.N(region.Box.Y + PlaneLayout.RegionNameDepth), name.OuterHtml);
            Assert.NotNull(text);
        }
    }
}

public class PlaneZoomOutScriptTests
{
    [Fact]
    public void The_furthest_zoom_out_shows_the_whole_picture_at_a_third_of_the_window()
    {
        var script = Sources.Wwwroot("plane.js");
        var minZoom = Sources.Block(script, "const minZoom = ");

        Assert.Contains("const OUT = 3;", script);
        Assert.Contains("w / (state.bounds.width * OUT)", minZoom);
        Assert.Contains("h / (state.bounds.height * OUT)", minZoom);
        Assert.Contains("state.maxZoom", minZoom);
    }
}

public class PlaneKeyTests : PlaneContext
{
    private IRenderedComponent<PlaneKey> Key() => Render<PlaneKey>();

    [Fact]
    public void The_key_names_every_state_with_its_own_sign_and_says_what_a_stalled_one_is()
    {
        var cut = Key();

        foreach (var state in Enum.GetValues<NodeState>())
        {
            var (name, path) = PlaneIcons.Sign(state);
            var entry = Assert.Single(cut.FindAll($".plane-key li.{name}"));
            Assert.Equal(path, entry.QuerySelector("path.sign-shape")!.GetAttribute("d"));
            Assert.False(string.IsNullOrWhiteSpace(entry.TextContent));
        }

        Assert.Equal(PlaneIcons.Stalled, cut.Find(".plane-key li.stalled path.sign-shape").GetAttribute("d"));
        Assert.Equal(Enum.GetValues<NodeState>().Length + 1, cut.FindAll(".plane-key h3 + ul")[1].QuerySelectorAll("li").Length);
    }

    [Fact]
    public void The_key_draws_the_glyph_of_every_kind_of_mark_but_the_task_which_shows_its_state()
    {
        var cut = Key();
        var drawn = cut.FindAll(".plane-key path.glyph").Select(p => p.GetAttribute("d")!).ToList();

        foreach (var kind in Enum.GetValues<NodeKind>().Where(k => k is not (NodeKind.Task or NodeKind.Repository)))
        {
            var glyph = PlaneIcons.Kind(new WorldNode { Id = "", Kind = kind });
            Assert.Contains(glyph, drawn);
        }

        Assert.Contains(PlaneIcons.Kind(new WorldNode { Id = "", Kind = NodeKind.Agent, Role = "verify" }), drawn);
        Assert.Contains(PlaneIcons.Kind(new WorldNode { Id = "", Kind = NodeKind.Agent, Role = "author" }), drawn);
        Assert.Equal(drawn.Distinct().Count(), drawn.Count);
        Assert.Contains("Task", cut.Find(".plane-key").TextContent);
        Assert.DoesNotContain("no Desk", cut.Find(".plane-key").TextContent);
        Assert.DoesNotContain(PlaneIcons.Kind(new WorldNode { Id = "", Kind = NodeKind.Repository }), drawn);
    }

    [Fact]
    public void The_key_says_that_a_small_mark_at_the_foot_of_a_region_is_a_finished_task()
    {
        var cut = Key();

        var small = cut.FindAll(".plane-key li").Single(li => li.QuerySelector("circle.shape")?.GetAttribute("r") == "5");

        Assert.Contains("finished", small.TextContent);
        Assert.Contains("foot", small.TextContent);
    }

    [Fact]
    public void The_key_is_closed_until_asked_for()
    {
        var cut = Key();

        Assert.False(cut.Find("details.plane-key").HasAttribute("open"));
        Assert.Equal("Key", cut.Find("details.plane-key > summary").TextContent);
    }

    [Fact]
    public void The_plane_carries_the_key_with_no_handler_of_its_own_and_with_the_attributes_that_stop_events_at_it()
    {
        Open("three-repositories");
        var cut = RenderPlane();
        var key = Assert.Single(cut.FindAll(".plane > details.plane-key"));
        Session.Move(FocusMove.Next);
        var before = Session.Focus;

        // bUnit does not bubble events, so what is checked is the markup that tells the browser to stop them at the key.
        Assert.True(key.HasAttribute("blazor:onkeydown:stoppropagation"));
        Assert.True(key.HasAttribute("blazor:onclick:stoppropagation"));
        Assert.Throws<MissingEventHandlerException>(() => cut.Find(".plane-key > summary").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" }));
        Assert.Equal(before, Session.Focus);

        cut.Find(".plane").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        Assert.NotEqual(before, Session.Focus);
    }

    [Fact]
    public void The_key_stops_clicks_and_keys_at_itself_in_its_own_markup()
    {
        var source = Sources.Plane().Single(f => f.Name == "PlaneKey.razor").Text;

        Assert.Contains("@onkeydown:stopPropagation=\"true\"", source);
        Assert.Contains("@onclick:stopPropagation=\"true\"", source);
    }
}

public class PlaneLinkCurveTests : PlaneContext
{
    private static readonly Regex Path = new(@"^M(?<x1>-?[\d.]+) (?<y1>-?[\d.]+) Q(?<mx>-?[\d.]+) (?<my>-?[\d.]+) (?<x2>-?[\d.]+) (?<y2>-?[\d.]+)$");

    private static (double X1, double Y1, double X2, double Y2) Ends(string d)
    {
        var m = Path.Match(d);
        Assert.True(m.Success, d);
        double N(string g) => double.Parse(m.Groups[g].Value, System.Globalization.CultureInfo.InvariantCulture);
        return (N("x1"), N("y1"), N("x2"), N("y2"));
    }

    private static double Apart(double ax, double ay, double bx, double by) => Math.Sqrt(Math.Pow(ax - bx, 2) + Math.Pow(ay - by, 2));

    public static TheoryData<double, double, double, double> Pairs() => new()
    {
        { 0, 0, 400, 0 },
        { 0, 0, 0, 300 },
        { 100, 100, 300, 260 },
        { 500, 40, 100, 400 },
        { 0, 0, 160, 0 },
    };

    [Theory]
    [MemberData(nameof(Pairs))]
    public void Two_links_the_same_way_and_one_back_have_three_different_paths_with_ends_apart(double ax, double ay, double bx, double by)
    {
        Mark a = new("a", ax, ay, 38), b = new("b", bx, by, 38);

        var paths = new[] { SkinPlane.Curve(a, b, 0), SkinPlane.Curve(a, b, 1), SkinPlane.Curve(b, a, 0) };
        var ends = paths.Select(Ends).ToArray();

        Assert.Equal(3, paths.Distinct().Count());
        for (var i = 0; i < 3; i++)
        {
            for (var j = i + 1; j < 3; j++)
            {
                Assert.True(Apart(ends[i].X1, ends[i].Y1, ends[j].X1, ends[j].Y1) >= 3, $"starts of {i} and {j}: {paths[i]} / {paths[j]}");
                Assert.True(Apart(ends[i].X2, ends[i].Y2, ends[j].X2, ends[j].Y2) >= 3, $"ends of {i} and {j}: {paths[i]} / {paths[j]}");
            }
        }
    }

    [Fact]
    public void Every_further_link_between_the_same_two_marks_bends_further_and_leaves_from_its_own_point()
    {
        Mark a = new("a", 0, 0, 40), b = new("b", 500, 0, 40);

        var ends = Enumerable.Range(0, 5).Select(n => Ends(SkinPlane.Curve(a, b, n))).ToArray();

        Assert.Equal(5, ends.Select(e => (e.X1, e.Y1)).Distinct().Count());
        Assert.Equal(5, ends.Select(e => (e.X2, e.Y2)).Distinct().Count());
        Assert.True(ends.Zip(ends.Skip(1)).All(p => Apart(p.First.X1, p.First.Y1, p.Second.X1, p.Second.Y1) >= 3));
    }

    [Theory]
    [MemberData(nameof(Pairs))]
    public void A_link_starts_on_the_edge_of_the_mark_it_leaves_and_ends_near_the_edge_of_the_one_it_reaches(double ax, double ay, double bx, double by)
    {
        Mark a = new("a", ax, ay, 40), b = new("b", bx, by, 25);

        foreach (var nth in new[] { 0, 1, 2 })
        {
            var (x1, y1, x2, y2) = Ends(SkinPlane.Curve(a, b, nth));
            Assert.Equal(a.R, Apart(x1, y1, a.X, a.Y), 0.1);
            Assert.Equal(b.R + 3, Apart(x2, y2, b.X, b.Y), 0.1);

            var (rx1, ry1, rx2, ry2) = Ends(SkinPlane.Curve(b, a, nth));
            Assert.Equal(b.R, Apart(rx1, ry1, b.X, b.Y), 0.1);
            Assert.Equal(a.R + 3, Apart(rx2, ry2, a.X, a.Y), 0.1);
        }
    }

    [Fact]
    public void A_link_with_the_marks_on_one_another_is_still_a_path()
    {
        Mark a = new("a", 5, 5, 30), b = new("b", 5, 5, 30);

        Assert.Matches(Path, SkinPlane.Curve(a, b));
    }

    [Theory]
    [MemberData(nameof(PlaneRegionCircleTests.SceneNames), MemberType = typeof(PlaneRegionCircleTests))]
    public async Task No_two_links_drawn_on_the_plane_have_the_same_path(string scene)
    {
        Open(scene);
        OpenEveryTask();
        var cut = RenderPlane();
        await SettleOver(cut, 0.5);

        var drawn = cut.FindAll("path.link").Select(p => p.GetAttribute("d")!).ToList();

        Assert.Equal(drawn.Count, drawn.Distinct().Count());
    }

    [Fact]
    public async Task A_review_link_and_a_sends_back_link_between_the_same_two_parts_are_drawn_apart()
    {
        Open("review-loop");
        OpenEveryTask();
        var cut = RenderPlane();
        await SettleOver(cut, 0.5);
        var pairs = World.World.Links.GroupBy(l => string.Join('|', new[] { l.From, l.To }.Order())).Where(g => g.Count() > 1).ToList();
        Assert.NotEmpty(pairs);

        var drawn = cut.FindAll("path.link").Select(p => p.GetAttribute("d")!).ToList();

        Assert.True(drawn.Count >= World.World.Links.Count(l => cut.Instance.Layout.Find(l.From) is not null && cut.Instance.Layout.Find(l.To) is not null));
        Assert.Equal(drawn.Count, drawn.Distinct().Count());
        foreach (var group in pairs)
        {
            var links = group.ToList();
            var ds = links.Select(l => cut.FindAll("path.link").First(p => p.GetAttribute("aria-label") == Session.SpokenName(l)).GetAttribute("d")!).ToList();
            Assert.Equal(ds.Count, ds.Distinct().Count());
            var starts = ds.Select(Ends).ToList();
            for (var i = 0; i < starts.Count; i++)
            {
                for (var j = i + 1; j < starts.Count; j++)
                {
                    Assert.True(Apart(starts[i].X1, starts[i].Y1, starts[j].X1, starts[j].Y1) >= 3 || Apart(starts[i].X2, starts[i].Y2, starts[j].X2, starts[j].Y2) >= 3);
                }
            }
        }
    }

    [Fact]
    public async Task Two_links_the_same_way_between_the_same_marks_are_drawn_apart_by_how_many_came_before()
    {
        Open("quiet-task");
        var world = Made.World(new Shape("r", 1, 0, Parts: 2));
        var (p0, p1) = (Made.TaskId("r", "L00") + "/p0", Made.TaskId("r", "L00") + "/p1");
        var linked = new WorldView(world.Nodes, [new WorldLink(p0, p1, LinkKind.HandsOverTo, LinkState.Done), new WorldLink(p0, p1, LinkKind.Reviews, LinkState.Done), new WorldLink(p1, p0, LinkKind.SendsBack, LinkState.Live)]);
        Session.Show(linked);
        Session.Open(Made.TaskId("r", "L00"));
        var cut = Render<SkinPlane>(p => p.Add(x => x.World, linked).Add(x => x.Session, Session));
        await Settle(cut, 0.5, "r");

        var drawn = cut.FindAll("path.link").Select(p => p.GetAttribute("d")!).ToList();

        Assert.Equal(3, drawn.Count);
        Assert.Equal(3, drawn.Distinct().Count());
        var ends = drawn.Select(Ends).ToList();
        Assert.Equal(3, ends.Select(e => (e.X1, e.Y1)).Distinct().Count());
        Assert.Equal(3, ends.Select(e => (e.X2, e.Y2)).Distinct().Count());
    }
}

public class PlaneSelectionByPressTests : PlaneContext
{
    private IRenderedComponent<Pages.PlanePage> Page()
    {
        var page = RenderPage();
        page.WaitForState(() => page.FindAll(".mark").Count > 0);
        return page;
    }

    [Fact]
    public void A_press_on_the_empty_plane_has_no_handler_and_a_mark_still_selects()
    {
        Open("three-repositories");
        var page = Page();
        var task = World.World.Nodes.First(n => n.Kind == NodeKind.Task && n.Live);
        Marks(page)[task.Id].Click();
        Assert.Equal(task.Id, Session.Selected);

        Assert.Throws<MissingEventHandlerException>(() => page.Find(".plane").Click());
        Assert.Throws<MissingEventHandlerException>(() => page.Find("svg.plane-svg").Click());

        Assert.Equal(task.Id, Session.Selected);
    }

    [Fact]
    public void Escape_in_the_plane_and_the_close_control_in_the_column_clear_the_selection()
    {
        Open("three-repositories");
        WithCommands();
        var page = Page();
        var task = World.World.Nodes.First(n => n.Kind == NodeKind.Task && n.Live);

        Marks(page)[task.Id].Click();
        page.Find(".plane").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        Assert.Null(Session.Selected);

        Marks(page)[task.Id].Click();
        page.Find("aside.column button.close").Click();
        Assert.Null(Session.Selected);
    }
}

public class PlaneStepOutTests : PlaneContext
{
    private const string Repo = "r";

    private static readonly string Task = Made.TaskId(Repo, "L01");

    private static readonly string Part = Task + "/p0";

    private WorldView _world = null!;

    private IRenderedComponent<SkinPlane> Draw(params WorldLink[] links)
    {
        Open("quiet-task", show: false);
        var made = Made.World(new Shape(Repo, 3, 0, Parts: 2, Attempts: 1), new Shape("other", 2, 0));
        _world = new WorldView(made.Nodes, links);
        Session.Show(_world);
        Session.Open(Task);
        return Render<SkinPlane>(p => p.Add(x => x.World, _world).Add(x => x.Session, Session));
    }

    private static Task Rest(IRenderedComponent<SkinPlane> cut, Box view, double zoom, bool byWheel = true) =>
        cut.InvokeAsync(() => cut.Instance.ViewSettled(view.X, view.Y, view.Width, view.Height, zoom, byWheel));

    private static Box Times(Box box, double factor) =>
        new(box.CentreX - (box.Width * factor / 2), box.CentreY - (box.Height * factor / 2), box.Width * factor, box.Height * factor);

    private Box Around(IRenderedComponent<SkinPlane> cut, string id) => cut.Instance.Layout.Reach(_world, id)!.Value;

    private static Box Region(IRenderedComponent<SkinPlane> cut) => cut.Instance.Layout.RegionOf(Repo)!.Box;

    [Fact]
    public async Task A_selected_task_steps_out_to_its_repository_when_the_view_is_zoomed_out_to_hold_it_twice_over()
    {
        var cut = Draw();
        var around = Around(cut, Task);
        Assert.True(2.5 * Math.Max(around.Width, around.Height) < 2 * Math.Min(Region(cut).Width, Region(cut).Height), "the repository must be the bigger thing");
        await Rest(cut, around, 1);
        Session.Select(Task);

        await Rest(cut, around, 1);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, Times(around, 2.5), 0.4);

        Assert.Equal(Repo, Session.Selected);
    }

    [Fact]
    public async Task A_task_seen_less_than_twice_over_stays_selected_when_zoomed_out()
    {
        var cut = Draw();
        var around = Around(cut, Task);
        await Rest(cut, around, 1);
        Session.Select(Task);

        await Rest(cut, Times(around, 1.9), 0.5);

        Assert.Equal(Task, Session.Selected);
    }

    [Fact]
    public async Task A_selected_part_jumps_past_its_task_to_the_repository()
    {
        var cut = Draw();
        var around = Around(cut, Task);
        Assert.NotNull(cut.Instance.Layout.Find(Part));
        await Rest(cut, around, 1);
        Session.Select(Part);

        await Rest(cut, Times(around, 2.5), 0.4);

        Assert.Equal(Repo, Session.Selected);
    }

    [Fact]
    public async Task An_attempt_selected_steps_out_the_same_way()
    {
        var cut = Draw();
        var around = Around(cut, Task);
        await Rest(cut, around, 1);
        Session.Select(Part + "/a0");

        await Rest(cut, Times(around, 2.5), 0.4);

        Assert.Equal(Repo, Session.Selected);
    }

    [Fact]
    public async Task A_selected_link_steps_out_from_the_thing_it_starts_from()
    {
        var link = new WorldLink(Part, Task + "/p1", LinkKind.HandsOverTo, LinkState.Done);
        var cut = Draw(link);
        var around = Around(cut, Task);
        await Rest(cut, around, 1);
        Session.Select(link.Id);

        await Rest(cut, Times(around, 2.5), 0.4);

        Assert.Equal(Repo, Session.Selected);
    }

    [Fact]
    public async Task A_selected_repository_zoomed_far_out_selects_nothing()
    {
        var cut = Draw();
        var region = Region(cut);
        await Rest(cut, region, 1);
        Session.Select(Repo);

        await Rest(cut, region, 1);
        Assert.Equal(Repo, Session.Selected);

        await Rest(cut, Times(region, 2.5), 0.4);

        Assert.Null(Session.Selected);
    }

    [Fact]
    public async Task A_repository_not_yet_zoomed_far_out_enough_stays_selected()
    {
        var cut = Draw();
        var region = Region(cut);
        await Rest(cut, region, 1);
        Session.Select(Repo);

        await Rest(cut, Times(region, 1.5), 0.6);

        Assert.Equal(Repo, Session.Selected);
    }

    [Fact]
    public async Task Zooming_in_or_staying_at_the_same_zoom_never_changes_the_selection()
    {
        var cut = Draw();
        var around = Around(cut, Task);
        var wide = Times(around, 5);
        await Rest(cut, wide, 0.4);
        Session.Select(Task);

        await Rest(cut, wide, 0.4);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, wide, 0.4 - 0.00005);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, wide, 1.0);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, wide, 2.0);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, wide, 0.3);
        Assert.Equal(Repo, Session.Selected);
    }

    [Fact]
    public async Task A_view_already_nearly_at_the_furthest_zoom_in_does_not_take_the_thing_for_small()
    {
        var cut = Draw();
        var around = Around(cut, Task);
        var wide = Times(around, 5);
        await Rest(cut, wide, 2.0);
        Session.Select(Task);

        await Rest(cut, wide, 1.9);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, wide, 1.2);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, wide, 1.0);
        Assert.Equal(Repo, Session.Selected);
    }

    [Fact]
    public async Task With_nothing_selected_zooming_out_selects_nothing_and_asks_nothing_of_the_script()
    {
        var cut = Draw();
        var region = Region(cut);
        await Rest(cut, region, 1);

        await Rest(cut, Times(region, 4), 0.2);

        Assert.Null(Session.Selected);
        Assert.Empty(Script.Of("moveTo"));
    }

    [Fact]
    public async Task After_a_step_out_the_script_is_not_asked_to_move_the_view_and_focus_follows_the_selection()
    {
        Open("three-repositories");
        var page = RenderPage();
        page.WaitForState(() => page.FindAll(".mark").Count > 0);
        var plane = page.FindComponent<SkinPlane>().Instance;
        var task = World.World.Nodes.First(n => n is { Kind: NodeKind.Task, Live: true, Repository: "demo" });
        await page.InvokeAsync(() => Session.Select(task.Id));
        page.WaitForAssertion(() => Assert.Single(Script.Of("moveTo")));
        var around = (Box)Script.Of("moveTo").Single()[1]!;
        await page.InvokeAsync(() => plane.ViewSettled(around.X, around.Y, around.Width, around.Height, 1));

        var out_ = Times(around, 2.5);
        await page.InvokeAsync(() => plane.ViewSettled(out_.X, out_.Y, out_.Width, out_.Height, 0.4, true));
        await page.InvokeAsync(() => { });

        page.WaitForAssertion(() => Assert.Equal("demo", Session.Selected));
        Assert.Equal("demo", Session.Focus);
        Assert.Single(Script.Of("moveTo"));
    }

    [Fact]
    public async Task A_step_out_of_the_task_to_its_repository_is_followed_by_the_view_remaining_where_it_is()
    {
        var cut = Draw();
        var around = Around(cut, Task);
        await Rest(cut, around, 1);
        Session.Select(Task);
        var calls = Script.Calls.Count;

        await Rest(cut, Times(around, 2.5), 0.4);

        Assert.DoesNotContain(Script.Calls.Skip(calls), c => c.Name is "moveTo" or "fit" or "start");
    }
}
