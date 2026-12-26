using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

/// <summary>The plane on a narrow window, where a press selects and the column is opened from the strip.</summary>
public class PhonePlaneTests : PlaneContext
{
    private BunitNavigationManager Navigation => (BunitNavigationManager)Services.GetRequiredService<NavigationManager>();

    private async Task<IRenderedComponent<PlanePage>> PhonePage(string scene, string address = "/plane")
    {
        Open(scene);
        Navigation.NavigateTo(address);
        var cut = RenderPage();
        cut.WaitForState(() => cut.FindAll(".mark").Count > 0);
        var frame = cut.FindComponent<World.WorldFrame>();
        await cut.InvokeAsync(() => frame.Instance.Narrowed(true));
        return cut;
    }

    // On a narrow window the stylesheet shows the column only under this class.
    private static bool ColumnShown(IRenderedComponent<PlanePage> cut) => cut.Find(".world").ClassList.Contains("detail");

    [Fact]
    public async Task A_plan_and_the_marks_in_its_graph_are_pressed_with_the_graph_in_view_and_one_Back_leaves_it()
    {
        var cut = await PhonePage("plans");
        bool Quiet(WorldNode n) => n.Kind == NodeKind.PlanStep && !n.WaitsOnHuman && !Session.HoldsScene(n.Id) && Session.OnlyTask(n.Id) is null;
        var plan = World.World.Nodes.First(n => n.Kind == NodeKind.Plan && World.World.Children(n.Id).Count(Quiet) >= 2);
        var steps = World.World.Children(plan.Id).Where(Quiet).Take(2).ToList();

        Marks(cut)[plan.Id].Click();

        cut.WaitForAssertion(() => Assert.Equal(plan.Id, BoundOf(cut)));
        Assert.False(ColumnShown(cut));
        var entries = Navigation.History.Count;
        foreach (var step in steps)
        {
            Marks(cut)[step.Id].Click();
            cut.WaitForAssertion(() => Assert.Equal(step.Id, Session.Selected));
            Assert.False(ColumnShown(cut));
        }

        Assert.Equal(entries, Navigation.History.Count);
        cut.Find(".strip-back").Click();
        cut.WaitForAssertion(() => Assert.Single(Script.Of("back")));
    }

    [Theory]
    [InlineData("plan-toolbar", "waiting on you")]
    [InlineData("gate-asks", "waiting inside")]
    public async Task A_waiting_plan_keeps_its_graph_and_the_strip_says_what_waits(string scene, string said)
    {
        var cut = await PhonePage(scene);
        var plan = World.World.Nodes.First(n => n.Kind == NodeKind.Plan && (n.WaitsOnHuman || n.WaitsInside) && World.World.Children(n.Id).Any());

        Marks(cut)[plan.Id].Click();

        cut.WaitForAssertion(() => Assert.Equal(plan.Id, BoundOf(cut)));
        Assert.False(ColumnShown(cut));
        Assert.Contains(said, cut.Find(".strip").TextContent, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_waiting_gate_opens_the_column()
    {
        var cut = await PhonePage("gate-asks");
        var plan = World.World.Nodes.First(n => n.Kind == NodeKind.Plan && n.WaitsInside);
        var step = World.World.Children(plan.Id).First(n => n.WaitsOnHuman && !Session.HoldsScene(n.Id));
        Marks(cut)[plan.Id].Click();
        cut.WaitForAssertion(() => Assert.Equal(plan.Id, BoundOf(cut)));

        Marks(cut)[step.Id].Click();

        cut.WaitForAssertion(() => Assert.True(ColumnShown(cut)));
        Assert.Empty(cut.FindAll(".strip"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task On_a_page_opened_straight_on_a_selection_the_strip_opens_the_column_over_it_or_leaves_it(bool details)
    {
        var world = Scenes.Load("plans")!.World;
        var plan = world.Nodes.First(n => n.Kind == NodeKind.Plan && world.Children(n.Id).Any());
        var cut = await PhonePage("plans", $"/plane?at={Uri.EscapeDataString(plan.Id)}&column=closed");

        cut.Find(details ? ".strip-details" : ".strip-back").Click();

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".strip")));
        Assert.Equal(details ? plan.Id : null, Session.Selected);
        Assert.Equal(details, ColumnShown(cut));
        // Nothing of this page is beneath to go back to.
        Assert.Empty(Script.Of("back"));
    }

    [Fact]
    public async Task The_planes_keys_and_links_select_with_the_plane_still_in_view()
    {
        var cut = await PhonePage("plan-tree");
        var plan = World.World.Nodes.First(n => n.Kind == NodeKind.Plan && !n.WaitsOnHuman);
        // The focus on the plan with nothing selected.
        await cut.InvokeAsync(() => Session.ClearTo(plan.Id));

        cut.Find(".plane").KeyDown(new KeyboardEventArgs { Key = " " });

        cut.WaitForAssertion(() => Assert.Equal(plan.Id, BoundOf(cut)));
        Assert.False(ColumnShown(cut));

        cut.FindAll("path.link").First().Click();

        cut.WaitForAssertion(() => Assert.NotNull(Session.SelectedLink));
        Assert.False(ColumnShown(cut));
    }
}
