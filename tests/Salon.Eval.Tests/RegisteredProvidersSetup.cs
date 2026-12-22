using System.Runtime.CompilerServices;
using Salon.Core;
using Salon.Engine;

namespace Salon.Eval.Tests;

/// <summary>Stands in for the program, which gives the loader of configurations the providers it registers.</summary>
internal static class RegisteredProvidersSetup
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register() => ConfigLoader.Register(Salon.Cli.ProviderRegistrations.Shipped.ForCore);
}
