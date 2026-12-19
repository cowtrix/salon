using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>What is described of ordinary selection against what the driver does with the same input.</summary>
public class OrdinarySelectionTests
{
    private const string Assembled = """
        {
          "id": "w",
          "steps": [
            { "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] },
            { "id": "check", "step": "check" },
            { "id": "review", "step": "review", "model": "cheap", "verifies": ["implement"] },
            { "id": "approve", "step": "approve" }
          ]
        }
        """;

    private static SalonConfig WithTerritory() => DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["code"] = new() { Paths = ["src/**"] } },
    };

    private static Dictionary<string, string> Choice(string step, string model) => new() { [step] = model };

    /// <summary>As the Desk assembles it for the provider the task will start on, which the assignments record.</summary>
    private static Workflow Assemble(Dictionary<string, string>? stepModels = null) =>
        Assembly.Build(Assembled, WithTerritory() with { Provider = "fake" }, Assembly.Id, stepModels).Workflow!;

    private static SelectionDescription Describe(SimulatedTestRepo repo, Workflow workflow, string source = "direct") =>
        OrdinarySelection.Describe(workflow, source, ConfigLoader.Load(repo.Root) with { Provider = "fake" });

    /// <summary>Describes, then starts, and holds each agent step's description to the request the driver made of it.</summary>
    private static async Task<SelectionDescription> AsStarted(
        SimulatedTestRepo repo, Workflow workflow, string source = "direct", FakeProvider? second = null)
    {
        var before = SalonJson.Serialize(workflow);
        var described = Describe(repo, workflow, source);

        Assert.Equal(before, SalonJson.Serialize(workflow));
        Assert.False(Directory.Exists(repo.TasksDirectory));
        Assert.Empty(repo.SalonBranches());
        Assert.Null(described.Refusal);

        var first = new FakeProvider(Script(Passing));
        var driver = repo.DriverWithChecks(first);
        if (second is not null)
        {
            driver.RegisterProvider(new PlanWorkflowTests.SecondProvider(second));
        }

        await driver.StartAsync(workflow, new TaskOptions { TaskId = "t" });

        var requested = first.Requests.Select(r => (r.StepId, Provider: "fake", r.Model))
            .Concat((second?.Requests ?? []).Select(r => (r.StepId, Provider: "second", r.Model)));
        Assert.Equal(
            requested.OrderBy(r => r.StepId, StringComparer.Ordinal),
            described.Steps.Where(s => s.Model is not null)
                .Select(s => (StepId: s.Id, s.Model!.Choice!.Provider, Model: s.Model.Choice.Id))
                .OrderBy(r => r.StepId, StringComparer.Ordinal));
        return described;
    }

    private static DescribedModel Model(SelectionDescription described, string step) => described.Steps.Single(s => s.Id == step).Model!;

    [Fact]
    public async Task A_built_in_with_nothing_to_bind_is_described_as_it_runs()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write(SalonConfig.RelativePath, """
            {
              "models": { "strong": "model-b", "verifier": { "id": "model-c", "weight": 3 } },
              "checks": { "build": "echo ok", "test": "echo ok" }
            }
            """);

        var described = await AsStarted(repo, Templates.Resolve("reviewed"), "reviewed");

        Assert.Equal(ModelOrigin.Step, Model(described, "review").Origin);
        Assert.Equal("verifier", Model(described, "review").Name);
        Assert.Equal(3, Model(described, "review").Choice!.Weight);
    }

    [Theory]
    [InlineData("own")]
    [InlineData("reviewed")]
    public async Task A_repository_workflow_keeps_its_path_and_its_own_models_beside_a_role_default(string id)
    {
        using var repo = new SimulatedTestRepo(DefaultConfig with { RoleModels = Choice("review", "cheap") });
        repo.Write("mine.json", SalonJson.Serialize(SalonJson.ParseWorkflow(
            SalonJson.Serialize(Templates.Load("direct") with { Id = id }).Replace("\"modelFallback\": true", "\"modelFallback\": false", StringComparison.Ordinal))));
        var path = Path.Combine(repo.Root, "mine.json");

        var described = await AsStarted(repo, Templates.Resolve(path), path);

        Assert.Equal((path, id), (described.Source, described.Id));
        Assert.Equal(("verifier", ModelOrigin.Step), (Model(described, "review").Name, Model(described, "review").Origin));
    }

    [Fact]
    public async Task An_assembly_is_described_with_the_models_it_was_given()
    {
        using var repo = new SimulatedTestRepo(WithTerritory());
        var workflow = Assemble(Choice("review", "verifier"));

        var described = await AsStarted(repo, workflow, "assembly.json");

        Assert.True(described.Assembled);
        Assert.Equal(ModelOrigin.StepModels, Model(described, "review").Origin);
        Assert.Equal(["src/**"], described.Steps.Single(s => s.Id == "implement").WriteScope);
    }

    [Fact]
    public async Task A_role_default_replaces_a_built_ins_choice_with_one_of_another_provider()
    {
        using var repo = new SimulatedTestRepo(DefaultConfig with
        {
            Providers = SalonJson.ParseConfig("""{ "providers": { "second": { "models": { "deep": { "id": "reader", "weight": 4 } } } } }""").Providers,
            RoleModels = Choice("review", "second/deep"),
        });

        var described = await AsStarted(repo, Templates.Load("direct"), second: new FakeProvider(new FakeScript()));

        Assert.Equal(ModelOrigin.RoleDefault, Model(described, "review").Origin);
        Assert.Equal(new ModelChoice("second/deep", "second", "reader", 4), Model(described, "review").Choice);
    }

    [Fact]
    public async Task A_choice_for_the_task_beats_a_role_default()
    {
        using var repo = new SimulatedTestRepo(DefaultConfig with { RoleModels = Choice("review", "cheap") });

        var described = await AsStarted(repo, Templates.Load("direct") with { StepModels = Choice("review", "verifier") });

        Assert.Equal(ModelOrigin.StepModels, Model(described, "review").Origin);
    }

    [Theory]
    [InlineData("unmapped choice", SetupError.UnmappedModel)]
    [InlineData("unmapped step model", SetupError.UnmappedModel)]
    [InlineData("shared model", SetupError.VerifierSharesModel)]
    [InlineData("broken workflow", SetupError.WorkflowInvalid)]
    [InlineData("territory removed", SetupError.WorkflowInvalid)]
    [InlineData("stale assignment", SetupError.UnmappedModel)]
    public async Task A_refusal_is_described_as_the_start_gives_it(string what, SetupError kind)
    {
        using var repo = new SimulatedTestRepo(WithTerritory());
        var workflow = Templates.Load("direct");
        switch (what)
        {
            case "unmapped choice":
                workflow = workflow with { StepModels = Choice("review", "absent") };
                break;
            case "unmapped step model":
                repo.WriteConfig(DefaultConfig with { Models = Choice("strong", "model-b") });
                break;
            case "shared model":
                repo.WriteConfig(DefaultConfig with
                {
                    Models = new Dictionary<string, string> { ["strong"] = "model-b", ["verifier"] = "model-b" },
                });
                break;
            case "broken workflow":
                workflow = workflow with { Loops = [new Loop("check", "absent", 1)] };
                break;
            case "territory removed":
                workflow = Assemble();
                repo.WriteConfig(DefaultConfig);
                break;
            default:
                workflow = Assemble(Choice("review", "verifier"));
                repo.WriteConfig(WithTerritory() with
                {
                    Models = new Dictionary<string, string> { ["cheap"] = "model-a", ["strong"] = "model-b", ["verifier"] = "model-z" },
                });
                break;
        }

        var before = SalonJson.Serialize(workflow);
        var described = Describe(repo, workflow);
        var e = await Assert.ThrowsAsync<SalonSetupException>(() =>
            repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(workflow, new TaskOptions { TaskId = "t" }));

        Assert.Equal(before, SalonJson.Serialize(workflow));
        Assert.Equal(kind, e.Error);
        Assert.Equal(new SelectionRefusal(e.Error.ToString(), e.Message, new(e.Violations)), described.Refusal);
        Assert.Equal(what == "broken workflow", described.Refusal!.Violations.Count > 0);
    }

    [Fact]
    public void Descriptions_are_equal_by_what_they_hold()
    {
        using var repo = new SimulatedTestRepo();
        var workflow = Templates.Load("direct");
        var narrower = workflow with { Steps = [workflow.Steps[0] with { WriteScope = ["src/**"] }, .. workflow.Steps.Skip(1)] };

        Assert.Equal(Describe(repo, workflow), Describe(repo, Templates.Load("direct")));
        Assert.NotEqual(Describe(repo, workflow), Describe(repo, narrower));
    }
}
