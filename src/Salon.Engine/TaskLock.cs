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

    /// <summary>There while a driver works on the task, and left behind by one that did not finish.</summary>
    private const string DrivingFile = "task.driving";

    /// <summary>There where an abort set out to end the holder, so that a holder found gone is not taken to have died.</summary>
    private const string AbortingFile = "task.aborting";

    private readonly FileStream _held;
    private readonly string _ownerPath;
    private readonly string _drivingPath;

    private TaskLock(FileStream held, string ownerPath, string drivingPath)
    {
        _held = held;
        _ownerPath = ownerPath;
        _drivingPath = drivingPath;
    }

    /// <summary>Whether a driver began to work on the task and did not finish.</summary>
    public bool Unfinished => File.Exists(_drivingPath);

    /// <summary>Whether an abort set out to end the last to drive the task.</summary>
    public bool Aborted => Aborting(Path.GetDirectoryName(_drivingPath)!);

    public void BeginDriving()
    {
        ForgetAborting(Path.GetDirectoryName(_drivingPath)!);
        File.WriteAllText(_drivingPath, "");
    }

    public void EndDriving()
    {
        Delete(_drivingPath);
        ForgetAborting(Path.GetDirectoryName(_drivingPath)!);
    }

    public static void MarkAborting(string directory) => File.WriteAllText(Path.Combine(directory, AbortingFile), "");

    public static bool Aborting(string directory) => File.Exists(Path.Combine(directory, AbortingFile));

    public static void ForgetAborting(string directory)
    {
        if (Aborting(directory))
        {
            Delete(Path.Combine(directory, AbortingFile));
        }
    }

    /// <summary>How often <see cref="Take"/> looks again where no living driver is written down, 50 ms apart.</summary>
    private const int Looks = 100;

    /// <summary>
    /// The lock alone, for writing the task's record: it names no driver and leaves the owner file and the marks as
    /// they are. Null where it is not free.
    /// </summary>
    internal static IDisposable? TryTakeForRecord(string taskDirectory)
    {
        try
        {
            return Open(taskDirectory);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static FileStream Open(string taskDirectory) =>
        new(Path.Combine(taskDirectory, LockFile), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

    public static TaskLock Take(string taskDirectory, string taskId)
    {
        FileStream held;
        for (var look = 0; ; look++)
        {
            try
            {
                held = Open(taskDirectory);
                break;
            }
            catch (IOException)
            {
                // Held with no living driver written down: by a driver about to write its name, or by one who writes
                // the record and writes none. A dead driver's name may be left beside the latter.
                var owner = ReadOwner(taskDirectory);
                if (look < Looks && (owner is null || !ProcessIdentity.IsAlive(owner.ProcessId, owner.StartedAt)))
                {
                    Thread.Sleep(50);
                    continue;
                }

                var by = owner switch
                {
                    { StartedAt: { } since } => $"process {owner.ProcessId} since {since.ToLocalTime():yyyy-MM-dd HH:mm:ss}",
                    not null => $"process {owner.ProcessId}",
                    null => "another process",
                };
                throw new SalonSetupException(SetupError.TaskBusy, $"Task '{taskId}' is being driven by {by}.");
            }
        }

        var ownerPath = Path.Combine(taskDirectory, OwnerFile);
        try
        {
            using var process = Process.GetCurrentProcess();
            var owner = new TaskOwner(process.Id, ProcessIdentity.StartOf(process));
            File.WriteAllText(ownerPath, JsonSerializer.Serialize(owner, Json));
        }
        catch
        {
            held.Dispose();
            throw;
        }

        return new TaskLock(held, ownerPath, Path.Combine(taskDirectory, DrivingFile));
    }

    /// <summary>The process that holds the task, or null when the one written down is gone or nothing is written.</summary>
    public static TaskOwner? Driver(string taskDirectory)
    {
        if (ReadOwner(taskDirectory) is not { } owner)
        {
            return null;
        }

        return ProcessIdentity.IsAlive(owner.ProcessId, owner.StartedAt) ? owner : null;
    }

    /// <summary>
    /// Whether the process that drove the task has certainly ended. False where it runs, and where that cannot be
    /// told: unlike <see cref="Driver"/>, a look that fails says nothing.
    /// </summary>
    public static bool DriverGone(string taskDirectory)
    {
        if (File.Exists(Path.Combine(taskDirectory, OwnerFile))
            && (ReadOwner(taskDirectory) is not { } owner || ProcessIdentity.IsAlive(owner.ProcessId, owner.StartedAt)))
        {
            return false;
        }

        // IsAlive is also false for a process it may not look at. Only a lock that can be taken says nothing holds the task.
        try
        {
            using var free = new FileStream(Path.Combine(taskDirectory, LockFile), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public bool Released { get; private set; }

    /// <summary>Lets the task go. A second call does nothing: by then the owner file may be another holder's.</summary>
    public void Dispose()
    {
        if (Released)
        {
            return;
        }

        Released = true;
        Delete(_ownerPath);

        // The lock file stays: deleting it would let two later drivers each hold a different file of that name.
        _held.Dispose();
    }

    private static void Delete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Something has it open. The next holder writes over an owner; a mark left says once too often that a driver died.
        }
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
