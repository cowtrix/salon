using Salon.Core;

namespace Salon.Providers;

/// <summary>What a path option names, which decides how the command line makes it whole.</summary>
public enum ProviderOptionKind
{
    /// <summary>A program. A bare name is looked up on the path each time; one with a directory in it is made whole.</summary>
    Executable,

    /// <summary>A file, always made whole.</summary>
    File,
}

/// <summary>An option a provider takes on the command line, as <c>--</c><paramref name="Name"/>.</summary>
/// <param name="Placeholder">What the usage text shows for its value, as <c>executable</c> in <c>--tool-path &lt;executable&gt;</c>.</param>
/// <param name="Required">The provider cannot be made without it.</param>
public sealed record ProviderOption(string Name, string Placeholder, ProviderOptionKind Kind, bool Required = false);

/// <summary>What an adapter declares of itself, from which the command line is built.</summary>
/// <param name="SignInAdvice">How to install the harness or sign in to it, said to the person when it cannot be started.</param>
/// <param name="NeedsDescription">A task started with the provider is given a description.</param>
/// <param name="HarnessFolders">Globs of the folders the harness keeps its settings in, which no agent may change.</param>
/// <param name="ClaimedModelPrefixes">Prefixes of the model ids that only this provider runs.</param>
/// <param name="TakesAnyModelId">The provider runs whatever model id it is given.</param>
/// <param name="Efforts">The neutral efforts of <see cref="Effort.All"/> that the provider takes. A model with no effort runs at the provider's default.</param>
/// <param name="Make">Makes the provider from the values given for its options, by option name.</param>
public sealed record ProviderRegistration(
    string Name,
    IReadOnlyList<ProviderOption> Options,
    string SignInAdvice,
    bool NeedsDescription,
    IReadOnlyList<string> HarnessFolders,
    IReadOnlyList<string> ClaimedModelPrefixes,
    bool TakesAnyModelId,
    IReadOnlyList<string> Efforts,
    Func<IReadOnlyDictionary<string, string>, TimeProvider, IAgentProvider> Make)
{
    /// <summary>What Core needs of the registration.</summary>
    public RegisteredProvider Registered => new(Name, HarnessFolders, ClaimedModelPrefixes, TakesAnyModelId, Efforts);
}
