using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

public sealed class SpecialistActivationException(string message) : Exception(message);

/// <summary>A person's act on a Specialist: why it was refused, or null, and how the Specialist stands after it.</summary>
public sealed record SpecialistMove(string? Refusal, SpecialistStanding Standing);

/// <summary>
/// Which Specialists are active on this machine and what was accepted for each, kept in one file in salon's data
/// folder, by the root of the repository's main checkout. Every call reads what is committed and keeps what it
/// withdraws before it answers. <see cref="Activate"/>, <see cref="Confirm"/> and <see cref="Decline"/> are a
/// person's acts: no agent is offered them.
/// </summary>
public sealed class SpecialistActivations(string dataFolder)
{
    public const string FileName = "specialists.json";

    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(10);
    private static readonly StringComparison PathComparison =
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private readonly string _path = Path.Combine(dataFolder, FileName);

    /// <summary>Every Specialist that is committed or has been activated here.</summary>
    public IReadOnlyList<SpecialistStanding> Look(IRepository repository) =>
        Under(repository, (committed, records) => committed.Loaded.Select(s => s.Definition.Name)
            .Concat(committed.Broken.Select(b => Path.GetFileNameWithoutExtension(b.Path)))
            .Concat(records.Select(r => r.Name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(name => Standing(name, committed, records))
            .ToList());

    public SpecialistStanding Look(IRepository repository, string name) =>
        Under(repository, (committed, records) => Standing(name, committed, records));

    /// <summary>Activates an inactive Specialist with the definition the person was shown.</summary>
    public SpecialistMove Activate(IRepository repository, string name, SpecialistDifference shown) =>
        Act(repository, name, shown, activating: true, (standing, difference) => new(standing.Name, true, difference.To, null));

    /// <summary>Accepts the difference the person was shown on an active Specialist.</summary>
    public SpecialistMove Confirm(IRepository repository, string name, SpecialistDifference shown) =>
        Act(repository, name, shown, activating: false, (standing, difference) => new(standing.Name, true, difference.To, null));

    /// <summary>Declines the difference the person was shown. What was withdrawn stays withdrawn.</summary>
    public SpecialistMove Decline(IRepository repository, string name, SpecialistDifference shown) =>
        Act(repository, name, shown, activating: false, (standing, difference) => new(standing.Name, true, difference.From, difference.Fingerprint));

    private SpecialistMove Act(
        IRepository repository, string name, SpecialistDifference shown, bool activating,
        Func<SpecialistStanding, SpecialistDifference, SpecialistActivation> act) =>
        Under(repository, (committed, records) =>
        {
            var standing = Standing(name, committed, records);
            var refusal = standing.Active == activating ? $"{standing.Name} is {(activating ? "already" : "not")} active on this machine."
                : standing.Difference is null ? $"{standing.Name} has nothing to accept or decline."
                : standing.Difference.Fingerprint != shown.Fingerprint ? $"{standing.Name} has changed since it was shown. Look at the new difference."
                : null;
            if (refusal is not null)
            {
                return new SpecialistMove(refusal, standing);
            }

            var held = records.FirstOrDefault(r => Named(r.Name, name));
            var next = act(standing, standing.Difference!) with
            {
                Paused = standing.Paused,
                Edits = held?.Edits ?? [],
                Inbox = held?.Inbox,
            };
            if (activating)
            {
                next = next with { Inbox = SpecialistEvents.Activated(repository, next) };
            }

            records.RemoveAll(r => Named(r.Name, name));
            records.Add(next);
            return new SpecialistMove(null, Standing(name, committed, records));
        });

    /// <summary>
    /// One Specialist's standing, activation record and committed definition as read together, and the record kept in
    /// its place where <paramref name="work"/> gives one.
    /// </summary>
    internal T Holding<T>(
        IRepository repository, string name,
        Func<SpecialistStanding, SpecialistActivation?, Specialist?, (SpecialistActivation? Keep, T Result)> work) =>
        Under(repository, (committed, records) =>
        {
            var at = records.FindIndex(r => Named(r.Name, name));
            var (keep, result) = work(
                Standing(name, committed, records), at < 0 ? null : records[at],
                committed.Loaded.FirstOrDefault(s => Named(s.Definition.Name, name)));
            if (keep is not null && at >= 0)
            {
                records[at] = keep;
            }

            return result;
        });

    private static bool Named(string one, string other) => string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

    private static SpecialistStanding Standing(string name, SpecialistSet committed, List<SpecialistActivation> records)
    {
        var record = records.FirstOrDefault(r => Named(r.Name, name));
        var specialist = committed.Loaded.FirstOrDefault(s => Named(s.Definition.Name, name));
        var problems = committed.Broken.Where(b => Named(Path.GetFileNameWithoutExtension(b.Path), name)).SelectMany(b => b.Problems).ToList();
        return SpecialistGrants.Standing(specialist?.Definition.Name ?? record?.Name ?? name, record, specialist, problems);
    }

    /// <summary>
    /// Runs <paramref name="work"/> on this repository's records, reduced by what is committed now, and writes what
    /// changed. The definitions are read under the lock, so an older reading never replaces a newer one.
    /// </summary>
    private T Under<T>(IRepository repository, Func<SpecialistSet, List<SpecialistActivation>, T> work)
    {
        var root = Path.GetFullPath(repository.MainRootFolder);
        try
        {
            Directory.CreateDirectory(dataFolder);
            using var held = Hold();
            var all = Read();
            var others = all.Where(k => !string.Equals(k.Repository, root, PathComparison)).ToList();
            var before = all.Except(others).Select(k => k.Activation).ToList();
            var committed = SpecialistLoader.Load(repository);
            var records = before
                .Select(r => SpecialistGrants.Reduced(r, committed.Loaded.FirstOrDefault(s => Named(s.Definition.Name, r.Name))))
                .ToList();
            var result = work(committed, records);
            if (JsonSerializer.Serialize(records, Json) != JsonSerializer.Serialize(before, Json))
            {
                var document = new Document([.. others, .. records.Select(r => new Kept(root, r))]);
                QueueFiles.Replace(_path, JsonSerializer.Serialize(document, Json) + "\n");
            }

            return result;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new SpecialistActivationException($"The activations of Specialists at {_path} could not be kept: {e.Message}");
        }
    }

    private IReadOnlyList<Kept> Read()
    {
        if (!File.Exists(_path))
        {
            return [];
        }

        try
        {
            var list = JsonSerializer.Deserialize<Document>(File.ReadAllText(_path), Json)?.Specialists;
            if (list is null || list.Any(k => k is not { Repository.Length: > 0, Activation.Name.Length: > 0 }
                || k.Activation.Accepted is { } a && (a.Definition is null || a.Writes is null)
                || k.Activation.Inbox is { } i && (i.Cursor is not { Revision.Length: > 0 } || i.Tasks is null || i.Reasons is null
                    || i.Reasons.Any(r => r is not { Matches: not null }))
                || k.Activation.Edits is null || k.Activation.Edits.Any(e => e is not { Name.Length: > 0, By: not null, Withdrawn: not null }
                    || e.Listener is { } l && (l.Name is null || l.Assignment is null || l.Paths is null || l.Origin is null))))
            {
                throw new SpecialistActivationException($"The activations of Specialists at {_path} cannot be understood. Mend the file or delete it.");
            }

            return list;
        }
        catch (JsonException e)
        {
            throw new SpecialistActivationException($"The activations of Specialists at {_path} cannot be understood: {e.Message} Mend the file or delete it.");
        }
    }

    private FileStream Hold()
    {
        var path = Path.Combine(dataFolder, "specialists.lock");
        for (var waited = TimeSpan.Zero; ; waited += TimeSpan.FromMilliseconds(50))
        {
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (waited < LockWait)
            {
                Thread.Sleep(50);
            }
        }
    }

    private sealed record Kept(string Repository, SpecialistActivation Activation);

    private sealed record Document(List<Kept>? Specialists);
}
