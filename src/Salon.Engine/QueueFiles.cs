using System.Text;

namespace Salon.Engine;

/// <summary>
/// The lock and the write shared by the files of the machine's queue: <see cref="ResourceQueue"/>'s,
/// <see cref="CommandRuns"/>'s, <see cref="UnchangedPassStore"/>'s and <see cref="CheckTurn"/>'s, which are changed
/// under one lock.
/// </summary>
internal static class QueueFiles
{
    /// <summary>Takes the queue's lock in <paramref name="dataFolder"/>; <paramref name="busy"/> is the message where another holds it too long.</summary>
    /// <param name="wait">How long to try for; <see cref="ResourceQueue.LockWait"/> where null.</param>
    public static FileStream Hold(string dataFolder, string busy, TimeSpan? wait = null)
    {
        var path = Path.Combine(dataFolder, ResourceQueue.LockFileName);
        var most = wait ?? ResourceQueue.LockWait;
        for (var waited = TimeSpan.Zero; ; waited += ResourceQueue.LockRetry)
        {
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (waited < most)
            {
                Thread.Sleep(ResourceQueue.LockRetry);
            }
            catch (IOException)
            {
                throw new ResourceQueueBusyException(busy);
            }
            catch (UnauthorizedAccessException) when (waited < most)
            {
                // On Windows a file being deleted or replaced refuses for a moment.
                Thread.Sleep(ResourceQueue.LockRetry);
            }
        }
    }

    /// <summary>
    /// Makes a change that must not be lost, such as letting go, however long the lock stays busy. A holder's
    /// lock goes with its process, so the wait ends.
    /// </summary>
    public static T Patiently<T>(Func<T> change)
    {
        while (true)
        {
            try
            {
                return change();
            }
            catch (ResourceQueueBusyException)
            {
                Thread.Sleep(ResourceQueue.LockRetry);
            }
        }
    }

    /// <summary>The text of one of the queue's files; null where there is none, or where it holds nothing but 0x00 bytes.</summary>
    public static string? Read(string path)
    {
        try
        {
            // Another process may be replacing the file at this moment.
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var content = new MemoryStream();
            stream.CopyTo(content);

            // A write lost to a sudden stop leaves only zeros: nothing to recover, and the commands counted ended with the machine.
            if (content.Length > 0 && !content.GetBuffer().AsSpan(0, (int)content.Length).ContainsAnyExcept((byte)0))
            {
                return null;
            }

            content.Position = 0;
            using var reader = new StreamReader(content);
            return reader.ReadToEnd();
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    /// <summary>Replaces a file whole, by writing beside it and moving, so a reader sees the old or the new.</summary>
    /// <param name="later">
    /// Dates the new file at least 100 ns after the one it replaces, though the clock has not moved. A file system
    /// that rounds times more coarsely may still give both one date. The caller holds a lock against other writers.
    /// </param>
    public static void Replace(string path, string text, bool later = false)
    {
        var pending = path + "." + Guid.NewGuid().ToString("N")[..12];
        try
        {
            // On disk before the move, or a sudden stop can leave the moved file as zeros.
            using (var stream = new FileStream(pending, FileMode.CreateNew, FileAccess.Write))
            {
                stream.Write(Encoding.UTF8.GetBytes(text));
                stream.Flush(flushToDisk: true);
            }

            if (later && File.Exists(path) && File.GetLastWriteTimeUtc(path) is var replaced && File.GetLastWriteTimeUtc(pending) <= replaced)
            {
                File.SetLastWriteTimeUtc(pending, replaced.AddTicks(1));
            }

            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    File.Move(pending, path, overwrite: true);
                    return;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException && attempt < 40)
                {
                    // A reader has the file open for a moment.
                    Thread.Sleep(25);
                }
            }
        }
        finally
        {
            File.Delete(pending);
        }
    }
}
