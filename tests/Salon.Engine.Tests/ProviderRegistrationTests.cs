using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Providers;
using Salon.Providers.ClaudeCode;
using Salon.Providers.Codex;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class ProviderRegistrationTests
{
    private static ProviderRegistration MadeUp(string name, string option, Func<IReadOnlyDictionary<string, string>, IAgentProvider>? make = null) => new(
        name,
        [new ProviderOption(option, "thing", ProviderOptionKind.File)],
        "Sign in to the made-up harness.",
        NeedsDescription: false,
        HarnessFolders: [],
        ClaimedModelPrefixes: [],
        TakesAnyModelId: false,
        Efforts: [],
        (options, _) => (make ?? (_ => throw new InvalidOperationException("Not made.")))(options));

    [Theory]
    [InlineData("fake", ".codex/config.toml")]
    [InlineData("codex", ".codex/config.toml")]
    [InlineData("claude-code", ".codex/config.toml")]
    [InlineData("fake", ".claude/settings.json")]
    [InlineData("codex", ".claude/settings.json")]
    public void An_author_on_any_provider_cannot_change_the_harness_folder_of_another(string provider, string path)
    {
        var config = new SalonConfig { Provider = provider, Registered = ProviderRegistrations.Shipped.ForCore };
        var step = new Step { Id = "a", Kind = StepKind.Author, WriteScope = ["**"] };

        Assert.Equal([path], WriteDecision.OutsideScope(step, Policy.ProtectedPaths(config), [path, "src/fine.cs"]));
    }

    [Fact]
    public void Harness_folders_stay_protected_where_salon_json_cannot_be_read()
    {
        var step = new Step { Id = "a", Kind = StepKind.Author, WriteScope = ["**"] };
        var guarded = Policy.ProtectedPaths(ProviderRegistrations.Shipped.ForCore);

        Assert.Equal([".codex/a", ".claude/b"], WriteDecision.OutsideScope(step, guarded, [".codex/a", ".claude/b", "src/fine.cs"]));
    }

    [Fact]
    public void A_configuration_that_is_loaded_protects_the_harness_folders_of_the_registered_providers()
    {
        var root = Directory.CreateTempSubdirectory("salon-config-");
        try
        {
            Directory.CreateDirectory(Path.Combine(root.FullName, "docs", "salon"));
            File.WriteAllText(Path.Combine(root.FullName, SalonConfig.RelativePath), "{}");

            Assert.True(Policy.IsProtected(Policy.ProtectedPaths(ConfigLoader.Load(root.FullName)), ".codex/config.toml"));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData("codex", "claude-opus-4", "claude-code")]
    [InlineData("claude-code", "gpt-5", null)]
    [InlineData("claude-code", "opus", null)]
    [InlineData("codex", "Claude-Opus-4", "claude-code")]
    [InlineData("codex", "gpt-5", null)]
    [InlineData("codex", "gpt-5-codex", null)]
    [InlineData("fake", "claude-opus-4", null)]
    public void A_model_id_is_unfit_for_a_provider_where_only_another_claims_its_prefix(string provider, string id, string? claimedBy)
    {
        var claimed = ProviderRegistrations.Shipped.ForCore.ClaimedAgainst(provider, id);

        Assert.Equal(claimedBy, claimed?.Name);
    }

    private static SalonConfig Mapped(string provider, params (string Level, string Id)[] levels) => new()
    {
        Provider = provider,
        Models = levels.ToDictionary(l => l.Level, l => l.Id),
        Registered = ProviderRegistrations.Shipped.ForCore,
    };

    [Fact]
    public async Task A_codex_task_started_with_a_claude_model_id_is_refused_and_nothing_is_recorded()
    {
        using var commanded = new CommandedRepo();
        commanded.Repo.WriteConfig(SimulatedTestRepo.DefaultConfig with
        {
            Models = new Dictionary<string, string> { ["cheap"] = "claude-haiku", ["strong"] = "claude-opus-4", ["verifier"] = "claude-sonnet" },
        });

        var (exitCode, output) = await commanded.Salon("task", commanded.Workflow(CommandedRepo.Unchecked), "--provider", "codex", "--description", "words");

        Assert.NotEqual(0, exitCode);
        Assert.Contains("claude-opus-4", output);
        Assert.Contains("'codex'", output);
        Assert.Contains("'claude-code'", output);
        Assert.False(Directory.Exists(commanded.Repo.TasksDirectory) && Directory.GetFileSystemEntries(commanded.Repo.TasksDirectory).Length > 0);
    }

    [Fact]
    public void A_step_whose_level_names_another_provider_is_checked_against_that_provider()
    {
        var config = Mapped("claude-code", ("strong", "opus")) with
        {
            Providers = new Dictionary<string, ProviderModels>
            {
                ["claude-code"] = new(new Dictionary<string, string> { ["strong"] = "opus", ["cheap"] = "opus", ["verifier"] = "opus" }, new Dictionary<string, double>()),
                ["codex"] = new(new Dictionary<string, string> { ["strong"] = "claude-x" }, new Dictionary<string, double>()),
            },
        };
        var workflow = CommandedRepo.Unchecked with
        {
            Steps = [.. CommandedRepo.Unchecked.Steps.Select(s => s.RunsOnProvider ? s with { Model = "codex/strong" } : s)],
        };

        var unfit = ModelSelection.Unfit(config, "claude-code", workflow);

        var one = Assert.Single(unfit);
        Assert.Equal(("claude-x", "codex", "claude-code"), (one.Id, one.Provider, one.ClaimedBy));
    }

    [Fact]
    public void A_level_that_no_step_names_is_still_checked_against_the_provider_of_the_run()
    {
        var config = Mapped("codex", ("cheap", "gpt-5"), ("strong", "gpt-5"), ("verifier", "gpt-5"), ("spare", "claude-x"));

        var one = Assert.Single(ModelSelection.Unfit(config, "codex", CommandedRepo.Unchecked));

        Assert.Equal(("claude-x", "codex", "claude-code"), (one.Id, one.Provider, one.ClaimedBy));
    }

    [Theory]
    [InlineData("codex", "claude-opus-4", 1)]
    [InlineData("claude-code", "gpt-5", 0)]
    [InlineData("claude-code", "opus", 0)]
    [InlineData("fake", "claude-opus-4", 0)]
    public void A_conversation_role_is_unfit_where_its_model_is_claimed_by_another_provider(string provider, string id, int unfit)
    {
        var config = Mapped(provider, ("strong", id)) with { RoleModels = new Dictionary<string, string> { ["desk"] = "strong" } };

        Assert.Equal(unfit, ModelSelection.UnfitForRole(config, provider, "desk").Count);
        Assert.Equal(unfit, ModelSelection.UnfitForRole(config with { RoleModels = new Dictionary<string, string>() }, provider, "desk").Count);
    }

    [Theory]
    [InlineData("codex", "high", false)]
    [InlineData("claude-code", "low", true)]
    [InlineData("claude-code", "medium", true)]
    [InlineData("claude-code", "high", true)]
    [InlineData("claude-code", "xhigh", true)]
    [InlineData("claude-code", "max", true)]
    [InlineData("codex", null, true)]
    [InlineData("claude-code", null, true)]
    [InlineData("fake", "low", true)]
    [InlineData("fake", "medium", true)]
    [InlineData("fake", "high", true)]
    [InlineData("fake", "xhigh", true)]
    [InlineData("fake", "max", true)]
    public void A_provider_takes_an_effort_only_where_its_registration_lists_it_and_always_takes_none(string provider, string? effort, bool takes)
    {
        Assert.Equal(takes, ProviderRegistrations.Shipped.ForCore.Takes(provider, effort));
    }

    [Fact]
    public void A_provider_whose_registration_lists_no_effort_takes_none_but_the_absence_of_one()
    {
        var registered = new ProviderRegistrations([MadeUp("made-up", "made-option")]).ForCore;

        Assert.False(registered.Takes("made-up", "low"));
        Assert.True(registered.Takes("made-up", null));
    }

    [Fact]
    public void An_effort_of_a_model_entry_or_of_stepModels_is_unfit_where_the_provider_takes_none_and_a_model_without_one_is_fit()
    {
        var plain = Mapped("codex", ("cheap", "gpt-5"), ("strong", "gpt-5"), ("verifier", "gpt-5"));
        Assert.Empty(ModelSelection.Unfit(plain, "codex", CommandedRepo.Unchecked));

        var entry = plain with { Efforts = new Dictionary<string, string> { ["spare"] = "high" }, Models = new Dictionary<string, string>(plain.Models) { ["spare"] = "gpt-5" } };
        var refused = Assert.Single(ModelSelection.Unfit(entry, "codex", CommandedRepo.Unchecked));
        Assert.Equal(("gpt-5", "codex", null, "high"), (refused.Id, refused.Provider, refused.ClaimedBy, refused.Effort));
        Assert.Contains("'gpt-5'", refused.Message);
        Assert.Contains("'codex'", refused.Message);
        Assert.Contains("'high'", refused.Message);

        var step = CommandedRepo.Unchecked.Steps.First(s => s.RunsOnProvider);
        var staged = CommandedRepo.Unchecked with { StepModels = new Dictionary<string, string> { [step.Id] = "strong:max" } };
        Assert.Equal("max", Assert.Single(ModelSelection.Unfit(plain, "codex", staged)).Effort);
        Assert.Empty(ModelSelection.Unfit(plain with { Provider = "fake" }, "fake", staged));
    }

    [Theory]
    [InlineData("codex", 1)]
    [InlineData("claude-code", 0)]
    [InlineData("fake", 0)]
    public void A_conversation_role_is_unfit_where_its_model_has_an_effort_the_provider_does_not_take(string provider, int unfit)
    {
        var config = Mapped(provider, ("strong", "model-x")) with { Efforts = new Dictionary<string, string> { ["strong"] = "high" } };
        var named = config with { RoleModels = new Dictionary<string, string> { ["desk"] = "strong" } };

        Assert.Equal(unfit, ModelSelection.UnfitForRole(named, provider, "desk").Count);
        Assert.Equal(unfit, ModelSelection.UnfitForRole(config, provider, "desk").Count);
        Assert.Empty(ModelSelection.UnfitForRole(named with { Efforts = new Dictionary<string, string>() }, provider, "desk"));
    }

    [Fact]
    public async Task A_codex_task_whose_model_entry_has_an_effort_is_refused_and_nothing_is_recorded()
    {
        using var commanded = new CommandedRepo();
        commanded.Repo.WriteConfig(SimulatedTestRepo.DefaultConfig with
        {
            Models = new Dictionary<string, string> { ["cheap"] = "gpt-5-mini", ["strong"] = "gpt-5", ["verifier"] = "gpt-5-codex" },
            Efforts = new Dictionary<string, string> { ["strong"] = "high" },
        });

        var (exitCode, output) = await commanded.Salon("task", commanded.Workflow(CommandedRepo.Unchecked), "--provider", "codex", "--description", "words");

        Assert.NotEqual(0, exitCode);
        Assert.Contains("'gpt-5'", output);
        Assert.Contains("'codex'", output);
        Assert.Contains("'high'", output);
        Assert.False(Directory.Exists(commanded.Repo.TasksDirectory) && Directory.GetFileSystemEntries(commanded.Repo.TasksDirectory).Length > 0);
    }

    [Fact]
    public async Task A_provider_that_is_registered_is_taken_by_the_command_line_with_its_name_and_option()
    {
        using var commanded = new CommandedRepo();
        string? given = null;
        var made = MadeUp("made-up", "made-option", options =>
        {
            given = options["made-option"];
            return new FakeProvider(SimulatedTestRepo.Script(CommandedRepo.Passing));
        });

        var (exitCode, output) = await commanded.Salon(
            salon => salon.AddSingleton(new ProviderRegistrations([made])),
            "task", commanded.Workflow(CommandedRepo.Unchecked), "--provider", "made-up", "--made-option", "thing.txt");

        Assert.Equal(0, exitCode);
        Assert.True(Path.IsPathRooted(given), $"The file option is made whole: {given}. {output}");
        Assert.EndsWith("thing.txt", given);
    }

    private static ProviderRegistration Third() => new(
        "third-harness",
        [new ProviderOption("third-path", "executable", ProviderOptionKind.File)],
        "Sign in to the third harness.",
        NeedsDescription: false,
        HarnessFolders: [".third/**"],
        ClaimedModelPrefixes: ["third-"],
        TakesAnyModelId: false,
        Efforts: [],
        (options, _) => new FakeProvider(SimulatedTestRepo.Script(CommandedRepo.Passing)));

    private static ProviderRegistrations WithThird() =>
        new([FakeRegistration.Registration, ClaudeCodeRegistration.Registration, CodexRegistration.Registration, Third()]);

    [Fact]
    public async Task A_third_adapter_is_taken_by_the_command_line_the_protected_paths_and_the_model_ids_with_no_other_change()
    {
        using var commanded = new CommandedRepo();
        var (exitCode, output) = await commanded.Salon(
            salon => salon.AddSingleton(WithThird()),
            "task", commanded.Workflow(CommandedRepo.Unchecked), "--provider", "third-harness", "--third-path", "thing.txt");
        Assert.True(exitCode == 0, output);

        var config = SalonJson.ParseConfig("{}", WithThird().ForCore) with { Provider = "claude-code" };
        var step = new Step { Id = "a", Kind = StepKind.Author, WriteScope = ["**"] };
        Assert.Equal([".third/x"], WriteDecision.OutsideScope(step, Policy.ProtectedPaths(config), [".third/x", "src/fine.cs"]));

        Assert.Equal("third-harness", WithThird().ForCore.ClaimedAgainst("codex", "third-model")?.Name);
        Assert.Equal("third-harness", WithThird().ForCore.ClaimedAgainst("claude-code", "third-model")?.Name);
        Assert.Null(WithThird().ForCore.ClaimedAgainst("third-harness", "third-model"));
        Assert.Equal("claude-code", WithThird().ForCore.ClaimedAgainst("third-harness", "claude-opus-4")?.Name);
    }

    [Fact]
    public async Task A_provider_that_is_not_registered_is_refused_before_the_description_is_asked_for()
    {
        using var commanded = new CommandedRepo();

        var (exitCode, output) = await commanded.Salon(
            salon => salon.AddSingleton(new ProviderRegistrations([MadeUp("made-up", "made-option"), MadeUp("other", "other-option")])),
            "task", commanded.Workflow(CommandedRepo.Unchecked), "--provider", "nope");

        Assert.NotEqual(0, exitCode);
        Assert.Contains("Unknown provider 'nope'", output);
        Assert.Contains("made-up, other", output);
        Assert.DoesNotContain("needs a description", output);
    }

    [Fact]
    public void Every_providers_usage_line_takes_a_budget_and_a_task_id()
    {
        var lines = ProviderRegistrations.Shipped.TaskUsage().Split('\n');

        Assert.All(lines, line =>
        {
            Assert.Contains("[--budget <weighted tokens>]", line);
            Assert.Contains("[--task-id <id>]", line);
        });
    }

    [Fact]
    public void Two_providers_that_declare_one_option_are_refused_naming_both()
    {
        var e = Assert.Throws<InvalidOperationException>(() => new ProviderRegistrations([MadeUp("one", "shared"), MadeUp("two", "shared")]));

        Assert.Contains("--shared", e.Message);
        Assert.Contains("'one'", e.Message);
        Assert.Contains("'two'", e.Message);
    }

    [Theory]
    [InlineData("budget")]
    [InlineData("task-id")]
    [InlineData("model")]
    [InlineData("resume")]
    public void A_provider_that_declares_an_option_salon_uses_is_refused_naming_it(string option)
    {
        var e = Assert.Throws<InvalidOperationException>(() => new ProviderRegistrations([MadeUp("greedy", option)]));

        Assert.Contains($"--{option}", e.Message);
        Assert.Contains("'greedy'", e.Message);
    }

    [Fact]
    public async Task A_harness_that_cannot_be_started_is_reported_with_its_providers_sign_in_advice()
    {
        var missing = Path.Combine(Path.GetTempPath(), "salon-tests", "no-such-" + Guid.NewGuid().ToString("N")[..8], "harness");
        var folder = Directory.CreateTempSubdirectory("salon-advice-");
        try
        {
            foreach (var (registration, option, model) in new[]
            {
                (ClaudeCodeRegistration.Registration, "claude-path", "claude-x"),
                (CodexRegistration.Registration, "codex-path", "gpt-x"),
            })
            {
                var provider = registration.Make(new Dictionary<string, string> { [option] = missing }, TimeProvider.System);
                var request = new StepRequest
                {
                    TaskId = "t",
                    StepId = "implement",
                    Attempt = 1,
                    Role = "author",
                    Prompt = "go",
                    Model = model,
                    WorkingDirectory = folder.FullName,
                    ScratchDirectory = folder.FullName,
                };

                var e = await Assert.ThrowsAsync<Win32Exception>(async () =>
                {
                    await foreach (var _ in provider.RunStepAsync(request, CancellationToken.None))
                    {
                    }
                });

                Assert.Contains(registration.SignInAdvice, e.Message);
            }
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
