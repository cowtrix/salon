using Salon.Core;
using Salon.Engine;
using Salon.UI;

namespace Salon.Host;

/// <summary>Gives the page of spending each Desk's spending and each repository's configuration. It writes nothing.</summary>
internal sealed class UsageFeed(ITaskFeed tasks, DeskFeed? desks, TimeProvider time, string? dataFolder = null) : IUsageFeed
{
    /// <summary>How long a configuration read is taken to stand, so that a page drawn often reads it seldom.</summary>
    public static readonly TimeSpan Kept = TimeSpan.FromSeconds(5);

    private readonly Lock _gate = new();
    private readonly Dictionary<string, (DateTimeOffset At, SalonConfig? Config)> _read = [];

    public DateTimeOffset Now => time.GetUtcNow();

    public TimeZoneInfo Zone => time.LocalTimeZone;

    public IReadOnlyList<Spent> Desk(string repository) => desks?.State(repository)?.Spending ?? [];

    public long Allowed(string repository) =>
        dataFolder is not null && Config(repository) is { Limit: not null } config && tasks.Repositories.FirstOrDefault(r => r.Key == repository) is { } found
            ? new SpendingLimit(found.Path, time, allowedFile: Path.Combine(dataFolder, SpendingLimit.AllowedFileName)).Allowed(config)
            : 0;

    public SalonConfig? Config(string repository)
    {
        if (tasks.Repositories.FirstOrDefault(r => r.Key == repository) is not { Missing: false } found)
        {
            return null;
        }

        lock (_gate)
        {
            var now = time.GetUtcNow();
            if (_read.TryGetValue(found.Path, out var kept) && now - kept.At < Kept)
            {
                return kept.Config;
            }

            SalonConfig? config;
            try
            {
                config = ConfigLoader.Load(found.Path);
            }
            catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException)
            {
                config = null;
            }

            _read[found.Path] = (now, config);
            return config;
        }
    }
}
