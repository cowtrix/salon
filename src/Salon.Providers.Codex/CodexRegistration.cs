namespace Salon.Providers.Codex;

public static class CodexRegistration
{
    public const string SignInAdvice = "Install Codex and sign in by running 'codex login', or give --codex-path <executable>.";

    public static ProviderRegistration Registration { get; } = new(
        CodexProvider.ProviderName,
        [new ProviderOption("codex-path", "executable", ProviderOptionKind.Executable)],
        SignInAdvice,
        NeedsDescription: true,
        HarnessFolders: [".codex/**"],
        ClaimedModelPrefixes: [],
        TakesAnyModelId: false,
        Efforts: ["low", "medium", "high", "xhigh", "max"],
        (options, _) => new CodexProvider(options.GetValueOrDefault("codex-path", "codex")));
}
