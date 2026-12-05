namespace Salon.Engine;

/// <summary>
/// The lock and the write shared by the files of the machine's queue: <see cref="ResourceQueue"/>'s,
/// <see cref="CommandRuns"/>'s, <see cref="UnchangedPassStore"/>'s and <see cref="CheckTurn"/>'s, which are changed
/// under one lock.
/// </summary>
internal static class QueueFiles
{
    /// <summary>Takes the queue's lock in <paramref name="dataFolder"/>; <paramref name="busy"/> is the message where another holds it too long.</summary>
    public static FileStream Hold(string dataFolder, string busy)
    {
        var path = Path.Combine(dataFolder, ResourceQueue.LockFileName);
        for (var waited = TimeSpan.Zero; ; waited += ResourceQueue.LockRetry)
        {
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (waited < ResourceQueue.LockWait)
            {
                Thread.Sleep(ResourceQueue.LockRetry);
            }
            catch (IOException)
            {
                throw new ResourceQueueException(busy);
            }
            catch (UnauthorizedAccessException) when (waited < ResourceQueue.LockWait)
            {
                // On Windows a file being deleted or replaced refuses for a moment.
                Thread.Sleep(ResourceQueue.LockRetry);
            }
        }
    }

    /// <summary>Replaces a file whole, by writing beside it and moving, so a reader sees the old or the new.</summary>
    public static void Replace(string path, string text)
    {
        var pending = path + "." + Guid.NewGuid().ToString("N")[..12];
        try
        {
            File.WriteAllText(pending, text);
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
