using Salon.Core;

namespace Salon.Engine;

/// <summary>The plans that have an address and no document yet, which a step may wait on.</summary>
public static class DraftedPlans
{
    /// <summary>
    /// The plan addresses the catalogue has given, the numbers below its next, that have no document in the plans folder, <c>done/</c>
    /// or <c>declined/</c> of the main checkout or of the others given. A number spent where no document ever came reads as a draft.
    /// </summary>
    /// <param name="main">The repository's main checkout, whose catalogue is read.</param>
    /// <param name="others">Further checkouts whose documents count, as a worktree's.</param>
    public static IReadOnlySet<Address> Read(string main, params string[] others)
    {
        var prefix = Addresses.PrefixFor(ConfigLoader.Load(main).Prefix, Path.GetFileName(main));
        var next = Catalogue.NextNumberIn(main, prefix, Addresses.Plan);
        var written = new[] { main }.Concat(others).Distinct().SelectMany(PlanFiles.AddressesIn).ToHashSet();
        return Enumerable.Range(1, (int)Math.Min(Math.Max(next - 1, 0), int.MaxValue))
            .Select(number => new Address(prefix, Addresses.Plan, number))
            .Where(address => !written.Contains(address))
            .ToHashSet();
    }
}
