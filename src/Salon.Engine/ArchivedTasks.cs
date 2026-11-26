using System.Text.Json;

namespace Salon.Engine;

/// <summary>A task left out of every view: the root of its repository's main checkout, and its id.</summary>
public sealed record ArchivedTask(string Repository, string TaskId);

public sealed class ArchivedTasksException(string message) : Exception(message);

/// <summary>
/// Which tasks this machine has archived, kept in one file in salon's data folder. It is a fact about what
/// is shown here, so nothing in any repository is written.
/// </summary>
public sealed class ArchivedTasks(string dataFolder)
{
    public const string FileName = "archived.json";

    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(10);
    private static readonly StringComparison PathComparison =
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public string FilePath { get; } = Path.Combine(dataFolder, FileName);

    /// <summary>Whether a list holds the task of the repository at <paramref name="repository"/>.</summary>
    public static bool Holds(IEnumerable<ArchivedTask> list, string repository, string taskId) =>
        list.Any(a => a.TaskId == taskId && string.Equals(a.Repository, repository, PathComparison));

    /// <summary>The list, empty when there is no file yet.</summary>
    public IReadOnlyList<ArchivedTask> Read()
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
            throw new ArchivedTasksException($"The list of archived tasks at {FilePath} could not be read: {e.Message}");
        }

        try
        {
            var list = JsonSerializer.Deserialize<Document>(text, Json)?.Archived;
            if (list is null || list.Any(a => a is not { Repository.Length: > 0, TaskId.Length: > 0 }))
            {
                throw new ArchivedTasksException($"The list of archived tasks at {FilePath} cannot be understood. Mend it or delete it.");
            }

            return list;
        }
        catch (JsonException e)
        {
            throw new ArchivedTasksException($"The list of archived tasks at {FilePath} cannot be understood: {e.Message} Mend it or delete it.");
        }
    }

    /// <summary>Archives a task or brings it back. Returns whether the list changed.</summary>
    public bool Set(string repository, string taskId, bool archived)
    {
        try
        {
            Directory.CreateDirectory(dataFolder);
            using var held = Hold();
            var list = Read().ToList();
            var had = Holds(list, repository, taskId);
            if (had == archived)
            {
                return false;
            }

            if (archived)
            {
                list.Add(new ArchivedTask(repository, taskId));
            }
            else
            {
                list.RemoveAll(a => Holds([a], repository, taskId));
            }

            Write(list);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new ArchivedTasksException($"The list of archived tasks at {FilePath} could not be changed: {e.Message}");
        }
    }

    private FileStream Hold()
    {
        var path = Path.Combine(dataFolder, "archived.lock");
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
            catch (IOException)
            {
                throw new ArchivedTasksException($"Another salon is changing the list of archived tasks at {FilePath}. Try again.");
            }
            catch (UnauthorizedAccessException e)
            {
                throw new ArchivedTasksException($"The list of archived tasks at {FilePath} cannot be changed: {e.Message}");
            }
        }
    }

    private void Write(List<ArchivedTask> list)
    {
        var pending = FilePath + "." + Guid.NewGuid().ToString("N")[..12];
        try
        {
            File.WriteAllText(pending, JsonSerializer.Serialize(new Document(list), Json) + "\n");
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    File.Move(pending, FilePath, overwrite: true);
                    return;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException && attempt < 40)
                {
                    // A reader has the file open for a moment.
                    Thread.Sleep(50);
                }
            }
        }
        finally
        {
            File.Delete(pending);
        }
    }

    private sealed record Document(List<ArchivedTask>? Archived);
}
