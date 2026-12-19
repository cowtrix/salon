using Bunit;
using Salon.Core;
using Salon.UI.Plane;

namespace Salon.UI.Tests;

public class PersistentMarkTests : BunitContext
{
    private static readonly Mark Place = new("m", 10, 10, 30);

    private IRenderedComponent<PlaneMark> Draw(NodeKind kind, string role = "")
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var node = new WorldNode { Id = "demo/n", Kind = kind, Role = role, Label = "n", Repository = "demo", State = NodeState.Waiting };
        return Render<PlaneMark>(p => p.Add(x => x.Node, node).Add(x => x.Place, Place));
    }

    [Theory]
    [InlineData(NodeKind.Desk, 2)]
    [InlineData(NodeKind.Agent, 1)]
    [InlineData(NodeKind.Task, 1)]
    public void The_desk_is_drawn_with_two_rings_and_a_task_or_its_agent_with_one(NodeKind kind, int rings)
    {
        var mark = Draw(kind, "author");

        Assert.Equal(rings, mark.FindAll("g.mark > circle.body, g.mark > circle.persistent-ring").Count);
    }

    [Fact]
    public void The_desk_has_no_glyph_and_its_inner_ring_lies_within_the_outer()
    {
        var mark = Draw(NodeKind.Desk);

        Assert.Empty(mark.FindAll("g.mark .glyph"));
        Assert.True(double.Parse(mark.Find("circle.persistent-ring").GetAttribute("r")!, System.Globalization.CultureInfo.InvariantCulture) < Place.R);
    }

    [Fact]
    public void A_plans_owner_is_drawn_with_two_rings_and_no_glyph()
    {
        var owner = Render<PlaneOwner>(p => p.Add(x => x.Plan, "demo/@plan/DEM-PL-1").Add(x => x.Name, "Owner").Add(x => x.Place, Place));

        Assert.Equal(2, owner.FindAll("g.owner > circle.body, g.owner > circle.persistent-ring").Count);
        Assert.Empty(owner.FindAll("g.owner .glyph"));
    }

    [Theory]
    [InlineData(false, "pausing")]
    [InlineData(true, "paused")]
    public void A_held_owner_is_drawn_pausing_only_while_a_process_gives_its_turn(bool abandoned, string state)
    {
        var owner = Render<PlaneOwner>(p => p.Add(x => x.Plan, "demo/@plan/DEM-PL-1").Add(x => x.Name, "Owner").Add(x => x.Place, Place)
            .Add(x => x.Running, true).Add(x => x.Abandoned, abandoned).Add(x => x.PausedBy, "its own pause"));

        Assert.Equal($"Owner, {state}, its own pause", owner.Find("g.owner").GetAttribute("aria-label"));
    }

    [Fact]
    public void The_key_shows_the_double_ring_for_what_lasts()
    {
        var key = Render<PlaneKey>();

        Assert.Single(key.FindAll("li.persistent circle.persistent-ring"));
    }
}
