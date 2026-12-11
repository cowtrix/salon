using System.Text.RegularExpressions;
using Bunit;
using Salon.Core;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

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
