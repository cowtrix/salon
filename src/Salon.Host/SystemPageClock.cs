using Salon.UI;

namespace Salon.Host;

/// <summary>The server's clock, for the page's elapsed times.</summary>
internal sealed class SystemPageClock(TimeProvider time) : IPageClock
{
    public DateTimeOffset Now => time.GetUtcNow();

    public IDisposable Every(TimeSpan period, Action tick) => time.CreateTimer(_ => tick(), null, period, period);
}
