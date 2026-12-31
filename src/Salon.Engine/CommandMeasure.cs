using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Salon.Engine;

/// <summary>What a command and everything it started took of the machine.</summary>
/// <param name="PeakMemoryMb">The most memory they had committed at once, together, in megabytes rounded up.</param>
/// <param name="ProcessorMs">Their processor time, user and kernel, summed.</param>
public sealed record CommandUsage(long PeakMemoryMb, long ProcessorMs);

/// <summary>
/// Measures a started process and everything it starts, on Windows by a job object of its own, nested in any job
/// the driver is in. Elsewhere nothing is measured.
/// </summary>
internal sealed class CommandMeasure : IDisposable
{
    private const int BasicAccountingInformation = 1;
    private const int BasicProcessIdListInformation = 3;
    private const uint JobObjectQuery = 0x0004;
    private const int MoreData = 234;
    private const uint ProcessQueryLimited = 0x1000;
    private const int NoSuchProcess = 87;
    private const int ExtendedLimitInformation = 9;
    private const ulong Megabyte = 1024 * 1024;

    private nint _job;

    private CommandMeasure(nint job) => _job = job;

    /// <summary>The name of the job of a command run under a claim, by which another process may read it.</summary>
    public static string NameFor(string claimId) => $"salon-claim-{claimId}";

    /// <summary>
    /// Begins measuring a process that has just started. What it started before the call is not counted: a shell
    /// takes longer to start its command than this takes to return. Null where nothing can be measured.
    /// </summary>
    /// <param name="name">A name for the job, so that <see cref="HoldsMb"/> can read it from another process.</param>
    public static CommandMeasure? Of(Process process, string? name = null)
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        var job = CreateJobObjectW(0, name);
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

    /// <summary>The job, for a process started apart to be born in, so that it is measured with the first.</summary>
    internal nint Job => _job;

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

    /// <summary>
    /// The memory committed now by the processes in the job of that name, in megabytes rounded up; null where there
    /// is no such job, or it or its processes could not be read.
    /// </summary>
    public static long? HoldsMb(string name)
    {
        if (ProcessIdsOf(name) is not { } ids)
        {
            return null;
        }

        ulong committed = 0;
        foreach (var id in ids)
        {
            // Not Process.PrivateMemorySize64, which lists every process of the machine for each one asked about.
            var process = OpenProcess(ProcessQueryLimited, false, id);
            if (process == 0)
            {
                if (Marshal.GetLastWin32Error() == NoSuchProcess)
                {
                    // It has ended since the list was read.
                    continue;
                }

                return null;
            }

            try
            {
                if (!K32GetProcessMemoryInfo(process, out var memory, Marshal.SizeOf<ProcessMemory>()))
                {
                    return null;
                }

                committed += memory.PrivateUsage;
            }
            finally
            {
                CloseHandle(process);
            }
        }

        return (long)((committed + Megabyte - 1) / Megabyte);
    }

    /// <summary>The ids of the processes in the job of that name, and in the jobs nested in it; null where it cannot be read.</summary>
    internal static List<int>? ProcessIdsOf(string name)
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        var job = OpenJobObjectW(JobObjectQuery, false, name);
        if (job == 0)
        {
            return null;
        }

        try
        {
            return ProcessIds(job);
        }
        finally
        {
            CloseHandle(job);
        }
    }

    /// <summary>The processor time, user and kernel, taken so far in the job of that name; null where it cannot be read.</summary>
    public static long? CpuMs(string name)
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        var job = OpenJobObjectW(JobObjectQuery, false, name);
        if (job == 0)
        {
            return null;
        }

        try
        {
            return QueryInformationJobObject(job, BasicAccountingInformation, out BasicAccounting accounting, Marshal.SizeOf<BasicAccounting>(), 0)
                ? (accounting.TotalUserTime + accounting.TotalKernelTime) / 10_000
                : null;
        }
        finally
        {
            CloseHandle(job);
        }
    }

    /// <summary>The ids of the processes in a job, asking again with room for more while the list grows.</summary>
    private static List<int>? ProcessIds(nint job)
    {
        const int header = 8;
        for (var room = 256; room <= 1 << 16; room *= 4)
        {
            var length = header + room * IntPtr.Size;
            var buffer = Marshal.AllocHGlobal(length);
            try
            {
                if (QueryInformationJobObject(job, BasicProcessIdListInformation, buffer, length, 0))
                {
                    var listed = Marshal.ReadInt32(buffer, 4);
                    var ids = new List<int>(listed);
                    for (var i = 0; i < listed; i++)
                    {
                        ids.Add((int)Marshal.ReadIntPtr(buffer, header + i * IntPtr.Size));
                    }

                    return ids;
                }

                if (Marshal.GetLastWin32Error() != MoreData)
                {
                    return null;
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        return null;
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

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint OpenJobObjectW(uint access, bool inherit, string name);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool QueryInformationJobObject(nint job, int infoClass, nint info, int length, nint returnLength);

    [DllImport("kernel32.dll")]
    private static extern bool AssignProcessToJobObject(nint job, nint process);

    [DllImport("kernel32.dll")]
    private static extern bool QueryInformationJobObject(nint job, int infoClass, out ExtendedLimits info, int length, nint returnLength);

    [DllImport("kernel32.dll")]
    private static extern bool QueryInformationJobObject(nint job, int infoClass, out BasicAccounting info, int length, nint returnLength);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint OpenProcess(uint access, bool inherit, int processId);

    [DllImport("kernel32.dll")]
    private static extern bool K32GetProcessMemoryInfo(nint process, out ProcessMemory memory, int length);

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessMemory
    {
        public uint Size;
        public uint PageFaultCount;
        public nuint PeakWorkingSetSize;
        public nuint WorkingSetSize;
        public nuint QuotaPeakPagedPoolUsage;
        public nuint QuotaPagedPoolUsage;
        public nuint QuotaPeakNonPagedPoolUsage;
        public nuint QuotaNonPagedPoolUsage;
        public nuint PagefileUsage;
        public nuint PeakPagefileUsage;
        public nuint PrivateUsage;
    }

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
