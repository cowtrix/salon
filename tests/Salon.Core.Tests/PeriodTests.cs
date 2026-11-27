using Salon.Core;

namespace Salon.Core.Tests;

public class PeriodTests
{
    private static readonly TimeZoneInfo Plus11 = TimeZoneInfo.CreateCustomTimeZone("test+11", TimeSpan.FromHours(11), "test+11", "test+11");

    private static DateTimeOffset Local(int day, int hour, int minute = 0) => new(2026, 11, day, hour, minute, 0, TimeSpan.FromHours(11));

    [Theory]
    [InlineData(0, 0, 0, 8)]
    [InlineData(7, 59, 0, 8)]
    [InlineData(8, 0, 8, 16)]
    [InlineData(15, 59, 8, 16)]
    [InlineData(16, 0, 16, 24)]
    [InlineData(23, 59, 16, 24)]
    public void Eight_hour_periods_are_counted_from_local_midnight(int hour, int minute, int fromHour, int toHour)
    {
        var period = Period.Of(Local(10, hour, minute), 8, Plus11);

        Assert.Equal(Local(10, 0).AddHours(fromHour), period.From);
        Assert.Equal(Local(10, 0).AddHours(toHour), period.To);
    }

    [Fact]
    public void A_moment_given_in_another_offset_is_placed_by_the_zone()
    {
        var utc = Local(10, 8).ToUniversalTime();

        var period = Period.Of(utc, 8, Plus11);

        Assert.Equal(Local(10, 8), period.From);
        Assert.Equal(Local(10, 16), period.To);
    }

    [Fact]
    public void A_moment_after_local_midnight_belongs_to_the_new_local_day_though_utc_is_still_the_day_before()
    {
        var period = Period.Of(Local(10, 0, 30), 8, Plus11);

        Assert.Equal(Local(10, 0), period.From);
        Assert.Equal(Local(10, 8), period.To);
    }

    [Fact]
    public void Hours_that_do_not_divide_the_day_leave_a_shorter_last_period_ending_at_the_next_midnight()
    {
        var last = Period.Of(Local(10, 22), 5, Plus11);
        var fourth = Period.Of(Local(10, 15), 5, Plus11);
        var boundary = Period.Of(Local(10, 20), 5, Plus11);

        Assert.Equal((Local(10, 20), Local(11, 0)), (last.From, last.To));
        Assert.Equal((Local(10, 15), Local(10, 20)), (fourth.From, fourth.To));
        Assert.Equal(last, boundary);
    }

    [Fact]
    public void A_period_of_the_whole_day_runs_midnight_to_midnight()
    {
        var period = Period.Of(Local(10, 13), 24, Plus11);

        Assert.Equal((Local(10, 0), Local(11, 0)), (period.From, period.To));
    }

    [Fact]
    public void A_period_holds_its_start_and_not_its_end()
    {
        var period = Period.Of(Local(10, 9), 8, Plus11);

        Assert.True(period.Holds(period.From));
        Assert.True(period.Holds(period.To.AddTicks(-1)));
        Assert.False(period.Holds(period.To));
        Assert.False(period.Holds(period.From.AddTicks(-1)));
    }

    [Fact]
    public void Consecutive_periods_meet_with_no_gap_across_a_day()
    {
        var at = Local(10, 0);
        var seen = new List<Period>();
        while (at < Local(11, 0))
        {
            var period = Period.Of(at, 5, Plus11);
            seen.Add(period);
            at = period.To;
        }

        Assert.Equal(5, seen.Count);
        Assert.Equal(Local(10, 0), seen[0].From);
        Assert.Equal(Local(11, 0), seen[^1].To);
    }

    private static TimeZoneInfo? Find(params string[] ids)
    {
        foreach (var id in ids)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
            }
        }

        return null;
    }

    [Fact]
    public void On_the_day_clocks_go_forward_the_last_period_ends_at_the_next_local_midnight_an_hour_short()
    {
        if (Find("America/New_York", "Eastern Standard Time") is not { } zone)
        {
            return;
        }

        var at = new DateTimeOffset(2026, 3, 8, 22, 0, 0, TimeSpan.Zero);

        var period = Period.Of(at, 8, zone);

        Assert.Equal(new DateTimeOffset(2026, 3, 8, 21, 0, 0, TimeSpan.Zero), period.From);
        Assert.Equal(new DateTimeOffset(2026, 3, 9, 4, 0, 0, TimeSpan.Zero), period.To);
        Assert.Equal(TimeSpan.FromHours(7), period.To - period.From);
        Assert.Equal(TimeSpan.Zero, TimeZoneInfo.ConvertTime(period.To, zone).TimeOfDay);
    }

    [Fact]
    public void On_the_day_clocks_go_back_the_day_still_ends_at_its_local_midnight()
    {
        if (Find("America/New_York", "Eastern Standard Time") is not { } zone)
        {
            return;
        }

        var late = new DateTimeOffset(2026, 11, 2, 4, 30, 0, TimeSpan.Zero);

        var period = Period.Of(late, 8, zone);

        Assert.True(period.Holds(late));
        Assert.Equal(new DateTimeOffset(2026, 11, 2, 5, 0, 0, TimeSpan.Zero), period.To);
        Assert.Equal(TimeSpan.Zero, TimeZoneInfo.ConvertTime(period.To, zone).TimeOfDay);
    }
}
