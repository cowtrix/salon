using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

/// <summary>Whether this process may write task records: one running inside a step may not.</summary>
public delegate bool RecordsWritable();

public sealed class TaskRecordsFactory(TaskArchiveFactory archives, RecordsWritable writable)
{
    public TaskRecords For(string repositoryRoot) => new(archives.For(repositoryRoot), writable());

    /// <summary>As <see cref="For"/>, through an archive already opened.</summary>
    public TaskRecords Over(TaskArchive archive) => new(archive, writable());
}

/// <summary>
/// The one way to read an ended task: from its <c>record.json</c>, or from its log, writing the record for the next
/// reader. The record is written under the task's lock, and <see cref="EventStore.Append"/> removes it before it
/// writes to the log, so it is taken as it stands.
/// </summary>
public sealed class TaskRecords(TaskArchive archive, bool mayWrite)
{
    public const string FileName = "record.json";

    private static readonly ConcurrentDictionary<string, int> Openings = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>How many times a record at or under a folder has been opened to be read.</summary>
    internal static int Opened(string folder)
    {
        folder = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
        return Openings.Where(record => record.Key.StartsWith(folder, StringComparison.OrdinalIgnoreCase)).Sum(record => record.Value);
    }

    /// <summary>
    /// The task's record, or for a task that has none what its log gives in the same form. Null where the log cannot
    /// be read to its end. Moves kept and not yet recorded are the caller's to show (<see cref="TaskView.WithKept"/>).
    /// </summary>
    public TaskRecord? Read(string taskId)
    {
        if (archive.PlainFolder(taskId) is not { } folder)
        {
            return null;
        }

        if (KeptIn(folder) is { } kept)
        {
            return kept;
        }

        var config = Config();
        var made = Made(taskId, folder, config);
        if (made is not { HasEnded: true } || !mayWrite || config is null)
        {
            return made;
        }

        using var held = TaskLock.TryTakeForRecord(folder);
        if (held is null)
        {
            return made;
        }

        // Read again with the lock held, since a line may have been added meanwhile.
        made = Made(taskId, folder, config);
        if (made is { HasEnded: true })
        {
            Write(folder, made);
        }

        return made;
    }

    /// <summary>The record kept of the task, with nothing read of its log and nothing written; null where there is none.</summary>
    public TaskRecord? Kept(string taskId) => Kept(taskId, out _);

    /// <summary>For one that keeps what it makes of the record by the log's stamp.</summary>
    /// <param name="before">As <see cref="TaskListing.Record"/> gives it.</param>
    internal TaskRecord? Kept(string taskId, out (long Length, DateTime Written)? before)
    {
        before = null;
        return archive.PlainFolder(taskId) is { } folder ? KeptIn(folder, out before) : null;
    }

    /// <summary>For a reader that has read an ended task's log itself: writes the record, where this one may write.</summary>
    public void Keep(string taskId)
    {
        if (!mayWrite || archive.PlainFolder(taskId) is not { } folder || KeptIn(folder) is not null)
        {
            return;
        }

        // The log is read once, with the lock held: where another holds it, not at all.
        using var held = TaskLock.TryTakeForRecord(folder);
        if (held is not null)
        {
            WriteHeld(taskId);
        }
    }

    /// <summary>For the holder of the task's lock: writes the record where the task has ended.</summary>
    internal void WriteHeld(string taskId)
    {
        if (mayWrite && archive.PlainFolder(taskId) is { } folder && Config() is { } config && Made(taskId, folder, config) is { HasEnded: true } made)
        {
            Write(folder, made);
        }
    }

    // What the tests said is read with the checks' readers, so no record is made without the configuration.
    private SalonConfig? Config()
    {
        try
        {
            return ConfigLoader.Load(archive.Root);
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    internal static TaskRecord? KeptIn(string folder) => KeptIn(folder, out _);

    /// <param name="before">As <see cref="TaskListing.Record"/> gives it.</param>
    internal static TaskRecord? KeptIn(string folder, out (long Length, DateTime Written)? before) =>
        TaskListing.Record(folder, () => Open(folder), out before);

    private static TaskRecord? Open(string folder)
    {
        var file = new FileInfo(Path.Combine(folder, FileName));
        try
        {
            if (!TaskArchive.IsPlainFile(file))
            {
                return null;
            }

            // Shared so that reading never stops an append from removing it.
            using var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            Openings.AddOrUpdate(file.FullName, 1, (_, count) => count + 1);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return SalonJson.ParseRecord(reader.ReadToEnd());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private TaskRecord? Made(string taskId, string folder, SalonConfig? config)
    {
        try
        {
            if (!TaskArchive.IsPlainFile(new FileInfo(Path.Combine(folder, "workflow.json")))
                || !TaskArchive.IsPlainFile(new FileInfo(Path.Combine(folder, "events.jsonl"))))
            {
                return null;
            }

            var read = archive.Events(taskId).ReadFrom(0);
            return read.Problem is null && read.Events.Count > 0 ? TaskRecord.Of(taskId, archive.Workflow(taskId), read.Events, config) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private static void Write(string folder, TaskRecord record)
    {
        var path = Path.Combine(folder, FileName);
        var temporary = path + ".tmp";
        try
        {
            // Never through a link someone left under the name.
            File.Delete(temporary);
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
            {
                stream.Write(Encoding.UTF8.GetBytes(SalonJson.SerializeRecord(record)));
            }

            File.Move(temporary, path, overwrite: true);
            TaskListing.Forget(folder);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Without it the next reader reads the log and writes it.
        }
    }
}
