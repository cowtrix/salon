using Salon.Providers.Tests;

namespace Salon.Providers.ClaudeCode.Tests;

public sealed class ClaudeCodeContractTests : AdapterContractTests
{
    protected override IAgentProvider Provider(string stub) => new ClaudeCodeProvider(TimeProvider.System, stub);

    protected override IReadOnlyList<string> OfferedTools(IReadOnlyList<string> arguments) =>
        [.. arguments[arguments.ToList().IndexOf("--allowedTools") + 1].Split(',').Select(tool => tool["mcp__salon__".Length..])];
}
