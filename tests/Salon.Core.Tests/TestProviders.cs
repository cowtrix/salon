using Salon.Core;

namespace Salon.Core.Tests;

/// <summary>
/// The providers the program registers, as Core is given them. Core's tests cannot reach the adapters, so this lists the
/// harness folders of the shipped ones: the one place a Core test takes them from.
/// </summary>
internal static class TestProviders
{
    internal static RegisteredProviders Registered { get; } = new(
    [
        new("claude-code", [".claude/**"], ["claude-"], false, ["low", "medium", "high", "xhigh", "max"]),
        new("codex", [".codex/**"], [], false, ["low", "medium", "high", "xhigh", "max"]),
        new("fake", [], [], true, ["low", "medium", "high", "xhigh", "max"]),
    ]);

    /// <summary>What a step may not write: salon's own paths and the registered harness folders.</summary>
    internal static IReadOnlyList<string> Protected { get; } = Policy.ProtectedPaths(Registered);

    internal static IReadOnlyList<Violation> Validate(Workflow workflow, bool inPlan = false) => Validator.Validate(workflow, Protected, inPlan);

    /// <summary>The configuration of a document that names no provider is of one that names claude-code, which the models then serve.</summary>
    internal static SalonConfig Parse(string json) =>
        SalonJson.ParseConfig(json, Registered) is { Provider: null } config ? config with { Provider = "claude-code" } : SalonJson.ParseConfig(json, Registered);
}
