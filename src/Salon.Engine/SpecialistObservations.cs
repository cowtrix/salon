using System.Collections.Concurrent;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>One Specialist as one look found it.</summary>
/// <param name="Record">What this machine holds of it, or null where it was never activated here.</param>
/// <param name="Committed">Its committed definition, or null where there is none that holds.</param>
public sealed record ObservedSpecialist(SpecialistStanding Standing, SpecialistActivation? Record, Specialist? Committed);

/// <summary>The Specialists of a repository, committed or activated here, by name, as read together. Never changed.</summary>
public sealed record SpecialistObservation(IReadOnlyList<ObservedSpecialist> Specialists)
{
    /// <summary>One of them by name; of a name that is none of them, a Specialist that holds nothing.</summary>
    public ObservedSpecialist Of(string name) =>
        Specialists.FirstOrDefault(s => string.Equals(s.Standing.Name, name, StringComparison.OrdinalIgnoreCase))
        ?? new(SpecialistGrants.Standing(name, null, null, []), null, null);
}

/// <summary>
/// The one observation of Specialist definitions and activations that lasts as long as the program, so that a look
/// that finds nothing changed loads no definition, does not open the activations file and does not take its lock,
/// save once in <see cref="SpecialistObservationRules.Believed"/>.
/// </summary>
/// <remarks>
/// <para>
/// Offers: the Specialists of one repository as an immutable <see cref="SpecialistObservation"/>. It says what was so at
/// some time, and is no authority: who acts, or writes, asks <see cref="SpecialistActivations"/> under its lock.
/// Consumed by <see cref="SpecialistPictures"/> and by <see cref="OwnerNews"/>, for the turns a server's rounds give.
/// </para>
/// <para>
/// Inputs: the commit checked out, git's ancestry records and the committed definitions at them, and the activations
/// file, and the time. It owns, in memory only, the definitions last loaded for each repository and one observation
/// for each data folder and repository. A start reads the durable inputs again.
/// </para>
/// <para>
/// Effects: none of its own. Where the marks moved it looks through <see cref="SpecialistActivations"/>, whose locked
/// look may write a withdrawal and the reason that tells of it. What such a look found is given and not kept, so that
/// its own write cannot hide another's. A failure is thrown as that look throws it, and nothing is kept of it.
/// </para>
/// <para>
/// The activations file is marked by its length and last write, taken before its content is read. Every writer holds
/// the lock, replaces the file whole and dates it 100 ns or more after the one it replaces, so that on a file system
/// that keeps times so finely, as NTFS, ext4 and APFS do, two contents salon writes never share a mark. The mark can
/// miss a write that keeps the length and date: where times are rounded more coarsely, where an older salon writes,
/// or where a hand edit restores both. So an observation is kept for <see cref="SpecialistObservationRules.Believed"/>
/// at most, and a missed write is seen at the first look after that.
/// </para>
/// </remarks>
public sealed class SpecialistObservations(TimeProvider time)
{
    private static readonly StringComparer Paths = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    private readonly ConcurrentDictionary<string, (SpecialistMarks Marks, DateTimeOffset At, SpecialistObservation Observation)> _observed = new(Paths);
    private readonly ConcurrentDictionary<string, (string Head, string Ancestry, SpecialistSet Set)> _definitions = new(Paths);

    /// <summary>The Specialists of the repository, from what is kept where its inputs have not moved.</summary>
    /// <param name="forget">
    /// Has <paramref name="repository"/> ask git again for what it answered before. It is called with the lock held,
    /// since an older answer may be older than what another has since judged.
    /// </param>
    /// <exception cref="SpecialistActivationException">The activations cannot be read or kept.</exception>
    public SpecialistObservation Look(string dataFolder, IRepository repository, Action forget)
    {
        var root = Path.GetFullPath(repository.MainRootFolder);
        var key = $"{Path.GetFullPath(dataFolder)}|{root}";
        var at = time.GetUtcNow();
        var now = new SpecialistMarks(
            repository.Head(), repository.AncestryRecords(), SpendingLimit.Stamps([Path.Combine(dataFolder, SpecialistActivations.FileName)]));
        if (_observed.TryGetValue(key, out var kept) && SpecialistObservationRules.Holds(kept.Marks, kept.At, now, at))
        {
            return kept.Observation;
        }

        var judged = now;
        var activations = new SpecialistActivations(dataFolder)
        {
            Committed = held =>
            {
                forget();
                // Read before the definitions: records newer than what was loaded would keep it for good.
                judged = now with { Head = held.Head(), Ancestry = held.AncestryRecords() };
                return Definitions(root, held, judged);
            },
        };
        var (specialists, wrote) = activations.Observe(repository);
        var observation = new SpecialistObservation(specialists);
        if (wrote)
        {
            _observed.TryRemove(key, out _);
        }
        else
        {
            _observed[key] = (judged, at, observation);
        }

        return observation;
    }

    private SpecialistSet Definitions(string root, IRepository repository, SpecialistMarks at)
    {
        if (_definitions.TryGetValue(root, out var kept) && (kept.Head, kept.Ancestry) == (at.Head, at.Ancestry))
        {
            return kept.Set;
        }

        var set = SpecialistLoader.Load(repository, at.Head);
        _definitions[root] = (at.Head, at.Ancestry, set);
        return set;
    }
}
