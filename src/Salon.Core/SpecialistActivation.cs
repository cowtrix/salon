using System.Text.Json;

namespace Salon.Core;

/// <summary>What one machine holds of one Specialist. Never committed.</summary>
/// <param name="Accepted">
/// The definition and territory accepted here, less everything withdrawn since. Null while inactive, and after the
/// definition was gone or did not hold.
/// </param>
/// <param name="Declined">The <see cref="SpecialistDifference.Fingerprint"/> of the difference the person last declined.</param>
public sealed record SpecialistActivation(string Name, bool Active, Specialist? Accepted, string? Declined)
{
    /// <summary>A paused Specialist takes no new turn and dispatches nothing. Its running tasks go on.</summary>
    public bool Paused { get; init; }

    /// <summary>The listener adjustments made on this machine, over the definition's defaults.</summary>
    public IReadOnlyList<ListenerEdit> Edits { get; init; } = [];

    /// <summary>What has been looked at and heard since activation; null where there is no baseline to look from.</summary>
    public SpecialistInbox? Inbox { get; init; }
}

/// <summary>What activating or confirming would accept: from what holds here to what is committed.</summary>
public sealed record SpecialistDifference(Specialist? From, Specialist To)
{
    /// <summary>The same for two differences only where both sides are.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string Fingerprint => JsonSerializer.Serialize(this);
}

/// <summary>How a Specialist stands on this machine.</summary>
/// <param name="Effective">What it may do now, and toward which objective. Null where nothing may run on it.</param>
/// <param name="Difference">What waits for the person to activate or confirm, or null.</param>
/// <param name="Declined">The person has declined <paramref name="Difference"/>. It may still be confirmed.</param>
/// <param name="Problems">Why the committed definition does not hold. Empty where it does, or there is none.</param>
public sealed record SpecialistStanding(
    string Name, bool Active, Specialist? Effective, SpecialistDifference? Difference, bool Declined, IReadOnlyList<string> Problems)
{
    /// <inheritdoc cref="SpecialistActivation.Paused"/>
    public bool Paused { get; init; }

    /// <summary>The difference an active Specialist still asks the person about.</summary>
    public SpecialistDifference? Pending => Active && !Declined ? Difference : null;
}

/// <summary>
/// The rules of local activation. What is accepted only ever shrinks by itself, so a permission withdrawn and later
/// restored is a new one, which the person confirms.
/// </summary>
public static class SpecialistGrants
{
    /// <summary>The activation once <paramref name="committed"/> has been read, null where no definition holds.</summary>
    public static SpecialistActivation Reduced(SpecialistActivation activation, Specialist? committed)
    {
        var accepted = activation.Accepted is { } held && committed is not null ? Common(held, committed) : null;
        return activation with
        {
            Accepted = accepted,
            // With nothing accepted nothing is heard, and the edits wait for a grant to be held to.
            Edits = accepted is null ? activation.Edits : SpecialistListening.Rechecked(activation.Edits, accepted),
        };
    }

    /// <param name="activation">The activation as <see cref="Reduced"/> by <paramref name="committed"/>, or null where there is none.</param>
    public static SpecialistStanding Standing(string name, SpecialistActivation? activation, Specialist? committed, IReadOnlyList<string> problems)
    {
        var accepted = activation?.Accepted;
        var difference = committed is null || (accepted is not null && Same(accepted, committed))
            ? null
            : new SpecialistDifference(accepted, committed);
        return new(
            name, activation?.Active == true, activation?.Active == true ? accepted : null, difference,
            difference is not null && activation?.Declined == difference.Fingerprint, problems)
        {
            Paused = activation?.Paused == true,
        };
    }

    private static bool Same(Specialist a, Specialist b) => JsonSerializer.Serialize(a) == JsonSerializer.Serialize(b);

    /// <summary>
    /// What both allow, with the objective that was accepted. It is written in the committed definition's order, so it
    /// is that definition exactly where nothing waits.
    /// </summary>
    private static Specialist Common(Specialist accepted, Specialist committed)
    {
        var was = accepted.Definition;
        var now = committed.Definition;
        return new(
            committed.Path,
            now with
            {
                Goal = was.Goal,
                Sources = was.Sources,
                Progress = was.Progress,
                Workflows = [.. now.Workflows.Where(was.Workflows.Contains)],
                Rights = [.. now.Rights.Select(n => was.Rights.FirstOrDefault(w => w.Name == n.Name) is { } w ? Common(w, n) : null).OfType<StepRight>()],
                Listeners =
                [
                    .. now.Listeners
                        .Select(n => was.Listeners.FirstOrDefault(w => string.Equals(w.Name, n.Name, StringComparison.OrdinalIgnoreCase)) is { } w ? Common(w, n) : null)
                        .OfType<SpecialistListener>(),
                ],
                Cap = Math.Min(was.Cap, now.Cap),
            },
            Common(accepted.Writes, committed.Writes));
    }

    /// <summary>Only <c>web-read</c> reaches further in one grant than in another.</summary>
    private static StepRight? Common(StepRight was, StepRight now)
    {
        if (now.Name != Rights.WebRead || was.Any)
        {
            return now;
        }

        if (now.Any)
        {
            return was;
        }

        string[] hosts = [.. (now.Hosts ?? []).Where(h => (was.Hosts ?? []).Contains(h, StringComparer.OrdinalIgnoreCase))];
        return hosts.Length == 0 ? null : now with { Hosts = hosts };
    }

    private static SpecialistListener? Common(SpecialistListener was, SpecialistListener now)
    {
        var origin = was.Origin == now.Origin || was.Origin == "any" ? now.Origin : now.Origin == "any" ? was.Origin : null;
        string[] assignment = [.. now.Assignment.Where(was.Assignment.Contains)];
        var paths = Common(was.Paths, now.Paths);
        return origin is null || (assignment.Length == 0 && paths.Count == 0)
            ? null
            : now with { Assignment = assignment, Paths = paths, Origin = origin };
    }

    /// <summary>
    /// The patterns of either side that the other is seen to cover. Where that cannot be seen the pattern is left out,
    /// so the answer is never wider than both.
    /// </summary>
    private static IReadOnlyList<string> Common(IReadOnlyList<string> was, IReadOnlyList<string> now) =>
        [.. now.Where(p => Covered(p, was)), .. was.Where(p => !now.Contains(p) && Covered(p, now))];

    /// <summary>Whether every path of <paramref name="inner"/> is seen to be among <paramref name="outer"/>'s.</summary>
    internal static bool Covered(string inner, IEnumerable<string> outer)
    {
        var literal = Globs.LiteralPrefix(inner).Length == Globs.Normalize(inner).Split('/', StringSplitOptions.RemoveEmptyEntries).Length;
        return outer.Any(o => Globs.Within(inner, o) || (literal && Globs.Matches(o, inner)));
    }
}
