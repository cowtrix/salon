namespace Salon.Engine;

/// <summary>Deleting a folder an agent may have written in.</summary>
internal static class Folders
{
    /// <summary>
    /// Deletes a directory salon is done with. One a process still holds a file in, such as a test run that outlived
    /// its step, is left where it is: false is returned, and the next sweep of the task's worktrees takes it.
    /// </summary>
    public static bool Discard(string path, TimeSpan? wait = null)
    {
        var until = DateTime.UtcNow + (wait ?? TimeSpan.FromSeconds(3));
        while (true)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    DeleteDirectory(path);
                }

                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                if (DateTime.UtcNow >= until)
                {
                    return false;
                }

                Thread.Sleep(100);
            }
        }
    }

    /// <summary>Links are removed, never followed.</summary>
    public static void DeleteDirectory(string path)
    {
        var directory = new DirectoryInfo(path);
        if (!directory.Attributes.HasFlag(FileAttributes.ReparsePoint))
        {
            foreach (var entry in directory.EnumerateFileSystemInfos())
            {
                if (entry is DirectoryInfo)
                {
                    DeleteDirectory(entry.FullName);
                }
                else
                {
                    if (!entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    {
                        entry.Attributes = FileAttributes.Normal;
                    }

                    entry.Delete();
                }
            }
        }

        directory.Attributes &= ~FileAttributes.ReadOnly;
        directory.Delete();
    }
}
