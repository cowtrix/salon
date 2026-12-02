using System.Runtime.InteropServices;
using Salon.Core;

namespace Salon.Engine;

/// <summary>What the queue reads of the machine as it decides who may start, so that a test may stand in for it.</summary>
public interface IMachineReadings
{
    /// <summary>The machine's memory now; null where it cannot be read.</summary>
    MemoryReading? Memory();

    /// <summary>What the command run under a claim holds of memory now; null where it cannot be read.</summary>
    long? HoldsMb(string claimId);
}

/// <summary>The machine as it is: free memory from the system, and a command's from its named job.</summary>
public sealed class MachineReadings : IMachineReadings
{
    private const long Megabyte = 1024 * 1024;

    public static MachineReadings Live { get; } = new();

    private MachineReadings()
    {
    }

    public MemoryReading? Memory()
    {
        if (OperatingSystem.IsWindows())
        {
            var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
            return GlobalMemoryStatusEx(ref status)
                ? new MemoryReading((long)(status.AvailablePhysical / Megabyte), (long)(status.TotalPhysical / Megabyte))
                : null;
        }

        if (OperatingSystem.IsLinux())
        {
            return FromMeminfo();
        }

        return null;
    }

    public long? HoldsMb(string claimId) => CommandMeasure.HoldsMb(CommandMeasure.NameFor(claimId));

    private static MemoryReading? FromMeminfo()
    {
        try
        {
            long? Kb(string[] lines, string key) =>
                lines.FirstOrDefault(l => l.StartsWith(key + ":", StringComparison.Ordinal)) is { } line
                && long.TryParse(line[(key.Length + 1)..].Trim().Split(' ')[0], out var kb) ? kb : null;

            var lines = File.ReadAllLines("/proc/meminfo");
            return Kb(lines, "MemAvailable") is { } free && Kb(lines, "MemTotal") is { } total
                ? new MemoryReading(free / 1024, total / 1024)
                : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    [DllImport("kernel32.dll")]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }
}
