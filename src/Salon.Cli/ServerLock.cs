using System.Text.Json;

namespace Salon.Cli;

/// <summary>The server of a data folder, as it wrote itself down once it was listening.</summary>
internal sealed record ServerOwner(int ProcessId, string Address, string Version);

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

    private readonly FileStream _held;
    private readonly string _ownerPath;

    private ServerLock(FileStream held, string ownerPath)
    {
        _held = held;
        _ownerPath = ownerPath;
    }

    public static ServerLock Take(string dataFolder)
    {
        Directory.CreateDirectory(dataFolder);
        var ownerPath = Path.Combine(dataFolder, OwnerFile);
        FileStream held;
        try
        {
            held = new FileStream(Path.Combine(dataFolder, LockFile), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException)
        {
            // The holder writes its address once it is listening, a moment after taking the lock.
            var owner = ReadOwner(ownerPath);
            for (var waited = TimeSpan.Zero; owner is null && waited < OwnerWait; waited += TimeSpan.FromMilliseconds(100))
            {
                Thread.Sleep(100);
                owner = ReadOwner(ownerPath);
            }

            throw new InvalidOperationException(owner is null
                ? "Another salon server is starting on this machine, and only one runs at a time. Try again in a moment."
                : $"salon is already serving at {owner.Address} (process {owner.ProcessId}, version {owner.Version}). Only one server runs on a machine.");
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

    /// <summary>Writes down where this server is listening, for a second one to tell its user.</summary>
    public void Announce(string address, string version)
    {
        var pending = _ownerPath + "." + Guid.NewGuid().ToString("N")[..12];
        File.WriteAllText(pending, JsonSerializer.Serialize(new ServerOwner(Environment.ProcessId, address, version), Json));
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
