using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class WeightedBudgetUiTests : BunitContext
{
    private static readonly SalonConfig Weights = new()
    {
        Models = new Dictionary<string, string> { ["strong"] = "model-strong", ["verifier"] = "model-verifier" },
        Weights = new Dictionary<string, double> { ["strong"] = 2, ["verifier"] = 0.2 },
    };

    public WeightedBudgetUiTests()
    {
        Services.AddSingleton<ITaskCommands>(new FakeCommands());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    // The strong model used 500 in and 75 out, the verifier 200 in and 25 out.
    private static TaskView TwoModels(SalonConfig? weights) =>
        TaskView.Build("20261125-0900-reviewed", Samples.Reviewed, [.. Samples.ToTheGate("20261125-0900-reviewed", budget: 2000).Select((e, i) => e with { Seq = i + 1, At = Samples.Start.AddSeconds(i) })], weights: weights);

    private IRenderedComponent<BudgetPanel> Panel(TaskView task) => Render<BudgetPanel>(p => p.Add(x => x.Task, task));

    private static string[] Cells(IRenderedComponent<BudgetPanel> cut, int table, string first) =>
        [.. cut.FindAll("table.split")[table].QuerySelectorAll("tbody tr").Single(r => r.Children[0].TextContent == first).Children.Select(c => c.TextContent.Trim())];

    [Fact]
    public void A_task_on_two_models_shows_totals_weighted_and_in_and_out_unweighted()
    {
        var cut = Panel(TwoModels(Weights));

        Assert.Equal("1,195 tokens used of 2,000", string.Join(' ', cut.Find("section > p").TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));
        Assert.Equal(["implement", "3", "500", "75", "1,150", ""], Cells(cut, 0, "implement"));
        Assert.Equal(["review", "1", "200", "25", "45", ""], Cells(cut, 0, "review"));
        Assert.Equal(["model-strong", "1,150", ""], Cells(cut, 1, "model-strong"));
        Assert.Equal(["model-verifier", "45", ""], Cells(cut, 1, "model-verifier"));
        Assert.Equal(["width: 96.2%", "width: 3.8%", "width: 96.2%", "width: 3.8%"], cut.FindAll("td.share span").Select(s => s.GetAttribute("style")));
        Assert.Equal("width: 59.8%", cut.Find("section > .meter span").GetAttribute("style"));
    }

    [Fact]
    public void With_no_weighted_use_the_panel_draws_no_used_figure_and_no_meter()
    {
        var cut = Panel(TwoModels(null));

        Assert.Equal("Budget 2,000", cut.Find("section > p").TextContent.Trim());
        Assert.Empty(cut.FindAll(".meter"));
        Assert.Equal(["implement", "3", "500", "75", Format.NoValue, ""], Cells(cut, 0, "implement"));
        Assert.Equal(["model-strong", Format.NoValue, ""], Cells(cut, 1, "model-strong"));
    }

    [Fact]
    public void A_budget_shown_has_the_tip_that_says_its_unit()
    {
        var cut = Panel(TwoModels(Weights));

        Assert.Equal("Weighted tokens", cut.Find("section > p [data-tip]").GetAttribute("data-tip"));
    }

    [Fact]
    public void The_box_for_tokens_to_add_has_the_tip_and_offers_the_budget_where_the_use_is_not_known()
    {
        var cut = Render<InterveneCommands>(p => p.Add(x => x.Task, Samples.OverBudget() with { WeightedTokens = null }));

        var box = cut.Find("input[type=number]");
        Assert.Equal("Weighted tokens", box.GetAttribute("data-tip"));
        Assert.Equal("500", box.GetAttribute("value"));
    }
}
