using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;
using Salon.UI;

namespace Salon.Host;

/// <summary>
/// Gives the page of spending each Desk's spending and each repository's configuration and allowance, as last read.
/// It writes nothing.
/// </summary>
internal sealed class UsageFeed(ITaskFeed tasks, DeskFeed? desks, TimeProvider time, string? dataFolder = null, ILogger<UsageFeed>? logger = null, ISourceControl? sourceControl = null)
    : HeldFeed(tasks, logger), IUsageFeed
{
    private volatile IReadOnlyDictionary<string, Held> _held = new Dictionary<string, Held>();

    public DateTimeOffset Now => time.GetUtcNow();

    public TimeZoneInfo Zone => time.LocalTimeZone;

    public IReadOnlyList<Spent> Desk(string repository) => desks?.State(repository)?.Spending ?? [];

    // What was allowed for a period that has since ended counts for nothing, whether or not it has been read again.
    public long Allowed(string repository) => Of(repository) is { } held && held.Period.Holds(time.GetUtcNow()) ? held.Allowed : 0;

    public SalonConfig? Config(string repository) => Of(repository)?.Config;

    public bool Knows(string repository) =>
        Tasks.Repositories.FirstOrDefault(r => r.Key == repository) is not { Missing: false } found || _held.ContainsKey(found.Path);

    protected override bool Read(IReadOnlyList<RepositoryView> listed)
    {
        var before = _held;
        var next = new Dictionary<string, Held>();
        var changed = false;
        foreach (var repository in listed.Where(r => !r.Missing))
        {
            var held = ReadOne(repository.Path);
            next[repository.Path] = held;
            changed |= !before.TryGetValue(repository.Path, out var last) || last.Text != held.Text || last.Allowed != held.Allowed;
        }

        changed |= before.Keys.Any(path => !next.ContainsKey(path));
        _held = next;
        return changed;
    }

    private Held? Of(string repository) =>
        Tasks.Repositories.FirstOrDefault(r => r.Key == repository) is { Missing: false } found ? _held.GetValueOrDefault(found.Path) : null;

    private Held ReadOne(string path)
    {
        SalonConfig config;
        try
        {
            config = ConfigLoader.Load(path);
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException)
        {
            return new Held(null, "", default, 0);
        }

        var period = default(Period);
        long allowed = 0;
        if (dataFolder is not null && config.Limit is { } limit)
        {
            // Taken before the record is read: a period that ends meanwhile then counts for nothing until read again.
            period = Period.Of(time.GetUtcNow(), limit.Hours, time.LocalTimeZone);
            allowed = new SpendingLimit(path, time, allowedFile: Path.Combine(dataFolder, SpendingLimit.AllowedFileName), sourceControl: sourceControl).Allowed(config);
        }

        return new Held(config, SalonJson.Serialize(config), period, allowed);
    }

    /// <summary>One repository as last read. <paramref name="Text"/> is what two readings of a configuration are compared by.</summary>
    private sealed record Held(SalonConfig? Config, string Text, Period Period, long Allowed);
}
