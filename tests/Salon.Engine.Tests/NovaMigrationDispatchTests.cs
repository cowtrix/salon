using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.NovaTrial;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>
/// The Migration Specialist's dispatches in a simulated Nova, made by the test as a turn's tool calls would: the
/// docs workflow, one task for each key, a person at the gate, and the concept addresses.
/// </summary>
public sealed class NovaMigrationDispatchTests : IDisposable
{
    private const string Key = "nova";

    private static readonly FakeAttempt Adding = new()
    {
        ToolCalls = [new FakeToolCall { Tool = AddressRequests.Tool, Select = ["CN"] }],
        Files = { [NewConcept] = "Remembered readings are kept until the watermark passes them." },
    };

    private static readonly FakeAttempt Editing = new() { Files = { [Observed] = "Observed state is what a client last heard, and when." } };

    private readonly SimulatedTestRepo _repo = new(Config(DefaultConfig));

    private readonly TempFolder _data = new();

    private FakeAttempt _writing = Adding;

    private DriverPoint? _cutAt;

    public NovaMigrationDispatchTests()
    {
        Lay(_repo);
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(repository, Name, activations.Look(repository, Name).Difference!).Refusal);
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private Driver Driving()
    {
        var driver = _repo.DriverWithChecks(new FakeProvider(new FakeScript { Steps = { ["write"] = [_writing] } }));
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

    private SpecialistRoom Room() => TestEngine.SpecialistRoom(
        _data.Path, Key, _repo.Root, Name, "model-a", _repo.Source,
        new SpecialistLaunching(
            (start, _) => Run(() =>
            {
                var driver = Driving();
                var cut = _cutAt;
                _cutAt = null;
                driver.Probe = (point, _, _) => point == cut;
                return driver.StartAsync(
                    Templates.Load(start.Workflow),
                    new TaskOptions { TaskId = start.TaskId, Specialist = start.Specialist, Description = start.Description, NewAddress = start.NewConcept ? Addresses.Concept : null });
            }),
            (taskId, _) => Run(() => Driving().ResumeAsync(taskId)),
            (taskId, note, _) => Run(() => Driving().RetryAsync(taskId, note))));

    private static Task<ToolCallResult> Call(SpecialistRoom room, string tool, params string[] given) =>
        room.Tools(TestEngine.Conversations()).CallAsync(tool, given, CancellationToken.None);

    private static Task<ToolCallResult> Start(SpecialistRoom room, string key, bool newConcept, string workflow = "docs") =>
        Call(room, SpecialistAgent.StartTask, key, "Document the retained readings.", workflow, newConcept ? "yes" : "");

    private string[] Tasks() =>
        Directory.Exists(_repo.TasksDirectory) ? [.. Directory.GetDirectories(_repo.TasksDirectory).Select(d => Path.GetFileName(d)!)] : [];

    private string? Given(string task) => TaskState.Fold(_repo.Events(task)).Concept;

    [Fact]
    public async Task A_new_concept_is_dispatched_once_waits_for_a_person_and_is_given_one_address()
    {
        var first = await Start(Room(), "watermark", newConcept: true);
        var again = await Start(Room(), "watermark", newConcept: true);

        var task = Assert.Single(Tasks());
        Assert.False(first.Refused, first.Text);
        Assert.Contains("Already dispatched", again.Text);
        Assert.Equal("NOV-CN-2", Given(task));
        Assert.Equal(TaskOutcome.AwaitingGate, TaskState.Fold(_repo.Events(task)).Outcome);
        Assert.False(_repo.HeadHas(NewConcept));

        Assert.True((await Driving().DecideAsync(task, approve: true)).Merge!.Done);

        Assert.True(_repo.HeadHas(NewConcept));
        Assert.Equal("NOV-CN-2", Given(task));
    }

    [Theory]
    [InlineData(nameof(DriverPoint.BeforeStartRecorded))]
    [InlineData(nameof(DriverPoint.AfterStepStarted))]
    public async Task A_start_cut_off_and_dispatched_again_is_the_one_task_with_the_one_address(string point)
    {
        _cutAt = Enum.Parse<DriverPoint>(point);
        await Start(Room(), "watermark", newConcept: true);

        var again = await Start(Room(), "watermark", newConcept: true);

        Assert.False(again.Refused, again.Text);
        var task = Assert.Single(Tasks());
        Assert.Equal("NOV-CN-2", Given(task));
        Assert.Equal(TaskOutcome.AwaitingGate, TaskState.Fold(_repo.Events(task)).Outcome);
    }

    [Fact]
    public async Task A_change_to_the_concept_that_exists_keeps_its_address_and_spends_no_number()
    {
        _writing = Editing;
        await Start(Room(), "observed", newConcept: false);
        var edit = Assert.Single(Tasks());

        await Driving().DecideAsync(edit, approve: true);

        Assert.Null(Given(edit));
        Assert.Contains("and when", _repo.Show("main", Observed));
        Assert.False(_repo.HeadHas(NewConcept));

        _writing = Adding;
        await Start(Room(), "watermark", newConcept: true);

        Assert.Equal("NOV-CN-2", Given(Assert.Single(Tasks(), t => t != edit)));
    }

    [Fact]
    public async Task A_declined_change_is_not_started_again_by_its_key_or_by_a_turn_that_reconciles()
    {
        _writing = Editing;
        await Start(Room(), "observed", newConcept: false);
        var declined = Assert.Single(Tasks());
        await Driving().DecideAsync(declined, approve: false);

        var again = await Start(Room(), "observed", newConcept: false);

        Assert.False(again.Refused, again.Text);
        Assert.Contains("Already dispatched", again.Text);
        Assert.Equal([declined], Tasks());
        var starts = 0;
        var launching = new SpecialistLaunching(
            (_, _) => { starts++; return Task.FromResult((false, "")); },
            (_, _) => { starts++; return Task.FromResult((false, "")); },
            (_, _, _) => { starts++; return Task.FromResult((false, "")); });
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var dispatch = new SpecialistDispatch(SpecialistRoom.Folder(_data.Path, Key, Name), Name, repository, launching, TimeProvider.System, () => null, () => null);

        var reconciled = await dispatch.ReconcileAsync(CancellationToken.None);

        Assert.Contains(declined, reconciled);
        Assert.Equal(0, starts);
        Assert.Equal([declined], Tasks());
        Assert.Contains("Observed state is what a client last heard.", _repo.Show("main", Observed));

        _writing = Adding;
        await Start(Room(), "watermark", newConcept: true);
        Assert.Equal("NOV-CN-2", Given(Assert.Single(Tasks(), t => t != declined)));
    }

    [Fact]
    public async Task A_workflow_beyond_the_grant_starts_nothing_and_gives_no_address()
    {
        var refused = await Start(Room(), "code", newConcept: true, workflow: "direct");

        Assert.True(refused.Refused);
        Assert.Contains("may not run the workflow", refused.Text);
        Assert.Empty(Tasks());
        Assert.False(File.Exists(Path.Combine(_repo.Root, "docs", "salon", "catalogue.json")));
    }
}
