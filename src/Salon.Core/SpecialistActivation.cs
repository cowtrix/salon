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
    /// <summary>A paused Specialist takes no new turn and dispatches nothing. Its tasks stop at their next safe point.</summary>
    public bool Paused { get; init; }

    /// <summary>
    /// An archived Specialist takes no turn, and no agent step is taken for it. <see cref="Accepted"/> stays, as what
    /// its finished work is still judged against when a person lands it.
    /// </summary>
    public bool Archived { get; init; }

    /// <summary>The listener adjustments made on this machine, over the definition's defaults.</summary>
    public IReadOnlyList<ListenerEdit> Edits { get; init; } = [];

    /// <summary>What has been looked at and heard since activation; null where there is no baseline to look from.</summary>
    public SpecialistInbox? Inbox { get; init; }

    /// <summary>
    /// What the definition has withdrawn from <see cref="Accepted"/> while something else still waits: each line is
    /// what was accepted and what holds now. Cleared where the person accepts or declines, and where nothing waits.
    /// </summary>
    public IReadOnlyList<GrantRow> Withdrawn { get; init; } = [];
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
/// <param name="Problems">What is wrong with the committed definition. Empty where it is sound, or there is none.</param>
public sealed record SpecialistStanding(
    string Name, bool Active, Specialist? Effective, SpecialistDifference? Difference, bool Declined, IReadOnlyList<string> Problems)
{
    /// <inheritdoc cref="SpecialistActivation.Paused"/>
    public bool Paused { get; init; }

    /// <inheritdoc cref="SpecialistActivation.Archived"/>
    public bool Archived { get; init; }

    /// <summary>What an archived Specialist may still have landed for it, and nothing else; null for any other.</summary>
    public Specialist? Retired { get; init; }

    /// <summary>The difference an active Specialist still asks the person about.</summary>
    public SpecialistDifference? Pending => Active && !Declined ? Difference : null;

    /// <inheritdoc cref="SpecialistActivation.Withdrawn"/>
    public IReadOnlyList<GrantRow> Withdrawn { get; init; } = [];

    /// <summary>
    /// Why its definition keeps anything from running on it, and what the person can do; null where it does not, or it
    /// is archived, or it is not active and nothing is wrong. It is read on the page, in a terminal and by agents.
    /// </summary>
    public string? CannotRun()
    {
        if (Archived || Effective is not null || (!Active && Problems.Count == 0))
        {
            return null;
        }

        var file = $"{SpecialistDefinition.Folder}/{Name}.json";
        if (Problems.Count > 0)
        {
            // A problem may lie in salon.json, so the definition's file is not said to be the one to correct.
            var then = Active ? "confirm the definition" : $"activate {Name}";
            return $"{Name} cannot run: its definition, {file}, cannot be used. {string.Join(" ", Problems)} Correct what is wrong and commit it, then {then} on salon's page.";
        }

        return Difference is null
            ? $"{Name} cannot run: its definition, {file}, is not committed on the branch checked out. Restore and commit the file, or check out a branch that has it, then confirm the definition on salon's page. If {Name} is no longer wanted, archive it."
            : $"{Name} cannot run until its definition is confirmed. The definition was missing or had a problem, so what was accepted before no longer counts. {(Declined ? "It was declined, and may still be confirmed: review it" : "Review it")} and press Confirm on salon's page.";
    }
}

/// <summary>What of a Specialist is under way: a turn of its own, and the tasks it delegated that are running (SAL-CN-5).</summary>
public sealed record SpecialistWork(bool Turn, IReadOnlyList<string> Tasks)
{
    public bool Any => Turn || Tasks.Count > 0;

    public string Describe() => string.Join(", ", Tasks.Select(t => $"task {t}").Prepend(Turn ? "a turn" : "").Where(w => w.Length > 0));
}

/// <summary>Why each of the person's moves on a Specialist cannot be made now; null where it can.</summary>
/// <param name="Running">What is under way, which is what holds Archive.</param>
public sealed record SpecialistControlState(
    SpecialistStanding Standing, SpecialistWork Running, string? Pause, string? Resume, string? Rescan, string? Archive)
{
    public static SpecialistControlState Of(SpecialistStanding standing, SpecialistWork running)
    {
        var name = standing.Name;
        var gone = standing.Archived ? $"{name} is archived."
            : !standing.Active ? $"{name} is not active on this machine."
            : null;
        return new(
            standing, running,
            gone ?? (standing.Paused ? $"{name} is already paused." : null),
            gone ?? (standing.Paused ? null : $"{name} is not paused."),
            gone ?? standing.CannotRun(),
            gone ?? (running.Any ? $"{name} has running work: {running.Describe()}." : null));
    }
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
            Withdrawn = accepted is null ? activation.Withdrawn
                : committed is not null && Same(accepted, committed) ? []
                : activation.Accepted is { } was ? WithdrawnBy(activation.Withdrawn, was, accepted) : activation.Withdrawn,
            // With nothing accepted nothing is heard, and the edits wait for a grant to be held to.
            Edits = accepted is null ? activation.Edits : SpecialistListening.Rechecked(activation.Edits, accepted),
        };
    }

    /// <param name="activation">The activation as <see cref="Reduced"/> by <paramref name="committed"/>, or null where there is none.</param>
    public static SpecialistStanding Standing(string name, SpecialistActivation? activation, Specialist? committed, IReadOnlyList<string> problems)
    {
        var accepted = activation?.Accepted;
        if (activation?.Archived == true)
        {
            return new(name, false, null, null, false, problems) { Archived = true, Retired = accepted };
        }

        var difference = committed is null || (accepted is not null && Same(accepted, committed))
            ? null
            : new SpecialistDifference(accepted, committed);
        return new(
            name, activation?.Active == true, activation?.Active == true ? accepted : null, difference,
            difference is not null && activation?.Declined == difference.Fingerprint, problems)
        {
            Paused = activation?.Paused == true,
            Withdrawn = difference is null ? [] : activation?.Withdrawn ?? [],
        };
    }

    /// <summary>
    /// The lines in which <paramref name="now"/> differs from <paramref name="was"/>, null where nothing was accepted.
    /// A list in another order is no change, be it the definition's or one listener's or right's.
    /// </summary>
    public static IReadOnlyList<GrantRow> Changes(Specialist? was, Specialist now)
    {
        var sorted = SpecialistComparison.Of(new SpecialistDifference(was is null ? null : Sorted(was), Sorted(now)));
        return
        [
            .. SpecialistComparison.Of(new SpecialistDifference(was, now))
                .Where((_, i) => sorted[i].Accepted != sorted[i].Committed),
        ];
    }

    private static Specialist Sorted(Specialist specialist)
    {
        var definition = specialist.Definition;
        return new(
            specialist.Path,
            definition with
            {
                Sources = Sorted(definition.Sources),
                Workflows = Sorted(definition.Workflows),
                Rights = [.. definition.Rights
                    .OrderBy(r => r.Name, StringComparer.Ordinal)
                    .Select(r => r with { Hosts = r.Hosts is null ? null : Sorted(r.Hosts) })],
                Reads = Sorted(definition.Reads),
                Listeners = [.. definition.Listeners
                    .OrderBy(l => l.Name, StringComparer.Ordinal)
                    .Select(l => l with { Assignment = Sorted(l.Assignment), Paths = Sorted(l.Paths) })],
                Samples = definition.Samples is { } samples ? samples with { Paths = Sorted(samples.Paths) } : null,
            },
            Sorted(specialist.Writes));
    }

    private static IReadOnlyList<string> Sorted(IReadOnlyList<string> items) => [.. items.Order(StringComparer.Ordinal)];

    /// <summary>The lines already withdrawn, with those <paramref name="reduced"/> withdrew from <paramref name="was"/> now.</summary>
    private static IReadOnlyList<GrantRow> WithdrawnBy(IReadOnlyList<GrantRow> already, Specialist was, Specialist reduced)
    {
        var now = Changes(was, reduced).Select(r => r with { Waits = true }).ToList();
        return
        [
            .. already.Select(a => now.FirstOrDefault(r => r.Field == a.Field) is { } r ? a with { Committed = r.Committed } : a),
            .. now.Where(r => already.All(a => a.Field != r.Field)),
        ];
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
                Reads = [.. now.Reads.Where(was.Reads.Contains)],
                Listeners =
                [
                    .. now.Listeners
                        .Select(n => was.Listeners.FirstOrDefault(w => string.Equals(w.Name, n.Name, StringComparison.OrdinalIgnoreCase)) is { } w ? Common(w, n) : null)
                        .OfType<SpecialistListener>(),
                ],
                Samples = Common(was.Samples, now.Samples),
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

    /// <summary>Samples only where both ask for them, at the slower rate and from the paths both take in.</summary>
    private static SpecialistSamples? Common(SpecialistSamples? was, SpecialistSamples? now)
    {
        if (was is null || now is null)
        {
            return null;
        }

        var paths = was.Paths.Count == 0 ? now.Paths : now.Paths.Count == 0 ? was.Paths : Common(was.Paths, now.Paths);

        // No paths means every path, so two lists with nothing in common must not leave an empty one.
        return paths.Count == 0 && now.Paths.Count > 0
            ? null
            : now with { EveryHours = Math.Max(was.EveryHours, now.EveryHours), Paths = paths };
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
