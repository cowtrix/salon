using System.Diagnostics;
using System.Text;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>How a project's command line is started.</summary>
internal static class Shell
{
    /// <summary>The shell's start information: its streams redirected, and salon's own environment not passed on.</summary>
    /// <param name="sourceControl">Whose variables are not passed on; git's when none is given.</param>
    public static ProcessStartInfo StartInfo(string commandLine, string workingDirectory, ISourceControl? sourceControl = null)
    {
        var windows = OperatingSystem.IsWindows();
        var info = new ProcessStartInfo(windows ? "cmd.exe" : "/bin/sh")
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
        if (windows)
        {
            info.Arguments = $"/d /s /c \"{commandLine}\"";
        }
        else
        {
            info.ArgumentList.Add("-c");
            info.ArgumentList.Add(commandLine);
        }

        // Inherited values would point the command at some other repository or index.
        foreach (var name in (sourceControl ?? SourceRepositories.Default()).RepositoryVariables)
        {
            info.Environment.Remove(name);
        }

        // Salon's own switches, such as the one that lets its tests spend money, are not for a project's commands.
        foreach (var name in info.Environment.Keys.Where(k => k.StartsWith("SALON_", StringComparison.OrdinalIgnoreCase)).ToList())
        {
            info.Environment.Remove(name);
        }

        // Every command line salon runs for a project is run for a task's work, so none may do what only the person may.
        info.Environment[Providers.StepMark.Variable] = Providers.StepMark.Value;
        return info;
    }
}
