using AngleSharp.Dom;
using Bunit;
using Salon.Core;
using Salon.UI.World;

namespace Salon.UI.Tests;

/// <summary>What a landing draws of the work behind it.</summary>
public class LandingWorkTests : PlaneContext
{
    [Fact]
    public void A_gate_shows_its_pictures_findings_and_checks_above_its_size_on_the_plan_and_on_its_step()
    {
        var drawn = Landings("landing-shows");

        Assert.Equal(2, drawn.Count);
        foreach (var landing in drawn)
        {
            var all = landing.QuerySelectorAll("*").ToList();
            int At(string selector) => all.FindIndex(e => e.Matches(selector));
            IElement Heading(string words) => landing.QuerySelectorAll("h4").Single(h => h.TextContent.Trim().StartsWith(words, StringComparison.Ordinal));

            int[] order =
            [
                At(".gate-quote"), all.IndexOf(Heading("Pictures")), At("[aria-label=\"Owner's findings\"]"),
                all.IndexOf(Heading("Unsettled")), At("[aria-label=\"Carried checks\"]"), At("[aria-label=\"Skipped checks\"]"),
                At(".landing-diff"),
            ];
            Assert.DoesNotContain(-1, order);
            Assert.Equal(order.Order(), order);
            Assert.Equal(["DEM-PL-1a", "DEM-PL-1i"], landing.QuerySelectorAll("h5").Select(h => h.TextContent.Trim()));
            Assert.Empty(landing.QuerySelectorAll(".landing-diff pre"));
        }
    }

    [Fact]
    public void A_landing_whose_task_and_diff_cannot_be_read_says_so_and_shows_the_rest()
    {
        var drawn = Landings("landing-shows", world => world.Lands(
            "demo", new Address("DEM", Addresses.Plan, 1), "b", [new("DEM-PL-1a", "DEM-TK-99", "gone")], null));

        Assert.NotEmpty(drawn);
        foreach (var landing in drawn)
        {
            Assert.Contains("DEM-PL-1a: task DEM-TK-99 cannot be read", landing.TextContent);
            Assert.Contains("Size cannot be read", landing.TextContent);
            Assert.NotEmpty(landing.QuerySelectorAll(".gate-quote"));
            Assert.NotEmpty(landing.QuerySelectorAll("[aria-label=\"Owner's findings\"]"));
            Assert.Empty(landing.QuerySelectorAll(".landing-diff"));
        }
    }

    /// <summary>The landing section as the plan and the gate's step draw it.</summary>
    private List<IElement> Landings(string scene, Action<Salon.Mock.MockWorld>? change = null)
    {
        Open(scene);
        WithCommands();
        change?.Invoke(World);
        List<IElement> drawn = [];
        foreach (var node in World.World.Nodes.Where(n => n.Kind is NodeKind.Plan or NodeKind.Gate or NodeKind.PlanStep))
        {
            Session.Select(node.Id);
            var cut = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
            drawn.AddRange(cut.FindAll(".plan-landing"));
        }

        return drawn;
    }
}
