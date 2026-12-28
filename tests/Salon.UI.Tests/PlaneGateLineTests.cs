using Salon.Core;
using Salon.Mock;
using Salon.UI.Plane;

namespace Salon.UI.Tests;

public class PlaneGateLineTests
{
    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void No_line_out_of_a_gate_runs_through_a_mark_or_across_a_link(string name)
    {
        var world = Scenes.Load(name)!.World;
        foreach (var plan in world.Nodes.Where(n => n.Kind == NodeKind.Plan && world.Children(n.Id).Any()))
        {
            var layout = PlaneLayout.Of(world, plan.Id);
            var links = world.Links.Select(l => layout.WayOf(l.Id)).OfType<Way>().SelectMany(w => Legs(w.Path)).ToList();
            foreach (var gate in world.Children(plan.Id).Where(n => layout.FlowOut(n.Id) is not null))
            {
                var (from, beyond) = (layout.Find(gate.Id)!, layout.FlowOut(gate.Id)!.Mark);
                var line = Legs(PlaneLayout.Straight(from, beyond)).Single();
                var marks = layout.Marks.Concat(layout.Proxies.Select(p => p.Mark)).Where(m => m.Id != gate.Id && m.Id != beyond.Id);
                Assert.All(marks, m => Assert.False(PlaneLayout.Through(from, beyond, m), $"{name}: the line out of {gate.Id} runs through {m.Id}"));
                Assert.All(links, link => Assert.False(Cross(line, link), $"{name}: the line out of {gate.Id} crosses a link"));
            }
        }

        static IEnumerable<((double X, double Y) A, (double X, double Y) B)> Legs(string path)
        {
            var points = PlaneChevrons.Flatten(path);
            return points.Zip(points.Skip(1));
        }

        static bool Cross(((double X, double Y) A, (double X, double Y) B) one, ((double X, double Y) A, (double X, double Y) B) other)
        {
            static double Side((double X, double Y) p, (double X, double Y) q, (double X, double Y) r) =>
                Math.Sign(((q.X - p.X) * (r.Y - p.Y)) - ((q.Y - p.Y) * (r.X - p.X)));
            return Side(one.A, one.B, other.A) * Side(one.A, one.B, other.B) < 0 && Side(other.A, other.B, one.A) * Side(other.A, other.B, one.B) < 0;
        }
    }

    [Fact]
    public void Only_the_gates_of_a_row_with_a_clear_side_have_a_line_out()
    {
        // One step, four gates after it in one row, and a step after all four.
        var world = MadePlan.World(6, s => s == 0 ? [] : s < 5 ? [0] : [1, 2, 3, 4], gate: s => s is > 0 and < 5);

        var layout = InScene.AssertSound(world, MadePlan.Plan);

        Assert.Equal(2, Enumerable.Range(1, 4).Count(s => layout.FlowOut(MadePlan.Step(s)) is not null));
    }

    [Fact]
    public void A_gate_with_no_room_for_its_name_keeps_its_letter()
    {
        var mark = new Mark("g", 0, 0, 80);
        var wanted = new Wanted("g", mark, "q The second part lands", LabelRank.NotFinished, 20, 88) { Least = "q" };
        // Marks stand close at each side, under and over the gate.
        List<(string?, Box)> beside = [(null, new Box(-200, -200, 170, 400)), (null, new Box(30, -200, 170, 400))];

        var placed = PlaneLabels.Of([wanted], beside, zoom: 1);

        Assert.Equal("q", placed["g"].Text);
    }
}
