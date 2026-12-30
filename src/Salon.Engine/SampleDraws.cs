using System.Collections.Concurrent;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// The draw of a sample of landed work, for a Specialist whose grant in effect has samples: at most one piece in each
/// interval, picked at random among what landed since the last draw, kept as a reason for a turn. It writes only the
/// Specialist's activation.
/// </summary>
public sealed class SampleDraws(LandedPieces landed, Random random, TimeProvider time)
{
    private const int Told = 20;

    private static readonly TimeSpan LookAgain = TimeSpan.FromMinutes(5);

    /// <summary>
    /// The last listing that gave no draw for each repository's Specialist: what it was made for, and when. Held in
    /// memory only, so a new process looks at once.
    /// </summary>
    private readonly ConcurrentDictionary<(string Repository, string Specialist), (SpecialistSamples Samples, DateTimeOffset From, DateTimeOffset At)> _none = new();

    /// <summary>
    /// Starts the time the next draw looks from, where the grant has samples and none is kept, and clears it where the
    /// grant has none. This is no draw, so it is done also while the Specialist is paused or held.
    /// </summary>
    /// <returns>Whether it took the lock, after which what was observed may be out of date.</returns>
    internal bool Start(string dataFolder, IRepository repository, ObservedSpecialist observed)
    {
        if (observed.Standing.Effective is not { } grant || observed.Record?.Inbox is not { } inbox || Started(grant, inbox) is null)
        {
            return false;
        }

        return new SpecialistActivations(dataFolder).Holding(repository, observed.Standing.Name, (standing, record, _) =>
        {
            var next = standing.Effective is { } now && record?.Inbox is { } held ? Started(now, held) : null;
            return (next is null ? null : record! with { Inbox = next }, true);
        });
    }

    /// <summary>
    /// Whether a draw could be due, as far as what was observed says and no listing of the last 5 minutes has shown
    /// otherwise: no log is opened and git is asked nothing for this.
    /// </summary>
    internal bool Due(IRepository repository, ObservedSpecialist observed) => Due(repository, observed, time.GetUtcNow()) is not null;

    /// <summary>
    /// Draws where a draw is due. Ask only where a turn may be given now: that is for the caller to judge. Where the
    /// listing gives no draw, none is due for 5 minutes for the same time kept and the same samples.
    /// </summary>
    /// <returns>What waits once a sample has been drawn, or null where none was.</returns>
    internal IReadOnlyList<SpecialistReason>? Draw(string dataFolder, IRepository repository, ObservedSpecialist observed)
    {
        // The clock first, then the tip, then the pieces. A merge is recorded after its branch moves, so a piece that
        // lands meanwhile is later than this reading, and is left for the next draw.
        var now = time.GetUtcNow();
        if (Due(repository, observed, now) is not var (samples, from))
        {
            return null;
        }

        var name = observed.Standing.Name;
        List<LandedPiece> candidates;
        try
        {
            candidates = [.. landed.Since(repository, from, SpecialistEvents.Tip(repository).Revision).Where(piece =>
                piece.At <= now
                && !string.Equals(piece.Specialist, name, StringComparison.OrdinalIgnoreCase)
                && (samples.Paths.Count == 0 || piece.Paths.Any(path => Globs.MatchesAny(samples.Paths, path))))];
        }
        catch (SourceControlException)
        {
            candidates = [];
        }

        // Oldest first: the interval runs from the oldest that no draw has covered.
        if (candidates.Count == 0 || (now - candidates[0].At).TotalHours < samples.EveryHours)
        {
            _none[(repository.MainRootFolder, name)] = (samples, from, now);
            return null;
        }

        var picked = candidates[random.Next(candidates.Count)];
        var others = candidates.Where(piece => !ReferenceEquals(piece, picked)).ToList();
        var sample = new SampleEvidence(
            Named(picked), picked.Summaries, [.. picked.Paths.Take(Told)], Math.Max(0, picked.Paths.Count - Told),
            [.. others.Take(Told).Select(Named)], Math.Max(0, others.Count - Told));
        return new SpecialistActivations(dataFolder).Holding(repository, name, (standing, record, _) =>
        {
            // Judged again: the server and a command are two processes, and can draw at once.
            if (standing is not { Paused: false, Effective.Definition.Samples: not null }
                || record?.Inbox is not { } held || held.SampledAt != from || held.SampleWaits())
            {
                return ((SpecialistActivation?)null, (IReadOnlyList<SpecialistReason>?)null);
            }

            // With no paths, so that no path listener hears the landing a second time.
            var happened = new SpecialistEvent(SpecialistListening.SampleDrawn, [], Own: false, picked.Address) { Sample = sample };
            var next = held.Add([SpecialistListening.Match(SpecialistListening.Rules(standing.Effective, record.Edits), happened)])
                with { SampledAt = now, LastSample = new(now, picked.Address, sample.Picked.Title) };
            return (record with { Inbox = next }, next.Reasons);
        });
    }

    private (SpecialistSamples Samples, DateTimeOffset From)? Due(IRepository repository, ObservedSpecialist observed, DateTimeOffset now) =>
        observed.Standing is { Paused: false, Effective.Definition.Samples: { } samples }
        && observed.Record?.Inbox is { SampledAt: { } from } inbox && !inbox.SampleWaits()
        // Hours are compared, as a very large number of them overflows a span.
        && (now - from).TotalHours >= samples.EveryHours
        && !GaveNone((repository.MainRootFolder, observed.Standing.Name), samples, from, now)
            ? (samples, from)
            : null;

    private bool GaveNone((string, string) key, SpecialistSamples samples, DateTimeOffset from, DateTimeOffset now) =>
        _none.TryGetValue(key, out var none) && now - none.At < LookAgain && none.From == from
        // By value: a definition read again holds another list of paths.
        && none.Samples.EveryHours == samples.EveryHours && none.Samples.Paths.SequenceEqual(samples.Paths);

    /// <summary>The inbox with the time started or cleared, or null where it stands as the grant asks.</summary>
    private SpecialistInbox? Started(Specialist grant, SpecialistInbox inbox) =>
        grant.Definition.Samples is null
            ? inbox.SampledAt is null ? null : inbox with { SampledAt = null }
            : inbox.SampledAt is null ? inbox with { SampledAt = time.GetUtcNow() } : null;

    private static SampledPiece Named(LandedPiece piece) =>
        new(piece.Address, string.Join(' ', piece.Title.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)), piece.Commit);
}
