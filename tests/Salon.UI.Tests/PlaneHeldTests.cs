using Salon.Core;
using Salon.Mock;
using Salon.UI.Plane;

namespace Salon.UI.Tests;

public class PlaneHeldTests
{
    private static readonly WorldView World = Scenes.Load("held-by-gate")!.World;

    private static readonly string Plan = WorldView.PlanNodeId("demo", new Address("DEM", Addresses.Plan, 1));

    private static string Step(string letter) => $"{Plan}/{letter}";

    private static WorldLink Link(string from, string to) => World.Links.Single(l => l.From == Step(from) && l.To == Step(to));

    private static WorldView Without(params LinkKind[] kinds) => new(World.Nodes, World.Links.Where(l => !kinds.Contains(l.Kind)));

    [Fact]
    public void A_held_step_stands_in_a_row_below_the_gate_and_what_comes_after_it_below_that()
    {
        var layout = InScene.AssertSound(World, Plan);
        double Y(string letter) => layout.Find(Step(letter))!.Y;

        Assert.All(["c", "d"], held => Assert.True(Y(held) > Y("b")));
        Assert.True(Y("e") > Y("c"));
        Assert.All(["c", "d"], held => Assert.NotNull(layout.WayOf(Link("b", held).Id)));
    }

    [Fact]
    public void Where_nothing_is_held_the_steps_stand_as_their_afters_say()
    {
        var layout = PlaneLayout.Of(Without(LinkKind.Holds), Plan);
        double Y(string letter) => layout.Find(Step(letter))!.Y;

        Assert.Equal(Y("b"), Y("c"));
        Assert.Equal(Y("a"), Y("d"));
    }

    [Theory]
    [InlineData("b", "d")]
    [InlineData("d", "b")]
    public void The_scene_of_a_gate_or_of_a_held_step_has_a_proxy_of_the_other(string scope, string other)
    {
        // A step has a scene of its own once a task is under it.
        var task = new WorldNode { Id = $"{Step(scope)}/task", Kind = NodeKind.Task, Label = "task", Parent = Step(scope), Repository = "demo" };
        var world = new WorldView([.. World.Nodes, task], World.Links);

        var layout = PlaneLayout.Of(world, Step(scope));

        Assert.NotNull(layout.ProxyFor(world, Step(other)));
        Assert.Contains(Link("b", "d").Id, layout.Joins.Select(j => j.Link));
    }

    [Fact]
    public void A_hold_by_a_gate_that_comes_after_the_held_step_moves_no_row()
    {
        // As where a gate waits on the done part of a split step whose other part it holds.
        var round = new WorldView(World.Nodes, [.. Without(LinkKind.Holds).Links, new WorldLink(Step("f"), Step("c"), LinkKind.Holds, LinkState.Waiting)]);
        var layout = PlaneLayout.Of(round, Plan);
        var plain = PlaneLayout.Of(Without(LinkKind.Holds), Plan);

        Assert.All("abcdef", letter => Assert.Equal(plain.Find(Step($"{letter}"))!.Y, layout.Find(Step($"{letter}"))!.Y));
    }
}
