using Salon.Core.Tests;

namespace Salon.Engine.Tests;

public class RegisteredProvidersCopyTests
{
    [Fact]
    public void The_providers_Core_tests_list_by_hand_are_those_the_program_registers()
    {
        static string[] Describe(Salon.Core.RegisteredProviders registered) =>
        [
            .. registered.All.Select(p => $"{p.Name}|{string.Join(",", p.HarnessFolders)}|{string.Join(",", p.ClaimedModelPrefixes)}|{p.TakesAnyModelId}|{string.Join(",", p.Efforts)}").Order(StringComparer.Ordinal)
        ];

        Assert.Equal(Describe(Salon.Cli.ProviderRegistrations.Shipped.ForCore), Describe(TestProviders.Registered));
    }
}
