using Salon.Core;

namespace Salon.Engine.Tests;

public class ClaimWarningsTests
{
    private static readonly ResourceBudget Machine = ResourceBudget.Of(memoryMb: 8192, processors: 4);

    [Fact]
    public void A_claim_larger_than_the_budget_is_warned_of_with_the_check_and_both_numbers()
    {
        var config = SalonJson.ParseConfig("""
            { "checks": { "test": { "run": "t", "claims": { "memoryMb": 16384, "cpus": 2 } } } }
            """);

        var warning = Assert.Single(ClaimWarnings.Of(config, Machine));

        Assert.Contains("'test'", warning);
        Assert.Contains("16384", warning);
        Assert.Contains("8192", warning);
        Assert.Contains("memoryMb", warning);
    }

    [Fact]
    public void A_tool_of_its_own_claim_is_warned_of_by_its_name()
    {
        var config = SalonJson.ParseConfig("""
            { "checks": { "build": "b" }, "tools": { "build": { "claims": { "cpus": 16 } } } }
            """);

        var warning = Assert.Single(ClaimWarnings.Of(config, Machine));

        Assert.Contains("'build'", warning);
        Assert.Contains("16", warning);
        Assert.Contains("4", warning);
    }

    [Fact]
    public void Each_resource_that_is_too_large_is_warned_of()
    {
        var config = SalonJson.ParseConfig("""
            { "checks": { "test": { "run": "t", "claims": { "memoryMb": 16384, "cpus": 64 } } } }
            """);

        Assert.Equal(2, ClaimWarnings.Of(config, Machine).Count);
    }

    [Fact]
    public void Claims_that_fit_and_a_config_without_claims_give_no_warning()
    {
        var fits = SalonJson.ParseConfig("""
            { "checks": { "test": { "run": "t", "claims": { "memoryMb": 8192, "cpus": 4 } } } }
            """);
        var none = SalonJson.ParseConfig("""{ "checks": { "test": "t" } }""");

        Assert.Empty(ClaimWarnings.Of(fits, Machine));
        Assert.Empty(ClaimWarnings.Of(none, Machine));
    }
}
