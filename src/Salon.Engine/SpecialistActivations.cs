using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

public sealed class SpecialistActivationException(string message) : Exception(message);

/// <summary>What a look at the Specialists reads or takes.</summary>
internal enum SpecialistRead
{
    Definitions,
    File,
    Lock,
}

/// <summary>
/// The person's moves on a Specialist that is active on this machine, and why one cannot be made. Archive is
/// confirmed by the person before <see cref="Archive"/> is called; not calling it changes nothing.
/// </summary>
/// <param name="repositoryKey">The repository's key on the machine's list, by which its conversations are kept.</param>
public sealed class SpecialistControls(string dataFolder, string repositoryKey, LandedWork landedWork)
{
    private readonly SpecialistActivations _activations = new(dataFolder);

    public SpecialistControlState Look(IRepository repository, string name) =>
        _activations.Holding(repository, name, (standing, _, _) =>
            ((SpecialistActivation?)null, SpecialistControlState.Of(standing, Running(repository, standing.Name))));

    public SpecialistMove Pause(IRepository repository, string name) =>
        Move(repository, name, state => state.Pause, record => record with { Paused = true });

    public SpecialistMove Resume(IRepository repository, string name) =>
        Move(repository, name, state => state.Resume, record => record with { Paused = false });

    /// <summary>Checks again for running work, since some may have begun after the person was asked.</summary>
    public SpecialistMove Archive(IRepository repository, string name) =>
        Move(repository, name, state => state.Archive, record => record with { Archived = true, Active = false });

    public (string? Refusal, SpecialistScan? Scan) Rescan(IRepository repository, string name) =>
        Look(repository, name).Rescan is { } refusal ? (refusal, null) : (null, new SpecialistEvents(dataFolder, landedWork).Rescan(repository, name));

    private SpecialistMove Move(
        IRepository repository, string name, Func<SpecialistControlState, string?> refuse,
        Func<SpecialistActivation, SpecialistActivation> change)
    {
        var refusal = _activations.Holding(repository, name, (standing, record, _) =>
        {
            var why = refuse(SpecialistControlState.Of(standing, Running(repository, standing.Name)));
            return (why is null ? change(record!) : null, why);
        });
        return new(refusal, _activations.Look(repository, name));
    }

    /// <summary>Called under the lock on the activations, so it reads logs and locks and nothing that takes that lock.</summary>
    private SpecialistWork Running(IRepository repository, string name)
    {
        var turn = TaskLock.Driver(SpecialistRoom.Folder(dataFolder, repositoryKey, name)) is not null;
        var archive = TaskArchive.OfMain(repository);
        var tasks = new List<string>();
        foreach (var id in archive.TaskIds().Where(id => archive.DrivenBy(id) is not null))
        {
            try
            {
                var read = archive.Events(id).ReadFrom(0);
                if (read.Problem is not null || TaskState.Fold(read.Events) is not { Outcome: TaskOutcome.Running, Finished: false, GivenUp: false } state
                    || !string.Equals(state.Specialist, name, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var view = TaskView.Build(id, archive.Workflow(id), read.Events) with { DrivenBy = archive.DrivenBy(id) };
                if (!view.WaitsOnAnswers)
                {
                    tasks.Add(state.Address ?? id);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
                // Its next agent step asks for the standing, and so is refused after an archive.
            }
        }

        return new(turn, tasks);
    }
}

/// <summary>A person's act on a Specialist: why it was refused, or null, and how the Specialist stands after it.</summary>
public sealed record SpecialistMove(string? Refusal, SpecialistStanding Standing);

/// <summary>
/// Which Specialists are active on this machine and what was accepted for each, kept in one file in salon's data
/// folder, by the root of the repository's main checkout. Every call reads what is committed and keeps what it
/// withdraws before it answers. <see cref="Activate"/>, <see cref="Confirm"/> and <see cref="Decline"/> are a
/// person's acts, as are those of <see cref="SpecialistControls"/>: no agent is offered them.
/// </summary>
/// <remarks>
/// The lock on the file orders an archive against new work: a turn and a task's driver take their own lock first and
/// read the standing after, so each is either seen by the archive or sees it.
/// </remarks>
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

    /// <summary>
    /// Told of each load of the definitions, opening of the file and taking of its lock in the flow that sets it, so
    /// that a test can count them. Nothing else sets it.
    /// </summary>
    internal static AsyncLocal<Action<SpecialistRead>?> Counting { get; } = new();

    /// <summary>
    /// What gives the committed definitions. It is asked with the lock held, so one that reads through kept answers
    /// must have the head and the branch tips asked of git again then.
    /// </summary>
    internal Func<IRepository, SpecialistSet> Committed { private get; init; } = SpecialistLoader.Load;

    /// <summary>Every Specialist that is committed or has been activated here.</summary>
    public IReadOnlyList<SpecialistStanding> Look(IRepository repository) =>
        Under(repository, (committed, records) => Names(committed, records).Select(name => Standing(name, committed, records)).ToList());

    /// <summary>Every one of them as one look finds it, and whether that look wrote the file.</summary>
    internal (IReadOnlyList<ObservedSpecialist> Specialists, bool Wrote) Observe(IRepository repository)
    {
        var wrote = false;
        var observed = Under(
            repository,
            (committed, records) => Names(committed, records)
                .Select(name => new ObservedSpecialist(
                    Standing(name, committed, records), records.FirstOrDefault(r => Named(r.Name, name)),
                    committed.Loaded.FirstOrDefault(s => Named(s.Definition.Name, name))))
                .ToList(),
            () => wrote = true);
        return (observed, wrote);
    }

    private static IEnumerable<string> Names(SpecialistSet committed, List<SpecialistActivation> records) =>
        committed.Loaded.Select(s => s.Definition.Name)
            .Concat(committed.Broken.Select(b => Path.GetFileNameWithoutExtension(b.Path)))
            .Concat(records.Select(r => r.Name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase);

    public SpecialistStanding Look(IRepository repository, string name) =>
        Under(repository, (committed, records) => Standing(name, committed, records));

    /// <summary>
    /// Those of the named Specialists that are paused, as <see cref="Look(IRepository, string)"/> tells it, for a reader
    /// that writes nothing: it takes no lock. The file is replaced whole, so it is read as before a change or after it.
    /// It is read where none is named too.
    /// </summary>
    /// <exception cref="SalonSetupException">The file cannot be read.</exception>
    public IReadOnlyList<string> Paused(IRepository repository, IEnumerable<string> names)
    {
        var root = Path.GetFullPath(repository.MainRootFolder);
        try
        {
            var records = Read().Where(k => string.Equals(k.Repository, root, PathComparison)).Select(k => k.Activation).ToList();
            return [.. names.Where(name => SpecialistGrants.Standing(name, records.FirstOrDefault(r => Named(r.Name, name)), committed: null, []).Paused)];
        }
        catch (SpecialistActivationException e)
        {
            throw new SalonSetupException(SetupError.ConfigInvalid, e.Message);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new SalonSetupException(SetupError.ConfigInvalid, $"The activations of Specialists at {_path} could not be read: {e.Message}");
        }
    }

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
            var refusal = standing.Archived ? $"{standing.Name} is archived on this machine."
                : standing.Active == activating ? $"{standing.Name} is {(activating ? "already" : "not")} active on this machine."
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
            next = activating
                ? next with { Inbox = SpecialistEvents.Activated(dataFolder, repository, next) }
                : SpecialistEvents.Changed(repository, next, held?.Accepted);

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
    /// changed, what was withdrawn together with the reason that tells of it. The definitions are read under the lock,
    /// so an older reading never replaces a newer one.
    /// </summary>
    private T Under<T>(IRepository repository, Func<SpecialistSet, List<SpecialistActivation>, T> work, Action? writing = null)
    {
        var root = Path.GetFullPath(repository.MainRootFolder);
        try
        {
            Directory.CreateDirectory(dataFolder);
            using var held = Hold();
            var all = Read();
            var others = all.Where(k => !string.Equals(k.Repository, root, PathComparison)).ToList();
            var before = all.Except(others).Select(k => k.Activation).ToList();
            var committed = Committed(repository);
            var records = before
                .Select(r => SpecialistEvents.Changed(
                    repository, SpecialistGrants.Reduced(r, committed.Loaded.FirstOrDefault(s => Named(s.Definition.Name, r.Name))), r.Accepted))
                .ToList();
            var result = work(committed, records);
            if (JsonSerializer.Serialize(records, Json) != JsonSerializer.Serialize(before, Json))
            {
                var document = new Document([.. others, .. records.Select(r => new Kept(root, r))]);
                writing?.Invoke();
                // Dated later than what it replaces: an observation is marked by the file's length and date.
                QueueFiles.Replace(_path, JsonSerializer.Serialize(document, Json) + "\n", later: true);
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
        Counting.Value?.Invoke(SpecialistRead.File);
        string text;
        try
        {
            // A reader without the lock may open it while another process replaces it.
            using var stream = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            text = reader.ReadToEnd();
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return [];
        }

        try
        {
            var list = JsonSerializer.Deserialize<Document>(text, Json)?.Specialists;
            if (list is null || list.Any(k => k is not { Repository.Length: > 0, Activation.Name.Length: > 0 }
                || k.Activation.Accepted is { } a && (a.Definition?.Reads is null || a.Writes is null)
                || k.Activation.Inbox is { } i && (i.Cursor is not { Revision.Length: > 0 } || i.Tasks is null || i.Reasons is null || i.Waits is null
                    || i.Reasons.Any(r => r is not { Matches: not null } || r.Matches.Any(m => m is not { Changed: not null, Pieces: not null }
                   || m.Sample is { } s && (s.Picked is null || s.Summaries is null || s.Paths is null || s.Others is null || s.Others.Any(o => o is null)))))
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
        Counting.Value?.Invoke(SpecialistRead.Lock);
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
