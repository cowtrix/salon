using Salon.Core;

namespace Salon.Providers.Fake;

public static class FakeRegistration
{
    public static ProviderRegistration Registration { get; } = new(
        "fake",
        [new ProviderOption("script", "script.json", ProviderOptionKind.File, Required: true)],
        "The fake provider runs no program: give --script <script.json>.",
        NeedsDescription: false,
        HarnessFolders: [],
        ClaimedModelPrefixes: [],
        TakesAnyModelId: true,
        Efforts: [.. Effort.All],
        (options, _) => options.TryGetValue("script", out var script)
            ? new FakeProvider(FakeScript.Load(script))
            : throw new ArgumentException("The fake provider needs --script <script.json>."));
}
