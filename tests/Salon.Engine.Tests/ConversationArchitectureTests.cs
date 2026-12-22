using System.Text.RegularExpressions;
using Salon.Cli;
using Salon.Core;
using Salon.Providers;

namespace Salon.Engine.Tests;

/// <summary>
/// Holds that no provider has special standing: a provider's names stand only in its adapter, in
/// <c>src/Salon.Cli/ProviderRegistrations.cs</c> and in the <c>ProjectReference</c> lines of <c>Salon.Cli.csproj</c>.
/// The names are taken from the shipped registrations and their adapters' assemblies. A third adapter touches its own
/// project, its tests, <c>ProviderRegistrations.cs</c>, one <c>ProjectReference</c> in <c>Salon.Cli.csproj</c> and
/// <c>Salon.slnx</c>, and nothing in Core, the engine, the page or the command line's lists.
/// </summary>
public class ConversationArchitectureTests
{
    private static string SourceRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "Salon.slnx")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory.FullName, "src");
    }

    [Fact]
    public void The_conversation_contract_lives_in_the_provider_abstractions_and_core_and_the_engine_hold_no_provider_name()
    {
        Assert.Equal("Salon.Providers.Abstractions", typeof(IConversationProvider).Assembly.GetName().Name);
        Assert.Equal("Salon.Providers.Abstractions", typeof(TurnRequest).Assembly.GetName().Name);
        Assert.Equal("Salon.Providers.Abstractions", typeof(AgentSessionLost).Assembly.GetName().Name);
        Assert.Equal("Salon.Core", typeof(ConversationState).Assembly.GetName().Name);
        Assert.Equal("Salon.Engine", typeof(ConversationHost).Assembly.GetName().Name);

        var references = typeof(ConversationHost).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();
        Assert.DoesNotContain(references, name => name.StartsWith("Salon.Providers.", StringComparison.Ordinal) && name != "Salon.Providers.Abstractions");
        Assert.DoesNotContain(typeof(ConversationState).Assembly.GetReferencedAssemblies(), a => a.Name!.StartsWith("Salon", StringComparison.Ordinal));
    }

    /// <summary>
    /// The fake provider, which the page's made-up worlds and the tests may name; Core, the engine and the other adapters'
    /// projects may not.
    /// </summary>
    private const string Fake = "fake";

    /// <summary>
    /// Words that mention a harness without being a name the registration or the adapter's types carry: the product's own
    /// name, in any case. Found by hand, since no assembly says what its harness is called.
    /// </summary>
    private static readonly Dictionary<string, string[]> ProductNames = new()
    {
        ["claude-code"] = ["Claude"],
        ["codex"] = ["Codex"],
    };

    private sealed record ProviderName(string Provider, string Adapter, Regex Pattern);

    private static IEnumerable<ProviderName> NamesOf(ProviderRegistration registration, IEnumerable<string> commonTypes)
    {
        var adapter = registration.Make.Method.DeclaringType!.Assembly;
        var assembly = adapter.GetName().Name!;
        ProviderName Of(Regex pattern) => new(registration.Name, assembly, pattern);
        static Regex Plain(string text, RegexOptions options = RegexOptions.None) => new(Regex.Escape(text), options | RegexOptions.CultureInvariant);

        // A name or an option is a common word as often as not, so only its quoted or flag form counts.
        foreach (var word in registration.Options.Select(o => o.Name).Prepend(registration.Name))
        {
            yield return Of(new($"""(?:["']|--){Regex.Escape(word)}(?:["']|(?![\w-]))""", RegexOptions.CultureInvariant));
        }

        yield return Of(Plain(assembly));
        foreach (var folder in registration.HarnessFolders)
        {
            yield return Of(Plain(folder.Replace("/**", "", StringComparison.Ordinal)));
        }

        foreach (var prefix in registration.ClaimedModelPrefixes)
        {
            yield return Of(Plain(prefix, RegexOptions.IgnoreCase));
        }

        // A type another project of salon also has (a plain `Registration`, say) is not a mention of this adapter.
        foreach (var type in adapter.GetTypes().Where(t => !t.IsNested).Select(t => t.Name)
            .Where(n => n.All(char.IsLetterOrDigit) && !commonTypes.Contains(n)))
        {
            yield return Of(new($@"(?<![A-Za-z0-9_]){type}(?![A-Za-z0-9_])", RegexOptions.CultureInvariant));
        }

        foreach (var product in ProductNames.GetValueOrDefault(registration.Name, []))
        {
            yield return Of(Plain(product, RegexOptions.IgnoreCase));
        }
    }

    /// <summary>
    /// Skipped: build output, and the cases of the evals, which are repositories of other people's code made up to be
    /// worked on, not salon's own.
    /// </summary>
    private static bool IsSalonsOwn(string root, string file)
    {
        var parts = Path.GetRelativePath(root, file).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return !parts.Contains("bin") && !parts.Contains("obj") && !(parts[0] == "Salon.Eval" && parts.Length > 1 && parts[1] == "Cases");
    }

    private static readonly string[] Extensions = [".cs", ".csproj", ".md", ".json", ".razor", ".js", ".css"];

    [Fact]
    public void No_source_of_salon_names_a_provider_outside_its_adapter_the_file_of_registrations_and_the_references_of_the_command_line()
    {
        var root = SourceRoot();
        var registrations = ProviderRegistrations.Shipped.All;
        var common = new[] { typeof(SalonConfig), typeof(ConversationHost), typeof(IAgentProvider) }
            .SelectMany(t => t.Assembly.GetTypes()).Select(t => t.Name).ToHashSet();
        var names = registrations.SelectMany(r => NamesOf(r, common)).ToList();
        foreach (var registration in registrations)
        {
            Assert.Contains(names, n => n.Provider == registration.Name && n.Pattern.IsMatch(n.Adapter));
        }

        var files = Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
            .Where(f => Extensions.Contains(Path.GetExtension(f)) && IsSalonsOwn(root, f))
            .ToList();
        Assert.Contains(files, f => Path.GetFileName(f) is "Conversation.cs" or "ConversationHost.cs");

        var found = new List<string>();
        foreach (var file in files)
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            var project = relative.Split('/')[0];
            var isRegistrations = relative == "Salon.Cli/ProviderRegistrations.cs";
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                if (isRegistrations || (relative == "Salon.Cli/Salon.Cli.csproj" && lines[i].Contains("<ProjectReference", StringComparison.Ordinal)))
                {
                    continue;
                }

                foreach (var name in names.Where(n => n.Adapter != project && n.Pattern.IsMatch(lines[i])))
                {
                    var fakeIsForbidden = project is "Salon.Core" or "Salon.Engine" || project.StartsWith("Salon.Providers.", StringComparison.Ordinal);
                    if (name.Provider != Fake || fakeIsForbidden)
                    {
                        found.Add($"{relative}:{i + 1} names '{name.Provider}' ({name.Pattern})");
                    }
                }
            }
        }

        Assert.True(found.Count == 0, string.Join('\n', found));
    }
}
