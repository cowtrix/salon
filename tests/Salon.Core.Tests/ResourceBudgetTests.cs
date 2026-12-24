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

    private static readonly MemoryReading Machine = new(FreeMb: 2600, TotalMb: 10_000);

    private static HeldClaim Held(int memoryMb, long? holds, int cpus = 1) => new(Claim(memoryMb, cpus), holds);

    [Fact]
    public void Memory_is_admitted_against_what_is_free_less_the_reserve_less_what_held_claims_have_yet_to_take()
    {
        // 2600 free, less a tenth of 10000, less 1000 claimed and 400 of it held: 1000 left.
        Assert.Equal([0], Budget.Admitted([Held(1000, 400)], [Claim(1000, 1)], Machine));
        Assert.Empty(Budget.Admitted([Held(1000, 400)], [Claim(1001, 1)], Machine));
    }

    [Fact]
    public void The_first_waiter_that_does_not_fit_is_said_to_lack_the_resource_that_keeps_it()
    {
        Assert.Equal(Lack.BudgetMemory, Budget.Admit([Held(3000, 3000)], [Claim(2000, 1)], Machine).Lacks);
        Assert.Equal(Lack.Processors, Budget.Admit([Held(100, 100, cpus: 3)], [Claim(100, 2)], Machine).Lacks);
        Assert.Equal(Lack.MachineMemory, Budget.Admit([Held(1000, 400)], [Claim(1001, 1)], Machine).Lacks);
    }

    [Fact]
    public void A_waiter_lacking_the_budgets_memory_and_processors_is_said_to_lack_memory_and_one_behind_it_changes_nothing()
    {
        var admission = Budget.Admit([Held(3000, 3000, cpus: 3)], [Claim(2000, 2), Claim(10, 1)], Machine);

        Assert.Equal(Lack.BudgetMemory, admission.Lacks);
        Assert.Empty(admission.Admitted);
    }

    [Fact]
    public void Where_every_waiter_fits_nothing_is_lacked()
    {
        var admission = Budget.Admit([Held(1000, 400)], [Claim(500, 1)], Machine);

        Assert.Null(admission.Lacks);
        Assert.Equal([0], admission.Admitted);
    }

    [Fact]
    public void A_held_claim_whose_command_could_not_be_read_counts_its_whole_claim()
    {
        Assert.Equal([0], Budget.Admitted([Held(1000, null)], [Claim(600, 1)], Machine));
        Assert.Empty(Budget.Admitted([Held(1000, null)], [Claim(601, 1)], Machine));
    }

    [Fact]
    public void A_command_holding_more_than_it_claimed_has_nothing_yet_to_take()
    {
        Assert.Equal([0], Budget.Admitted([Held(1000, 1500)], [Claim(1600, 1)], Machine));
    }

    [Fact]
    public void The_budget_still_caps_memory_however_much_is_free()
    {
        var plenty = new MemoryReading(FreeMb: 100_000, TotalMb: 100_000);

        Assert.Empty(Budget.Admitted([Held(3000, 3000)], [Claim(2000, 1)], plenty));
    }

    [Fact]
    public void Processors_are_admitted_against_the_budget_less_the_claims_held_whatever_is_free()
    {
        var plenty = new MemoryReading(FreeMb: 100_000, TotalMb: 100_000);

        Assert.Empty(Budget.Admitted([Held(100, 100, cpus: 3)], [Claim(100, 2)], plenty));
        Assert.Equal([0], Budget.Admitted([Held(100, 100, cpus: 3)], [Claim(100, 1)], plenty));
    }

    [Fact]
    public void With_nothing_held_the_first_waiter_starts_though_too_little_is_free_and_the_next_waits()
    {
        var tight = new MemoryReading(FreeMb: 1500, TotalMb: 10_000);

        Assert.Equal([0], Budget.Admitted([], [Claim(2000, 1), Claim(1, 1)], tight));
    }

    [Fact]
    public void A_claim_of_no_memory_is_not_held_back_by_a_machine_with_none_free()
    {
        var full = new MemoryReading(FreeMb: 0, TotalMb: 10_000);

        Assert.Equal([0], Budget.Admitted([Held(1000, null)], [Claim(0, 1)], full));
    }

    [Fact]
    public void Waiters_admitted_together_each_take_from_what_is_free()
    {
        // 1600 left once the reserve is kept back.
        Assert.Equal([0, 1], Budget.Admitted([Held(0, 0)], [Claim(800, 1), Claim(800, 1), Claim(1, 1)], Machine));
    }

    [Fact]
    public void With_no_reading_of_the_machine_only_the_budget_decides()
    {
        Assert.Equal(
            Budget.Admitted([Claim(1000, 1)], [Claim(3000, 1), Claim(100, 2)]),
            Budget.Admitted([Held(1000, null)], [Claim(3000, 1), Claim(100, 2)], memory: null));
    }
}
