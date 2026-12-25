namespace Salon.Engine.Tests;

/// <summary>Time that passes only when a test moves it, so that what was waited does not turn on how busy the machine is.</summary>
internal sealed class HandTime : TimeProvider
{
    private readonly List<Timer> _armed = [];
    private long _ticks;

    /// <summary>Where the date starts, for a test of a date that moves with this time; without one the date is the machine's.</summary>
    public DateTimeOffset? From { get; init; }

    public override DateTimeOffset GetUtcNow() => From is { } from ? from + TimeSpan.FromTicks(GetTimestamp()) : base.GetUtcNow();

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp()
    {
        lock (_armed)
        {
            return _ticks;
        }
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new Timer(this, callback, state);
        timer.Change(dueTime, period);
        return timer;
    }

    /// <summary>Waits until something waits this long on this time, as a call does that has begun to wait in the line.</summary>
    public async Task ArmedAsync(TimeSpan dueTime, Task? orEnded = null)
    {
        using var hung = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        while (orEnded?.IsCompleted != true)
        {
            lock (_armed)
            {
                if (_armed.Any(timer => timer.Wait == dueTime))
                {
                    return;
                }
            }

            await Task.Delay(10, hung.Token);
        }
    }

    public void Advance(TimeSpan by)
    {
        List<Timer> due;
        lock (_armed)
        {
            _ticks += by.Ticks;
            due = _armed.Where(timer => timer.Due <= _ticks).ToList();
            _armed.RemoveAll(due.Contains);
        }

        due.ForEach(timer => timer.Fire());
    }

    private sealed class Timer(HandTime time, TimerCallback callback, object? state) : ITimer
    {
        public TimeSpan Wait { get; private set; }

        public long Due { get; private set; }

        public void Fire() => callback(state);

        // Salon's waits are single ones: no period is served.
        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            lock (time._armed)
            {
                time._armed.Remove(this);
                if (dueTime != Timeout.InfiniteTimeSpan)
                {
                    (Wait, Due) = (dueTime, time._ticks + dueTime.Ticks);
                    time._armed.Add(this);
                }
            }

            return true;
        }

        public void Dispose() => Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
