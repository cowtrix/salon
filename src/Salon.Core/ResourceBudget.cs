namespace Salon.Core;

/// <summary>The names of the resources a claim may ask for. A claim is a map, so a name may be added later.</summary>
public static class ResourceNames
{
    public const string Memory = "memoryMb";
    public const string Processors = "cpus";

    /// <summary>The same name as <see cref="Processors"/>, as the claim and the budget file spell it.</summary>
    public const string Cpus = Processors;

    /// <summary>Every name a claim may use.</summary>
    public static IReadOnlyList<string> All { get; } = [Memory, Processors];
}

/// <summary>
/// The size of what the machine lends to commands, and the rule that says who may start. No I/O: the queue that
/// keeps the claims and the waiters is in Salon.Engine.
/// </summary>
public sealed class ResourceBudget
{
    /// <summary>The part of the machine's memory kept back from every claim: a tenth.</summary>
    public const int ReserveShare = 10;

    private readonly IReadOnlyDictionary<string, int> _size;

    public ResourceBudget(IReadOnlyDictionary<string, int> size)
    {
        if (size.Any(s => s.Value < 0))
        {
            throw new ArgumentException("A budget cannot hold a negative amount.", nameof(size));
        }

        _size = new Dictionary<string, int>(size);
    }

    public static ResourceBudget Of(int memoryMb, int processors) =>
        new(new Dictionary<string, int> { [ResourceNames.Memory] = memoryMb, [ResourceNames.Processors] = processors });

    /// <summary>The amount of each resource the budget holds.</summary>
    public IReadOnlyDictionary<string, int> Size => _size;

    public int Of(string name) => _size.GetValueOrDefault(name);

    /// <summary>
    /// Why a claim can never be granted, or null when it could be granted to a machine that was idle.
    /// A claim for a resource the budget does not hold is refused as well.
    /// </summary>
    public string? Refusal(IReadOnlyDictionary<string, int> claim)
    {
        foreach (var (name, amount) in claim.OrderBy(c => c.Key, StringComparer.Ordinal))
        {
            if (amount < 0)
            {
                return $"This command claims {amount} {name}, and a claim cannot be negative.";
            }

            if (amount > Of(name))
            {
                return $"This command claims {amount} {name} and the machine's budget is {Of(name)} {name}; change `claims` or the budget.";
            }
        }

        return null;
    }

    /// <summary>Whether a claim fits beside what is held now.</summary>
    public bool Fits(IEnumerable<IReadOnlyDictionary<string, int>> held, IReadOnlyDictionary<string, int> claim)
    {
        var used = Sum(held);
        return claim.All(c => c.Value <= 0 || used.GetValueOrDefault(c.Key) + c.Value <= Of(c.Key));
    }

    /// <summary>
    /// Which of the waiters may start now, as positions in <paramref name="waiters"/>, in order. The waiters are
    /// given in the order of <see cref="QueueOrder"/>: the first that does not fit holds everyone behind it, however small they are. One that could never
    /// fit (see <see cref="Refusal"/>) is passed over, so that it does not hold the line for ever.
    /// </summary>
    public IReadOnlyList<int> Admitted(IEnumerable<IReadOnlyDictionary<string, int>> held, IReadOnlyList<IReadOnlyDictionary<string, int>> waiters)
    {
        var running = held.ToList();
        var admitted = new List<int>();
        for (var i = 0; i < waiters.Count; i++)
        {
            if (Refusal(waiters[i]) is not null)
            {
                continue;
            }

            if (!Fits(running, waiters[i]))
            {
                break;
            }

            running.Add(waiters[i]);
            admitted.Add(i);
        }

        return admitted;
    }

    /// <summary>
    /// As <see cref="Admitted(IEnumerable{IReadOnlyDictionary{string, int}}, IReadOnlyList{IReadOnlyDictionary{string, int}})"/>,
    /// and memory must also fit in what the machine has free, less <see cref="ReserveShare"/> of it, less what the
    /// claims held have yet to take: each one's claim less what its command holds now, or the whole claim where that
    /// could not be read. With nothing held, the first waiter is not kept by the machine's free memory, which salon
    /// cannot wait to be given back.
    /// </summary>
    /// <param name="memory">The machine's memory now; null where it could not be read, and only the budget decides.</param>
    public IReadOnlyList<int> Admitted(IReadOnlyList<HeldClaim> held, IReadOnlyList<IReadOnlyDictionary<string, int>> waiters, MemoryReading? memory) =>
        Admit(held, waiters, memory).Admitted;

    /// <summary>
    /// As the machine-aware <c>Admitted</c>, and says what the first waiter that does not fit lacks. Where it lacks
    /// several, the budget's memory comes before processors, and both before the machine's free memory: what the
    /// budget lacks is held by claims, and the machine's reading may change before the next poll.
    /// </summary>
    public Admission Admit(IReadOnlyList<HeldClaim> held, IReadOnlyList<IReadOnlyDictionary<string, int>> waiters, MemoryReading? memory)
    {
        var room = new Dictionary<string, long>();
        foreach (var name in _size.Keys)
        {
            room[name] = Of(name) - held.Sum(h => (long)h.Claim.GetValueOrDefault(name));
        }

        long? free = memory is null
            ? null
            : memory.FreeMb - memory.TotalMb / ReserveShare - held.Sum(h => YetToTake(h));

        var admitted = new List<int>();
        for (var i = 0; i < waiters.Count; i++)
        {
            var claim = waiters[i];
            if (Refusal(claim) is not null)
            {
                continue;
            }

            var wanted = claim.GetValueOrDefault(ResourceNames.Memory);
            var machineDecides = free is not null && (held.Count > 0 || admitted.Count > 0);
            var over = claim.Where(c => c.Value > 0 && c.Value > room.GetValueOrDefault(c.Key)).Select(c => c.Key).ToList();
            var machineLacks = machineDecides && wanted > 0 && wanted > free;
            if (over.Count > 0 || machineLacks)
            {
                return new Admission(admitted, over.Contains(ResourceNames.Memory) ? Lack.BudgetMemory
                    : over.Count > 0 ? Lack.Processors
                    : Lack.MachineMemory);
            }

            foreach (var (name, amount) in claim)
            {
                room[name] = room.GetValueOrDefault(name) - amount;
            }

            free -= wanted;
            admitted.Add(i);
        }

        return new Admission(admitted, null);
    }

    private static long YetToTake(HeldClaim held)
    {
        var claimed = held.Claim.GetValueOrDefault(ResourceNames.Memory);
        return held.HoldsMemoryMb is { } holds ? Math.Max(0, claimed - holds) : claimed;
    }

    private static Dictionary<string, int> Sum(IEnumerable<IReadOnlyDictionary<string, int>> claims)
    {
        var total = new Dictionary<string, int>();
        foreach (var claim in claims)
        {
            foreach (var (name, amount) in claim)
            {
                total[name] = total.GetValueOrDefault(name) + amount;
            }
        }

        return total;
    }
}

/// <summary>What keeps the first waiter that does not fit from starting.</summary>
public enum Lack
{
    /// <summary>The budget's memory is claimed by others.</summary>
    BudgetMemory,

    /// <summary>The machine has not the memory free.</summary>
    MachineMemory,

    /// <summary>The budget's processors are claimed by others.</summary>
    Processors,
}

/// <summary>Who may start, as positions in the waiters, and what holds the first that may not; null where all fit.</summary>
public sealed record Admission(IReadOnlyList<int> Admitted, Lack? Lacks);

/// <summary>How much of a wait went by with the line held by each <see cref="Lack"/>, in milliseconds.</summary>
public sealed record WaitShares(long BudgetMemoryMs, long MachineMemoryMs, long ProcessorsMs);

/// <summary>A claim held, and what its command holds of memory now; null where that could not be read.</summary>
public sealed record HeldClaim(IReadOnlyDictionary<string, int> Claim, long? HoldsMemoryMb);

/// <summary>The machine's memory as read at one moment.</summary>
public sealed record MemoryReading(long FreeMb, long TotalMb);

/// <summary>
/// The machine's processor time since some fixed moment, summed over its <paramref name="Cpus"/> processors: all of it,
/// and the part spent busy. Only the difference between two readings says how busy it is.
/// </summary>
public sealed record CpuReading(long BusyMs, long AllMs, int Cpus);
