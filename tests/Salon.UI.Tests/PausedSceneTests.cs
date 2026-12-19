using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;

namespace Salon.UI.Tests;

public class PausedSceneTests : PlaneContext
{
    private static string Plan(int number) => WorldView.PlanNodeId("demo", new Address("DEM", Addresses.Plan, number));

    [Fact]
    public async Task The_column_of_a_paused_plan_shows_its_check_and_names_no_next_step()
    {
        Open("paused");
        WithCommands();
        Services.AddSingleton<IPlanMoves>(World);
        var cut = RenderList();

        await cut.InvokeAsync(() => Session.Select(Plan(1)));

        Assert.Contains(World.Plans, p => p.Plan.Doing?.Next.Any(step => step.Title == "Downloads are taken up again.") == true);
        cut.WaitForAssertion(() => Assert.Contains("build", cut.Find("aside.column .plan-doing").TextContent));
        Assert.DoesNotContain("Downloads are taken up again", cut.Find("aside.column").TextContent);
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
