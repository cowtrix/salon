namespace Salon.UI;

/// <summary>
/// The time the page reckons elapsed times by, given by the host: the pages read no clock of their own. Without
/// one a page leaves an elapsed time out.
/// </summary>
public interface IPageClock
{
    DateTimeOffset Now { get; }

    /// <summary>
    /// Calls <paramref name="tick"/>, on any thread, once each <paramref name="period"/> until what is returned is
    /// disposed of, so that an elapsed time on the page moves while nothing else changes.
    /// </summary>
    IDisposable Every(TimeSpan period, Action tick);
}
