namespace Salon.Core;

/// <summary>
/// Tokens a provider reported at one moment. <see cref="Input"/> includes <see cref="Cached"/>. The provider
/// and the model are empty where the log does not name them.
/// </summary>
public sealed record Spent(DateTimeOffset At, string Provider, string Model, long Input, long Output, long Cached)
{
    /// <summary>What a budget counts: tokens in and out.</summary>
    public long Tokens => Input + Output;
}

/// <summary>A limit on what a repository spends in each <see cref="Period"/>, in weighted tokens.</summary>
public sealed record LimitConfig
{
    public const int DefaultHours = 8;

    public long Tokens { get; init; }

    /// <summary>The length of a period. Periods are counted from local midnight, and the last of a day ends with it.</summary>
    public int Hours { get; init; } = DefaultHours;
}

/// <summary>One of the stretches a day is cut into, over which a limit is counted.</summary>
public readonly record struct Period(DateTimeOffset From, DateTimeOffset To)
{
    public bool Holds(DateTimeOffset at) => at >= From && at < To;

    /// <summary>The period of <paramref name="hours"/> hours that holds a moment, counted from midnight in the zone.</summary>
    public static Period Of(DateTimeOffset at, int hours, TimeZoneInfo zone)
    {
        var day = TimeZoneInfo.ConvertTime(at, zone).Date;
        var midnight = Midnight(day, zone);
        var next = Midnight(day.AddDays(1), zone);
        var passed = Math.Max(0, (int)((at - midnight).TotalHours / hours));
        var from = midnight + TimeSpan.FromHours((double)hours * passed);
        var to = from + TimeSpan.FromHours(hours);
        return new Period(from, to < next ? to : next);
    }

    private static DateTimeOffset Midnight(DateTime day, TimeZoneInfo zone) => new(day, zone.GetUtcOffset(day));
}
