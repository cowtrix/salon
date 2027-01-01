using Salon.Core;

namespace Salon.Core.Tests;

public class QueueOrderTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);

    private static (string Name, DateTimeOffset At, TimeSpan? Takes) Waiter(string name, int askedMinutes, double? takesMinutes) =>
        (name, Start.AddMinutes(askedMinutes), takesMinutes is { } m ? TimeSpan.FromMinutes(m) : null);

    private static string[] Order(params (string Name, DateTimeOffset At, TimeSpan? Takes)[] waiters) => Order([], waiters);

    private static string[] Order(string[] heads, params (string Name, DateTimeOffset At, TimeSpan? Takes)[] waiters) =>
        [.. QueueOrder.Sort(waiters, w => heads.Contains(w.Name), w => w.At, w => w.Takes).Select(w => w.Name)];

    [Fact]
    public void A_head_goes_before_a_waiter_that_asked_long_before_it_and_would_take_less()
    {
        Assert.Equal(["head", "early"], Order(["head"], Waiter("early", 0, 0.1), Waiter("head", 60, null)));
    }

    [Fact]
    public void Heads_go_among_themselves_as_others_do_and_so_do_the_others()
    {
        Assert.Equal(["short head", "long head", "short", "long"],
            Order(["long head", "short head"], Waiter("long", 0, 5), Waiter("short", 1, 0.5), Waiter("long head", 2, 5), Waiter("short head", 3, 0.5)));
    }

    [Fact]
    public void A_short_command_starts_before_a_long_one_that_asked_a_minute_earlier()
    {
        Assert.Equal(["short", "long"], Order(Waiter("long", 0, 5), Waiter("short", 1, 0.5)));
    }

    [Fact]
    public void A_short_command_that_asked_ten_minutes_after_a_long_one_starts_after_it()
    {
        Assert.Equal(["long", "short"], Order(Waiter("long", 0, 5), Waiter("short", 10, 0.5)));
    }

    [Fact]
    public void A_command_never_measured_is_passed_for_no_longer_than_ten_minutes()
    {
        Assert.Equal(["short", "unknown"], Order(Waiter("unknown", 0, null), Waiter("short", 9, 0.1)));
        Assert.Equal(["unknown", "late"], Order(Waiter("unknown", 0, null), Waiter("late", 11, 0.1)));
    }

    [Fact]
    public void A_command_expected_to_take_very_long_is_put_back_no_further_than_one_never_measured()
    {
        Assert.Equal(["huge", "late"], Order(Waiter("huge", 0, 600), Waiter("late", 11, 0)));
    }

    [Fact]
    public void Waiters_with_the_same_turn_go_in_the_order_asked_and_then_the_order_of_the_file()
    {
        Assert.Equal(["a", "b", "c"], Order(Waiter("a", 0, 1), Waiter("b", 0, 1), Waiter("c", 0, 1)));
        Assert.Equal(["x", "y"], Order(Waiter("x", 0, 2), Waiter("y", 1, 1.75)));
    }

    [Fact]
    public void The_first_in_the_order_that_does_not_fit_holds_the_rest()
    {
        var budget = ResourceBudget.Of(1000, 4);
        IReadOnlyDictionary<string, int> Mb(int mb) => new Dictionary<string, int> { [ResourceNames.Memory] = mb, [ResourceNames.Processors] = 1 };
        var held = new[] { Mb(600) };
        var waiters = QueueOrder.Sort(
            [(Claim: Mb(300), At: Start, Takes: (TimeSpan?)TimeSpan.FromMinutes(4)), (Claim: Mb(600), At: Start, Takes: TimeSpan.FromMinutes(1))],
            _ => false, w => w.At, w => w.Takes);

        Assert.Equal(600, waiters[0].Claim[ResourceNames.Memory]);
        Assert.Empty(budget.Admitted(held, waiters.Select(w => w.Claim).ToList()));
    }
}
