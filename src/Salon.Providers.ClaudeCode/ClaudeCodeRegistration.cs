namespace Salon.Providers.ClaudeCode;

public static class ClaudeCodeRegistration
{
    public const string SignInAdvice = "Install Claude Code and sign in by running 'claude' once, or give --claude-path <executable>.";

    public static ProviderRegistration Registration { get; } = new(
        ClaudeCodeProvider.ProviderName,
        [new ProviderOption("claude-path", "executable", ProviderOptionKind.Executable)],
        SignInAdvice,
        NeedsDescription: true,
        HarnessFolders: [".claude/**"],
        ClaimedModelPrefixes: ["claude-"],
        TakesAnyModelId: false,
        Efforts: ["low", "medium", "high", "xhigh", "max"],
        (options, time) => new ClaudeCodeProvider(time, options.GetValueOrDefault("claude-path", "claude")));
}
