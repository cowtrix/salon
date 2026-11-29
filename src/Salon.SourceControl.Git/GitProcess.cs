using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Salon.SourceControl;

/// <summary>What a run of git said. <see cref="Output"/> is standard output with standard error after it; <see cref="Stdout"/> is the first alone.</summary>
internal sealed record GitResult(int ExitCode, string Output, string Stdout);

/// <summary>
/// Starts the <c>git</c> executable: an argument list, no shell, standard input closed, output read.
/// <paramref name="intercept"/> is for tests: it may answer a call itself, and answers null to let git have it.
/// </summary>
internal sealed class GitProcess(Func<IReadOnlyList<string>, GitResult?>? intercept = null)
{
    public GitResult Run(IReadOnlyList<string> arguments, string workingDirectory, IReadOnlyDictionary<string, string>? environment = null)
    {
        if (intercept?.Invoke(arguments) is { } answered)
        {
            return answered;
        }

        var info = new ProcessStartInfo("git")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        // Inherited values would point git at some other repository or index.
        foreach (var name in new[] { "GIT_DIR", "GIT_WORK_TREE", "GIT_INDEX_FILE" })
        {
            info.Environment.Remove(name);
        }

        // Salon's own switches, such as the one that lets its tests spend money, are not for a project's commands.
        foreach (var name in info.Environment.Keys.Where(k => k.StartsWith("SALON_", StringComparison.OrdinalIgnoreCase)).ToList())
        {
            info.Environment.Remove(name);
        }

        foreach (var (key, value) in environment ?? new Dictionary<string, string>())
        {
            info.Environment[key] = value;
        }

        try
        {
            using var process = Process.Start(info) ?? throw new SourceControlException("Could not start 'git'.");
            process.StandardInput.Close();
            var stderr = process.StandardError.ReadToEndAsync();
            var stdout = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            var error = stderr.GetAwaiter().GetResult();
            return new GitResult(process.ExitCode, error.Length == 0 ? stdout : stdout + error, stdout);
        }
        catch (Win32Exception e)
        {
            throw new SourceControlException($"Could not start 'git' in '{workingDirectory}': {e.Message}");
        }
    }
}

/// <summary>Deleting a folder an agent may have written in, by salon and never through a link.</summary>
internal static class Folders
{
    /// <summary>
    /// Deletes a directory salon is done with. One a process still holds a file in is left where it is: false is returned.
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
