using Salon.Core;
using Salon.Mock;
using Salon.UI.Plane;

namespace Salon.UI.Tests;

public class PlaneGateLineTests
{
    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void No_line_out_of_a_gate_runs_through_a_mark(string name)
    {
        var world = Scenes.Load(name)!.World;
        foreach (var plan in world.Nodes.Where(n => n.Kind == NodeKind.Plan && world.Children(n.Id).Any()))
        {
            var layout = PlaneLayout.Of(world, plan.Id);
            foreach (var gate in world.Children(plan.Id).Where(n => layout.FlowOut(n.Id) is not null))
            {
                var line = PlaneChevrons.Flatten(layout.FlowOutPath(gate.Id));
                var marks = layout.Marks.Concat(layout.Proxies.Select(p => p.Mark))
                    .Where(m => m.Id != gate.Id && m.Id != layout.FlowOut(gate.Id)!.Key);
                Assert.All(marks, m => Assert.All(line.Zip(line.Skip(1)), leg => Assert.False(
                    PlaneLayout.Through(new Mark("from", leg.First.X, leg.First.Y, 0), new Mark("to", leg.Second.X, leg.Second.Y, 0), m),
                    $"{name}: the line out of {gate.Id} runs through {m.Id}")));
            }
        }
    }

    [Fact]
    public void Gates_with_others_of_their_row_at_each_side_share_one_way_out()
    {
        // One step, four gates after it in one row, and a step after all four.
        var world = MadePlan.World(6, s => s == 0 ? [] : s < 5 ? [0] : [1, 2, 3, 4], gate: s => s is > 0 and < 5);

        var layout = InScene.AssertSound(world, MadePlan.Plan);

        // The outer two go straight out, one to each side, and the inner two share a way.
        Assert.Equal(3, Enumerable.Range(1, 4).Select(s => layout.FlowOut(MadePlan.Step(s))!.Key).Distinct().Count());
    }

    [Fact]
    public void A_gate_with_no_room_for_its_name_keeps_its_letter()
    {
        var mark = new Mark("g", 0, 0, 80);
        var wanted = new Wanted("g", mark, "q The second part lands", LabelRank.NotFinished, 20, 88) { Least = "q" };
        // Marks stand close at each side, under and over the gate.
        (string?, Box)[] beside = [(null, new Box(-200, -200, 170, 400)), (null, new Box(30, -200, 170, 400))];

        var placed = PlaneLabels.Of([wanted], beside, zoom: 1);

        Assert.Equal("q", placed["g"].Text);
    }
}
