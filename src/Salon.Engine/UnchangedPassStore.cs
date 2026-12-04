using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// The tests that failed a check and passed unchanged, kept for the machine in salon's data folder and changed under
/// the queue's lock, the repository of each named by <see cref="Driver.RepositoryKey"/>. It is a record beside the
/// checks: no failure to read or write it reaches them. A file that cannot be understood is left as it is.
/// </summary>
public sealed class UnchangedPassStore(string dataFolder)
{
    public const string FileName = "passed-unchanged.json";

    /// <summary>The most entries kept; the oldest go first.</summary>
    public const int MostKept = 5000;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public string FilePath { get; } = Path.Combine(dataFolder, FileName);

    /// <summary>Adds an entry for each test. Never throws for a store that cannot be read or written: the entries are then lost.</summary>
    /// <param name="dataFolder">Null where salon has none, and nothing is kept.</param>
    internal static void Keep(string? dataFolder, string repositoryRoot, string check, IReadOnlyList<string> tests, string commit, string? taskId, TimeProvider time)
    {
        if (dataFolder is null || tests.Count == 0)
        {
            return;
        }

        try
        {
            var repository = Driver.RepositoryKey(repositoryRoot);
            var at = time.GetUtcNow();
            new UnchangedPassStore(dataFolder).Add(tests.Select(test => new UnchangedPass(repository, check, test, commit, at, taskId)));
        }
        catch (Exception e) when (Unusable(e))
        {
        }
    }

    /// <summary>The entries of one repository, oldest first; null where the store cannot be read or understood.</summary>
    public IReadOnlyList<UnchangedPass>? Of(string repositoryRoot) => Of([new(repositoryRoot, repositoryRoot)]);

    /// <summary>The entries of several repositories, each named as the key of its root; null where the store cannot be read or understood.</summary>
    public IReadOnlyList<UnchangedPass>? Of(IReadOnlyList<KeyValuePair<string, string>> roots)
    {
        try
        {
            var names = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (name, root) in roots)
            {
                names.TryAdd(Driver.RepositoryKey(root), name);
            }

            return [.. Read().Where(pass => names.ContainsKey(pass.Repository)).Select(pass => pass with { Repository = names[pass.Repository] })];
        }
        catch (Exception e) when (Unusable(e))
        {
            return null;
        }
    }

    private static bool Unusable(Exception e) =>
        e is IOException or UnauthorizedAccessException or JsonException or ResourceQueueException or ArgumentException or NotSupportedException;

    private void Add(IEnumerable<UnchangedPass> passes)
    {
        Directory.CreateDirectory(dataFolder);
        using var held = QueueFiles.Hold(dataFolder, $"Another salon is changing {FilePath}.");
        List<UnchangedPass> kept = [.. Read(), .. passes];
        kept.RemoveRange(0, Math.Max(0, kept.Count - MostKept));
        QueueFiles.Replace(FilePath, JsonSerializer.Serialize(new Document(kept), Json) + "\n");
    }

    private List<UnchangedPass> Read()
    {
        string text;
        try
        {
            // Another process may be replacing the file at this moment.
            using var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            text = reader.ReadToEnd();
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return [];
        }

        var passes = JsonSerializer.Deserialize<Document>(text, Json)?.Passes;
        return passes is null || passes.Any(p => p is not { Repository.Length: > 0, Check.Length: > 0, Test.Length: > 0, Commit.Length: > 0 })
            ? throw new JsonException($"{FilePath} cannot be understood.")
            : passes;
    }

    private sealed record Document(List<UnchangedPass>? Passes);
}
