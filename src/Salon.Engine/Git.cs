using System.Diagnostics;
using System.Text;

namespace Salon.Engine;

public sealed class GitException(string message) : Exception(message);

internal sealed record ProcessResult(int ExitCode, string Output);

internal static class Processes
{
    public static ProcessResult Run(
        string fileName,
        IEnumerable<string> arguments,
        string workingDirectory,
        IReadOnlyDictionary<string, string>? environment = null)
    {
        var info = NewStartInfo(fileName, workingDirectory);
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        foreach (var (key, value) in environment ?? new Dictionary<string, string>())
        {
            info.Environment[key] = value;
        }

        return Run(info);
    }

    public static ProcessResult RunShell(string commandLine, string workingDirectory) => Run(ShellStartInfo(commandLine, workingDirectory));

    public static ProcessStartInfo ShellStartInfo(string commandLine, string workingDirectory)
    {
        ProcessStartInfo info;
        if (OperatingSystem.IsWindows())
        {
            info = NewStartInfo("cmd.exe", workingDirectory);
            info.Arguments = $"/d /s /c \"{commandLine}\"";
        }
        else
        {
            info = NewStartInfo("/bin/sh", workingDirectory);
            info.ArgumentList.Add("-c");
            info.ArgumentList.Add(commandLine);
        }

        // Every command line salon runs for a project is run for a task's work, so none may do what only the person may.
        info.Environment[Providers.StepMark.Variable] = Providers.StepMark.Value;
        return info;
    }

    private static ProcessStartInfo NewStartInfo(string fileName, string workingDirectory)
    {
        var info = new ProcessStartInfo(fileName)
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

        return info;
    }

    private static ProcessResult Run(ProcessStartInfo info)
    {
        using var process = Process.Start(info) ?? throw new InvalidOperationException($"Could not start '{info.FileName}'.");
        process.StandardInput.Close();
        var stderr = process.StandardError.ReadToEndAsync();
        var stdout = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        var error = stderr.GetAwaiter().GetResult();
        return new ProcessResult(process.ExitCode, error.Length == 0 ? stdout : stdout + error);
    }
}

internal static class Git
{
    public const string AuthorName = "salon";
    public const string AuthorEmail = "salon@localhost";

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

    /// <summary>Deletes a directory an agent may have written in. Links are removed, never followed.</summary>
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
