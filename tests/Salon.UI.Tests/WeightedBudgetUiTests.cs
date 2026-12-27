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
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    // The strong model used 500 in and 75 out, the verifier 200 in and 25 out.
    private static TaskView TwoModels(SalonConfig? weights, int budget = 2000) =>
        TaskView.Build("20261125-0900-reviewed", Samples.Reviewed, [.. Samples.ToTheGate("20261125-0900-reviewed", budget: budget).Select((e, i) => e with { Seq = i + 1, At = Samples.Start.AddSeconds(i) })], weights: weights);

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
        // The tip that says the unit of the budget shown.
        Assert.NotEmpty(cut.Find("section > p [data-tip]").GetAttribute("data-tip")!);
    }

    [Fact]
    public void A_large_budget_is_drawn_short_and_its_tip_says_the_unit_and_the_exact_figure()
    {
        var cut = Panel(TwoModels(Weights, budget: 12_478_532));

        Assert.Equal("1,195 tokens used of 12.4M", string.Join(' ', cut.Find("section > p").TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));
        var budget = Assert.Single(cut.FindAll("section > p [tabindex]"));
        Assert.Equal(("12.4M", "Weighted tokens: 12,478,532"), (budget.TextContent, budget.GetAttribute("data-tip")));
    }

    [Fact]
    public void A_large_amount_a_budget_button_adds_stays_exact()
    {
        var cut = Render<Toolbar>(p => p.Add(x => x.Task, Samples.OverBudget() with { Budget = 12_000_000, WeightedTokens = 12_500_000 }));

        Assert.NotNull(cut.Button("Add 12,000,000"));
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

    // The task has used 1,200 tokens, on a model of weight 1.
    private static TaskView Estimated(long? estimate, params TaskEvent[] more) => Samples.Build("20261125-0520-reviewed",
    [
        new TaskStarted
        {
            TaskId = "20261125-0520-reviewed", WorkflowId = "reviewed", BaseCommit = "aaaaaaaa00000000", TaskBranch = "salon/x",
            Description = "Add a greeting", Budget = 100_000, ExpectedCost = estimate,
            Models = new Dictionary<string, string> { ["strong"] = "model-strong" },
        },
        new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "aaaaaaaa00000000", Model = "model-strong" },
        new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 1_000, OutputTokens = 200 },
        .. more,
    ]);

    private IRenderedComponent<TaskDetail> Detail(TaskView task, bool head = true)
    {
        Services.AddWorld(new FakeFeed());
        return Render<TaskDetail>(p => p.Add(x => x.Task, task).Add(x => x.Folder, FakeFeed.DemoPath).Add(x => x.Head, head));
    }

    // The column draws the head itself and turns the detail's own off.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_head_of_a_task_past_its_estimate_says_by_how_much(bool ownHead)
    {
        var head = Detail(Estimated(1_000), ownHead).Find(".over-estimate");

        Assert.Equal("Over estimate · 200 tokens", head.TextContent.Trim());
        Assert.Null(head.Closest("details"));
        Assert.Null(head.Closest("[role=tabpanel]"));
    }

    [Theory]
    [InlineData(1_200L)]
    [InlineData(null)]
    public void The_head_of_a_task_within_its_estimate_or_with_none_says_nothing_of_it(long? estimate) =>
        Assert.DoesNotContain("Over estimate", Detail(Estimated(estimate)).Markup);

    [Fact]
    public void A_stop_at_twice_the_estimate_stands_as_over_budget()
    {
        var task = Estimated(500, new BudgetExceeded { Used = 1_200, Budget = 1_000, Step = true });

        Assert.Equal(Stands.OverBudget, Acts.StandsOf(task));
    }

    [Fact]
    public void The_box_for_tokens_to_add_has_the_tip_and_offers_the_budget_where_the_use_is_not_known()
    {
        var cut = Render<Toolbar>(p => p.Add(x => x.Task, Samples.OverBudget() with { WeightedTokens = null }));
        cut.Button("Other amount").Click();

        var box = cut.Find("input[type=number]");
        Assert.NotEmpty(box.GetAttribute("data-tip")!);
        Assert.Equal("500", box.GetAttribute("value"));
    }
}
