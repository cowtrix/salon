using System.Text.Json.Serialization;

namespace Salon.Core;

/// <summary>Names one record as it stood, in the log of one task or one plan.</summary>
/// <param name="Repository">The repository's key; null in a task's or plan's log, whose holder's it is.</param>
/// <param name="Checkout">Which checkout held the key: a freed key may name another. Null where <paramref name="Repository"/> is.</param>
/// <param name="Holder">The plan's address, or the task's dated id.</param>
/// <param name="Log">The log's identity: the same while the log only grows.</param>
/// <param name="Record">The record's number in the log.</param>
/// <param name="Position">A place within the record, from nought, where the record holds a list.</param>
public sealed record RecordReference(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Repository,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Checkout,
    string Holder,
    string Log,
    long Record,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Position = null)
{
    /// <summary>The record as text cites it. Nothing resolves a citation.</summary>
    /// <param name="address">The task's address, where it has one.</param>
    public string Citation(string? address = null) =>
        string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{address ?? Holder}#{Record}{(Position is { } at ? "." + at : "")}");
}

/// <summary>Why a reference gives no record, in the order they are checked.</summary>
public enum ReferenceReport
{
    UnknownRepository,

    /// <summary>The key names another checkout than the reference was made for.</summary>
    OtherCheckout,

    /// <summary>The list of repositories or the log cannot be read, or the log holds a line that cannot be.</summary>
    Unreadable,

    /// <summary>Another log stands where the named one stood.</summary>
    Replaced,

    /// <summary>There is no log, record or position, or the record is not of the kind expected.</summary>
    Missing,
}

/// <summary>A record, or why there is none; never both.</summary>
public sealed record RecordResolution<T>(T? Record, ReferenceReport? Report)
    where T : class
{
    public static RecordResolution<T> Refused(ReferenceReport why) => new(null, why);
}

/// <summary>
/// Reads a reference from a log's identity and records. Neither looks at <see cref="RecordReference.Repository"/>,
/// <see cref="RecordReference.Checkout"/> or <see cref="RecordReference.Holder"/>: whoever reads the log answers
/// for them.
/// </summary>
public static class RecordReferences
{
    /// <param name="identity">The log's identity; empty where there is no log.</param>
    /// <param name="places">How many places the record holds; left out, no position is one of them.</param>
    public static RecordResolution<T> In<T>(this RecordReference reference, string identity, IReadOnlyList<TaskEvent> log, Func<T, int>? places = null)
        where T : TaskEvent =>
        Find(reference, identity, log.FirstOrDefault(e => e.Seq == reference.Record) as T, places);

    /// <inheritdoc cref="In{T}(RecordReference, string, IReadOnlyList{TaskEvent}, Func{T, int}?)"/>
    public static RecordResolution<T> In<T>(this RecordReference reference, string identity, IReadOnlyList<PlanEvent> log, Func<T, int>? places = null)
        where T : PlanEvent =>
        Find(reference, identity, log.FirstOrDefault(e => e.Seq == reference.Record) as T, places);

    private static RecordResolution<T> Find<T>(RecordReference reference, string identity, T? record, Func<T, int>? places)
        where T : class
    {
        if (identity.Length > 0 && identity != reference.Log)
        {
            return RecordResolution<T>.Refused(ReferenceReport.Replaced);
        }

        return identity.Length == 0 || record is null || (reference.Position is { } at && (places is null || at < 0 || at >= places(record)))
            ? RecordResolution<T>.Refused(ReferenceReport.Missing)
            : new(record, null);
    }
}
