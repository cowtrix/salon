using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// What the recent runs of each kind of command in each repository were measured to take, kept for the machine in
/// salon's data folder beside the queue, and changed under the queue's lock. Only as many runs are kept as
/// <see cref="ClaimEstimate"/> weighs, and of the selections of tests only the <see cref="SelectionsKept"/> run last.
/// An installed salon of another version reads and writes the same file.
/// </summary>
public sealed class CommandRuns(string dataFolder)
{
    public const string FileName = "command-runs.json";

    /// <summary>The most selections of tests whose runs are kept for one repository.</summary>
    public const int SelectionsKept = 100;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public string FilePath { get; } = Path.Combine(dataFolder, FileName);

    /// <summary>The runs kept of a kind of command in a repository, oldest first. Takes no lock.</summary>
    public IReadOnlyList<MeasuredRun> Of(string repositoryRoot, string kind) =>
        Runs(ReadDocument(), repositoryRoot, kind).Select(r => new MeasuredRun(r.PeakMemoryMb, r.ProcessorMs, r.DurationMs)).ToList();

    /// <summary>Adds a run of a kind of command in a repository, and lets the oldest go past what is weighed.</summary>
    public void Record(string repositoryRoot, string kind, MeasuredRun run)
    {
        try
        {
            Directory.CreateDirectory(dataFolder);
            using var held = QueueFiles.Hold(dataFolder, $"Another salon is changing the runs at {FilePath}. Try again.");
            var document = ReadDocument();
            var key = Driver.RepositoryKey(repositoryRoot);
            var repository = document.TryGetValue(key, out var kept) ? kept : document[key] = [];
            var runs = repository.TryGetValue(kind, out var known) ? known : repository[kind] = [];
            runs.Add(new Run(run.PeakMemoryMb, run.ProcessorMs, run.DurationMs));
            runs.RemoveRange(0, Math.Max(0, runs.Count - ClaimEstimate.RunsWeighed));
            if (CommandKinds.IsSelection(kind))
            {
                // The selection just run goes last, so that the first are those run longest ago.
                repository.Remove(kind);
                repository.Add(kind, runs);
                foreach (var old in repository.Keys.Where(CommandKinds.IsSelection).SkipLast(SelectionsKept).ToList())
                {
                    repository.Remove(old);
                }
            }

            QueueFiles.Replace(FilePath, JsonSerializer.Serialize(document, Json) + "\n");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new ResourceQueueException($"The runs at {FilePath} could not be changed: {e.Message}");
        }
    }

    private static List<Run> Runs(Dictionary<string, OrderedDictionary<string, List<Run>>> document, string repositoryRoot, string kind) =>
        document.GetValueOrDefault(Driver.RepositoryKey(repositoryRoot))?.GetValueOrDefault(kind) ?? [];

    private Dictionary<string, OrderedDictionary<string, List<Run>>> ReadDocument()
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
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new ResourceQueueException($"The runs at {FilePath} could not be read: {e.Message}");
        }

        try
        {
            var document = JsonSerializer.Deserialize<Dictionary<string, OrderedDictionary<string, List<Run>>>>(text, Json);
            if (document is null || document.Values.Any(kinds => kinds is null || kinds.Values.Any(runs => runs is null || runs.Any(r => r is null))))
            {
                throw new ResourceQueueException($"The runs at {FilePath} cannot be understood. Mend the file or delete it.");
            }

            return document;
        }
        catch (JsonException e)
        {
            throw new ResourceQueueException($"The runs at {FilePath} cannot be understood: {e.Message} Mend the file or delete it.");
        }
    }

    private sealed record Run(long PeakMemoryMb, long ProcessorMs, long DurationMs);
}
