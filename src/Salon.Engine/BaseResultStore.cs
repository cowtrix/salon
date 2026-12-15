using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// What a check failed in on a base commit, kept for the machine in salon's data folder for <see cref="KeptFor"/> and
/// changed under the queue's lock. A file that cannot be read or understood is left as it is, and the base is run again.
/// </summary>
internal sealed class BaseResultStore(string dataFolder, TimeProvider time)
{
    public const string FileName = "base-results.json";

    /// <summary>An outside advisory can appear on an unchanged commit, so a result is not believed for long.</summary>
    public static readonly TimeSpan KeptFor = TimeSpan.FromHours(1);

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private string FilePath => Path.Combine(dataFolder, FileName);

    /// <summary>The failures kept, none where the base passed; null where no result is kept.</summary>
    public IReadOnlyList<NamedFailure>? Of(string repositoryRoot, string check, string command, string commit)
    {
        try
        {
            var repository = Driver.RepositoryKey(repositoryRoot);
            return Read().LastOrDefault(r => r.Repository == repository && r.Check == check && r.Command == command && r.Commit == commit && Fresh(r))?.Failures;
        }
        catch (Exception e) when (Unusable(e))
        {
            return null;
        }
    }

    public void Keep(string repositoryRoot, string check, string command, string commit, IReadOnlyList<NamedFailure> failures)
    {
        try
        {
            var result = new Result(Driver.RepositoryKey(repositoryRoot), check, command, commit, time.GetUtcNow(), failures);
            Directory.CreateDirectory(dataFolder);
            using var held = QueueFiles.Hold(dataFolder, $"Another salon is changing {FilePath}.");
            List<Result> kept = [.. Read().Where(Fresh), result];
            QueueFiles.Replace(FilePath, JsonSerializer.Serialize(new Document(kept), Json) + "\n");
        }
        catch (Exception e) when (Unusable(e))
        {
        }
    }

    private bool Fresh(Result result) => time.GetUtcNow() - result.At <= KeptFor;

    private static bool Unusable(Exception e) =>
        e is IOException or UnauthorizedAccessException or JsonException or ResourceQueueException or ArgumentException or NotSupportedException;

    private List<Result> Read()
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

        var results = JsonSerializer.Deserialize<Document>(text, Json)?.Results;
        return results is null || results.Any(r => r is not { Repository: not null, Check: not null, Command: not null, Commit: not null, Failures: not null }
                || r.Failures.Any(f => f is not { Key: not null, Text: not null }))
            ? throw new JsonException($"{FilePath} cannot be understood.")
            : results;
    }

    private sealed record Result(string Repository, string Check, string Command, string Commit, DateTimeOffset At, IReadOnlyList<NamedFailure> Failures);

    private sealed record Document(List<Result>? Results);
}
