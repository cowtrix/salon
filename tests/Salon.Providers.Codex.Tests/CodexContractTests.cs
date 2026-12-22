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
}
