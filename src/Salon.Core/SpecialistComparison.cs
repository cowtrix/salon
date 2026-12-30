using System.Globalization;

namespace Salon.Core;

/// <summary>One line of a comparison of what is accepted here with what is committed now.</summary>
/// <param name="Accepted">What holds here; "None" where nothing has been accepted.</param>
/// <param name="Committed">What the definition now says.</param>
/// <param name="Waits">The two differ, so the person's confirmation decides it.</param>
public sealed record GrantRow(string Field, string Accepted, string Committed, bool Waits);

/// <summary>
/// What a person is shown before they activate or confirm: the definition and cap as committed, beside what holds
/// here. What the definition withdrew is already out of what holds here (<see cref="SpecialistGrants.Reduced"/>), so
/// every line that differs is an expansion or a new objective, which waits.
/// </summary>
public static class SpecialistComparison
{
    private const string None = "None";

    public static IReadOnlyList<GrantRow> Of(SpecialistDifference difference)
    {
        var (was, now) = (difference.From, difference.To);
        return
        [
            Row("Goal", was?.Definition.Goal, now.Definition.Goal),
            Row("Progress", was?.Definition.Progress, now.Definition.Progress),
            Row("Sources", was is null ? null : List(was.Definition.Sources), List(now.Definition.Sources)),
            Row("Territory", was is null ? null : List(was.Writes), List(now.Writes)),
            Row("Workflows", was is null ? null : List(was.Definition.Workflows), List(now.Definition.Workflows)),
            Row("Rights", was is null ? null : List(was.Definition.Rights.Select(Right)), List(now.Definition.Rights.Select(Right))),
            Row("Reads", was is null ? null : List(was.Definition.Reads), List(now.Definition.Reads)),
            Row("Listeners", was is null ? null : List(was.Definition.Listeners.Select(Listener)), List(now.Definition.Listeners.Select(Listener))),
            Row("Samples", was is null ? null : Samples(was.Definition.Samples), Samples(now.Definition.Samples)),
            Row("Cap", was is null ? null : Cap(was.Definition.Cap), Cap(now.Definition.Cap)),
        ];
    }

    /// <summary>What the committed definition's own lines say, for a Specialist with nothing accepted.</summary>
    public static IReadOnlyList<GrantRow> Of(Specialist committed) => Of(new SpecialistDifference(null, committed));

    private static GrantRow Row(string field, string? accepted, string committed) =>
        new(field, accepted ?? None, committed, accepted != committed);

    private static string List(IEnumerable<string> items) => items.Any() ? string.Join(", ", items) : None;

    private static string Cap(long tokens) => $"{tokens.ToString("N0", CultureInfo.InvariantCulture)} tokens";

    private static string Right(StepRight right) => right.Hosts is { Count: > 0 } hosts ? $"{right.Name} ({string.Join(", ", hosts)})" : right.Name;

    private static string Listener(SpecialistListener listener) =>
        $"{listener.Name} ({string.Join(", ", listener.Assignment.Concat(listener.Paths))}; {listener.Origin})";

    private static string Samples(SpecialistSamples? samples) => samples is null
        ? None
        : $"{(samples.EveryHours == 1 ? "Every hour" : $"Every {samples.EveryHours} hours")}; {(samples.Paths.Count == 0 ? "every path" : string.Join(", ", samples.Paths))}";
}
