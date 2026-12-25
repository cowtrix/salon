using Salon.Engine;
using Salon.UI;

namespace Salon.Host;

/// <summary>
/// The key of the search service as the program hands it to the server. It is no record, so that no printing of it
/// shows the key.
/// </summary>
public sealed class SearchKey(string value)
{
    internal string Value => value;
}

/// <summary>
/// Tavily's figures of the server's key and its account. Tavily is asked only when the page says it was opened, at
/// most once in <see cref="Rest"/> however the ask ended, and the figures of the last answer that held any are kept.
/// </summary>
internal sealed class SearchUsageFeed(SearchUsageReader reader, SearchKey key, TimeProvider time, ILogger<SearchUsageFeed>? logger = null)
    : ISearchFiguresFeed
{
    // Tavily allows 10 asks of its usage address in 10 minutes.
    public static readonly TimeSpan Rest = TimeSpan.FromMinutes(5);

    private readonly Lock _gate = new();
    private long? _asked;
    private volatile SearchFigures _figures = new(null, Failed: false);

    public SearchFigures Figures => _figures;

    /// <summary>The last ask begun, for a test to wait on.</summary>
    internal Task LastAsk { get; private set; } = Task.CompletedTask;

    public event Action? Changed;

    public void Opened()
    {
        lock (_gate)
        {
            if (!LastAsk.IsCompleted || _asked is { } asked && time.GetElapsedTime(asked) < Rest)
            {
                return;
            }

            _asked = time.GetTimestamp();
            LastAsk = Task.Run(AskAsync);
        }
    }

    // Nobody awaits it, so nothing is let out of it.
    private async Task AskAsync()
    {
        SearchUsageResult result;
        try
        {
            result = await reader.ReadAsync(key.Value);
        }
        catch (Exception e)
        {
            // Only the type is told: the message of an error the reader did not expect could quote the key.
            result = SearchUsageResult.Refused($"Asking for the search usage failed with {e.GetType().Name}.");
        }

        if (result.Refusal is { } reason)
        {
            logger?.LogWarning("Tavily's figures could not be had. {Reason}", reason);
        }

        _figures = result.Usage is { } usage
            ? new SearchFigures(
                new SearchCredits(
                    time.GetUtcNow(), usage.KeyUsage, usage.KeyLimit, usage.KeyUnlimited,
                    usage.PlanUsage, usage.PlanLimit, usage.PaygoUsage, usage.PaygoLimit),
                Failed: false)
            : _figures with { Failed = true };

        foreach (var listener in Changed?.GetInvocationList() ?? [])
        {
            try
            {
                ((Action)listener)();
            }
            catch (Exception e)
            {
                logger?.LogWarning(e, "A listener to {Feed} failed.", nameof(SearchUsageFeed));
            }
        }
    }
}
