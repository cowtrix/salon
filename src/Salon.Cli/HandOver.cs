using System.Diagnostics;
using Salon.Install;

namespace Salon.Cli;

internal enum HandOverKind
{
    Stay,
    Hand,
    Refuse,
}

/// <summary>A task stays on the build that started it: an installed build passes the task's commands to that one.</summary>
internal static class HandOver
{
    public const string Dev = "dev";

    /// <summary>
    /// A build of the source tree drives whatever it is asked to, and anything drives a task that names no installed
    /// build. Otherwise the task's own build does, when it is installed.
    /// </summary>
    public static HandOverKind Choose(string own, string? taskVersion, Func<string, bool> installed)
    {
        if (own == Dev || taskVersion is null or Dev || taskVersion == own)
        {
            return HandOverKind.Stay;
        }

        return SalonHome.IsVersionName(taskVersion) && installed(taskVersion) ? HandOverKind.Hand : HandOverKind.Refuse;
    }
}

/// <summary>
/// How salon starts another salon: this build again, as <paramref name="FileName"/> with <paramref name="Leading"/>
/// before the rest, or an installed one.
/// </summary>
internal sealed record OtherSalon(string FileName, IReadOnlyList<string> Leading)
{
    /// <summary>Runs the same command on another installed build and returns what it returned.</summary>
    public int HandTo(string version, string[] args, TextWriter error)
    {
        // Ctrl+C reaches the other build as well, which decides what to do with it.
        Console.CancelKeyPress += (_, e) => e.Cancel = true;

        var info = new ProcessStartInfo(SalonHome.Executable(version)) { UseShellExecute = false };
        foreach (var argument in args)
        {
            info.ArgumentList.Add(argument);
        }

        try
        {
            using var process = Process.Start(info)!;
            process.WaitForExit();
            return process.ExitCode;
        }
        catch (System.ComponentModel.Win32Exception e)
        {
            error.WriteLine($"salon {version} could not be started from {SalonHome.Executable(version)}: {e.Message}");
            return Program.SetupFailed;
        }
    }
}
