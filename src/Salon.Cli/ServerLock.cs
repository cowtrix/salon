using System.Text.Json;
using Salon.Engine;

namespace Salon.Cli;

/// <summary>The server of a data folder, as it wrote itself down once it was listening.</summary>
/// <param name="StartedAt">Tells it from a later process of the same id. Null in a file an earlier build wrote.</param>
internal sealed record ServerOwner(int ProcessId, string Address, string Version, DateTimeOffset? StartedAt = null);

/// <summary>
/// One server per data folder, and so per machine. The lock is a file held open and shared with nobody, which
/// the operating system lets go of when the process ends. The holder is named in a second file.
/// </summary>
internal sealed class ServerLock : IDisposable
{
    public const string LockFile = "serve.lock";
    public const string OwnerFile = "serve.owner";

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private static readonly TimeSpan OwnerWait = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(100);

    private readonly FileStream _held;
    private readonly string _ownerPath;

    private ServerLock(FileStream held, string ownerPath)
    {
        _held = held;
        _ownerPath = ownerPath;
    }

    /// <param name="pause">Sleeps between two tries at a lock that no living server has said it holds.</param>
    public static ServerLock Take(string dataFolder, Action<TimeSpan> pause)
    {
        Directory.CreateDirectory(dataFolder);
        var ownerPath = Path.Combine(dataFolder, OwnerFile);
        FileStream? held = null;
        for (var waited = TimeSpan.Zero; held is null; waited += Pause)
        {
            try
            {
                held = new FileStream(Path.Combine(dataFolder, LockFile), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException)
            {
                // A dead server's address refuses nobody: its lock may outlast it by a moment. A new holder writes its
                // address once it is listening, a moment after taking the lock.
                if (ReadOwner(ownerPath) is { } owner && ProcessIdentity.IsAlive(owner.ProcessId, owner.StartedAt))
                {
                    throw new InvalidOperationException(
                        $"salon is already serving at {owner.Address} (process {owner.ProcessId}, version {owner.Version}). Only one server runs on a machine.");
                }

                if (waited >= OwnerWait)
                {
                    throw new InvalidOperationException("Another salon server is starting on this machine, and only one runs at a time. Try again in a moment.");
                }

                pause(Pause);
            }
        }

        try
        {
            // What a server that was killed left behind is not this one's address.
            File.Delete(ownerPath);
        }
        catch
        {
            held.Dispose();
            throw;
        }

        return new ServerLock(held, ownerPath);
    }

    /// <summary>The process of the server that last wrote itself down; null where none did, or it has gone.</summary>
    public static int? Running(string dataFolder) => ReadOwner(Path.Combine(dataFolder, OwnerFile))?.ProcessId;

    /// <summary>The server's process, where one is running on that data folder.</summary>
    public static (int Id, DateTimeOffset? StartedAt)? Serving(string dataFolder) =>
        ReadOwner(Path.Combine(dataFolder, OwnerFile)) is { } owner && ProcessIdentity.IsAlive(owner.ProcessId, owner.StartedAt)
            ? (owner.ProcessId, owner.StartedAt)
            : null;

    /// <summary>Writes down where this server is listening, for a second one to tell its user.</summary>
    public void Announce(string address, string version)
    {
        var pending = _ownerPath + "." + Guid.NewGuid().ToString("N")[..12];
        var owner = new ServerOwner(Environment.ProcessId, address, version, ProcessIdentity.StartOf(Environment.ProcessId));
        File.WriteAllText(pending, JsonSerializer.Serialize(owner, Json));
        File.Move(pending, _ownerPath, overwrite: true);
    }

    public void Dispose()
    {
        try
        {
            File.Delete(_ownerPath);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The next server removes it.
        }

        _held.Dispose();
    }

    private static ServerOwner? ReadOwner(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return JsonSerializer.Deserialize<ServerOwner>(stream, Json) is { Address.Length: > 0 } owner ? owner : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }
}
