namespace Salon.Core;

/// <summary>A claim held, and how much longer its command is expected to run; null where that is not known.</summary>
public sealed record RunningClaim(IReadOnlyDictionary<string, int> Claim, TimeSpan? Left);

/// <summary>A claim waiting, and how long its command is expected to run once granted; null where that is not known.</summary>
public sealed record WaitingClaim(IReadOnlyDictionary<string, int> Claim, TimeSpan? Takes);

/// <summary>
/// When a waiter in the machine's line is likely to be granted, by playing the line forward against the budget. The
/// waiters are given in the order of <see cref="QueueOrder"/>, which is the order the queue takes them.
/// </summary>
public static class QueueForecast
{
    /// <summary>
    /// About how long until the waiter at <paramref name="place"/> (from 0) is granted, as the budget alone would admit
    /// it. Null where a claim held, or one waiting ahead of it, has no expected time, or where it would never be granted.
    /// </summary>
    public static TimeSpan? Until(ResourceBudget budget, IReadOnlyList<RunningClaim> held, IReadOnlyList<WaitingClaim> waiters, int place)
    {
        if (place < 0 || place >= waiters.Count
            || held.Any(h => h.Left is null) || waiters.Take(place).Any(w => w.Takes is null))
        {
            return null;
        }

        var now = TimeSpan.Zero;
        var running = held.Select(h => (h.Claim, Ends: h.Left!.Value)).ToList();
        var line = waiters.Select((w, i) => (w.Claim, w.Takes, Mine: i == place)).ToList();
        while (true)
        {
            var admitted = budget.Admitted(running.Select(r => r.Claim), line.Select(w => w.Claim).ToList());
            if (admitted.Any(i => line[i].Mine))
            {
                return now;
            }

            if (admitted.Count == 0)
            {
                if (running.Count == 0)
                {
                    return null;
                }

                now = running.Min(r => r.Ends);
                var at = now;
                running.RemoveAll(r => r.Ends <= at);
                continue;
            }

            foreach (var i in admitted)
            {
                running.Add((line[i].Claim, now + line[i].Takes!.Value));
            }

            foreach (var i in admitted.OrderDescending())
            {
                line.RemoveAt(i);
            }
        }
    }

    /// <summary>How long a command is expected to run: the longest of its last <see cref="ClaimEstimate.RunsWeighed"/> runs, or null with none.</summary>
    public static TimeSpan? Takes(IReadOnlyList<MeasuredRun> runs) =>
        runs.Count == 0 ? null : TimeSpan.FromMilliseconds(runs.TakeLast(ClaimEstimate.RunsWeighed).Max(r => r.DurationMs));

    /// <summary>How long a selection of tests with no run of its own is expected to run: the middle one of the last runs of all selections, or null with none.</summary>
    public static TimeSpan? TakesNew(IReadOnlyList<MeasuredRun> runs) =>
        runs.Count == 0 ? null : TimeSpan.FromMilliseconds(ClaimEstimate.Middle(runs.TakeLast(ClaimEstimate.RunsWeighed).Select(r => r.DurationMs)));
}
