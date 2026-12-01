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
                    foreach (var scenes in new[] { "none", "first", "all" })
                    {
                        data.Add(live, finished, parts, scenes);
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

            // The name is set along an arc outside the circle, so no mark inside the circle can lie under it.
        }
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void Every_mark_of_a_mock_scene_lies_in_the_circle_of_its_repository_at_the_top_and_in_its_bound_in_a_scene(string scene)
    {
        var world = Scenes.Load(scene)!.World;

        AssertCircle(world, PlaneLayout.Of(world), $"{scene}, the top");
        Assert.All(InScene.Holders(world), id => InScene.AssertSound(world, id, $"{scene}, {id}"));
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void Every_mark_of_a_made_up_repository_lies_in_its_circle_and_every_mark_of_a_scene_in_its_bound(int live, int finished, int parts, string scenes)
    {
        var world = Made.World(new Shape("r", live, finished, parts, Attempts: parts > 0 ? 2 : 0), new Shape("s", 3, 2, parts), new Shape("t", 1, 0, parts, Desk: false), new Shape("a-repository-with-a-long-name", 2, 1, parts));
        var holders = InScene.Holders(world);
        var into = scenes switch
        {
            "first" => holders.Where(id => id == Made.TaskId("r", live > 0 ? "L00" : "F00")).ToList(),
            "all" => holders,
            _ => [],
        };

        AssertCircle(world, PlaneLayout.Of(world), $"{live}/{finished}/{parts}");
        Assert.Equal(parts == 0 ? 0 : live + finished + 5 + 1 + 3, holders.Count);
        Assert.Equal(scenes == "none" || parts == 0 ? 0 : scenes == "all" ? holders.Count : live + finished > 0 ? 1 : 0, into.Count);
        Assert.All(into, id => InScene.AssertSound(world, id, $"{live}/{finished}/{parts}, {id}"));
    }

    [Fact]
    public void A_repository_with_a_single_task_of_many_parts_fits_its_circle_and_the_tasks_scene_its_bound()
    {
        var world = Made.World(new Shape("r", 1, 0, Parts: 12, Attempts: 6));

        AssertCircle(world, PlaneLayout.Of(world), "twelve parts, the top");
        Assert.Equal(12, InScene.AssertSound(world, Made.TaskId("r", "L00")).Marks.Count);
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
    public void A_repository_name_is_written_along_an_arc_over_the_top_of_its_circle()
    {
        Open("three-repositories");
        var cut = RenderPlane();

        foreach (var region in cut.Instance.Layout.Regions)
        {
            var name = cut.Find($"[id='region:{region.Repository}'] .region-name");
            Assert.Contains(region.Repository, name.TextContent);
            Assert.Contains(" " + PlaneIcons.N(region.Box.CentreY) + " A", cut.Find($"[id='region:{region.Repository}'] path.region-arc").GetAttribute("d"));
            Assert.NotNull(name.QuerySelector("textPath"));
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
    public void The_key_draws_the_glyph_of_every_kind_of_mark_that_has_one_and_none_for_an_attempt_which_has_no_mark()
    {
        var cut = Key();
        var drawn = cut.FindAll(".plane-key path.glyph").Select(p => p.GetAttribute("d")!).ToList();

        foreach (var kind in Enum.GetValues<NodeKind>().Where(k => k is not (NodeKind.Task or NodeKind.Repository or NodeKind.Plan or NodeKind.PlanStep or NodeKind.Attempt)))
        {
            var glyph = PlaneIcons.Kind(new WorldNode { Id = "", Kind = kind });
            Assert.Contains(glyph, drawn);
        }

        Assert.DoesNotContain(PlaneIcons.Kind(new WorldNode { Id = "", Kind = NodeKind.Attempt }), drawn);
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
        Assert.Contains("finished", small.TextContent);
    }

    [Fact]
    public void The_key_says_a_ring_is_what_a_mark_holds_and_a_dashed_mark_is_outside_the_scene_and_speaks_of_no_dots_or_ring_of_progress()
    {
        var cut = Key();
        var entries = cut.FindAll(".plane-key h3 + ul")[0].QuerySelectorAll("li").Select(li => li.TextContent.Trim()).ToList();

        Assert.Contains("Task: sign is state", entries);
        Assert.Contains("Ring: what it holds", entries);
        Assert.Contains("Dashed: outside the scene", entries);
        Assert.DoesNotContain(entries, e => e.Contains("Dots", StringComparison.OrdinalIgnoreCase) || e.Contains("progress", StringComparison.OrdinalIgnoreCase));

        var ring = cut.FindAll(".plane-key li").Single(li => li.TextContent.Contains("Ring", StringComparison.Ordinal)).QuerySelector("circle.shape")!;
        var dashed = cut.FindAll(".plane-key li").Single(li => li.TextContent.Contains("Dashed", StringComparison.Ordinal)).QuerySelector("circle.shape")!;
        Assert.NotNull(ring.GetAttribute("stroke-dasharray"));
        Assert.NotNull(dashed.GetAttribute("stroke-dasharray"));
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

    /// <summary>Where any drawn link starts and ends, whether it is one bent line or goes round in a lane.</summary>
    private static (double X1, double Y1, double X2, double Y2) DrawnEnds(string d)
    {
        var shape = PlanePath.Of(d);
        return (shape[0].X, shape[0].Y, shape[^1].X, shape[^1].Y);
    }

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
    public async Task No_two_links_drawn_at_the_top_or_in_any_one_scene_have_the_same_path(string scene)
    {
        Open(scene);
        var cut = RenderPlane();
        await SettleOver(cut, 0.5);

        foreach (var scope in InScene.Holders(World.World).Prepend(null))
        {
            Enter(cut, scope);
            Assert.Equal(scope, cut.Instance.Layout.Scope);

            var drawn = cut.FindAll("path.link").Select(p => p.GetAttribute("d")!).ToList();

            Assert.Equal(LinksDrawn(World.World, Marks(cut).Keys, scope is not null).Count, drawn.Count);
            Assert.Equal(drawn.Count, drawn.Distinct().Count());
        }
    }

    [Fact]
    public async Task A_review_link_and_a_sends_back_link_between_the_same_two_parts_are_drawn_apart()
    {
        Open("review-loop");
        var cut = RenderPlane();
        await SettleOver(cut, 0.5);
        var pairs = World.World.Links.GroupBy(l => string.Join('|', new[] { l.From, l.To }.Order())).Where(g => g.Count() > 1).ToList();
        Assert.NotEmpty(pairs);
        var task = World.World.Find(pairs[0].First().From)!.Parent!;
        Assert.All(pairs, g => Assert.All(g, l => Assert.True(World.World.Find(l.From)!.Parent == task && World.World.Find(l.To)!.Parent == task)));
        Enter(cut, task);

        var drawn = cut.FindAll("path.link").Select(p => p.GetAttribute("d")!).ToList();

        Assert.True(drawn.Count >= World.World.Links.Count(l => cut.Instance.Layout.Find(l.From) is not null && cut.Instance.Layout.Find(l.To) is not null));
        Assert.Equal(drawn.Count, drawn.Distinct().Count());
        foreach (var group in pairs)
        {
            var links = group.ToList();
            var ds = links.Select(l => cut.FindAll("path.link").First(p => p.GetAttribute("aria-label") == Session.SpokenName(l)).GetAttribute("d")!).ToList();
            Assert.Equal(ds.Count, ds.Distinct().Count());
            var starts = ds.Select(DrawnEnds).ToList();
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
        var cut = Render<SkinPlane>(p => p.Add(x => x.World, linked).Add(x => x.Session, Session));
        await Settle(cut, 0.5, "r");
        Enter(cut, Made.TaskId("r", "L00"));

        var drawn = cut.FindAll("path.link").Select(p => p.GetAttribute("d")!).ToList();

        Assert.Equal(3, drawn.Count);
        Assert.Equal(3, drawn.Distinct().Count());
        var ends = drawn.Select(DrawnEnds).ToList();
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

    /// <summary>A task that holds nothing, and so has no scene.</summary>
    private static readonly string Bare = Made.TaskId("bare", "L01");

    private WorldView _world = null!;

    private IRenderedComponent<SkinPlane> Draw(params WorldLink[] links)
    {
        Open("quiet-task", show: false);
        var made = Made.World(new Shape(Repo, 3, 0, Parts: 2, Attempts: 1), new Shape("other", 2, 0), new Shape("bare", 3, 0, Parts: 0));
        _world = new WorldView(made.Nodes, links);
        Session.Show(_world);
        return Render<SkinPlane>(p => p.Add(x => x.World, _world).Add(x => x.Session, Session));
    }

    private static Task Rest(IRenderedComponent<SkinPlane> cut, Box view, double zoom, bool byWheel = true) =>
        cut.InvokeAsync(() => cut.Instance.ViewSettled(view.X, view.Y, view.Width, view.Height, zoom, byWheel));

    private static Box Times(Box box, double factor) =>
        new(box.CentreX - (box.Width * factor / 2), box.CentreY - (box.Height * factor / 2), box.Width * factor, box.Height * factor);

    private Box Around(IRenderedComponent<SkinPlane> cut, string id) => cut.Instance.Layout.Reach(_world, id)!.Value;

    private static Box Region(IRenderedComponent<SkinPlane> cut, string repository = Repo) => cut.Instance.Layout.RegionOf(repository)!.Box;

    /// <summary>The thing is selected, the scene it is in drawn, and the box of that scene's bound given.</summary>
    private Box Into(IRenderedComponent<SkinPlane> cut, string id)
    {
        Enter(cut, id);
        Assert.Equal(Task, cut.Instance.Layout.Scope);
        return cut.Instance.Layout.Bound!.Box;
    }

    private void AssertLeft()
    {
        Assert.Null(Session.Scope);
        Assert.Null(Session.Selected);
        Assert.Equal(Task, Session.Focus);
    }

    [Fact]
    public async Task A_tasks_scene_is_left_for_the_top_when_the_view_is_zoomed_out_to_hold_its_bound_twice_over()
    {
        var cut = Draw();
        var bound = Into(cut, Task);

        await Rest(cut, bound, 1);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, Times(bound, 2.5), 0.4);

        AssertLeft();
    }

    [Fact]
    public async Task A_selected_task_that_holds_nothing_steps_out_to_its_repository_when_the_view_is_zoomed_out_to_hold_it_twice_over()
    {
        var cut = Draw();
        var around = Around(cut, Bare);
        Assert.True(2.5 * Math.Max(around.Width, around.Height) < 2 * Math.Min(Region(cut, "bare").Width, Region(cut, "bare").Height), "the repository must be the bigger thing");
        await Rest(cut, around, 1);
        Enter(cut, Bare);
        Assert.Null(cut.Instance.Layout.Scope);

        await Rest(cut, around, 1);
        Assert.Equal(Bare, Session.Selected);

        await Rest(cut, Times(around, 2.5), 0.4);

        Assert.Equal("bare", Session.Selected);
    }

    [Fact]
    public async Task A_tasks_scene_whose_bound_is_seen_less_than_twice_over_is_not_left_when_zoomed_out()
    {
        var cut = Draw();
        var bound = Into(cut, Task);
        await Rest(cut, bound, 1);

        await Rest(cut, Times(bound, 1.9), 0.5);

        Assert.Equal(Task, Session.Selected);
        Assert.Equal(Task, Session.Scope);
    }

    [Fact]
    public async Task A_selected_task_that_holds_nothing_seen_less_than_twice_over_stays_selected_when_zoomed_out()
    {
        var cut = Draw();
        var around = Around(cut, Bare);
        await Rest(cut, around, 1);
        Enter(cut, Bare);

        await Rest(cut, Times(around, 1.9), 0.5);

        Assert.Equal(Bare, Session.Selected);
    }

    [Fact]
    public async Task With_a_part_selected_zooming_out_leaves_its_tasks_scene_for_the_top()
    {
        var cut = Draw();
        var bound = Into(cut, Part);
        Assert.NotNull(cut.Instance.Layout.Find(Part));
        await Rest(cut, bound, 1);

        await Rest(cut, Times(bound, 2.5), 0.4);

        AssertLeft();
    }

    [Fact]
    public async Task With_an_attempt_selected_zooming_out_leaves_the_scene_the_same_way()
    {
        var cut = Draw();
        var bound = Into(cut, Part + "/a0");
        await Rest(cut, bound, 1);

        await Rest(cut, Times(bound, 2.5), 0.4);

        AssertLeft();
    }

    [Fact]
    public async Task With_a_link_selected_zooming_out_leaves_the_scene_it_starts_in()
    {
        var link = new WorldLink(Part, Task + "/p1", LinkKind.HandsOverTo, LinkState.Done);
        var cut = Draw(link);
        var bound = Into(cut, link.Id);
        await Rest(cut, bound, 1);

        await Rest(cut, Times(bound, 2.5), 0.4);

        AssertLeft();
    }

    [Fact]
    public async Task A_selected_repository_zoomed_far_out_selects_nothing()
    {
        var cut = Draw();
        var region = Region(cut);
        await Rest(cut, region, 1);
        Enter(cut, Repo);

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
        Enter(cut, Repo);

        await Rest(cut, Times(region, 1.5), 0.6);

        Assert.Equal(Repo, Session.Selected);
    }

    [Fact]
    public async Task Zooming_in_or_staying_at_the_same_zoom_never_leaves_a_scene()
    {
        var cut = Draw();
        var wide = Times(Into(cut, Task), 5);
        await Rest(cut, wide, 0.4);

        await Rest(cut, wide, 0.4);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, wide, 0.4 - 0.00005);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, wide, 1.0);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, wide, 2.0);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, wide, 0.3);
        AssertLeft();
    }

    [Fact]
    public async Task Zooming_in_or_staying_at_the_same_zoom_never_changes_the_selection_at_the_top()
    {
        var cut = Draw();
        var wide = Times(Around(cut, Bare), 4);
        await Rest(cut, wide, 0.4);
        Enter(cut, Bare);

        await Rest(cut, wide, 0.4);
        Assert.Equal(Bare, Session.Selected);

        await Rest(cut, wide, 0.4 - 0.00005);
        Assert.Equal(Bare, Session.Selected);

        await Rest(cut, wide, 1.0);
        Assert.Equal(Bare, Session.Selected);

        await Rest(cut, wide, 2.0);
        Assert.Equal(Bare, Session.Selected);

        await Rest(cut, wide, 0.3);
        Assert.Equal("bare", Session.Selected);
    }

    [Fact]
    public async Task A_view_already_nearly_at_the_furthest_zoom_in_does_not_take_a_scene_for_small()
    {
        var cut = Draw();
        var wide = Times(Into(cut, Task), 5);
        await Rest(cut, wide, 2.0);

        await Rest(cut, wide, 1.9);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, wide, 1.2);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, wide, 1.0);
        AssertLeft();
    }

    [Fact]
    public async Task A_view_already_nearly_at_the_furthest_zoom_in_does_not_take_a_thing_at_the_top_for_small()
    {
        var cut = Draw();
        var wide = Times(Around(cut, Bare), 4);
        await Rest(cut, wide, 2.0);
        Enter(cut, Bare);

        await Rest(cut, wide, 1.9);
        Assert.Equal(Bare, Session.Selected);

        await Rest(cut, wide, 1.2);
        Assert.Equal(Bare, Session.Selected);

        await Rest(cut, wide, 1.0);
        Assert.Equal("bare", Session.Selected);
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
        Assert.Equal(0, Passage(cut).Number);
    }

    [Fact]
    public async Task After_a_step_out_of_a_scene_a_passage_to_the_top_is_written_and_the_script_is_not_asked_to_move_and_focus_is_on_what_was_left()
    {
        Open("three-repositories");
        var page = RenderPage();
        page.WaitForState(() => page.FindAll(".mark").Count > 0);
        var plane = page.FindComponent<SkinPlane>().Instance;
        var task = World.World.Nodes.First(n => n is { Kind: NodeKind.Task, Live: true, Repository: "demo" } && World.World.Children(n.Id).Any());
        await page.InvokeAsync(() => Session.Select(task.Id));
        page.WaitForAssertion(() => Assert.Equal(1, Passage(page).Number));
        var bound = plane.Layout.Bound!.Box;
        await page.InvokeAsync(() => plane.ViewSettled(bound.X, bound.Y, bound.Width, bound.Height, 1));

        var out_ = Times(bound, 2.5);
        await page.InvokeAsync(() => plane.ViewSettled(out_.X, out_.Y, out_.Width, out_.Height, 0.4, true));
        await page.InvokeAsync(() => { });

        page.WaitForAssertion(() => Assert.Equal(2, Passage(page).Number));
        Assert.Null(Session.Selected);
        Assert.Equal(task.Id, Session.Focus);
        Assert.Null(plane.Layout.Scope);
        AssertSame(bound, Passage(page).Was);
        AssertSame(Square(plane.Layout.Find(task.Id)!), Passage(page).Now);
        Assert.Empty(Script.Of("moveTo"));
    }

    [Fact]
    public async Task A_step_out_of_a_tasks_scene_puts_the_view_back_on_the_top_as_it_was_left_and_asks_for_no_move()
    {
        var cut = Draw();
        var top = Region(cut);
        await Rest(cut, top, 1);
        var bound = Into(cut, Task);
        await Rest(cut, bound, 1);
        var calls = Script.Calls.Count;

        await Rest(cut, Times(bound, 2.5), 0.4);
        cut.Render(p => p.Add(x => x.World, _world));

        cut.WaitForAssertion(() => Assert.Equal(2, Passage(cut).Number));
        Assert.DoesNotContain(Script.Calls.Skip(calls), c => c.Name is "moveTo" or "fit" or "start" or "show");
        AssertSame(top, Passage(cut).To);
    }

    [Fact]
    public async Task A_step_out_of_a_task_at_the_top_to_its_repository_is_followed_by_the_view_remaining_where_it_is()
    {
        var cut = Draw();
        var around = Around(cut, Bare);
        await Rest(cut, around, 1);
        Enter(cut, Bare);
        var calls = Script.Calls.Count;

        await Rest(cut, Times(around, 2.5), 0.4);
        cut.Render(p => p.Add(x => x.World, _world));

        Assert.Equal("bare", Session.Selected);
        Assert.DoesNotContain(Script.Calls.Skip(calls), c => c.Name is "moveTo" or "fit" or "start" or "show");
        Assert.Equal(0, Passage(cut).Number);
    }
}
