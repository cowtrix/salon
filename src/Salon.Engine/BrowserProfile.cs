using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Salon.Engine;

/// <summary>
/// The record of a browser's profile folder, by which a later start finds one that was left behind. The records of
/// all of a user's processes lie in one folder, whatever folders the profiles are in. A record is held open, to the
/// exclusion of all others, by the process that made it, so one that can be opened has lost its owner, whatever has
/// become of that process's id. It names the profile and then the browser's process. The profile holds a file naming
/// the record, without which nothing in it is removed.
/// </summary>
internal sealed class BrowserProfile
{
    internal const string Mark = "salon-browser";

    /// <summary>How old a record that names nothing must be before it is taken for one that never will.</summary>
    private static readonly TimeSpan Unwritten = TimeSpan.FromHours(1);

    private readonly string _folder;
    private readonly FileStream _record;

    private BrowserProfile(string folder, FileStream record) => (_folder, _record) = (folder, record);

    private static string Records => Path.Combine(Path.GetTempPath(), OperatingSystem.IsWindows() ? "salon-browsers" : $"salon-browsers-{Environment.UserName}");

    /// <summary>Makes the folder and records it. Null where it cannot be recorded; the browser can run either way.</summary>
    internal static BrowserProfile? Make(string folder)
    {
        FileStream? record = null;
        try
        {
            Directory.CreateDirectory(Records);
            var id = Guid.NewGuid().ToString("N");
            record = new FileStream(Path.Combine(Records, id), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
            var made = new BrowserProfile(Path.GetFullPath(folder), record);
            made.Write(made._folder);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, Mark), id);
            return made;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            record?.Dispose();
            return null;
        }
    }

    internal void Started(Process browser)
    {
        try
        {
            Write(string.Create(CultureInfo.InvariantCulture, $"{browser.Id} {ProcessIdentity.StartOf(browser)?.UtcTicks ?? 0}"));
        }
        catch (IOException)
        {
        }
    }

    /// <summary>Removes the folder, once its browser has ended. Where it cannot be, a later start tries again.</summary>
    internal async Task DiscardAsync()
    {
        var removed = await RemoveAsync(_folder, Path.GetFileName(_record.Name));
        await _record.DisposeAsync();
        if (removed)
        {
            Forget(_record.Name);
        }
    }

    /// <summary>Removes the profiles whose owner and browser are both gone.</summary>
    internal static async Task RemoveLeftAsync()
    {
        string[] records;
        try
        {
            records = Directory.Exists(Records) ? Directory.GetFiles(Records) : [];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return;
        }

        foreach (var path in records)
        {
            var done = false;
            try
            {
                await using var record = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                using var reader = new StreamReader(record, Encoding.UTF8, leaveOpen: true);
                // Only a line that was ended was written whole.
                var lines = (await reader.ReadToEndAsync()).Split('\n')[..^1];
                if (lines.Length == 0)
                {
                    done = DateTime.UtcNow - File.GetLastWriteTimeUtc(path) > Unwritten;
                }
                else if (!Runs(lines.ElementAtOrDefault(1)))
                {
                    done = await RemoveAsync(lines[0], Path.GetFileName(path));
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                // Its owner holds it, or it has just been removed.
            }

            if (done)
            {
                Forget(path);
            }
        }
    }

    /// <param name="browser">The line of a record that names the browser's process, where it was written.</param>
    private static bool Runs(string? browser) =>
        browser?.Split(' ') is [var id, var ticks]
        && int.TryParse(id, CultureInfo.InvariantCulture, out var process)
        && long.TryParse(ticks, CultureInfo.InvariantCulture, out var started)
        && ProcessIdentity.IsAlive(process, started == 0 ? null : new DateTimeOffset(started, TimeSpan.Zero));

    /// <summary>True once nothing of the record's is left: the folder is gone, or is not the one the record was made for.</summary>
    private static async Task<bool> RemoveAsync(string folder, string id)
    {
        // A browser that has just ended may hold a file of its profile a moment longer.
        for (var attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                if (!Directory.Exists(folder))
                {
                    return true;
                }

                var mark = Path.Combine(folder, Mark);
                if (!File.Exists(mark))
                {
                    if (!Directory.EnumerateFileSystemEntries(folder).Any())
                    {
                        Directory.Delete(folder);
                    }

                    return true;
                }

                if (await File.ReadAllTextAsync(mark) != id)
                {
                    return true;
                }

                // The mark goes last, so that a folder removed only in part is still known.
                foreach (var entry in new DirectoryInfo(folder).GetFileSystemInfos().Where(entry => entry.Name != Mark))
                {
                    if (entry is DirectoryInfo directory)
                    {
                        directory.Delete(recursive: true);
                    }
                    else
                    {
                        entry.Delete();
                    }
                }

                File.Delete(mark);
                Directory.Delete(folder);
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                await Task.Delay(200, CancellationToken.None);
            }
        }

        return false;
    }

    private static void Forget(string record)
    {
        try
        {
            File.Delete(record);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    private void Write(string line)
    {
        _record.Write(Encoding.UTF8.GetBytes(line + "\n"));
        _record.Flush();
    }
}
