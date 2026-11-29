namespace Salon.UI;

/// <summary>
/// The time the page reckons elapsed times by, given by the host: the pages read no clock of their own. Without
/// one a page leaves an elapsed time out.
/// </summary>
public interface IPageClock
{
    DateTimeOffset Now { get; }
}
