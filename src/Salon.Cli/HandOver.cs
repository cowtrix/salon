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

    /// <summary>
    /// A command in the words of a build from before <c>decline</c>, which knows <c>abandon</c> and
    /// <c>decide … reject</c>.
    /// </summary>
    public static string[] InEarlierWords(string[] args)
    {
        string[] leading = args is [TaskLauncher.Detached, ..] ? [TaskLauncher.Detached] : [];
        return args[leading.Length..] switch
        {
            ["decline", .. var rest] => [.. leading, "abandon", .. rest],
            ["decide", var task, "decline", .. var rest] => [.. leading, "decide", task, "reject", .. rest],
            _ => args,
        };
    }
}

/// <summary>
/// How salon starts another salon: this build again, as <paramref name="FileName"/> with <paramref name="Leading"/>
/// before the rest, or an installed one.
/// </summary>
internal sealed record OtherSalon(string FileName, IReadOnlyList<string> Leading)
{
    /// <summary>Runs the same command on another installed build and returns what it returned.</summary>
    public int HandTo(string version, string executable, string[] args, TextWriter error)
    {
        var info = new ProcessStartInfo(executable) { UseShellExecute = false };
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
            error.WriteLine($"salon {version} could not be started from {executable}: {e.Message}");
            return Program.SetupFailed;
        }
    }
}
