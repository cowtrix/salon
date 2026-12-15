namespace Salon.Providers;

/// <summary>A step's waits in the machine's queue, which are no part of its time.</summary>
/// <param name="Clock">What the waits are measured on, and so what the step's time is counted on beside them.</param>
/// <param name="Waited">How long the step has waited so far, a wait under way included.</param>
public sealed record StepWaits(TimeProvider Clock, Func<TimeSpan> Waited);

/// <summary>
/// Cancels <see cref="Token"/> when a step has had its time, which the time it waited in the machine's queue is no
/// part of. Also cancelled with the caller's token, and by disposal.
/// </summary>
public sealed class StepDeadline : IAsyncDisposable
{
    // A wait under way moves the time on as fast as it comes, so what is left may stay tiny for as long as it lasts.
    private static readonly TimeSpan Soonest = TimeSpan.FromMilliseconds(100);

    private readonly CancellationTokenSource _source;
    private readonly Task _watch = Task.CompletedTask;

    /// <param name="timeout">The step's time. Nothing is cancelled at a time that is zero or infinite.</param>
    /// <param name="waits">Null for a step that never waits.</param>
    public StepDeadline(TimeSpan timeout, StepWaits? waits, CancellationToken cancellationToken)
    {
        _source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Token = _source.Token;
        if (timeout <= TimeSpan.Zero)
        {
            return;
        }

        if (waits is null)
        {
            _source.CancelAfter(timeout);
        }
        else
        {
            _watch = WatchAsync(timeout, waits);
        }
    }

    public CancellationToken Token { get; }

    public async ValueTask DisposeAsync()
    {
        await _source.CancelAsync();
        await _watch;
        _source.Dispose();
    }

    private async Task WatchAsync(TimeSpan timeout, StepWaits waits)
    {
        var begun = waits.Clock.GetTimestamp();
        try
        {
            while (timeout + waits.Waited() - waits.Clock.GetElapsedTime(begun) is var left && left > TimeSpan.Zero)
            {
                await Task.Delay(left > Soonest ? left : Soonest, waits.Clock, Token);
            }

            await _source.CancelAsync();
        }
        catch (OperationCanceledException)
        {
        }
    }
}
