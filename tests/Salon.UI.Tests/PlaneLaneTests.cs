using Bunit;
using Salon.Core;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

/// <summary>
/// The send-backs and reviews of a task's scene, held against the geometry of what is drawn. Names are held only to
/// standing inside the ring that every lane is outside of: how wide a word is drawn only a picture shows.
/// </summary>
public class PlaneLaneTests : PlaneContext
{
    /// <summary>How far outside its circle the ring of what a mark holds reaches, as <see cref="PlaneMark"/> draws it.</summary>
    private static double HeldReach(double r) => 6 + Math.Max(4, r * 0.11);

    private sealed record Drawn(WorldLink Link, string D, List<(double X, double Y)> Points, Mark From, Mark To);

    private static double Out((double X, double Y) point) => PlanePath.Apart(point, (0, 0));

    private static double Far((double X, double Y) point, Mark mark) => PlanePath.Apart(point, (mark.X, mark.Y));

    /// <summary>Everything the geometry can hold of a task's scene, given the paths as drawn.</summary>
    private static void AssertReadable(WorldView world, PlaneLayout layout, List<Drawn> drawn)
    {
        var parts = world.Children(layout.Scope!).Where(PlaneLayout.IsFlow).Select(n => (Node: n, Mark: layout.Find(n.Id)!)).ToList();
        var ring = Out((parts[0].Mark.X, parts[0].Mark.Y));
        var lanes = drawn.Where(l => PlaneLanes.InLanes(l.Link.Kind)).ToList();
        Assert.NotEmpty(lanes);

        // No two between different pairs of parts are one path, and none of those in lanes lies along any other link.
        foreach (var (first, i) in drawn.Select((l, i) => (l, i)))
        {
            foreach (var second in drawn.Skip(i + 1))
            {
                Assert.True(first.D != second.D, $"{first.Link.Id} and {second.Link.Id} have one path");
                if (PlaneLanes.InLanes(first.Link.Kind) || PlaneLanes.InLanes(second.Link.Kind))
                {
                    var shared = PlanePath.Together(first.Points, second.Points);
                    Assert.True(shared < 6, $"{first.Link.Id} lies along {second.Link.Id} for {shared:0}");
                }
            }
        }

        // No arrow ends inside a part, its target or any other.
        Assert.All(drawn, l => Assert.All(parts, p => Assert.True(Far(l.Points[^1], p.Mark) >= p.Mark.R, $"{l.Link.Id} ends inside {p.Node.Id}")));

        foreach (var link in lanes)
        {
            var (start, end) = (link.Points[0], link.Points[^1]);
            Assert.InRange(Far(start, link.From), link.From.R - 0.1, link.From.R + PlaneLanes.Clear + 0.1);
            Assert.InRange(Far(end, link.To), link.To.R + PlaneLanes.Near - 0.1, link.To.R + PlaneLanes.Clear + 0.1);

            // Under no mark: clear of every other part and all that is drawn about it, and into neither of its own.
            Assert.All(parts, p =>
            {
                var least = p.Mark.Id == link.From.Id || p.Mark.Id == link.To.Id ? p.Mark.R - 0.1 : p.Mark.R + PlaneLanes.Clear;
                Assert.True(link.Points.All(at => Far(at, p.Mark) >= least), $"{link.Link.Id} runs under {p.Node.Id}");
            });

            // The arrow's head: the end of a straight run toward the ring, as long as the head, over no ring and no sign.
            var run = link.D[(link.D.LastIndexOf('Q') + 1)..];
            var last = PlanePath.Of("M" + run[(run.IndexOf(' ', run.IndexOf(' ') + 1) + 1)..]);
            Assert.True(PlanePath.Apart(last[0], end) >= 9, $"{link.Link.Id} has no room for its head");
            var target = parts.Single(p => p.Mark.Id == link.To.Id);
            if (world.Children(target.Node.Id).Any())
            {
                Assert.True(Far(end, link.To) > link.To.R + HeldReach(link.To.R), $"the ring of {target.Node.Id} covers the head of {link.Link.Id}");
            }

            Assert.All(PlaneLanes.Signs(target.Node, link.To.R), sign => Assert.True(
                PlanePath.Apart((end.X - link.To.X, end.Y - link.To.Y), (sign.X, sign.Y)) > sign.R + 1,
                $"a sign of {target.Node.Id} covers the head of {link.Link.Id}"));

            // Outside the ring wherever it is not beside one of its own parts, and within the scene's bound.
            Assert.All(link.Points, at => Assert.True(Out(at) > ring || Far(at, link.From) <= link.From.R + PlaneLanes.Clear, $"{link.Link.Id} goes inside the ring"));
            Assert.All(link.Points, at => Assert.True(Out(at) < (layout.Bound!.Box.Width / 2) - 20, $"{link.Link.Id} reaches the bound"));
        }

        // Every name of a part stands inside the ring, where no lane goes.
        Assert.All(parts, p =>
        {
            var at = layout.NameAt(p.Node.Id, p.Node.Label)!.Value;
            Assert.True(Out((p.Mark.X + at.X, p.Mark.Y + at.Y)) < ring, $"the name of {p.Node.Id} is not inside the ring");
        });
    }

    private (IRenderedComponent<SkinPlane> Cut, List<Drawn> Links) Draw(WorldView world, string task)
    {
        Session.Show(world);
        Session.Select(task);
        var cut = Render<SkinPlane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
        cut.InvokeAsync(() => cut.Instance.ViewSettled(0, 0, 1000, 1000, 1)).GetAwaiter().GetResult();
        cut.WaitForState(() => cut.FindAll("path.link").Count > 0);
        var layout = cut.Instance.Layout;
        var links = world.Links
            .Where(l => layout.Find(l.From) is not null && layout.Find(l.To) is not null)
            .Select(l =>
            {
                var d = cut.FindAll("path.link").Single(p => p.GetAttribute("aria-label") == Session.SpokenName(l)).GetAttribute("d")!;
                return new Drawn(l, d, PlanePath.Of(d), layout.Find(l.From)!, layout.Find(l.To)!);
            })
            .ToList();
        return (cut, links);
    }

    [Fact]
    public void Every_send_back_and_review_of_the_loops_scene_is_a_path_of_its_own_clear_of_every_mark()
    {
        Open("loops");
        var task = World.World.Nodes.Single(n => n.Kind == NodeKind.Task).Id;

        var (cut, links) = Draw(World.World, task);

        Assert.Equal(5, links.Count(l => l.Link.Kind == LinkKind.SendsBack));
        Assert.Equal(4, links.Count(l => l.Link.Kind == LinkKind.Reviews));
        AssertReadable(World.World, cut.Instance.Layout, links);
    }

    [Fact]
    public void The_names_of_the_parts_of_a_tasks_ring_are_written_where_the_layout_says()
    {
        Open("loops");
        var task = World.World.Nodes.Single(n => n.Kind == NodeKind.Task).Id;

        var (cut, _) = Draw(World.World, task);

        Assert.All(World.World.Children(task).Where(PlaneLayout.IsFlow), part =>
        {
            var text = cut.Find($"[id='mark:{part.Id}'] > text.label");
            var at = cut.Instance.Layout.NameAt(part.Id, text.TextContent)!.Value;
            Assert.Equal((PlaneIcons.N(at.X), PlaneIcons.N(at.Y)), (text.GetAttribute("x"), text.GetAttribute("y")));
        });
    }

    /// <summary>Tasks of other shapes: each part reviews the one some places back, and every few parts send work back.</summary>
    [Theory]
    [InlineData(2, 1, 1)]
    [InlineData(3, 1, 1)]
    [InlineData(5, 2, 2)]
    [InlineData(8, 1, 3)]
    [InlineData(12, 5, 2)]
    [InlineData(24, 7, 4)]
    public void The_same_holds_for_tasks_of_other_shapes(int count, int back, int every)
    {
        Open("quiet-task");
        var made = Made.World(new Shape("r", 1, 0, Parts: count));
        var task = Made.TaskId("r", "L00");
        string Part(int i) => $"{task}/p{i}";
        List<WorldLink> links =
        [
            .. Enumerable.Range(1, count - 1).Select(i => new WorldLink(Part(i - 1), Part(i), LinkKind.HandsOverTo, LinkState.Done)),
            .. Enumerable.Range(back, count - back).Select(i => new WorldLink(Part(i), Part(i - back), LinkKind.Reviews, LinkState.Done)),
            .. Enumerable.Range(1, count - 1).Where(i => i % every == 0).Select(i => new WorldLink(Part(i), Part(Math.Max(0, i - every - 1)), LinkKind.SendsBack, LinkState.Done)),
            new WorldLink(Part(count - 1), Part(0), LinkKind.SendsBack, LinkState.Done),
        ];
        var world = new WorldView(made.Nodes, links.DistinctBy(l => l.Id).ToList());

        var (cut, drawn) = Draw(world, task);

        AssertReadable(world, cut.Instance.Layout, drawn);
    }

    [Fact]
    public void A_link_that_is_not_a_send_back_or_a_review_and_a_scene_that_is_not_a_tasks_have_no_lane()
    {
        Open("loops");
        var world = World.World;
        var task = world.Nodes.Single(n => n.Kind == NodeKind.Task).Id;

        var layout = PlaneLayout.Of(world, task);
        var top = PlaneLayout.Of(world);

        Assert.All(world.Links, l => Assert.Equal(PlaneLanes.InLanes(l.Kind), layout.RouteOf(l.Id) is not null));
        Assert.All(world.Links, l => Assert.Null(top.RouteOf(l.Id)));
        Assert.All(world.Nodes, n => Assert.Null(top.NameAt(n.Id, n.Label)));
    }
}
