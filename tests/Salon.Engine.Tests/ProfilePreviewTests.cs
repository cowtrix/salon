using System.Text;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A profile's comparison against what the driver asks of a provider for the same workflow.</summary>
public class ProfilePreviewTests
{
    private const string Assembled = """
        {
          "id": "w",
          "steps": [
            { "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] },
            { "id": "check", "step": "check" },
            { "id": "review", "step": "review", "model": "verifier", "verifies": ["implement"] },
            { "id": "approve", "step": "approve" }
          ]
        }
        """;

    private static SalonConfig Configured => DefaultConfig with
    {
        Models = new Dictionary<string, string>
        {
            ["cheap"] = "model-a",
            ["strong"] = "model-b",
            ["verifier"] = "model-c",
            ["other"] = "model-c",
            ["twin"] = "model-b",
        },
        Scopes = new Dictionary<string, ScopeConfig> { ["code"] = new() { Paths = ["src/**"] } },
    };

    /// <summary>With a step model, so that binding assigns every agent step.</summary>
    private static Workflow Assemble() => Assembly.Build(
        Assembled,
        Configured with { Provider = "fake" },
        Assembly.Id,
        new Dictionary<string, string> { ["review"] = "verifier" }).Workflow!;

    /// <summary>The profile 'second', whose one plugin, 'alternative', supplies the choice.</summary>
    private static ProfileResolution Supplying(string step, string model)
    {
        var document = $$"""
            {
              "version": 1,
              "plugins": [ { "id": "alternative", "revision": "1", "requires": [], "review": { "step": "{{step}}", "model": "{{model}}" } } ],
              "profiles": [ { "id": "second", "parent": "default", "enable": ["alternative"] } ]
            }
            """;
        var reading = TrialDocument.Parse(Encoding.UTF8.GetBytes(document), "trial.json");
        return ProfileResolver.Resolve("second", reading.Document).Resolution!;
    }

    private static ProfileResolution Shipped => ProfileResolver.Resolve("default", null).Resolution!;

    /// <summary>Compares, and holds the comparison to having changed and created nothing.</summary>
    private static ProfileComparison Compare(SimulatedTestRepo repo, Workflow workflow, ProfileResolution resolution)
    {
        var before = SalonJson.Serialize(workflow);
        var branches = repo.SalonBranches();

        var comparison = ProfilePreview.Compare(
            workflow, "direct", ConfigLoader.Load(repo.Root) with { Provider = "fake" }, resolution);

        Assert.Equal(before, SalonJson.Serialize(workflow));
        Assert.False(Directory.Exists(repo.TasksDirectory));
        Assert.Equal(branches, repo.SalonBranches());
        return comparison;
    }

    /// <summary>The model the driver asks for, by step, when it starts the workflow.</summary>
    private static async Task<IReadOnlyDictionary<string, string?>> Requested(SimulatedTestRepo repo, Workflow workflow)
    {
        var provider = new FakeProvider(Script(Passing));
        await repo.DriverWithChecks(provider).StartAsync(workflow, new TaskOptions { TaskId = "t" });
        return provider.Requests.ToDictionary(r => r.StepId, r => (string?)r.Model);
    }

    private static Dictionary<string, string?> Described(SelectionDescription? description) =>
        description!.Steps.Where(s => s.Model is not null).ToDictionary(s => s.Id, s => s.Model!.Choice?.Id);

    [Theory]
    [InlineData("built-in")]
    [InlineData("role default")]
    [InlineData("step models")]
    [InlineData("repository file")]
    [InlineData("file with a built-in's id")]
    [InlineData("assembly")]
    public async Task The_default_profile_agrees_with_what_the_driver_requests(string what)
    {
        using var repo = new SimulatedTestRepo(what == "role default"
            ? Configured with { RoleModels = new Dictionary<string, string> { ["review"] = "cheap" } }
            : Configured);
        var workflow = Templates.Load("direct");
        switch (what)
        {
            case "step models":
                workflow = workflow with { StepModels = new Dictionary<string, string> { ["review"] = "cheap" } };
                break;
            case "repository file":
            case "file with a built-in's id":
                repo.Write("mine.json", SalonJson.Serialize(workflow with { Id = what == "repository file" ? "own" : "reviewed" }));
                workflow = Templates.Resolve(Path.Combine(repo.Root, "mine.json"));
                break;
            case "assembly":
                workflow = Assemble();
                break;
        }

        var comparison = Compare(repo, workflow, Shipped);

        Assert.True(comparison.Agrees);
        var requested = await Requested(repo, workflow);
        Assert.Equal(requested, Described(comparison.Ordinary));
        Assert.Equal(requested, Described(comparison.Candidate));
    }

    [Fact]
    public async Task A_changed_reviewer_is_the_only_difference_and_runs_as_the_same_choice_written_by_hand()
    {
        using var repo = new SimulatedTestRepo(Configured);
        var workflow = Templates.Load("direct");

        var comparison = Compare(repo, workflow, Supplying("review", "cheap"));

        Assert.False(comparison.Agrees);
        Assert.Null(comparison.Failure);
        var difference = Assert.Single(comparison.Differences);
        Assert.Equal(("review", DifferenceKind.Model, "alternative"), (difference.Step, difference.Kind, difference.Plugin));
        Assert.Equal(
            new JudgedStep("implement", new("strong", ModelOrigin.Step, new("strong", "fake", "model-b", 1))),
            Assert.Single(difference.Judges));
        Assert.Equal(new DescribedModel("verifier", ModelOrigin.Step, new("verifier", "fake", "model-c", 1)), difference.Old);
        Assert.Equal(new DescribedModel("cheap", ModelOrigin.StepModels, new("cheap", "fake", "model-a", 1)), difference.New);

        var requested = await Requested(repo, workflow with { StepModels = new Dictionary<string, string> { ["review"] = "cheap" } });
        Assert.Equal(requested, Described(comparison.Candidate));
    }

    [Fact]
    public void A_workflows_own_choice_for_another_step_stands_beside_a_plugins()
    {
        using var repo = new SimulatedTestRepo(Configured);
        var workflow = Templates.Load("direct") with { StepModels = new Dictionary<string, string> { ["implement"] = "twin" } };

        var comparison = Compare(repo, workflow, Supplying("review", "cheap"));

        Assert.Null(comparison.Failure);
        Assert.Equal("review", Assert.Single(comparison.Differences).Step);
    }

    [Theory]
    [InlineData("verifier")]
    [InlineData("other")]
    public void The_same_model_from_a_plugin_is_a_change_of_source_only(string name)
    {
        using var repo = new SimulatedTestRepo(Configured);

        var comparison = Compare(repo, Templates.Load("direct"), Supplying("review", name));

        Assert.Null(comparison.Failure);
        var difference = Assert.Single(comparison.Differences);
        Assert.Equal((DifferenceKind.Source, "alternative", name), (difference.Kind, difference.Plugin, difference.New!.Name));
    }

    [Fact]
    public void The_same_model_at_another_effort_is_a_change_of_model_and_both_efforts_are_shown()
    {
        using var repo = new SimulatedTestRepo(Configured);

        var comparison = Compare(repo, Templates.Load("direct"), Supplying("review", "verifier:high"));

        Assert.Null(comparison.Failure);
        var difference = Assert.Single(comparison.Differences);
        Assert.Equal(DifferenceKind.Model, difference.Kind);
        Assert.Equal((null, "high"), (difference.Old!.Choice!.Effort, difference.New!.Choice!.Effort));
    }

    [Theory]
    [InlineData("absent", null)]
    [InlineData("implement", StepKind.Author)]
    [InlineData("check", StepKind.Check)]
    [InlineData("approve", StepKind.HumanGate)]
    public async Task A_choice_for_anything_but_a_review_is_refused_with_its_step_and_plugin(string step, StepKind? kind)
    {
        using var repo = new SimulatedTestRepo(Configured);
        var workflow = Templates.Load("direct");

        var comparison = Compare(repo, workflow, Supplying(step, "cheap"));

        Assert.Equal(ComparisonSide.Candidate, comparison.Failure!.Side);
        Assert.Equal(new RefusedChoice(new(step, "cheap", "alternative"), kind), Assert.Single(comparison.Failure.Choices));
        Assert.Contains($"'{step}'", comparison.Failure.Message);
        Assert.Contains("'alternative'", comparison.Failure.Message);
        Assert.Null(comparison.Candidate);
        Assert.Equal(Described(comparison.Ordinary), await Requested(repo, workflow));
    }

    [Fact]
    public async Task A_supplied_model_that_is_not_mapped_is_refused_without_its_control_characters_in_the_message()
    {
        using var repo = new SimulatedTestRepo(Configured);
        var workflow = Templates.Load("direct");

        var comparison = Compare(repo, workflow, Supplying("review", @"no\u001bsuch"));

        Assert.Equal(ComparisonSide.Candidate, comparison.Failure!.Side);
        Assert.Equal(nameof(SetupError.UnmappedModel), comparison.Candidate!.Refusal!.Kind);
        Assert.DoesNotContain(comparison.Failure.Message, char.IsControl);
        var difference = Assert.Single(comparison.Differences);
        Assert.Equal(("review", "alternative", "no\u001bsuch"), (difference.Step, difference.Plugin, difference.New!.Name));
        Assert.Equal(Described(comparison.Ordinary), await Requested(repo, workflow));
    }

    [Theory]
    [InlineData("strong")]
    [InlineData("twin")]
    public async Task A_reviewer_on_its_authors_model_is_refused_with_both_steps_and_the_supplier(string name)
    {
        using var repo = new SimulatedTestRepo(Configured);
        var workflow = Templates.Load("direct");

        var comparison = Compare(repo, workflow, Supplying("review", name));

        Assert.Equal(ComparisonSide.Candidate, comparison.Failure!.Side);
        Assert.Equal(new SharedModel("review", "implement", "alternative"), Assert.Single(comparison.Failure.Shared));
        Assert.Contains("'review'", comparison.Failure.Message);
        Assert.Contains("'implement'", comparison.Failure.Message);
        Assert.Equal(Described(comparison.Ordinary), await Requested(repo, workflow));
    }

    [Fact]
    public async Task An_assembly_that_breaks_its_rules_is_refused_whatever_the_profile_proposes()
    {
        using var repo = new SimulatedTestRepo(Configured);
        var workflow = Assemble();
        repo.WriteConfig(Configured with { Scopes = new Dictionary<string, ScopeConfig>() });

        var comparison = Compare(repo, workflow, Supplying("review", "cheap"));

        Assert.Equal(ComparisonSide.Ordinary, comparison.Failure!.Side);
        Assert.Null(comparison.Candidate);
        var e = await Assert.ThrowsAsync<SalonSetupException>(() => Requested(repo, workflow));
        Assert.Equal(e.Message, comparison.Failure.Message);
    }

    [Fact]
    public void An_assembled_review_is_overridden_though_it_was_assigned_and_the_other_assignments_stay()
    {
        using var repo = new SimulatedTestRepo(Configured);
        var workflow = Assemble();
        var resolution = Supplying("review", "cheap");

        var comparison = Compare(repo, workflow, resolution);

        Assert.Null(comparison.Failure);
        Assert.Equal("review", Assert.Single(comparison.Differences).Step);
        var candidate = ProfileComparison.Apply(workflow, resolution.Choices);
        Assert.Equal(workflow.FindStep("implement")!.Assignment, candidate.FindStep("implement")!.Assignment);
        Assert.NotNull(candidate.FindStep("implement")!.Assignment);
    }

    [Fact]
    public async Task A_stale_assignment_fails_the_ordinary_side_even_on_the_overridden_review()
    {
        using var repo = new SimulatedTestRepo(Configured);
        var workflow = Assemble();
        repo.WriteConfig(Configured with
        {
            Models = new Dictionary<string, string>(Configured.Models) { ["verifier"] = "model-z" },
        });

        var comparison = Compare(repo, workflow, Supplying("review", "cheap"));

        Assert.Equal(ComparisonSide.Ordinary, comparison.Failure!.Side);
        Assert.Null(comparison.Candidate);
        var e = await Assert.ThrowsAsync<SalonSetupException>(() => Requested(repo, workflow));
        Assert.Equal(e.Message, comparison.Failure.Message);
    }
}
