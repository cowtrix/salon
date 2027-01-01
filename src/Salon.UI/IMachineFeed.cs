using Salon.Core;

namespace Salon.UI;

/// <summary>
/// A claim held, or a waiter in line, on the machine's budget. <see cref="Repository"/>, <see cref="Address"/> and
/// <see cref="Name"/> are filled in where the host knows the task, and are null where it does not.
/// <see cref="HoldsMb"/> is what a held claim's command holds of memory now, null where that was not read.
/// <see cref="Command"/> is the command line run under the claim, null where the queue has none.
/// <see cref="BranchCheck"/> is whether the command checks a plan's branch. The check of a task's merge is asked for under
/// the task, and is filled in as any task's entry is. Any other is asked for under the plan: <see cref="TaskId"/> is then
/// the plan's address, <see cref="Repository"/> is filled in where exactly one repository has a plan of that address, and
/// <see cref="Address"/> and <see cref="Name"/> are null.
/// </summary>
public sealed record MachineEntry(
    string TaskId,
    string Step,
    int MemoryMb,
    int Cpus,
    DateTimeOffset Since,
    string? Repository = null,
    string? Address = null,
    string? Name = null,
    long? HoldsMb = null,
    string? Command = null,
    bool BranchCheck = false)
{
    /// <summary>How a person names the task: its address, else its id.</summary>
    public string Reference => Address ?? TaskId;
}

/// <summary>
/// The whole machine's amount of a resource, how much of it is in use, and how much of that by other than salon's
/// commands: memory in megabytes, or processors.
/// </summary>
public sealed record MachineLoad(double Total, double Used, double Other)
{
    /// <summary>What salon's commands use, as measured; a command whose use cannot be read counts as its claim.</summary>
    public double Salon => Used - Other;
}

/// <summary>The server runs a build other than the one in use, as after an install made while it runs.</summary>
public sealed record OlderServer(string Running, string InUse)
{
    public string Said => $"This server runs build {Running}; build {InUse} is in use. Start the server again.";
}

/// <summary>
/// What the machine's budget is and who holds or waits for it: a snapshot, never changed. Totals of 0 are unknown, as
/// when the budget file cannot be read. <see cref="Problem"/> says why the queue or the budget could not be understood.
/// <see cref="MemoryLoad"/> and <see cref="CpuLoad"/> are null where the machine's own load was not read.
/// </summary>
public sealed record MachineView(
    int MemoryMb,
    int Processors,
    int UsedMemoryMb,
    int UsedProcessors,
    IReadOnlyList<MachineEntry> Claims,
    IReadOnlyList<MachineEntry> Waiters,
    string? Problem = null)
{
    public static MachineView Empty { get; } = new(0, 0, 0, 0, [], [], null);

    public MachineLoad? MemoryLoad { get; init; }

    public MachineLoad? CpuLoad { get; init; }

    /// <summary>What the first in line lacks to start; null where nothing waits or all would fit.</summary>
    public Lack? Lacks { get; init; }

    /// <summary>Null where the server's build is the one in use, or where either is unknown.</summary>
    public OlderServer? Older { get; init; }

    /// <summary>Nothing held, nothing waiting and no <see cref="Problem"/>; <see cref="Older"/> does not count.</summary>
    public bool Idle => Claims.Count == 0 && Waiters.Count == 0 && Problem is null;

    public bool SameAs(MachineView other) =>
        MemoryMb == other.MemoryMb && Processors == other.Processors
        && UsedMemoryMb == other.UsedMemoryMb && UsedProcessors == other.UsedProcessors
        && Problem == other.Problem && MemoryLoad == other.MemoryLoad && CpuLoad == other.CpuLoad
        && Lacks == other.Lacks && Older == other.Older
        && Claims.SequenceEqual(other.Claims) && Waiters.SequenceEqual(other.Waiters);
}

/// <summary>The machine's shared budget as the pages see it. Read-only.</summary>
public interface IMachineFeed
{
    MachineView Machine { get; }

    /// <summary>Raised on any thread after the view was replaced.</summary>
    event Action? Changed;
}
