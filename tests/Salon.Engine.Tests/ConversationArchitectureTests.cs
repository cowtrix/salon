using Salon.Core;
using Salon.Providers;

namespace Salon.Engine.Tests;

public class ConversationArchitectureTests
{
    private static readonly string[] ProviderNames =
        ["ClaudeCode", "Claude Code", "claude-code", "ClaudeCommand", "ClaudeStream", "Salon.Providers.Codex", "CodexProvider", "CodexStream", "Salon.Providers.Fake", "FakeProvider", "FakeScript"];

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

    [Fact]
    public void No_source_file_of_core_or_the_engine_names_a_provider_apart_from_the_configured_default_and_its_protected_folder()
    {
        var allowed = Path.Combine("Salon.Core", "SalonConfig.cs");
        foreach (var project in new[] { "Salon.Core", "Salon.Engine" })
        {
            var files = Directory.EnumerateFiles(Path.Combine(SourceRoot(), project), "*.*", SearchOption.AllDirectories)
                .Where(f => f.EndsWith(".cs", StringComparison.Ordinal) || f.EndsWith(".csproj", StringComparison.Ordinal) || f.EndsWith(".json", StringComparison.Ordinal))
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
                .Where(f => !f.EndsWith(allowed, StringComparison.Ordinal))
                .ToList();

            Assert.Contains(files, f => Path.GetFileName(f) is "Conversation.cs" or "ConversationHost.cs");
            foreach (var file in files)
            {
                var text = File.ReadAllText(file);
                Assert.DoesNotContain(ProviderNames, name => text.Contains(name, StringComparison.Ordinal));
            }
        }
    }

    [Fact]
    public void The_project_files_of_core_and_the_engine_reference_no_provider_but_the_abstractions()
    {
        foreach (var project in new[] { "Salon.Core", "Salon.Engine" })
        {
            var text = File.ReadAllText(Path.Combine(SourceRoot(), project, $"{project}.csproj"));
            Assert.DoesNotContain("Providers.ClaudeCode", text, StringComparison.Ordinal);
            Assert.DoesNotContain("Providers.Codex", text, StringComparison.Ordinal);
            Assert.DoesNotContain("Providers.Fake", text, StringComparison.Ordinal);
        }
    }
}
