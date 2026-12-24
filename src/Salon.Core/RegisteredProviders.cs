namespace Salon.Core;

/// <summary>What Core needs of one registered provider.</summary>
/// <param name="HarnessFolders">Globs of the folders its harness keeps settings in.</param>
/// <param name="ClaimedModelPrefixes">Prefixes of the model ids only this provider runs.</param>
/// <param name="TakesAnyModelId">It runs whatever id it is given.</param>
/// <param name="Efforts">The neutral efforts it takes, of <see cref="Effort.All"/>. No effort is the provider's default, which it always takes.</param>
public sealed record RegisteredProvider(
    string Name,
    IReadOnlyList<string> HarnessFolders,
    IReadOnlyList<string> ClaimedModelPrefixes,
    bool TakesAnyModelId,
    IReadOnlyList<string> Efforts);

/// <summary>The providers the program registers, as plain data that the program hands to Core.</summary>
public sealed record RegisteredProviders(IReadOnlyList<RegisteredProvider> All)
{
    /// <summary>The harness folders of every registered provider, which are protected in every run.</summary>
    public IReadOnlyList<string> HarnessFolders => [.. All.SelectMany(p => p.HarnessFolders).Distinct()];

    /// <summary>
    /// The provider that claims a prefix of <paramref name="modelId"/>, where <paramref name="provider"/> is unfit to run it:
    /// some other registration claims a prefix of the id and the provider claims none. Null where the id is fit.
    /// </summary>
    public RegisteredProvider? ClaimedAgainst(string provider, string modelId)
    {
        var own = All.FirstOrDefault(p => p.Name == provider);
        if (own is null || own.TakesAnyModelId || Claims(own, modelId))
        {
            return null;
        }

        return All.FirstOrDefault(p => p != own && Claims(p, modelId));
    }

    /// <summary>Whether <paramref name="provider"/> takes <paramref name="effort"/>. No effort and a provider that is not registered are taken.</summary>
    public bool Takes(string provider, string? effort) =>
        effort is null || All.FirstOrDefault(p => p.Name == provider) is not { } own
        || own.Efforts.Contains(effort, StringComparer.OrdinalIgnoreCase);

    private static bool Claims(RegisteredProvider provider, string modelId) =>
        provider.ClaimedModelPrefixes.Any(prefix => modelId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
}
