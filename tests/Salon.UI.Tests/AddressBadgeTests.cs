using Bunit;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

/// <summary>A shortcode drawn as a badge: what pressing it selects.</summary>
public class AddressBadgeTests : PlaneContext
{
    private const string Repository = "demo";

    public AddressBadgeTests()
    {
        Open("busy-desk");
        RenderList();
    }

    private IRenderedComponent<AddressBadge> Badge(string address) =>
        Render<AddressBadge>(p => p
            .Add(b => b.Address, address)
            .Add(b => b.Session, Session)
            .Add(b => b.Repository, Repository));

    private WorldNode Node(NodeKind kind, string? address = null) =>
        Session.World.Nodes.First(n => n.Repository == Repository && n.Kind == kind && n.Address is not null && (address is null || n.Address == address));

    [Theory]
    [InlineData(NodeKind.Task)]
    [InlineData(NodeKind.Plan)]
    public void Pressing_the_badge_of_an_address_the_world_holds_selects_that_node(NodeKind kind)
    {
        var node = Node(kind);
        var cut = Badge(node.Address!);

        cut.Find("button").Click();

        Assert.Equal(node.Id, Session.Selected);
        Assert.Equal(node.Address, cut.Find("code").TextContent);
    }

    [Fact]
    public void A_plan_steps_address_finds_its_step_and_a_part_of_it_finds_the_step()
    {
        var step = Badge("DEM-PL-1a");
        var node = Node(NodeKind.PlanStep, "DEM-PL-1a");

        step.Find("button").Click();
        Assert.Equal(node.Id, Session.Selected);

        var part = Render<AddressBadge>(p => p
            .Add(b => b.Address, "DEM-PL-1a.1")
            .Add(b => b.Session, Session)
            .Add(b => b.Repository, Repository));
        Session.Select("demo/@desk");
        part.Find("button").Click();

        Assert.Equal(node.Id, Session.Selected);
        Assert.Equal("DEM-PL-1a.1", part.Find("code").TextContent);
    }

    [Fact]
    public void A_badge_of_an_address_the_world_lacks_has_no_button_and_no_tab_stop()
    {
        var cut = Badge("DEM-TK-999");

        Assert.Empty(cut.FindAll("button, [tabindex]"));
        Assert.Equal("DEM-TK-999", cut.Find("code").TextContent);
    }

    [Fact]
    public void The_badge_of_the_selected_nodes_own_address_leaves_the_selection_unchanged()
    {
        var node = Node(NodeKind.Task);
        Session.Select(node.Id);
        var cut = Badge(node.Address!);

        // Selecting the text is the browser's own act, run by the script on the element.
        Assert.Empty(cut.FindAll("button"));
        Assert.Contains("selectAllChildren", cut.Find("code").GetAttribute("onclick"));
        Assert.Equal(node.Address, cut.Find("code").TextContent);
        Assert.Equal(node.Id, Session.Selected);
    }
}
