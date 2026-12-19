using Salon.Core;

namespace Salon.Engine;

/// <summary>Reads the one file a trial names, and nothing else.</summary>
public static class TrialFile
{
    /// <param name="path">The file, already resolved from the working directory.</param>
    public static TrialReading Read(string path)
    {
        byte[] bytes;
        try
        {
            if (Directory.Exists(path))
            {
                return Refused(path, "is a folder, not a file");
            }

            bytes = File.ReadAllBytes(path);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return Refused(path, "there is no such file");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return Refused(path, $"could not be read: {e.Message}");
        }

        return TrialDocument.Parse(bytes, path);
    }

    private static TrialReading Refused(string path, string problem) => new(null, new(path, null, problem));
}
