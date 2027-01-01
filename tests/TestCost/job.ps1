param([Parameter(Mandatory)][string]$Command)

Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;

public static class Job
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Accounting { public long User, Kernel, PeriodUser, PeriodKernel; public uint Faults, Total, Active, Ended; }

    [StructLayout(LayoutKind.Sequential)]
    public struct Limits
    {
        public long ProcessTime, JobTime;
        public uint Flags;
        public UIntPtr MinimumSet, MaximumSet;
        public uint ActiveLimit;
        public UIntPtr Affinity;
        public uint Priority, Scheduling;
        public ulong Reads, Writes, Others, ReadBytes, WriteBytes, OtherBytes;
        public UIntPtr ProcessMemory, JobMemory, PeakProcessMemory, PeakJobMemory;
    }

    [DllImport("kernel32.dll")] public static extern IntPtr CreateJobObjectW(IntPtr attributes, IntPtr name);
    [DllImport("kernel32.dll")] public static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
    [DllImport("kernel32.dll")] static extern bool QueryInformationJobObject(IntPtr job, int kind, out Accounting info, int length, IntPtr written);
    [DllImport("kernel32.dll")] static extern bool QueryInformationJobObject(IntPtr job, int kind, out Limits info, int length, IntPtr written);

    public static double[] Read(IntPtr job)
    {
        Accounting a; Limits l;
        if (!QueryInformationJobObject(job, 1, out a, Marshal.SizeOf(typeof(Accounting)), IntPtr.Zero)
            || !QueryInformationJobObject(job, 9, out l, Marshal.SizeOf(typeof(Limits)), IntPtr.Zero))
        {
            throw new Exception("The job could not be read.");
        }

        return new double[] { (a.User + a.Kernel) / 1e7, l.PeakJobMemory.ToUInt64() / 1048576.0 };
    }
}
'@

$job = [Job]::CreateJobObjectW([IntPtr]::Zero, [IntPtr]::Zero)
$clock = [Diagnostics.Stopwatch]::StartNew()
$process = Start-Process cmd.exe -ArgumentList "/d /c $Command" -NoNewWindow -PassThru
if (-not [Job]::AssignProcessToJobObject($job, $process.Handle)) { throw 'The command was not put in the job.' }
$process.WaitForExit()
$taken = [Job]::Read($job)
'MEASURED exit {0}; processor {1:N1} s; peak {2:N0} MiB; elapsed {3:N1} s; {4}' -f $process.ExitCode, $taken[0], $taken[1], $clock.Elapsed.TotalSeconds, $Command
