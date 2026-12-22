using Salon.Core;
using Salon.Providers;

namespace Salon.Engine;

/// <summary>How salon's tools reach a provider's agent: handed over as an object, or served at an address.</summary>
internal static class ToolTransport
{
    /// <summary>Whether the tools are to be served at an address.</summary>
    public static bool Serves(ProviderCapabilities capabilities, bool toolServer) =>
        toolServer && capabilities.HasFlag(ProviderCapabilities.AcceptsToolServer);

    /// <summary>Whether a request carries the tools, given whether they are served at an address.</summary>
    public static bool Carries(ProviderCapabilities capabilities, bool served) =>
        served || capabilities.HasFlag(ProviderCapabilities.CallsTools);
}

public static class TodaysTools
{
    /// <summary>
    /// What bears on a step's tools now. A configuration that cannot be read is left out, so that the saved facts can
    /// still be read. Nothing is registered or started.
    /// </summary>
    /// <param name="provider">The provider the step would run on; null where this salon has none to ask.</param>
    /// <param name="toolServer">Whether this salon would have a server for tools when it runs the step.</param>
    public static TodaysToolInputs Inputs(string repositoryRoot, IAgentProvider? provider, bool toolServer) =>
        new(
            ConfigLoader.TryWeights(repositoryRoot),
            provider is null ? null : StepFiles.Serves(provider.Capabilities),
            provider is null
                ? null
                : ToolTransport.Carries(provider.Capabilities, ToolTransport.Serves(provider.Capabilities, toolServer)),
            ConfigLoader.Registered);
}
