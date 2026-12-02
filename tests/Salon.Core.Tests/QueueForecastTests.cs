using Salon.Core;

namespace Salon.Core.Tests;

public class QueueForecastTests
{
    private static readonly ResourceBudget Budget = ResourceBudget.Of(1000, 4);

    private static IReadOnlyDictionary<string, int> Mb(int memoryMb) =>
        new Dictionary<string, int> { [ResourceNames.Memory] = memoryMb, [ResourceNames.Processors] = 1 };

    private static RunningClaim Held(int memoryMb, int? minutesLeft) => new(Mb(memoryMb), minutesLeft is { } m ? TimeSpan.FromMinutes(m) : null);

    private static WaitingClaim Waiting(int memoryMb, int? minutes) => new(Mb(memoryMb), minutes is { } m ? TimeSpan.FromMinutes(m) : null);

    [Fact]
    public void A_waiter_that_fits_now_is_granted_now()
    {
        Assert.Equal(TimeSpan.Zero, QueueForecast.Until(Budget, [], [Waiting(600, null)], 0));
    }

    [Fact]
    public void A_waiter_behind_a_claim_held_is_granted_when_that_command_is_expected_to_end()
    {
        Assert.Equal(TimeSpan.FromMinutes(3), QueueForecast.Until(Budget, [Held(600, 3)], [Waiting(600, null)], 0));
    }

    [Fact]
    public void A_waiter_waits_for_the_waiters_ahead_of_it_to_be_granted_and_to_end()
    {
        Assert.Equal(TimeSpan.FromMinutes(6), QueueForecast.Until(Budget, [Held(600, 2)], [Waiting(600, 4), Waiting(600, null)], 1));
    }

    [Fact]
    public void A_waiter_is_granted_as_soon_as_what_runs_leaves_it_room_beside_what_was_granted_before_it()
    {
        Assert.Equal(TimeSpan.FromMinutes(2), QueueForecast.Until(Budget, [Held(400, 2)], [Waiting(400, 10), Waiting(400, null)], 1));
    }

    [Fact]
    public void There_is_no_forecast_where_a_claim_held_or_a_waiter_ahead_has_no_expected_time()
    {
        Assert.Null(QueueForecast.Until(Budget, [Held(600, null)], [Waiting(600, 1)], 0));
        Assert.Null(QueueForecast.Until(Budget, [Held(600, 2)], [Waiting(600, null), Waiting(600, 1)], 1));
    }

    [Fact]
    public void A_waiter_behind_one_that_could_never_fit_is_not_held_by_it()
    {
        Assert.Equal(TimeSpan.Zero, QueueForecast.Until(Budget, [], [Waiting(2000, 5), Waiting(600, null)], 1));
    }

    [Fact]
    public void A_command_is_expected_to_take_the_longest_of_its_last_five_runs()
    {
        MeasuredRun Run(long ms) => new(100, 0, ms);

        Assert.Null(QueueForecast.Takes([]));
        Assert.Equal(TimeSpan.FromSeconds(50), QueueForecast.Takes([Run(90_000), Run(10_000), Run(50_000), Run(20_000), Run(30_000), Run(40_000)]));
    }
}
