namespace Salon.UI.World;

/// <summary>
/// The page's clock as the message times of one conversation read it. One timer serves them all, however many there
/// are, and none runs while no time is drawn.
/// </summary>
/// <param name="dispatch">Runs a tick where the conversation is rendered.</param>
internal sealed class MessageClock(IPageClock clock, Action<Action> dispatch)
{
    private static readonly TimeSpan Period = TimeSpan.FromSeconds(10);

    private readonly HashSet<Action> _times = [];
    private IDisposable? _ticking;

    public DateTimeOffset Now => clock.Now;

    public void Add(Action time)
    {
        _times.Add(time);
        _ticking ??= clock.Every(Period, () => dispatch(Tick));
    }

    public void Remove(Action time)
    {
        if (_times.Remove(time) && _times.Count == 0)
        {
            _ticking?.Dispose();
            _ticking = null;
        }
    }

    private void Tick()
    {
        foreach (var time in _times.ToList())
        {
            time();
        }
    }
}
