using System.Runtime.CompilerServices;

namespace Salon.Engine.Tests;

/// <summary>The data folder of every process a test starts without one of its own: never the machine's.</summary>
internal static class TestDataFolder
{
    public const string Variable = "SALON_HOME";

    /// <summary>
    /// The machine's queue would have a test's checks wait behind the check that runs the tests. The budget here is
    /// small, so that a claim of a third of it is admitted on a busy machine.
    /// </summary>
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void KeepOffTheRealFolder()
    {
        var home = Path.Combine(Path.GetTempPath(), "salon-tests", $"home-unset-{Environment.ProcessId}");
        Directory.CreateDirectory(home);
        File.WriteAllText(Path.Combine(home, MachineBudget.FileName), """{ "memoryMb": 300, "cpus": 48 }""");
        Environment.SetEnvironmentVariable(Variable, home);
    }

    /// <summary>What the program gives the loader of configurations: the providers that ship.</summary>
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterTheShippedProviders() => ConfigLoader.Register(Salon.Cli.ProviderRegistrations.Shipped.ForCore);
}
