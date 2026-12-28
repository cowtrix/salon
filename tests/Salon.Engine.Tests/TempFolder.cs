namespace Salon.Engine.Tests;

/// <summary>An empty folder of a test's own, which is deleted with everything in it when this is disposed.</summary>
internal sealed class TempFolder : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "salon-tests", "tmp-" + Guid.NewGuid().ToString("N")[..12]);

    public TempFolder() => Directory.CreateDirectory(Path);

    public void Dispose() => Remove(Path);

    /// <summary>
    /// Deletes a folder a test made, read-only files too. One still held after a few tries is left: a test does not fail
    /// for it.
    /// </summary>
    public static void Remove(string folder)
    {
        // A link is deleted as a link: what it points at is not the test's to change.
        var within = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
        for (var tries = 0; tries < 5; tries++)
        {
            try
            {
                foreach (var entry in new DirectoryInfo(folder).EnumerateFileSystemInfos("*", within))
                {
                    if (entry.Attributes.HasFlag(FileAttributes.ReadOnly))
                    {
                        entry.Attributes &= ~FileAttributes.ReadOnly;
                    }
                }

                Directory.Delete(folder, recursive: true);
                return;
            }
            catch (DirectoryNotFoundException)
            {
                return;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Thread.Sleep(100);
            }
        }
    }
}
