using System.Diagnostics;

namespace Salon.Providers;

/// <summary>
/// Cancels <see cref="Token"/> when a step has had its time, which the time it waited in the machine's queue is no
/// part of. Also cancelled with the caller's token, and by disposal.
/// </summary>
public sealed class StepDeadline : IAsyncDisposable
{
    // A wait under way moves the time on as fast as it comes, so what is left may stay tiny for as long as it lasts.
    private static readonly TimeSpan Soonest = TimeSpan.FromMilliseconds(100);

    private readonly CancellationTokenSource _source;
    private readonly Task _watch;

    /// <param name="timeout">The step's time. Nothing is cancelled at a time that is zero or infinite.</param>
    /// <param name="waited">How long the step has waited so far, a wait under way included.</param>
    public StepDeadline(TimeSpan timeout, Func<TimeSpan> waited, CancellationToken cancellationToken)
    {
        _source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Token = _source.Token;
        _watch = timeout > TimeSpan.Zero ? WatchAsync(timeout, waited) : Task.CompletedTask;
    }

    public CancellationToken Token { get; }

    public async ValueTask DisposeAsync()
    {
        await _source.CancelAsync();
        await _watch;
        _source.Dispose();
    }

    private async Task WatchAsync(TimeSpan timeout, Func<TimeSpan> waited)
    {
        var begun = Stopwatch.GetTimestamp();
        try
        {
            while (timeout + waited() - Stopwatch.GetElapsedTime(begun) is var left && left > TimeSpan.Zero)
            {
                await Task.Delay(left > Soonest ? left : Soonest, Token);
            }

            await _source.CancelAsync();
        }
        catch (OperationCanceledException)
        {
        }
    }
}
