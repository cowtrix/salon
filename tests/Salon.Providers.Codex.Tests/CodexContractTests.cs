using System.Text.Json;
using Salon.Providers.Tests;

namespace Salon.Providers.Codex.Tests;

public sealed class CodexContractTests : AdapterContractTests
{
    protected override IAgentProvider Provider(string stub) => new CodexProvider(stub);

    protected override IReadOnlyList<string> OfferedTools(IReadOnlyList<string> arguments)
    {
        const string Key = "mcp_servers.salon.enabled_tools=";
        return JsonSerializer.Deserialize<string[]>(arguments.Single(a => a.StartsWith(Key, StringComparison.Ordinal))[Key.Length..])!;
    }

    [Fact]
    [Trait("Tier", "process")]
    public async Task An_effort_is_passed_to_codex_as_its_reasoning_effort()
    {
        await RunAsync(Request("author") with { Effort = "high" });

        Assert.Contains("model_reasoning_effort=\"high\"", File.ReadAllLines(Path.Combine(Out, "stub.args")));
    }

    [Fact]
    [Trait("Tier", "process")]
    public async Task No_reasoning_effort_is_passed_where_no_effort_is_set()
    {
        await RunAsync(Request("author") with { Effort = null });

        Assert.DoesNotContain(File.ReadAllLines(Path.Combine(Out, "stub.args")), a => a.Contains("model_reasoning_effort", StringComparison.Ordinal));
    }
}
