using Salon.Core;

namespace Salon.Core.Tests;

public class ClaimEstimateTests
{
    private static readonly ResourceBudget Budget = ResourceBudget.Of(24_000, 21);

    private static MeasuredRun Run(long memoryMb, long processorMs = 0, long durationMs = 1000) => new(memoryMb, processorMs, durationMs);

    [Fact]
    public void A_command_with_no_run_measured_claims_a_third_of_the_budget_rounded_up()
    {
        var claim = ClaimEstimate.Of(Budget, []);

        Assert.Equal(8000, claim[ResourceNames.Memory]);
        Assert.Equal(7, claim[ResourceNames.Processors]);
        Assert.Equal(1, ClaimEstimate.Of(ResourceBudget.Of(2, 1), [])[ResourceNames.Processors]);
    }

    [Fact]
    public void A_measured_command_claims_the_largest_of_its_runs_and_a_quarter()
    {
        var claim = ClaimEstimate.Of(Budget, [Run(800), Run(1000), Run(600)]);

        Assert.Equal(1250, claim[ResourceNames.Memory]);
    }

    [Fact]
    public void Only_the_last_five_runs_are_weighed()
    {
        var claim = ClaimEstimate.Of(Budget, [Run(9000), Run(100), Run(200), Run(400), Run(300), Run(100)]);

        Assert.Equal(500, claim[ResourceNames.Memory]);
    }

    [Fact]
    public void A_runs_processors_are_its_processor_time_over_how_long_it_took()
    {
        Assert.Equal(2.5, Run(0, processorMs: 25_000, durationMs: 10_000).Processors);
        Assert.Equal(0, Run(0, processorMs: 25_000, durationMs: 0).Processors);

        var claim = ClaimEstimate.Of(Budget, [Run(100, 25_000, 10_000), Run(100, 8_000, 10_000)]);

        Assert.Equal(4, claim[ResourceNames.Processors]);
    }

    [Fact]
    public void Memory_and_processors_are_each_the_largest_of_their_own_though_from_different_runs()
    {
        var claim = ClaimEstimate.Of(Budget, [Run(4000, 1_000, 10_000), Run(400, 40_000, 10_000)]);

        Assert.Equal(5000, claim[ResourceNames.Memory]);
        Assert.Equal(5, claim[ResourceNames.Processors]);
    }

    [Fact]
    public void An_estimate_is_never_more_than_the_budget()
    {
        var claim = ClaimEstimate.Of(Budget, [Run(30_000, 400_000, 10_000)]);

        Assert.Equal(24_000, claim[ResourceNames.Memory]);
        Assert.Equal(21, claim[ResourceNames.Processors]);
        Assert.Null(Budget.Refusal(claim));
    }

    [Fact]
    public void A_selection_is_the_same_in_any_order_and_another_one_past_the_filter()
    {
        Assert.Equal(CommandKinds.Selection(["A", "B"]), CommandKinds.Selection(["B", "A", "B"]));
        Assert.NotEqual(CommandKinds.Selection(["A"]), CommandKinds.Selection(["A", ToolCommands.EveryTier]));
    }

    [Fact]
    public void A_declared_claim_is_used_in_place_of_the_estimate_even_an_empty_one()
    {
        var declared = new Dictionary<string, int> { [ResourceNames.Memory] = 512 };

        Assert.Same(declared, ClaimEstimate.Of(Budget, [Run(9000)], declared));
        Assert.Empty(ClaimEstimate.Of(Budget, [], new Dictionary<string, int>()));
    }
}
