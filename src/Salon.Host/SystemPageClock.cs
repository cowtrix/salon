using Salon.UI;

namespace Salon.Host;

/// <summary>The machine's own clock, for the page's elapsed times.</summary>
internal sealed class SystemPageClock : IPageClock
{
    public DateTimeOffset Now => TimeProvider.System.GetUtcNow();

    public IDisposable Every(TimeSpan period, Action tick) => TimeProvider.System.CreateTimer(_ => tick(), null, period, period);
}
