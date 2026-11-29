using Salon.UI;

namespace Salon.Host;

/// <summary>The machine's own clock, for the page's elapsed times.</summary>
internal sealed class SystemPageClock : IPageClock
{
    public DateTimeOffset Now => TimeProvider.System.GetUtcNow();
}
