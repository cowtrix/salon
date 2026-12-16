using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Salon.Cli;

/// <summary>Ties the processes a driver starts to the driver, so that one killed in mid-step leaves no agent at work.</summary>
internal static class ChildProcesses
{
    private const int ExtendedLimitInformation = 9;
    private const uint KillOnJobClose = 0x2000;
    private const uint SilentBreakawayOk = 0x1000;

    private static readonly Lock Starting = new();

    private static nint _job;

    /// <summary>
    /// On Windows, puts this process in a job that ends its members when the last handle to it closes, which is
    /// when this process ends. Elsewhere, and where the system refuses, nothing changes.
    /// </summary>
    public static void EndWithThisProcess()
    {
        if (!OperatingSystem.IsWindows() || _job != 0)
        {
            return;
        }

        var job = CreateJobObjectW(0, null);
        if (job == 0)
        {
            return;
        }

        using var self = Process.GetCurrentProcess();
        if (Limit(job, KillOnJobClose) && AssignProcessToJobObject(job, self.Handle))
        {
            _job = job;
        }
    }

    /// <summary>
    /// Starts a process that is to go on when this one ends, outside the job of <see cref="EndWithThisProcess"/>.
    /// The job lets go of every process started while <paramref name="start"/> runs, so it is to start that one alone.
    /// </summary>
    public static Process StartLasting(Func<Process> start)
    {
        lock (Starting)
        {
            if (_job == 0)
            {
                return start();
            }

            Limit(_job, KillOnJobClose | SilentBreakawayOk);
            try
            {
                return start();
            }
            finally
            {
                Limit(_job, KillOnJobClose);
            }
        }
    }

    private static bool Limit(nint job, uint flags)
    {
        var limits = new ExtendedLimits { Basic = { LimitFlags = flags } };
        return SetInformationJobObject(job, ExtendedLimitInformation, ref limits, Marshal.SizeOf<ExtendedLimits>());
    }

    /// <summary>
    /// On Windows a process started with pipes of its own is still handed every handle of this one that may be
    /// inherited, its input and output among them, and whoever reads this process's output then waits for that
    /// process too. After this call they are no longer handed on.
    /// </summary>
    public static void KeepStandardHandles()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        foreach (var which in new[] { -10, -11, -12 })
        {
            var handle = GetStdHandle(which);
            if (handle != 0 && handle != -1)
            {
                SetHandleInformation(handle, InheritFlag, 0);
            }
        }
    }

    /// <summary>
    /// Elsewhere than Windows, takes this process out of its caller's session, so that neither Ctrl+C nor the closing
    /// of that terminal reaches it. Refused, and nothing changes, for a process that leads its own group.
    /// </summary>
    public static void LeaveTerminal()
    {
        if (!OperatingSystem.IsWindows())
        {
            _ = setsid();
        }
    }

    private const uint InheritFlag = 1;

    [DllImport("libc")]
    private static extern int setsid();

    [DllImport("kernel32.dll")]
    private static extern nint GetStdHandle(int which);

    [DllImport("kernel32.dll")]
    private static extern bool SetHandleInformation(nint handle, uint mask, uint flags);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint CreateJobObjectW(nint attributes, string? name);

    [DllImport("kernel32.dll")]
    private static extern bool SetInformationJobObject(nint job, int infoClass, ref ExtendedLimits info, int length);

    [DllImport("kernel32.dll")]
    private static extern bool AssignProcessToJobObject(nint job, nint process);

    [StructLayout(LayoutKind.Sequential)]
    private struct BasicLimits
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public nuint MinimumWorkingSetSize;
        public nuint MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public nuint Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IoCounters
    {
        public ulong ReadOperations;
        public ulong WriteOperations;
        public ulong OtherOperations;
        public ulong ReadBytes;
        public ulong WriteBytes;
        public ulong OtherBytes;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ExtendedLimits
    {
        public BasicLimits Basic;
        public IoCounters Io;
        public nuint ProcessMemoryLimit;
        public nuint JobMemoryLimit;
        public nuint PeakProcessMemoryUsed;
        public nuint PeakJobMemoryUsed;
    }
}
