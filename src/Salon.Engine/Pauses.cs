using System.Text.Json;
using System.Text.Json.Serialization;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// The pauses of this machine (SAL-CN-15), by the root of a repository's main checkout. A Specialist's pause is the
/// <see cref="SpecialistActivation.Paused"/> of its activation and is moved by <see cref="SpecialistControls"/>.
/// </summary>
/// <remarks>
/// Where what is kept cannot be read, every call throws a <see cref="SalonSetupException"/> that says to mend the
/// file: it is never taken to mean that nothing is paused.
/// </remarks>
public interface IPauses
{
    /// <summary>What holds a node now.</summary>
    PauseHolds Look(IRepository repository, PauseSubject subject);

    /// <summary>Every node recorded as paused, but no Specialist, whose pause <see cref="Look"/> tells.</summary>
    IReadOnlyList<PauseNode> Recorded(IRepository repository);

    /// <summary>
    /// Those of the named Specialists that are paused. What keeps their pauses is read where none is named too, so
    /// that damage to it is always told.
    /// </summary>
    IReadOnlyList<PauseNode> PausedSpecialists(IRepository repository, IEnumerable<string> names);

    /// <summary>Records a node's own pause. Returns whether it was not paused before.</summary>
    /// <exception cref="ArgumentException">The node is a Specialist.</exception>
    bool Pause(IRepository repository, PauseNode node);

    /// <summary>
    /// Lifts a node's own pause and no other. Returns whether it was paused. It does not ask whether a parent holds the
    /// node: <see cref="PauseHolds.ResumeRefusal"/> does.
    /// </summary>
    /// <exception cref="ArgumentException">The node is a Specialist.</exception>
    bool Resume(IRepository repository, PauseNode node);

    /// <summary>Records that the node was aborted now. It pauses nothing by itself.</summary>
    void Abort(IRepository repository, PauseNode node);

    /// <summary>What names the node's last abort, different for each; null where it was never aborted.</summary>
    string? Aborted(IRepository repository, PauseNode node);
}

/// <summary>The pauses kept in a data folder.</summary>
public delegate IPauses PausesMaker(string dataFolder);

/// <summary>That a node is held now, and why, as a person is told it.</summary>
/// <param name="Own">The node's own pause holds it.</param>
/// <param name="Parent">A parent's pause does, or what is paused could not be read.</param>
public sealed record PauseHold(string Why, bool Own, bool Parent)
{
    /// <summary>Only the node's own pause holds it, so what waits for a turn of a Desk or an owner goes on without it.</summary>
    public bool Alone => Own && !Parent;

    public static PauseHold? Of(PauseHolds holds)
    {
        if (!holds.Held)
        {
            return null;
        }

        var node = holds.Node.Describe();
        var why = holds.Parents.Count == 0 ? "is paused" : $"is held by {string.Join(" and ", holds.Parents.Select(p => p.Describe()))}, which is paused";
        return new PauseHold($"{char.ToUpperInvariant(node[0])}{node[1..]} {why}.", holds.Own, holds.Parents.Count > 0);
    }

    /// <summary>What holds a node now. It never throws: where the pauses cannot be read the node is held, with the reason.</summary>
    public static PauseHold? At(IPauses pauses, IRepository repository, PauseSubject subject)
    {
        try
        {
            return Of(pauses.Look(repository, subject));
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return Unread(e);
        }
    }

    internal static PauseHold Unread(Exception e) => new(e.Message, Own: false, Parent: true);
}

/// <summary>
/// Whether the nodes of one repository are held now, for one that starts work or gives turns. It never throws:
/// where the pauses cannot be read every node is held, with the reason.
/// </summary>
public sealed class PauseChecks(string repositoryRoot, ISourceControl sourceControl, IPauses pauses, TaskStates tasks)
{
    private IRepository? _repository;

    public PauseHold? On(PauseSubject subject) => Read(() => subject);

    /// <summary>What holds a task, by the plan and the Specialist its log names.</summary>
    public PauseHold? OnTask(string taskId) => Read(() =>
    {
        var state = tasks.Read(taskId);
        return PauseSubject.Task(taskId, state?.Plan, state?.Specialist);
    });

    private PauseHold? Read(Func<PauseSubject> subject)
    {
        try
        {
            _repository ??= SourceRepositories.OpenOrThrow(sourceControl, repositoryRoot);
            return PauseHold.Of(pauses.Look(_repository, subject()));
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return PauseHold.Unread(e);
        }
    }
}

public sealed class PauseChecksFactory(ISourceControl sourceControl, TaskArchiveFactory archives, PausesMaker pauses)
{
    public PauseChecks For(string dataFolder, string repositoryRoot) => For(dataFolder, repositoryRoot, new TaskStates(repositoryRoot, archives));

    public PauseChecks For(string dataFolder, string repositoryRoot, TaskStates tasks) => new(repositoryRoot, sourceControl, pauses(dataFolder), tasks);
}

/// <summary>The pauses of repositories, Desks, plan owners, plans and tasks, kept in one file in salon's data folder.</summary>
public sealed class PauseFile(string dataFolder) : IPauses
{
    public const string FileName = "pauses.json";

    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(10);
    private static readonly StringComparison PathComparison =
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    private readonly string _path = Path.Combine(dataFolder, FileName);

    public PauseHolds Look(IRepository repository, PauseSubject subject)
    {
        var here = Recorded(repository).ToHashSet();
        var activations = new SpecialistActivations(dataFolder);
        return PauseHolds.Of(subject, node => node.Kind == PauseKind.Specialist
            ? activations.Paused(repository, [node.Name]).Count > 0
            : here.Contains(node));
    }

    public IReadOnlyList<PauseNode> PausedSpecialists(IRepository repository, IEnumerable<string> names) =>
        [.. new SpecialistActivations(dataFolder).Paused(repository, names).Select(PauseNode.Specialist)];

    public IReadOnlyList<PauseNode> Recorded(IRepository repository)
    {
        var root = Root(repository);
        return [.. Read().Paused!.Where(k => string.Equals(k.Repository, root, PathComparison)).Select(k => new PauseNode(k.Kind, k.Name))];
    }

    public void Abort(IRepository repository, PauseNode node)
    {
        var root = Root(repository);
        Change(document => document with
        {
            Aborted =
            [
                .. (document.Aborted ?? []).Where(a => !Same(a.Repository, a.Kind, a.Name, root, node)),
                new Stamp(root, node.Kind, node.Name, Guid.NewGuid().ToString("N")),
            ],
        });
    }

    public string? Aborted(IRepository repository, PauseNode node)
    {
        var root = Root(repository);
        return Read().Aborted?.FirstOrDefault(a => Same(a.Repository, a.Kind, a.Name, root, node))?.Id;
    }

    private static bool Same(string repository, PauseKind kind, string name, string root, PauseNode node) =>
        string.Equals(repository, root, PathComparison) && node.Equals(new PauseNode(kind, name));

    public bool Pause(IRepository repository, PauseNode node) => Set(repository, node, paused: true);

    public bool Resume(IRepository repository, PauseNode node) => Set(repository, node, paused: false);

    private bool Set(IRepository repository, PauseNode node, bool paused)
    {
        if (node.Kind == PauseKind.Specialist)
        {
            throw new ArgumentException("A Specialist's pause is kept with its activation.", nameof(node));
        }

        var root = Root(repository);
        return Change(document =>
        {
            var all = (document.Paused ?? []).ToList();
            bool Is(Kept k) => Same(k.Repository, k.Kind, k.Name, root, node);
            if (all.Exists(Is) == paused)
            {
                return null;
            }

            if (paused)
            {
                all.Add(new Kept(root, node.Kind, node.Name));
            }
            else
            {
                all.RemoveAll(Is);
            }

            return document with { Paused = all };
        });
    }

    /// <summary>Writes what <paramref name="change"/> makes of the file, under its lock. False where it gives null, for no change.</summary>
    private bool Change(Func<Document, Document?> change)
    {
        try
        {
            Directory.CreateDirectory(dataFolder);
            using var held = Hold();
            if (change(Read()) is not { } changed)
            {
                return false;
            }

            QueueFiles.Replace(_path, JsonSerializer.Serialize(changed, Json) + "\n");
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw Failed($"The pauses at {_path} could not be changed: {e.Message}");
        }
    }

    private static string Root(IRepository repository) => Path.GetFullPath(repository.MainRootFolder);

    private static SalonSetupException Failed(string message) => new(SetupError.ConfigInvalid, message);

    private Document Read()
    {
        string text;
        try
        {
            // Another process may be replacing the file at this moment.
            using var stream = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            text = reader.ReadToEnd();
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return new Document([], []);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw Failed($"The pauses at {_path} could not be read: {e.Message}");
        }

        try
        {
            var document = JsonSerializer.Deserialize<Document>(text, Json);
            var list = document?.Paused;
            if (list is null || list.Any(k => k is not { Repository.Length: > 0, Name: not null }
                || !Enum.IsDefined(k.Kind) || k.Kind == PauseKind.Specialist
                || (k.Name.Length == 0) != (k.Kind is PauseKind.Repository or PauseKind.Desk)))
            {
                throw Failed($"The pauses at {_path} cannot be understood. Mend the file or delete it.");
            }

            return document!;
        }
        catch (JsonException e)
        {
            throw Failed($"The pauses at {_path} cannot be understood: {e.Message} Mend the file or delete it.");
        }
    }

    private FileStream Hold()
    {
        var path = Path.Combine(dataFolder, "pauses.lock");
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

    // A record, so that what else is true of a pause can be added to it, and a file without that still read.
    private sealed record Kept(string Repository, [property: JsonRequired] PauseKind Kind, string Name);

    /// <summary>The last abort of a node, which a resume leaves: a check under way tells by it that it was aborted.</summary>
    private sealed record Stamp(string Repository, PauseKind Kind, string Name, string Id);

    private sealed record Document(
        List<Kept>? Paused, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] List<Stamp>? Aborted = null);
}
