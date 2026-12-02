using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Salon.Engine;

/// <summary>What a command and everything it started took of the machine.</summary>
/// <param name="PeakMemoryMb">The most memory they had committed at once, together, in megabytes rounded up.</param>
/// <param name="ProcessorMs">Their processor time, user and kernel, summed.</param>
internal sealed record CommandUsage(long PeakMemoryMb, long ProcessorMs);

/// <summary>
/// Measures a started process and everything it starts, on Windows by a job object of its own, nested in any job
/// the driver is in. Elsewhere nothing is measured.
/// </summary>
internal sealed class CommandMeasure : IDisposable
{
    private const int BasicAccountingInformation = 1;
    private const int ExtendedLimitInformation = 9;
    private const ulong Megabyte = 1024 * 1024;

    private nint _job;

    private CommandMeasure(nint job) => _job = job;

    /// <summary>
    /// Begins measuring a process that has just started. What it started before the call is not counted: a shell
    /// takes longer to start its command than this takes to return. Null where nothing can be measured.
    /// </summary>
    public static CommandMeasure? Of(Process process)
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        var job = CreateJobObjectW(0, null);
        if (job == 0)
        {
            return null;
        }

        try
        {
            if (AssignProcessToJobObject(job, process.Handle))
            {
                return new CommandMeasure(job);
            }
        }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // The process has already gone.
        }

        CloseHandle(job);
        return null;
    }

    /// <summary>What was taken so far, by the process and everything it started; null where the system would not say.</summary>
    public CommandUsage? Read()
    {
        if (_job == 0
            || !QueryInformationJobObject(_job, ExtendedLimitInformation, out ExtendedLimits limits, Marshal.SizeOf<ExtendedLimits>(), 0)
            || !QueryInformationJobObject(_job, BasicAccountingInformation, out BasicAccounting accounting, Marshal.SizeOf<BasicAccounting>(), 0))
        {
            return null;
        }

        // The job's times are in units of 100 nanoseconds.
        return new CommandUsage((long)((limits.PeakJobMemoryUsed + Megabyte - 1) / Megabyte), (accounting.TotalUserTime + accounting.TotalKernelTime) / 10_000);
    }

    public void Dispose()
    {
        if (_job != 0)
        {
            CloseHandle(_job);
            _job = 0;
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint CreateJobObjectW(nint attributes, string? name);

    [DllImport("kernel32.dll")]
    private static extern bool AssignProcessToJobObject(nint job, nint process);

    [DllImport("kernel32.dll")]
    private static extern bool QueryInformationJobObject(nint job, int infoClass, out ExtendedLimits info, int length, nint returnLength);

    [DllImport("kernel32.dll")]
    private static extern bool QueryInformationJobObject(nint job, int infoClass, out BasicAccounting info, int length, nint returnLength);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);

    [StructLayout(LayoutKind.Sequential)]
    private struct BasicAccounting
    {
        public long TotalUserTime;
        public long TotalKernelTime;
        public long ThisPeriodTotalUserTime;
        public long ThisPeriodTotalKernelTime;
        public uint TotalPageFaultCount;
        public uint TotalProcesses;
        public uint ActiveProcesses;
        public uint TotalTerminatedProcesses;
    }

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
