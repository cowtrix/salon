using Bunit;
using Salon.Core;

namespace Salon.UI.Tests;

public class PausedSceneTests : PlaneContext
{
    private static string Plan(int number) => WorldView.PlanNodeId("demo", new Address("DEM", Addresses.Plan, number));

    [Fact]
    public async Task The_column_of_a_paused_plan_names_no_other_wait()
    {
        Open("paused");
        WithCommands();
        var cut = RenderList();

        await cut.InvokeAsync(() => Session.Select(Plan(1)));

        Assert.Contains(World.Plans, p => p.Plan.Doing?.What == "Waiting for a free place");
        cut.WaitForAssertion(() => Assert.Contains("Exports are taken up", cut.Find("aside.column").TextContent));
        Assert.DoesNotContain("Waiting for a free place", cut.Find("aside.column").TextContent);
    }

    [Fact]
    public async Task The_tip_of_a_paused_owners_mark_says_that_it_is_paused_and_by_what()
    {
        Open("paused");
        var cut = RenderPage();

        await cut.InvokeAsync(() => Session.Select(Plan(2)));

        var mark = cut.WaitForElement(".mark.owner");
        Assert.Equal("Owner of DEM-PL-2, paused, its own pause", mark.QuerySelector("title")!.TextContent);
    }
}
