using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>Dispatches are made by the test as a turn's tool calls would: no part of salon gives a Specialist a turn yet.</summary>
public sealed class SpecialistDispatchTests : IDisposable
{
    private const string Key = "atlas";

    private const string Name = "migration";

    private readonly SimulatedTestRepo _repo = new(DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig>(DefaultConfig.Scopes) { ["given"] = new() { Paths = ["src/**"] } },
    });

    private readonly TempFolder _data = new();

    /// <summary>Where the next start is cut off, as a crash would cut it; null for one that runs through.</summary>
    private DriverPoint? _cutAt;

    private string _writes = "one\n";

    public SpecialistDispatchTests()
    {
        _repo.Write($"docs/salon/specialists/{Name}.json", $$"""
            { "name": "{{Name}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "given",
              "workflows": ["direct"], "cap": 100 }
            """);
        _repo.Commit("define");
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(repository, Name, activations.Look(repository, Name).Difference!).Refusal);
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private Driver Driving(long tokens = 1)
    {
        var driver = _repo.Driver(new FakeProvider(Script(Passing with { InputTokens = tokens, Files = new() { ["src/ok.txt"] = "pass\n", ["src/shared.txt"] = _writes } })));
        driver.Commands = new SimulatedChecks();
        driver.Limit = new SpendingLimit(
            _repo.Root, _repo.Source, TimeProvider.System, null, Path.Combine(_data.Path, SpendingLimit.AllowedFileName), plansFolder: null,
            new SpecialistFolders(_data.Path, Key));
        return driver;
    }

    private static async Task<(bool, string)> Run(Func<Task> start)
    {
        try
        {
            await start();
            return (true, "");
        }
        catch (DriverInterruptedException)
        {
            return (false, "The start was cut off.");
        }
        catch (SalonSetupException e)
        {
            return (false, e.Message);
        }
    }

    private SpecialistLaunching Launching(long tokens) => new(
        (start, _) => Run(() =>
        {
            var driver = Driving(tokens);
            var cut = _cutAt;
            _cutAt = null;
            driver.Probe = (point, _, _) => point == cut;
            return driver.StartAsync(
                Templates.Load(start.Workflow),
                new TaskOptions { TaskId = start.TaskId, Specialist = start.Specialist, Description = start.Description });
        }),
        (taskId, _) => Run(() => Driving(tokens).ResumeAsync(taskId)),
        (taskId, note, _) => Run(() => Driving(tokens).RetryAsync(taskId, note)));

    private SpecialistRoom Room(long tokens = 1) =>
        TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, Name, "model-a", _repo.Source, Launching(tokens));

    private static Task<ToolCallResult> Call(SpecialistRoom room, string tool, params string[] given) =>
        room.Tools(TestEngine.Conversations()).CallAsync(tool, given, CancellationToken.None);

    private static Task<ToolCallResult> Start(SpecialistRoom room, string key = "first", string workflow = "direct") =>
        Call(room, SpecialistAgent.StartTask, key, "Write the page.", workflow, "");

    private string[] Tasks() =>
        Directory.Exists(_repo.TasksDirectory) ? [.. Directory.GetDirectories(_repo.TasksDirectory).Select(d => Path.GetFileName(d)!)] : [];

    [Fact]
    public async Task A_repeated_dispatch_yields_one_task_that_is_the_specialists()
    {
        var first = await Start(Room());
        var again = await Start(Room());

        var task = Assert.Single(Tasks());
        Assert.False(first.Refused, first.Text);
        Assert.Contains("Already dispatched", again.Text);
        Assert.Equal(Name, _repo.Events(task).OfType<TaskStarted>().Single().Specialist);
        Assert.Contains(task, (await Call(Room(), SpecialistAgent.OwnTasks)).Text);
    }

    [Theory]
    [InlineData(nameof(DriverPoint.BeforeStartRecorded))]
    [InlineData(nameof(DriverPoint.AfterStepStarted))]
    public async Task A_dispatch_repeated_after_an_interrupted_start_carries_on_the_one_task(string point)
    {
        _cutAt = Enum.Parse<DriverPoint>(point);
        await Start(Room());

        var again = await Start(Room());

        Assert.False(again.Refused, again.Text);
        var task = Assert.Single(Tasks());
        Assert.Empty(_repo.Events(task).OfType<Escalated>().Select(e => e.Reason));
        Assert.Single(_repo.Events(task).OfType<TaskStarted>());
        Assert.Equal(TaskOutcome.AwaitingGate, TaskState.Fold(_repo.Events(task)).Outcome);
    }

    [Fact]
    public async Task A_delegated_task_waits_for_a_person_and_the_specialist_has_no_tool_that_decides_it()
    {
        await Start(Room());
        var task = Assert.Single(Tasks());

        foreach (var tool in new[] { "approve", "decide", "answer", "propose_task" })
        {
            Assert.True((await Call(Room(), tool, task)).Refused);
        }

        Assert.Equal(TaskOutcome.AwaitingGate, TaskState.Fold(_repo.Events(task)).Outcome);
        Assert.False(_repo.BranchHas("main", "src/shared.txt"));
    }

    [Fact]
    public async Task Overlapping_siblings_both_run_and_their_conflict_is_met_at_the_merge()
    {
        await Start(Room(), "first");
        var first = Assert.Single(Tasks());
        _writes = "two\n";
        var overlapping = await Start(Room(), "second");
        var second = Assert.Single(Tasks(), t => t != first);
        Assert.False(overlapping.Refused, overlapping.Text);

        var landed = await Driving().DecideAsync(first, approve: true);
        var held = await Driving().DecideAsync(second, approve: true);

        Assert.True(landed.Merge!.Done);
        Assert.False(held.Merge!.Done);
    }

    [Fact]
    public async Task A_forbidden_workflow_starts_nothing()
    {
        var refused = await Start(Room(), workflow: "reviewed");

        Assert.True(refused.Refused);
        Assert.Contains("may not run the workflow", refused.Text);
        Assert.Empty(Tasks());
        Assert.False(File.Exists(Path.Combine(_repo.Root, "docs", "salon", "catalogue.json")));
    }

    [Theory]
    [InlineData("paused", "is paused")]
    [InlineData("revoked", "Nothing may run")]
    [InlineData("spent", "of its cap of 100")]
    public async Task A_specialist_that_may_not_start_work_is_told_why_and_starts_nothing(string state, string why)
    {
        var room = Room(tokens: 100);
        if (state == "spent")
        {
            await Start(room, "first");
        }
        else if (state == "paused")
        {
            var file = Path.Combine(_data.Path, "specialists.json");
            File.WriteAllText(file, File.ReadAllText(file).Replace("\"paused\": false", "\"paused\": true", StringComparison.Ordinal));
        }
        else
        {
            File.Delete(Path.Combine(_repo.Root, "docs", "salon", "specialists", $"{Name}.json"));
            _repo.Commit("revoke");
        }

        var before = Tasks();
        var refused = await Start(room, "next");

        Assert.True(refused.Refused);
        Assert.Contains(why, refused.Text);
        Assert.Equal(before, Tasks());
    }
}
