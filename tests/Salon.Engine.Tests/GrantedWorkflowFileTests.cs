using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A Specialist's grant names a repository's own workflow by its file, whatever id the file gives itself.</summary>
public sealed class GrantedWorkflowFileTests : IDisposable
{
    private const string Key = "atlas";
    private const string Name = "migration";

    /// <summary>A file of the repository whose id is not its name.</summary>
    private const string Core = "core.json";

    /// <summary>A file of the repository whose id is that of a built-in workflow.</summary>
    private const string Posing = "posing.json";

    private const string Ungranted = "other.json";

    private static readonly SalonConfig Config = DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig>(DefaultConfig.Scopes) { ["given"] = new() { Paths = ["src/**", "docs/notes/**"] } },
    };

    private readonly SimulatedTestRepo _repo = new(Config);
    private readonly TempFolder _data = new();
    private readonly TempFolder _elsewhere = new();

    private FakeAttempt _attempt = Passing;

    public GrantedWorkflowFileTests()
    {
        _repo.ConfigureUserName("test");
        _repo.Write($"docs/salon/workflows/{Core}", Own("nova-core"));
        _repo.Write($"docs/salon/workflows/{Posing}", Own("direct"));
        _repo.Write($"docs/salon/workflows/{Ungranted}", Own("other-flow"));
        Grant(_repo, _data.Path, Core, "direct");
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
        _elsewhere.Dispose();
    }

    private static string Own(string id) => SalonJson.Serialize(Templates.Load("direct") with { Id = id });

    /// <summary>Commits the Specialist's definition and activates what of it is not yet active, as the person would.</summary>
    private static void Grant(SimulatedTestRepo repo, string data, params string[] workflows)
    {
        repo.Write($"docs/salon/specialists/{Name}.json", $$"""
            { "name": "{{Name}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "given",
              "workflows": [{{string.Join(", ", workflows.Select(w => $"\"{w}\""))}}], "cap": 1000000 }
            """);
        repo.Commit($"grant {string.Join(' ', workflows)}");
        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(data);
        var standing = activations.Look(repository, Name);
        Assert.Empty(standing.Problems);
        if (!standing.Active)
        {
            Assert.Null(activations.Activate(repository, Name, standing.Difference!).Refusal);
        }
        else if (standing.Difference is { } difference)
        {
            // What only narrows holds already; what widens waits for the person.
            activations.Confirm(repository, Name, difference);
        }

        Assert.Equal(workflows.Order(), activations.Look(repository, Name).Effective!.Definition.Workflows.Order());
    }

    private void Grant(params string[] workflows) => Grant(_repo, _data.Path, workflows);

    private Driver Driving()
    {
        var driver = _repo.Driver(new FakeProvider(Script(_attempt)));
        driver.Commands = new SimulatedChecks();
        driver.Limit = new SpendingLimit(
            _repo.Root, _repo.Source, TimeProvider.System, null, Path.Combine(_data.Path, SpendingLimit.AllowedFileName), plansFolder: null,
            new SpecialistFolders(_data.Path, Key));
        return driver;
    }

    /// <summary>The workflow a dispatch names, loaded as <c>salon task</c> loads what the product passes it.</summary>
    private Workflow Loaded(string name) => Templates.Resolve(
        Templates.Names.Contains(name) ? name : Path.Combine(_repo.Root, "docs", "salon", "workflows", name), _repo.Root);

    private static async Task<(bool, string)> Run(Func<Task> start)
    {
        try
        {
            await start();
            return (true, "");
        }
        catch (SalonSetupException e)
        {
            return (false, e.Message);
        }
    }

    private SpecialistRoom Room() => TestEngine.SpecialistRoom(
        _data.Path, Key, _repo.Root, Name, "model-a", _repo.Source, new SpecialistLaunching(
            (start, _) => Run(() => Driving().StartAsync(
                Loaded(start.Workflow),
                new TaskOptions { TaskId = start.TaskId, Specialist = start.Specialist, Description = start.Description })),
            (taskId, _) => Run(() => Driving().ResumeAsync(taskId)),
            (taskId, note, _) => Run(() => Driving().RetryAsync(taskId, note))));

    private Task<ToolCallResult> Call(string tool, params string[] given) =>
        Room().Tools(TestEngine.Conversations()).CallAsync(tool, given, CancellationToken.None);

    private Task<ToolCallResult> Start(string workflow) => Call(SpecialistAgent.StartTask, "first", "Write the page.", workflow, "");

    private string[] Tasks() =>
        Directory.Exists(_repo.TasksDirectory) ? [.. Directory.GetDirectories(_repo.TasksDirectory).Select(d => Path.GetFileName(d)!)] : [];

    /// <summary>Starts a task whose author fails, and tells the Specialist that it waits on them; a later run passes.</summary>
    private async Task<string> StartStopped(string workflow)
    {
        _attempt = Passing with { Succeeded = false };
        var started = await Start(workflow);
        Assert.False(started.Refused, started.Text);
        var news = TestEngine.OwnerNews(_data.Path, Key, _repo.Root, _repo.Source);
        news.GivesSpecialistTurns = true;
        news.Pass();
        _attempt = Passing;
        return Assert.Single(Tasks());
    }

    [Fact]
    public async Task A_task_on_a_granted_file_is_started_retried_by_its_specialist_and_landed()
    {
        var task = await StartStopped(Core);

        var retried = await Call(Owner.RetryTask, task, "Once more.", "");
        Assert.False(retried.Refused, retried.Text);
        var landed = await Driving().DecideAsync(task, approve: true);

        Assert.True(landed.Merge!.Done);
    }

    [Theory]
    [InlineData(Core)]
    [InlineData(Posing)]
    public async Task Once_the_grant_stops_naming_a_file_its_task_is_not_landed(string file)
    {
        if (file != Core)
        {
            Grant(file, "direct");
        }

        var started = await Start(file);
        Assert.False(started.Refused, started.Text);
        var task = Assert.Single(Tasks());
        Grant("direct");

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Driving().DecideAsync(task, approve: true));

        Assert.Contains($"'{file}'", refused.Message);
        Assert.False(_repo.BranchHas("main", "src/ok.txt"));
    }

    [Fact]
    public async Task A_file_with_a_built_ins_id_is_not_retried_under_a_grant_of_the_built_in()
    {
        Grant(Posing, "direct");
        var task = await StartStopped(Posing);
        Grant("direct");

        var retried = await Call(Owner.RetryTask, task, "Once more.", "");

        Assert.True(retried.Refused);
        Assert.Contains($"'{Posing}'", retried.Text);
    }

    [Theory]
    [InlineData(Posing)]
    [InlineData(Ungranted)]
    public async Task A_file_the_grant_does_not_name_starts_nothing(string file)
    {
        var refused = await Start(file);

        Assert.True(refused.Refused);
        Assert.Contains($"'{file}'", refused.Text);
        Assert.Empty(Tasks());
    }

    [Fact]
    public async Task A_file_outside_the_workflows_folder_starts_nothing_though_it_is_named_as_a_granted_one()
    {
        var copy = Path.Combine(_elsewhere.Path, Core);
        File.WriteAllText(copy, Own("nova-core"));

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Driving().StartAsync(
            Templates.Resolve(copy, _repo.Root), new TaskOptions { TaskId = "t", Specialist = Name, Description = "Write it." }));

        Assert.Contains("no grant names it", refused.Message);
        Assert.Empty(Tasks());
    }

    [Fact]
    public async Task A_task_recorded_before_names_were_kept_is_still_landed_on_a_granted_built_in()
    {
        await Start("direct");
        var task = Assert.Single(Tasks());
        var log = Path.Combine(_repo.TasksDirectory, task, "events.jsonl");
        var recorded = File.ReadAllText(log);
        var older = recorded.Replace("\"workflowGrantName\":\"direct\",", "", StringComparison.Ordinal);
        Assert.NotEqual(recorded, older);
        File.WriteAllText(log, older);

        var landed = await Driving().DecideAsync(task, approve: true);

        Assert.True(landed.Merge!.Done);
    }

    [Fact]
    public async Task Salon_task_starts_a_specialists_task_on_a_granted_file()
    {
        using var commanded = new CommandedRepo();
        commanded.Repo.WriteConfig(Config);
        commanded.Repo.Write($"docs/salon/workflows/{Core}", SalonJson.Serialize(CommandedRepo.Unchecked with { Id = "nova-core" }));
        Grant(commanded.Repo, commanded.Data, Core);

        var (_, output) = await commanded.Salon(
            "task", $"docs/salon/workflows/{Core}", "--provider", "fake", "--script", commanded.Script(Script(CommandedRepo.Passing)),
            "--specialist", Name, "--task-id", "t", "--description", "Write it.");

        Assert.True(Directory.Exists(Path.Combine(commanded.Repo.TasksDirectory, "t")), output);
        Assert.Equal(TaskOutcome.AwaitingGate, TaskState.Fold(commanded.Repo.Events("t")).Outcome);
    }
}
