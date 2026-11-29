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
    /// Which of the waiters may start now, as positions in <paramref name="waiters"/>, in order. Strictly first in,
    /// first out: the first that does not fit holds everyone behind it, however small they are. One that could never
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
