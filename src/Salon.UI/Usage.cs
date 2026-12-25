using Salon.Core;

namespace Salon.UI;

/// <summary>What the page of spending needs that the tasks do not hold. It reaches no file itself.</summary>
public interface IUsageFeed
{
    /// <summary>The time now, and the zone whose midnight the periods are counted from.</summary>
    DateTimeOffset Now { get; }

    TimeZoneInfo Zone { get; }

    /// <summary>What the repository's Desk has spent, oldest first.</summary>
    IReadOnlyList<Spent> Desk(string repository);

    /// <summary>The repository's configuration, for its weights and its limit. Null when it cannot be read.</summary>
    SalonConfig? Config(string repository);

    /// <summary>What the user has allowed the repository beyond its limit, for the period now.</summary>
    long Allowed(string repository) => 0;

    /// <summary>False while the repository has not been read yet, and nothing is to be said of its configuration.</summary>
    bool Knows(string repository) => true;

    /// <summary>Raised on any thread once a configuration or an allowance differs.</summary>
    event Action? Changed
    {
        add { }
        remove { }
    }
}

/// <summary>The tests that failed a check and passed unchanged, as the page of spending lists them.</summary>
public interface IUnchangedPassFeed
{
    /// <summary>Those of the listed repositories, each named by its key; null where they cannot be read.</summary>
    IReadOnlyList<UnchangedPass>? Passes();

    /// <summary>Raised on any thread once <see cref="Passes"/> gives something else.</summary>
    event Action? Changed
    {
        add { }
        remove { }
    }
}

/// <summary>The credits Tavily reports as used, and their limits, for the server's key and its account.</summary>
public interface ISearchFiguresFeed
{
    /// <summary>What is held now. Reading it asks Tavily nothing.</summary>
    SearchFigures Figures { get; }

    /// <summary>Says that the page of spending was opened, so that Tavily may be asked. Returns at once.</summary>
    void Opened();

    /// <summary>Raised on any thread once an ask has ended, with figures or without.</summary>
    event Action? Changed;
}

/// <summary>
/// <see cref="Credits"/> is of the last answer that held figures, null before there was one. <see cref="Failed"/>
/// says that the last ask to end held none.
/// </summary>
public sealed record SearchFigures(SearchCredits? Credits, bool Failed);

/// <summary>
/// Tavily's figures as answered <paramref name="At"/> that time. A figure that is null was not reported, except that
/// <paramref name="KeyUnlimited"/> says that the key has no limit.
/// </summary>
public sealed record SearchCredits(
    DateTimeOffset At,
    decimal? KeyUsage,
    decimal? KeyLimit,
    bool KeyUnlimited,
    decimal? PlanUsage,
    decimal? PlanLimit,
    decimal? PaygoUsage,
    decimal? PaygoLimit);

public interface ISpendingCommands
{
    /// <summary>Allows a repository more than its limit for the period now. Null when done, else why not.</summary>
    Task<string?> AllowAsync(string repository, long tokens);
}

/// <summary>One report of tokens, with where it was spent. <see cref="TaskId"/> is null for a Desk's.</summary>
public sealed record UsageEntry(string Repository, string? TaskId, Spent Spent, double Weight)
{
    public double Weighted => Spent.Tokens * Weight;
}

/// <summary>One web search a task sent.</summary>
public sealed record UsageSearch(string Repository, DateTimeOffset At);

/// <summary><see cref="Input"/> leaves out tokens read from the cache.</summary>
public sealed record UsageTotal(long Input, long Output, double Weighted)
{
    public long Tokens => Input + Output;
}

public static class Usage
{
    public const string Address = "usage";

    /// <summary>Everything spent that this machine's logs hold: every task, archived or not, and every Desk.</summary>
    public static IReadOnlyList<UsageEntry> Entries(ITaskFeed feed, IUsageFeed? more)
    {
        var entries = new List<UsageEntry>();
        foreach (var repository in feed.Repositories)
        {
            var config = more?.Config(repository.Key);
            double Weight(Spent spent) => config?.WeightOf(spent.Model) ?? 1;

            entries.AddRange(feed.Tasks.Concat(feed.Archived)
                .Where(t => t.Repository == repository.Key)
                .SelectMany(t => t.Spending.Select(s => new UsageEntry(repository.Key, t.TaskId, s, Weight(s)))));
            entries.AddRange((more?.Desk(repository.Key) ?? []).Select(s => new UsageEntry(repository.Key, null, s, Weight(s))));
        }

        return entries;
    }

    /// <summary>Every search that this machine's logs hold: every task, archived or not. A Desk sends none.</summary>
    public static IReadOnlyList<UsageSearch> Searches(ITaskFeed feed) =>
    [
        .. feed.Repositories.SelectMany(repository => feed.Tasks.Concat(feed.Archived)
            .Where(t => t.Repository == repository.Key)
            .SelectMany(t => t.Searches.Select(at => new UsageSearch(repository.Key, at)))),
    ];

    public static UsageTotal Total(IEnumerable<UsageEntry> entries) =>
        entries.Aggregate(new UsageTotal(0, 0, 0), (sum, e) =>
            new UsageTotal(sum.Input + e.Spent.Uncached, sum.Output + e.Spent.Output, sum.Weighted + e.Weighted));
}
