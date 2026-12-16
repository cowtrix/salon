namespace Salon.Core;

/// <summary>
/// Tokens a provider reported at one moment. <see cref="Input"/> includes <see cref="Cached"/>. The provider
/// and the model are empty where the log does not name them.
/// </summary>
public sealed record Spent(DateTimeOffset At, string Provider, string Model, long Input, long Output, long Cached)
{
    /// <summary>Tokens in that were not read from the cache.</summary>
    public long Uncached => Spending.Uncached(Input, Cached);

    /// <summary>What a budget counts: tokens in, less those read from the cache, and out.</summary>
    public long Tokens => Uncached + Output;
}

/// <summary>How a repository stands against its limit in one period: what it spent, weighted, and what it may.</summary>
public sealed record LimitState(Period Period, double Spent, long Limit, long Allowed)
{
    public bool Reached => Spent >= Limit + Allowed;
}

/// <summary>How a Specialist stands against its cap in one period: what it and its tasks spent, weighted, and what they may.</summary>
public sealed record CapState(string Specialist, Period Period, double Spent, long Cap)
{
    public bool Reached => Spent >= Cap;
}

/// <summary>What holds work from spending now: the repository's limit, or a Specialist's cap.</summary>
/// <param name="Specialist">The Specialist whose cap holds it; null where it is the repository's limit.</param>
/// <param name="Why">What to tell whoever asked.</param>
public sealed record SpendingHold(long Spent, long May, DateTimeOffset Until, string? Specialist, string Why);

/// <summary>How a plan stands against its budget: what its tasks and its owner's turns have used, in weighted tokens, and what it may.</summary>
public sealed record PlanSpent(long Tasks, long Owner, long Budget)
{
    public long Used => Tasks + Owner;

    public long Left => Math.Max(0, Budget - Used);

    public bool Out => Budget > 0 && Used >= Budget;
}

public static class Spending
{
    /// <summary>Tokens in less those read from the cache, which are not counted against any budget or limit.</summary>
    public static long Uncached(long input, long cached) => Math.Max(0, input - cached);

    /// <summary>
    /// What reports of tokens count against a budget in weighted tokens: each one's tokens times the weight the
    /// configuration gives its model, summed, and rounded up once to a whole token.
    /// </summary>
    public static long Weighted(IEnumerable<Spent> spent, SalonConfig config) =>
        Weighted(spent.Select(s => KeyValuePair.Create(s.Model, s.Tokens)), config);

    /// <summary>As the other, from tokens already summed by the model that used them.</summary>
    public static long Weighted(IEnumerable<KeyValuePair<string, long>> byModel, SalonConfig config) =>
        // In decimal, so that a weight such as 0.05 does not push a whole sum just past itself and round it up.
        (long)Math.Clamp(decimal.Ceiling(byModel.Sum(model => model.Value * (decimal)config.WeightOf(model.Key))), long.MinValue, long.MaxValue);

    /// <summary>Unweighted tokens by the model that used them. Reports that name none are under the empty name.</summary>
    public static IReadOnlyDictionary<string, long> ByModel(IEnumerable<Spent> spent) =>
        spent.GroupBy(s => s.Model).ToDictionary(model => model.Key, model => model.Sum(s => s.Tokens));

    /// <summary>Every report of tokens in the log of a task or of a conversation, in its order.</summary>
    public static IReadOnlyList<Spent> Of(IEnumerable<TaskEvent> log)
    {
        var spent = new List<Spent>();
        var provider = "";
        var models = new Dictionary<(string Step, int Attempt), (string Provider, string Model)>();
        (int Turn, string Provider, string Model) began = (0, "", "");
        foreach (var e in log)
        {
            switch (e)
            {
                case TaskStarted x:
                    provider = x.Provider;
                    break;
                case StepStarted x:
                    models[(x.StepId, x.Attempt)] = (x.Provider ?? provider, x.Model ?? "");
                    break;
                case UsageReported x:
                    var (source, model) = models.GetValueOrDefault((x.StepId, x.Attempt), (provider, ""));
                    spent.Add(new Spent(x.At, source, model, x.InputTokens, x.OutputTokens, x.CachedInputTokens));
                    break;
                case TurnStarted x:
                    began = (x.Turn, x.Provider, x.Model);
                    break;
                case TurnUsage x:
                    var known = x.Turn == began.Turn;
                    spent.Add(new Spent(x.At, known ? began.Provider : "", known ? began.Model : "", x.InputTokens, x.OutputTokens, x.CachedInputTokens));
                    break;
            }
        }

        return spent;
    }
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
