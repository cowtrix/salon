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
    public static HandOverKind Choose(string own, string? task, Func<string, bool> installed)
    {
        if (own == Dev || task is null or Dev || task == own)
        {
            return HandOverKind.Stay;
        }

        return SalonHome.IsVersionName(task) && installed(task) ? HandOverKind.Hand : HandOverKind.Refuse;
    }

    /// <summary>Tasks the same command on another installed build and returns what it returned.</summary>
    public static int Run(string version, string[] args)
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
            Console.Error.WriteLine($"salon {version} could not be started from {SalonHome.Executable(version)}: {e.Message}");
            return Program.SetupFailed;
        }
    }
}
