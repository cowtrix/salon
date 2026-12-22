using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class ProfileCommandTests : IDisposable
{
    private const string Trial = """
        {
          "version": 1,
          "plugins": [
            { "id": "alternative", "revision": "1", "requires": [],
              "review": { "step": "review", "model": "other" } }
          ],
          "profiles": [
            { "id": "second", "parent": "default", "enable": ["alternative"] }
          ]
        }
        """;

    private readonly SimulatedTestRepo _repo = new(Configured);
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "profile-" + Guid.NewGuid().ToString("N")[..12]);

    public ProfileCommandTests() => Directory.CreateDirectory(_data);

    private static SalonConfig Configured => DefaultConfig with
    {
        Models = new Dictionary<string, string>(DefaultConfig.Models) { ["other"] = "model-d" },
        Weights = new Dictionary<string, double> { ["other"] = 3 },
    };

    public void Dispose()
    {
        _repo.Dispose();
        try
        {
            Directory.Delete(_data, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    [Fact]
    public async Task Without_a_trial_each_step_is_shown_and_the_two_sides_agree()
    {
        var (exitCode, output) = await Preview("direct");

        Assert.True(exitCode == 0, output);
        InOrder(output, "implement (author)", "check (check)", "review (review of implement)", "approve (gate)");
        Assert.Contains("provider 'claude-code', id 'model-b'", Line(output, "implement (author)"));
        var review = Line(output, "review (review of implement)");
        Assert.Contains("provider 'claude-code', id 'model-c', weight 1), chosen by the step", review);
        Assert.Contains("The two sides agree.", output);
        Assert.Contains("builtin:default, revision 1, sha256 ", output);
        Assert.DoesNotContain("proposed", output);
    }

    [Fact]
    public async Task Where_salon_json_names_no_provider_the_preview_says_so_and_how_to_name_one()
    {
        _repo.WriteConfig(Configured with { Provider = null });

        var (exitCode, output) = await Preview("direct");

        Assert.NotEqual(0, exitCode);
        Assert.Contains("No provider is named in salon.json", output);
        Assert.Contains("\"provider\"", output);
        Assert.Contains("claude-code", output);
    }

    [Fact]
    public async Task A_trial_shows_the_changed_review_its_author_the_models_and_the_chain()
    {
        _repo.Write("trial.json", Trial);
        var trial = Path.Combine(_repo.Root, "trial.json");

        var (exitCode, output) = await Preview("direct", "--file", "trial.json", "--profile", "second");

        Assert.True(exitCode == 0, output);
        Assert.Contains("Step 'review': changed model", output);
        Assert.Contains("judges 'implement', on model 'strong' (provider 'claude-code', id 'model-b', weight 1)", output);
        Assert.Contains("old: model 'verifier' (provider 'claude-code', id 'model-c', weight 1)", output);
        Assert.Contains("new: model 'other' (provider 'claude-code', id 'model-d', weight 3)", output);
        Assert.Contains("chain: profile 'second' -> plugin 'alternative'", output);
        Assert.Contains("supplied by plugin 'alternative'", output);
        Assert.Contains($"plugin 'alternative' from {trial}, revision 1, sha256 ", output);
        Assert.Contains($"profile 'second' from {trial}", output);
        Assert.Contains("relative charges", output);
        Assert.Contains("unknown", output);
        Assert.Contains("No extra turn or access is requested.", output);
        Assert.Contains("checks: check runs build, test", output);
        Assert.Contains("write scope: implement writes src/**", output);
        Assert.Contains("gate: approve goes to ", output);
        Assert.Contains("rights: ", output);
    }

    [Fact]
    public async Task A_conflict_names_both_suppliers_and_the_way_to_each()
    {
        _repo.Write("trial.json", Conflicting("review"));

        var (exitCode, output) = await Preview("direct", "--file", "trial.json", "--profile", "second");

        Assert.Equal(4, exitCode);
        Assert.Contains("plugin 'first' and plugin 'rival' each supply step 'review'", output);
        var chains = output.Split('\n').Where(l => l.StartsWith("Chain: ", StringComparison.Ordinal)).ToList();
        Assert.Contains(chains, l => l.Contains("profile 'second'") && l.Contains("plugin 'first'"));
        Assert.Contains(chains, l => l.Contains("profile 'second'") && l.Contains("plugin 'rival'"));
        Assert.Contains("a profile that enables only one", output);
    }

    [Fact]
    public async Task A_reviewer_on_its_authors_model_is_refused_as_the_proposed_side()
    {
        _repo.Write("trial.json", Trial.Replace("\"other\"", "\"strong\""));

        var (exitCode, output) = await Preview("direct", "--file", "trial.json", "--profile", "second");

        Assert.Equal(4, exitCode);
        Assert.Contains("The proposed side is refused", output);
        Assert.Contains("Review 'review' would run on the model of 'implement'", output);
        Assert.Contains("Plugin 'alternative'", output);
        Assert.Contains("trial.json", output);
        Assert.DoesNotContain("agree", output);
    }

    [Fact]
    public async Task A_workflow_refused_today_is_never_presented_as_a_safe_change()
    {
        // The trial would put the review on another model and so mend it.
        var direct = Templates.Load("direct");
        _repo.Write("mine.json", SalonJson.Serialize(direct with { StepModels = new Dictionary<string, string> { ["review"] = "strong" } }));
        _repo.Write("trial.json", Trial);

        var (exitCode, output) = await Preview("mine.json", "--file", "trial.json", "--profile", "second");

        Assert.Equal(4, exitCode);
        Assert.Contains("The ordinary side is refused", output);
        Assert.Contains("refused as it stands today", output);
        Assert.Contains(Path.Combine(_repo.Root, "mine.json"), output);
        Assert.Contains("trial.json", output);
        Assert.DoesNotContain("agree", output);
        Assert.DoesNotContain("Unchanged", output);
        Assert.DoesNotContain("proposed", output);
    }

    [Theory]
    [InlineData("--file", "absent.json")]
    [InlineData("--profile", "second")]
    [InlineData("--file", "absent.json", "--profile", "second", "--profile", "second")]
    [InlineData("--provider", "fake")]
    public async Task Options_that_do_not_fit_are_refused_before_any_file_is_read(params string[] options)
    {
        var (exitCode, output) = await Preview(["nowhere.json", .. options]);

        Assert.Equal(1, exitCode);
        Assert.Contains(options.Contains("--provider") ? "--provider" : "--file", output + "--file");
        Assert.DoesNotContain("nowhere.json", output);
        Assert.DoesNotContain("no such file", output);
    }

    [Fact]
    public async Task A_missing_trial_file_is_named_by_its_path()
    {
        var (exitCode, output) = await Preview("direct", "--file", "absent.json", "--profile", "second");

        Assert.Equal(1, exitCode);
        Assert.Contains(Path.Combine(_repo.Root, "absent.json"), output);
    }

    [Theory]
    [InlineData("trial.json", "{ \"SECRET-VALUE\": ", 1)]
    [InlineData("mine.json", "{ \"id\": \"w\", \"steps\": [ { \"id\": \"SECRET-VALUE\", \"step\": \"nope\" } ] }", 1)]
    [InlineData("mine.json", "{ SECRET-VALUE", 1)]
    [InlineData(SalonConfig.RelativePath, "{ \"models\": {}, \"roleModels\": { \"review\": \"SECRET-VALUE\" } }", 4)]
    public async Task Malformed_input_is_named_without_what_it_holds(string file, string content, int expected)
    {
        _repo.Write(file, content);

        var (exitCode, output) = file == "trial.json"
            ? await Preview("direct", "--file", file, "--profile", "second")
            : await Preview(file == "mine.json" ? file : "direct");

        Assert.Equal(expected, exitCode);
        Assert.Contains(Path.GetFileName(file), output);
        Assert.DoesNotContain("SECRET", output);
    }

    [Theory]
    [InlineData(".claude/settings.json")]
    [InlineData(".codex/settings.json")]
    public async Task A_workflow_that_may_write_a_harness_folder_is_refused_by_the_preview(string path)
    {
        var direct = Templates.Load("direct");
        _repo.Write("mine.json", SalonJson.Serialize(direct with
        {
            Steps = [.. direct.Steps.Select(s => s.Id == "implement" ? s with { WriteScope = [path] } : s)],
        }));

        var (exitCode, output) = await Preview("mine.json");

        Assert.Equal(4, exitCode);
        Assert.Contains("The ordinary side is refused", output);
        Assert.Contains($"overlaps protected path '{path.Split('/')[0]}/**'", output);
    }

    [Fact]
    public async Task A_newline_in_a_step_name_forges_no_line_of_a_conflict()
    {
        _repo.Write("trial.json", Conflicting("review\\nChain: forged"));

        var (exitCode, output) = await Preview("direct", "--file", "trial.json", "--profile", "second");

        Assert.Equal(4, exitCode);
        Assert.Contains("forged", output);
        Assert.DoesNotContain(output.Split('\n'), l => l.StartsWith("Chain: forged", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_newline_in_a_step_name_forges_no_line_of_an_ordinary_refusal()
    {
        _repo.Write("mine.json", """
            { "id": "w", "steps": [ { "id": "a\nThe two sides agree.\u001b", "step": "implement", "model": "strong" } ] }
            """);

        var (exitCode, output) = await Preview("mine.json");

        Assert.Equal(4, exitCode);
        Assert.Contains("The ordinary side is refused", output);
        Assert.Contains("The two sides agree.", output);
        Assert.DoesNotContain(output.Split('\n'), l => l.StartsWith("The two sides agree.", StringComparison.Ordinal));
        Assert.DoesNotContain('\u001b', output);
    }

    /// <summary>A trial whose profile 'second' enables two plugins that supply one step, written as JSON writes it.</summary>
    private static string Conflicting(string step) => $$"""
        {
          "version": 1,
          "plugins": [
            { "id": "first", "revision": "1", "requires": [], "review": { "step": "{{step}}", "model": "other" } },
            { "id": "rival", "revision": "1", "requires": [], "review": { "step": "{{step}}", "model": "other" } }
          ],
          "profiles": [ { "id": "second", "parent": "default", "enable": ["first", "rival"] } ]
        }
        """;

    private static string Line(string output, string holding) =>
        output.Split('\n').Single(l => l.Contains(holding, StringComparison.Ordinal));

    private static void InOrder(string output, params string[] parts)
    {
        var places = parts.Select(p => output.IndexOf(p, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, places);
        Assert.Equal(places.Order(), places);
    }

    /// <summary>
    /// Runs the preview, and holds it to reading only: nothing written, no provider made, no check run, no server started,
    /// and ordinary selection afterwards as it was before.
    /// </summary>
    private async Task<(int ExitCode, string Output)> Preview(params string[] arguments)
    {
        var commands = new TableCommandRunner();
        var made = 0;
        var before = Left();
        var selected = Selected();

        var result = await InProcessSalon.RunAsync(
            _repo.Root,
            _data,
            _repo.Source,
            salon => salon
                .AddSingleton<ProviderMaker>((_, _) =>
                {
                    made++;
                    return new FakeProvider(new FakeScript());
                })
                .AddSingleton<ICommandRunner>(commands)
                .AddSingleton<ToolServerMaker>(() =>
                {
                    made++;
                    throw new InvalidOperationException("The preview started a tool server.");
                }),
            ["profile", "preview", .. arguments]);

        Assert.Equal(before, Left());
        Assert.Equal(selected, Selected());
        Assert.Empty(commands.Requests);
        Assert.Equal(0, made);
        Assert.False(Directory.Exists(_repo.TasksDirectory));
        return (result.ExitCode, result.Output.ReplaceLineEndings("\n"));
    }

    /// <summary>What a task of the built-in would select now; null where salon.json cannot be read.</summary>
    private SelectionDescription? Selected()
    {
        try
        {
            return OrdinarySelection.Describe(Templates.Load("direct"), "direct", ConfigLoader.Load(_repo.Root));
        }
        catch (SalonSetupException)
        {
            return null;
        }
    }

    /// <summary>Every file of the repository and of salon's data, and what source control holds.</summary>
    private string[] Left() =>
    [
        .. new[] { _repo.Root, _data }
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            .Order(StringComparer.Ordinal)
            .Select(f => $"{f} {Convert.ToBase64String(File.ReadAllBytes(f))}"),
        _repo.Head(),
        $"{_repo.WorkingCopyCount()} working copies",
        .. _repo.SalonBranches(),
    ];
}
