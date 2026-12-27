using Salon.Core;

namespace Salon.Engine;

/// <summary>The plans that have an address and no document yet, which a step may wait on.</summary>
public static class DraftedPlans
{
    /// <summary>
    /// The plan addresses the catalogue has given, the numbers below its next, that have no document in the plans folder, <c>done/</c>
    /// or <c>declined/</c> of the main checkout or of the others given. A number spent where no document ever came reads as a draft.
    /// </summary>
    /// <param name="repository">The repository, whose main checkout's catalogue is read, and the mark in its git directory.</param>
    /// <param name="others">Further checkouts whose documents count, as a worktree's.</param>
    public static IReadOnlySet<Address> Read(Salon.SourceControl.IRepository repository, params string[] others) =>
        Read(repository.MainRootFolder, () => SharedFolderOf(repository), others);

    /// <summary>The git directory the repository shares, where the catalogue's mark is; null where it cannot say.</summary>
    public static string? SharedFolderOf(Salon.SourceControl.IRepository repository)
    {
        try
        {
            return repository.SharedFolder;
        }
        catch (Salon.SourceControl.SourceControlException)
        {
            return null;
        }
    }

    /// <summary>The form for a caller with no repository to hand, as <c>CheckRuns</c>.</summary>
    /// <param name="main">The repository's main checkout, whose catalogue is read.</param>
    /// <param name="sharedFolder">Gives where the catalogue's mark is kept, or null for none; asked once for each call.</param>
    /// <param name="others">Further checkouts whose documents count, as a worktree's.</param>
    public static IReadOnlySet<Address> Read(string main, Func<string?> sharedFolder, params string[] others) =>
        Of(main, sharedFolder(), others, out _);

    /// <summary>The same, saying whether the catalogue or its mark could not be had, so that plans may be missing.</summary>
    internal static IReadOnlySet<Address> Read(Salon.SourceControl.IRepository repository, out bool unopened)
    {
        var shared = SharedFolderOf(repository);
        var drafted = Of(repository.MainRootFolder, shared, [], out unopened);
        unopened |= shared is null;
        return drafted;
    }

    private static HashSet<Address> Of(string main, string? sharedFolder, string[] others, out bool unopened)
    {
        var prefix = Addresses.PrefixFor(ConfigLoader.Load(main).Prefix, Path.GetFileName(main));
        var next = Catalogue.NextNumberIn(main, prefix, Addresses.Plan, sharedFolder, out unopened);
        var written = new[] { main }.Concat(others).Distinct().SelectMany(PlanFiles.AddressesIn).ToHashSet();
        return Enumerable.Range(1, (int)Math.Min(Math.Max(next - 1, 0), int.MaxValue))
            .Select(number => new Address(prefix, Addresses.Plan, number))
            .Where(address => !written.Contains(address))
            .ToHashSet();
    }
}
