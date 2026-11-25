using System.Diagnostics;
using System.Text.Json;

namespace Salon.Engine;

/// <summary>The process driving a task, as it wrote itself down.</summary>
public sealed record TaskOwner(int ProcessId, DateTimeOffset? StartedAt);

/// <summary>
/// One driver per task. The lock is a file held open and shared with nobody, which the operating system lets go
/// of when the process ends. Nobody else can read a file held that way, so the holder is named in a second file.
/// </summary>
public sealed class TaskLock : IDisposable
{
    public const string LockFile = "task.lock";
    public const string OwnerFile = "task.owner";

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly FileStream _held;
    private readonly string _ownerPath;

    private TaskLock(FileStream held, string ownerPath)
    {
        _held = held;
        _ownerPath = ownerPath;
    }

    public static TaskLock Take(string taskDirectory, string taskId)
    {
        FileStream held;
        try
        {
            held = new FileStream(Path.Combine(taskDirectory, LockFile), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException)
        {
            // The holder writes its name a moment after taking the lock.
            var owner = ReadOwner(taskDirectory);
            for (var attempt = 0; owner is null && attempt < 10; attempt++)
            {
                Thread.Sleep(50);
                owner = ReadOwner(taskDirectory);
            }

            var by = owner switch
            {
                { StartedAt: { } since } => $"process {owner.ProcessId} since {since.ToLocalTime():yyyy-MM-dd HH:mm:ss}",
                not null => $"process {owner.ProcessId}",
                null => "another process",
            };
            throw new SalonSetupException(SetupError.TaskBusy, $"Task '{taskId}' is being driven by {by}.");
        }

        var ownerPath = Path.Combine(taskDirectory, OwnerFile);
        try
        {
            using var process = Process.GetCurrentProcess();
            var owner = new TaskOwner(process.Id, StartOf(process));
            File.WriteAllText(ownerPath, JsonSerializer.Serialize(owner, Json));
        }
        catch
        {
            held.Dispose();
            throw;
        }

        return new TaskLock(held, ownerPath);
    }

    /// <summary>The process that holds the task, or null when the one written down is gone or nothing is written.</summary>
    public static TaskOwner? Driver(string taskDirectory)
    {
        if (ReadOwner(taskDirectory) is not { } owner)
        {
            return null;
        }

        try
        {
            using var process = Process.GetProcessById(owner.ProcessId);

            if (process.HasExited)
            {
                return null;
            }

            // A process id is given out again once its process has ended; the start time tells the two apart.
            return owner.StartedAt is { } written && StartOf(process) is { } started && (started - written).Duration() >= TimeSpan.FromSeconds(1)
                ? null
                : owner;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    /// <summary>Null where the system does not say when a process started.</summary>
    private static DateTimeOffset? StartOf(Process process)
    {
        try
        {
            return new DateTimeOffset(process.StartTime.ToUniversalTime());
        }
        catch (Exception e) when (e is InvalidOperationException or NotSupportedException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    public void Dispose()
    {
        try
        {
            File.Delete(_ownerPath);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // A reader has it open; the next holder writes over it.
        }

        // The lock file stays: deleting it would let two later drivers each hold a different file of that name.
        _held.Dispose();
    }

    private static TaskOwner? ReadOwner(string taskDirectory)
    {
        var path = Path.Combine(taskDirectory, OwnerFile);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return JsonSerializer.Deserialize<TaskOwner>(stream, Json);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }
}
