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

    /// <summary>Records a node's own pause. Returns whether it was not paused before.</summary>
    /// <exception cref="ArgumentException">The node is a Specialist.</exception>
    bool Pause(IRepository repository, PauseNode node);

    /// <summary>
    /// Lifts a node's own pause and no other. Returns whether it was paused. It does not ask whether a parent holds the
    /// node: <see cref="PauseHolds.ResumeRefusal"/> does.
    /// </summary>
    /// <exception cref="ArgumentException">The node is a Specialist.</exception>
    bool Resume(IRepository repository, PauseNode node);
}

/// <summary>The pauses kept in a data folder.</summary>
public delegate IPauses PausesMaker(string dataFolder);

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
            ? activations.Look(repository, node.Name).Paused
            : here.Contains(node));
    }

    public IReadOnlyList<PauseNode> Recorded(IRepository repository)
    {
        var root = Root(repository);
        return [.. Read().Where(k => string.Equals(k.Repository, root, PathComparison)).Select(k => new PauseNode(k.Kind, k.Name))];
    }

    public bool Pause(IRepository repository, PauseNode node) => Set(repository, node, paused: true);

    public bool Resume(IRepository repository, PauseNode node) => Set(repository, node, paused: false);

    private bool Set(IRepository repository, PauseNode node, bool paused)
    {
        if (node.Kind == PauseKind.Specialist)
        {
            throw new ArgumentException("A Specialist's pause is kept with its activation.", nameof(node));
        }

        var root = Root(repository);
        try
        {
            Directory.CreateDirectory(dataFolder);
            using var held = Hold();
            var all = Read().ToList();
            bool Same(Kept k) => string.Equals(k.Repository, root, PathComparison) && node.Equals(new PauseNode(k.Kind, k.Name));
            if (all.Exists(Same) == paused)
            {
                return false;
            }

            if (paused)
            {
                all.Add(new Kept(root, node.Kind, node.Name));
            }
            else
            {
                all.RemoveAll(Same);
            }

            QueueFiles.Replace(_path, JsonSerializer.Serialize(new Document(all), Json) + "\n");
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw Failed($"The pauses at {_path} could not be changed: {e.Message}");
        }
    }

    private static string Root(IRepository repository) => Path.GetFullPath(repository.MainRootFolder);

    private static SalonSetupException Failed(string message) => new(SetupError.ConfigInvalid, message);

    private IReadOnlyList<Kept> Read()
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
            return [];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw Failed($"The pauses at {_path} could not be read: {e.Message}");
        }

        try
        {
            var list = JsonSerializer.Deserialize<Document>(text, Json)?.Paused;
            if (list is null || list.Any(k => k is not { Repository.Length: > 0, Name: not null }
                || !Enum.IsDefined(k.Kind) || k.Kind == PauseKind.Specialist
                || (k.Name.Length == 0) != (k.Kind is PauseKind.Repository or PauseKind.Desk)))
            {
                throw Failed($"The pauses at {_path} cannot be understood. Mend the file or delete it.");
            }

            return list;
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

    private sealed record Document(List<Kept>? Paused);
}
