namespace Salon.Core;

/// <summary>
/// The one order in which the machine's queue takes its waiters: those that work for the head of a merge queue, and
/// then the others. Among each, a waiter's key is when it asked plus four times the time its command is expected to
/// take, at most <see cref="Cap"/>; a command never measured gets the whole cap. Lowest key first, and ties in the
/// order asked: by when, then by position in the file. A key never changes, so no head is passed for ever by another
/// head, nor any other waiter by another that is no head; heads pass the others for as long as they are asked. The
/// first in this order that does not fit still holds everyone behind it.
/// </summary>
public static class QueueOrder
{
    /// <summary>How many times its expected time a command is put back from when it asked.</summary>
    public const int Factor = 4;

    /// <summary>The most a command is put back, and what one with no expected time is.</summary>
    public static readonly TimeSpan Cap = TimeSpan.FromMinutes(10);

    /// <summary>When a waiter that asked at <paramref name="at"/> takes its turn.</summary>
    public static DateTimeOffset Key(DateTimeOffset at, TimeSpan? takes) =>
        at + (takes is { } t ? (t.Ticks >= Cap.Ticks / Factor ? Cap : t * Factor) : Cap);

    /// <summary>The items in the order they are taken; the order of the file is the order asked.</summary>
    public static List<T> Sort<T>(IEnumerable<T> waiters, Func<T, bool> head, Func<T, DateTimeOffset> at, Func<T, TimeSpan?> takes) =>
        waiters.Select((w, i) => (w, i))
            .OrderByDescending(x => head(x.w))
            .ThenBy(x => Key(at(x.w), takes(x.w)))
            .ThenBy(x => at(x.w))
            .ThenBy(x => x.i)
            .Select(x => x.w)
            .ToList();
}
