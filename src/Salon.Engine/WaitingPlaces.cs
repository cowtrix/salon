using System.Diagnostics;

namespace Salon.Engine;

/// <summary>
/// One claim's place in the machine's line, waited in by one call after another. It asks the queue when made, and
/// keeps asking until it is granted or let go.
/// </summary>
internal sealed class WaitingPlace
{
    private readonly CancellationTokenSource _cancel;
    private readonly object _gate = new();
    private Action<QueuePlace>? _told;

    public WaitingPlace(ResourceRequest asked, IResourceQueue queue, CancellationToken closing)
    {
        _cancel = CancellationTokenSource.CreateLinkedTokenSource(closing);
        Asked = asked;
        Claim = queue.ClaimAsync(asked, _cancel.Token, Moved);
    }

    /// <summary>What the queue was asked for.</summary>
    public ResourceRequest Asked { get; }

    /// <summary>Whether a call may wait on in this place: it runs the same command, or claims no more than was asked.</summary>
    public bool Serves(ResourceRequest call) =>
        call.Command == Asked.Command || call.Claim.All(c => c.Value <= Asked.Claim.GetValueOrDefault(c.Key));

    /// <summary>The claim, once granted.</summary>
    public Task<IResourceClaim> Claim { get; }

    /// <summary>Where it stands in the line, or null while it has not been found waiting.</summary>
    public QueuePlace? Latest { get; private set; }

    /// <summary>When it was first found waiting, as a <see cref="Stopwatch"/> timestamp; 0 while it has not been.</summary>
    public long WaitingSince { get; private set; }

    /// <summary>
    /// Has <paramref name="told"/> called once with its place: at once if it still waits, else when it is first found
    /// waiting; never once it is granted. Null stops a call made earlier from being told.
    /// </summary>
    public void TellOnce(Action<QueuePlace>? told)
    {
        QueuePlace? now;
        lock (_gate)
        {
            now = Claim.IsCompleted ? null : Latest;
            _told = now is null ? told : null;
        }

        if (now is { } place)
        {
            told?.Invoke(place);
        }
    }

    /// <summary>Leaves the line, or lets the claim go if it was granted.</summary>
    public void Abandon()
    {
        _cancel.Cancel();
        Claim.ContinueWith(
            granted => granted.Result.Dispose(),
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnRanToCompletion | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    private void Moved(QueuePlace place)
    {
        Action<QueuePlace>? told;
        lock (_gate)
        {
            if (WaitingSince == 0)
            {
                WaitingSince = Stopwatch.GetTimestamp();
            }

            Latest = place;
            told = _told;
            _told = null;
        }

        told?.Invoke(place);
    }
}

/// <summary>
/// The places one attempt's calls have left in the machine's line, by kind of command. A place is taken by the next
/// call of its kind that it serves, and let go by one it does not; one granted while no call takes it is let go after
/// a grace, and every one when the attempt ends.
/// </summary>
internal sealed class WaitingPlaces : IDisposable
{
    private readonly Dictionary<string, WaitingPlace> _kept = new(StringComparer.Ordinal);
    private readonly CancellationTokenSource _closing = new();

    public WaitingPlaces(TimeSpan grace)
    {
        Grace = grace;
    }

    /// <summary>How long a place granted while no call takes it is held.</summary>
    public TimeSpan Grace { get; }

    /// <summary>The place a call of this kind left, now this call's; null where there is none that serves it.</summary>
    public WaitingPlace? Take(string kind, ResourceRequest call)
    {
        lock (_kept)
        {
            if (!_kept.Remove(kind, out var place))
            {
                return null;
            }

            if (place.Serves(call))
            {
                return place;
            }

            place.Abandon();
            return null;
        }
    }

    /// <summary>Keeps a place for the next call of its kind.</summary>
    public void Keep(string kind, WaitingPlace place)
    {
        lock (_kept)
        {
            if (_closing.IsCancellationRequested)
            {
                place.Abandon();
                return;
            }

            if (_kept.Remove(kind, out var before) && before != place)
            {
                before.Abandon();
            }

            _kept[kind] = place;
        }

        _ = LetGoUntakenAsync(kind, place);
    }

    /// <summary>Gives up every place kept now, as a pause does. Whether there was one.</summary>
    public bool GiveUp()
    {
        lock (_kept)
        {
            var any = _kept.Count > 0;
            foreach (var place in _kept.Values)
            {
                place.Abandon();
            }

            _kept.Clear();
            return any;
        }
    }

    public void Dispose()
    {
        List<WaitingPlace> left;
        lock (_kept)
        {
            _closing.Cancel();
            left = [.. _kept.Values];
            _kept.Clear();
        }

        foreach (var place in left)
        {
            place.Abandon();
        }
    }

    private async Task LetGoUntakenAsync(string kind, WaitingPlace place)
    {
        try
        {
            await place.Claim.ConfigureAwait(false);
            await Task.Delay(Grace, _closing.Token).ConfigureAwait(false);
        }
        catch (Exception e) when (e is OperationCanceledException or ResourceQueueException)
        {
            // Not granted, or the attempt ended: there is nothing held to let go here.
            return;
        }

        lock (_kept)
        {
            if (!_kept.TryGetValue(kind, out var kept) || kept != place)
            {
                return;
            }

            _kept.Remove(kind);
        }

        place.Abandon();
    }
}
