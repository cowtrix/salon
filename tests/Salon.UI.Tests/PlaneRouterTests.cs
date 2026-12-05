using System.Globalization;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Plane;

namespace Salon.UI.Tests;

public class PlaneRouterTests
{
    private sealed record Stretch(bool Down, double At, double From, double To);

    private sealed record Drawn(WorldLink Link, List<(double X, double Y)> Points, string Bundle)
    {
        public List<Stretch> Stretches => [.. Points.Zip(Points.Skip(1), (a, b) => a.X == b.X
            ? new Stretch(true, a.X, Math.Min(a.Y, b.Y), Math.Max(a.Y, b.Y))
            : new Stretch(false, a.Y, Math.Min(a.X, b.X), Math.Max(a.X, b.X)))];
    }

    private static List<(double X, double Y)> Points(string path)
    {
        var numbers = path.Split([' ', 'M', 'L'], StringSplitOptions.RemoveEmptyEntries).Select(n => double.Parse(n, CultureInfo.InvariantCulture)).ToList();
        return [.. Enumerable.Range(0, numbers.Count / 2).Select(i => (numbers[2 * i], numbers[(2 * i) + 1]))];
    }

    private static List<Drawn> Routed(WorldView world, PlaneLayout layout)
    {
        var before = world.Links.Where(l => l.Kind == LinkKind.ComesBefore && layout.Find(l.From) is not null).ToLookup(l => l.To, l => l.From);
        return [.. world.Links
            .Where(l => l.Kind == LinkKind.ComesBefore && layout.Find(l.From) is not null && layout.Find(l.To) is not null)
            .Select(l => new Drawn(l, Points(layout.WayOf(l.Id)!.Path), string.Join(' ', before[l.To].Order(StringComparer.Ordinal))))];
    }

    /// <summary>Every link between steps is drawn at right angles from its step to the other, through no mark, and on no line of another bundle.</summary>
    private static void AssertRouted(WorldView world, PlaneLayout layout, string what)
    {
        var drawn = Routed(world, layout);
        var steps = world.Nodes.Where(n => n.Kind == NodeKind.PlanStep).Select(n => layout.Find(n.Id)).OfType<Mark>().ToList();
        foreach (var one in drawn)
        {
            var (from, to) = (layout.Find(one.Link.From)!, layout.Find(one.Link.To)!);
            Assert.All(one.Points.Zip(one.Points.Skip(1)), p => Assert.True(p.First.X == p.Second.X || p.First.Y == p.Second.Y, $"{what}: {one.Link.Id} slants"));
            var (first, last) = (one.Points[0], one.Points[^1]);
            Assert.Equal(from.R, Math.Sqrt(Math.Pow(first.X - from.X, 2) + Math.Pow(first.Y - from.Y, 2)), 0.05);
            Assert.True(Math.Abs(last.X - to.X) < 0.5 && Math.Abs(last.Y - (to.Y - to.R - 3)) < 0.05, $"{what}: {one.Link.Id} does not come down into its target");
            foreach (var stretch in one.Stretches)
            {
                foreach (var mark in steps)
                {
                    var (across, along) = stretch.Down ? (mark.X, mark.Y) : (mark.Y, mark.X);
                    var near = Math.Sqrt(Math.Pow(stretch.At - across, 2) + Math.Pow(Math.Clamp(along, stretch.From, stretch.To) - along, 2));
                    Assert.True(near >= mark.R - 0.05, $"{what}: {one.Link.Id} runs through {mark.Id}");
                }
            }
        }

        foreach (var one in drawn)
        {
            foreach (var other in drawn.Where(o => o.Bundle != one.Bundle))
            {
                Assert.False(
                    one.Stretches.Any(a => other.Stretches.Any(b => a.Down == b.Down && Math.Abs(a.At - b.At) < 8 && Math.Min(a.To, b.To) - Math.Max(a.From, b.From) > 1)),
                    $"{what}: {one.Link.Id} lies on {other.Link.Id}");
            }
        }
    }

    private static (WorldView World, PlaneLayout Layout, Func<string, string, WorldLink> Link, Func<string, Mark> At) PlanTree()
    {
        var world = Scenes.Load("plan-tree")!.World;
        var plan = world.Nodes.Single(n => n.Address == "DEM-PL-1");
        var layout = InScene.AssertSound(world, plan.Id);
        string Id(string letter) => world.Children(plan.Id).Single(s => s.Letter == letter).Id;
        return (world, layout, (from, to) => world.Links.Single(l => l.From == Id(from) && l.To == Id(to)), letter => layout.Find(Id(letter))!);
    }

    [Fact]
    public void The_links_of_two_steps_after_the_same_two_share_one_bar_and_one_trunk_and_split_to_each()
    {
        var (_, layout, link, at) = PlanTree();
        string[] four = [link("a", "c").Id, link("a", "d").Id, link("b", "c").Id, link("b", "d").Id];

        var trunk = Points(Assert.Single(layout.Shared, s => s.Links.Order().SequenceEqual(four.Order())).Path);
        Assert.Equal(trunk[0].X, trunk[1].X);
        Assert.True(trunk[1].Y > trunk[0].Y);
        var (join, split) = (trunk[0].Y, trunk[1].Y);
        Assert.True(at("a").Y < join && split < at("c").Y);
        foreach (var (from, to) in new[] { ("a", "c"), ("a", "d"), ("b", "c"), ("b", "d") })
        {
            var points = Points(layout.WayOf(link(from, to).Id)!.Path);
            Assert.Equal((at(from).X, join), points[1]);
            Assert.Equal((trunk[0].X, join), points[2]);
            Assert.Equal((trunk[0].X, split), points[3]);
            Assert.Equal((at(to).X, split), points[4]);
        }
    }

    [Fact]
    public void A_link_past_a_row_goes_down_its_lane_through_no_mark()
    {
        var (world, layout, link, at) = PlanTree();

        var way = Routed(world, layout).Single(d => d.Link == link("d", "f"));

        var passed = at("e").Y;
        var lane = Assert.Single(way.Stretches, s => s.Down && s.From < passed - PlaneLayout.TaskRadius && s.To > passed + PlaneLayout.TaskRadius);
        Assert.True(Math.Abs(lane.At - at("e").X) > PlaneLayout.TaskRadius);
        AssertRouted(world, layout, "plan-tree");
    }

    [Theory]
    [MemberData(nameof(PlaneSceneTests.SceneNames), MemberType = typeof(PlaneSceneTests))]
    public void No_link_between_steps_of_a_mock_scene_runs_through_a_mark_or_on_a_line_of_another_bundle(string name)
    {
        var world = Scenes.Load(name)!.World;

        foreach (var plan in world.Nodes.Where(n => n.Kind == NodeKind.Plan && InScene.Holders(world).Contains(n.Id)))
        {
            AssertRouted(world, InScene.AssertSound(world, plan.Id), $"{name}, {plan.Id}");
        }
    }

    [Fact]
    public void Steps_that_lead_to_several_bundles_across_one_gap_and_past_rows_keep_their_bundles_apart()
    {
        int[][] after = [[], [], [], [0], [0, 1], [0, 1, 2], [1, 2], [2], [3, 4], [5, 0], [6, 7, 1], [8, 2], [9, 10, 11]];
        var world = MadePlan.World(after.Length, s => after[s], gate: s => s == after.Length - 1);

        AssertRouted(world, InScene.AssertSound(world, MadePlan.Plan), "a made plan");
    }
}
