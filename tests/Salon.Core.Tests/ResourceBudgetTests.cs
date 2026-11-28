using Salon.Core;

namespace Salon.Core.Tests;

public class ResourceBudgetTests
{
    private static readonly ResourceBudget Budget = ResourceBudget.Of(4096, 4);

    private static IReadOnlyDictionary<string, int> Claim(int memoryMb, int cpus) =>
        new Dictionary<string, int> { [ResourceNames.Memory] = memoryMb, [ResourceNames.Processors] = cpus };

    [Fact]
    public void A_claim_that_fits_beside_what_is_held_may_start()
    {
        Assert.True(Budget.Fits([Claim(1024, 1)], Claim(2048, 2)));
        Assert.Equal([0], Budget.Admitted([Claim(1024, 1)], [Claim(2048, 2)]));
    }

    [Fact]
    public void A_claim_that_does_not_fit_in_either_resource_waits()
    {
        Assert.False(Budget.Fits([Claim(3000, 1)], Claim(2048, 1)));
        Assert.False(Budget.Fits([Claim(100, 3)], Claim(100, 2)));
        Assert.Empty(Budget.Admitted([Claim(3000, 1)], [Claim(2048, 1)]));
    }

    [Fact]
    public void A_claim_that_exactly_fills_what_is_left_fits()
    {
        Assert.True(Budget.Fits([Claim(2048, 2)], Claim(2048, 2)));
    }

    [Fact]
    public void Strict_order_keeps_a_small_claim_behind_a_large_one()
    {
        var held = new[] { Claim(3000, 1) };

        var admitted = Budget.Admitted(held, [Claim(2048, 1), Claim(100, 1)]);

        Assert.Empty(admitted);
    }

    [Fact]
    public void Waiters_that_fit_together_in_order_start_together_up_to_the_first_that_does_not()
    {
        var admitted = Budget.Admitted([], [Claim(1024, 1), Claim(2048, 1), Claim(2048, 1), Claim(1, 1)]);

        Assert.Equal([0, 1], admitted);
    }

    [Fact]
    public void An_empty_claim_always_fits()
    {
        Assert.True(Budget.Fits([Claim(4096, 4)], new Dictionary<string, int>()));
    }

    [Fact]
    public void A_claim_larger_than_the_whole_budget_is_refused_with_both_numbers()
    {
        var refusal = Budget.Refusal(Claim(6144, 1));

        Assert.NotNull(refusal);
        Assert.Contains("6144", refusal);
        Assert.Contains("4096", refusal);
        Assert.Contains(ResourceNames.Memory, refusal);
        Assert.Null(Budget.Refusal(Claim(4096, 4)));
    }

    [Fact]
    public void A_claim_for_a_resource_the_budget_does_not_hold_is_refused()
    {
        var refusal = Budget.Refusal(new Dictionary<string, int> { ["gpu"] = 1 });

        Assert.Contains("gpu", refusal);
    }

    [Fact]
    public void A_waiter_that_could_never_fit_does_not_hold_the_line()
    {
        var admitted = Budget.Admitted([], [Claim(9999, 1), Claim(100, 1)]);

        Assert.Equal([1], admitted);
    }
}
