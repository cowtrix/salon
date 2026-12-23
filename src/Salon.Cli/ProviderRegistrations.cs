using Salon.Core;
using Salon.Providers;
using Salon.Providers.ClaudeCode;
using Salon.Providers.Codex;
using Salon.Providers.Fake;

namespace Salon.Cli;

/// <summary>The flags salon itself takes, which no provider may declare as an option.</summary>
internal static class SalonFlags
{
    /// <summary>Of <c>salon task</c>, besides the options of providers.</summary>
    public static IReadOnlyList<string> Task { get; } =
        ["provider", "default-provider", "budget", "description", "description-file", "task-id", "dispatched-by", "specialist", "proposal", "new-address", "steps", "builds", "rewrites", "reshapes", "mend"];

    /// <summary>Of <c>salon eval probes</c>, <c>review</c> and <c>tasks</c>, besides the options of providers.</summary>
    public static IReadOnlyList<string> Eval { get; } = ["provider", "model", "budget", "repeats", "resume"];
}

/// <summary>
/// The providers the command line knows, each as its adapter declares it. The flags, the usage text, how paths are made
/// whole, which tasks need a description and how a provider is made are all built from the list.
/// </summary>
internal sealed class ProviderRegistrations
{
    private readonly IReadOnlyList<ProviderRegistration> _all;

    /// <summary>What <c>salon</c> ships with.</summary>
    public static ProviderRegistrations Shipped { get; } =
        new([FakeRegistration.Registration, ClaudeCodeRegistration.Registration, CodexRegistration.Registration]);

    /// <exception cref="InvalidOperationException">Two registrations share a name or an option, or one declares a flag salon uses.</exception>
    public ProviderRegistrations(IEnumerable<ProviderRegistration> all)
    {
        _all = [.. all];
        var names = new HashSet<string>();
        var options = new Dictionary<string, string>();
        foreach (var registration in _all)
        {
            if (!names.Add(registration.Name))
            {
                throw new InvalidOperationException($"Two providers are registered as '{registration.Name}'.");
            }

            foreach (var option in registration.Options)
            {
                if (SalonFlags.Task.Concat(SalonFlags.Eval).Contains(option.Name))
                {
                    throw new InvalidOperationException($"Provider '{registration.Name}' declares --{option.Name}, which salon uses itself.");
                }

                if (!options.TryAdd(option.Name, registration.Name))
                {
                    throw new InvalidOperationException($"Providers '{options[option.Name]}' and '{registration.Name}' both declare --{option.Name}.");
                }
            }
        }
    }

    public IReadOnlyList<ProviderRegistration> All => _all;

    public IReadOnlyList<string> Names => [.. _all.Select(r => r.Name)];

    /// <summary>What Core is given of the registrations: every folder and claim, whichever provider a run uses.</summary>
    public RegisteredProviders ForCore => new([.. _all.Select(r => r.Registered)]);

    /// <summary>The flags that are options of providers.</summary>
    public IReadOnlyList<string> OptionNames => [.. _all.SelectMany(r => r.Options).Select(o => o.Name)];

    public bool IsRegistered(string name) => _all.Any(r => r.Name == name);

    /// <summary>Where a task is started with the provider, whether it needs a description.</summary>
    /// <exception cref="ArgumentException">No provider is registered under the name.</exception>
    public bool NeedsDescription(string name) =>
        _all.FirstOrDefault(r => r.Name == name)?.NeedsDescription
        ?? throw new ArgumentException($"Unknown provider '{name}'. The registered providers are: {string.Join(", ", Names)}.");

    /// <exception cref="ArgumentException">No provider is registered under the name.</exception>
    public IAgentProvider Make(string name, IReadOnlyDictionary<string, string> options, TimeProvider time) =>
        _all.FirstOrDefault(r => r.Name == name)?.Make(options, time)
        ?? throw new ArgumentException($"Unknown provider '{name}'. The registered providers are: {string.Join(", ", Names)}.");

    /// <summary>The options with their paths made whole by <paramref name="whole"/>. A bare program name is left to be looked up on the path.</summary>
    public Dictionary<string, string> Whole(IReadOnlyDictionary<string, string> options, Func<string, string> whole)
    {
        var made = options.ToDictionary(o => o.Key, o => o.Value);
        foreach (var option in _all.SelectMany(r => r.Options))
        {
            if (made.TryGetValue(option.Name, out var value)
                && (option.Kind == ProviderOptionKind.File || value.IndexOfAny(['/', '\\']) >= 0))
            {
                made[option.Name] = whole(value);
            }
        }

        return made;
    }

    /// <summary>The usage lines of <c>salon task --provider</c>, one for each provider.</summary>
    public string TaskUsage() => string.Join("\n", _all.Select(r =>
    {
        var options = string.Concat(r.Options.Select(o => o.Required ? $" --{o.Name} <{o.Placeholder}>" : $" [--{o.Name} <{o.Placeholder}>]"));
        var description = r.NeedsDescription ? " --description <text> | --description-file <path>" : " [--description <text> | --description-file <path>]";
        return $"salon task <workflow> --provider {r.Name}{options} [--budget <weighted tokens>]{description} [--task-id <id>]";
    }));

    /// <summary>The options of every provider, as the usage text shows them together.</summary>
    public string OptionsUsage() =>
        $"[{string.Join(" | ", _all.SelectMany(r => r.Options).Select(o => $"--{o.Name} <{o.Placeholder}>"))}]";
}
