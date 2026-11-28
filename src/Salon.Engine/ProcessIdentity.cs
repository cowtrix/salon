using System.Diagnostics;

namespace Salon.Engine;

/// <summary>
/// Whether the process a file names is still the one that wrote itself down: its id, and when it started.
/// A process id is given out again once its process has ended; the start time tells the two apart.
/// </summary>
public static class ProcessIdentity
{
    /// <summary>The difference in start times, as the system reports them, that makes two processes different.</summary>
    public static readonly TimeSpan StartTolerance = TimeSpan.FromSeconds(1);

    /// <summary>True when a process of that id is running and, if a start time was written, started then.</summary>
    public static bool IsAlive(int processId, DateTimeOffset? startedAt)
    {
        try
        {
            using var process = Process.GetProcessById(processId);

            if (process.HasExited)
            {
                return false;
            }

            return !(startedAt is { } written && StartOf(process) is { } started && (started - written).Duration() >= StartTolerance);
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }

    /// <summary>Null where the system does not say when a process started.</summary>
    public static DateTimeOffset? StartOf(Process process)
    {
        try
        {
            return new DateTimeOffset(process.StartTime.ToUniversalTime());
        }
        catch (Exception e) when (e is InvalidOperationException or NotSupportedException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    /// <summary>When the process of that id started; null when there is none or the system does not say.</summary>
    public static DateTimeOffset? StartOf(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return StartOf(process);
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }
}
