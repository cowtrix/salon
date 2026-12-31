using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;
using Salon.UI;
using static Salon.Engine.Tests.NovaTrial;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>
/// The migration trial rehearsed in a simulated Nova: the server's runner gives the Migration Specialist its turns, each
/// run by `salon specialist turn` inside the test, and its tasks run in the test on the simulation with a scripted writer.
/// Its dispatches and addresses are in NovaMigrationDispatchTests.
/// </summary>
public sealed class NovaMigrationRehearsalTests : IDisposable
{
    private static readonly FakeAttempt Adding = new() { Files = { [NewConcept] = "Remembered readings are kept." } };

    private static readonly FakeAttempt Editing = new() { Files = { [Observed] = "Observed state, and when." } };

    private readonly string _outside = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "salon-tests", "nova-" + Guid.NewGuid().ToString("N")[..12])).FullName;
    private readonly DataFolder _data = new();
    private readonly SimulatedTestRepo _repo;
    private readonly ListedRepository _listed;
    private readonly TurnCommands _commands;
    private readonly PlanRunner _runner;

    public NovaMigrationRehearsalTests()
    {
        var script = Path.Combine(_outside, "script.json");
        File.WriteAllText(script, (new FakeScript { Sessions = Path.Combine(_outside, "sessions"), Replies = [new FakeReply { Say = "seen" }] }).ToJson());
        _repo = new SimulatedTestRepo(Config(DefaultConfig with { ProviderOptions = new Dictionary<string, string> { ["script"] = script } }));
        _repo.ConfigureUserName("test");
        Lay(_repo);
        _listed = new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root);
        _commands = new TurnCommands(this);
        _runner = new PlanRunner(
            new FixedRepositories(_listed),
            _commands,
            TestEngine.Of<PlanSchedulerFactory>(_repo.Source),
            TestEngine.Of<RetryWaitsFactory>(_repo.Source),
            TestEngine.Of<LimitResetsFactory>(_repo.Source),
            TestEngine.Of<StalledTasksFactory>(_repo.Source),
            TestEngine.Of<SpendingLimitFactory>(_repo.Source),
            TestEngine.Of<PauseChecksFactory>(_repo.Source),
            TimeProvider.System,
            resources: null,
            _data.Path,
            owners: listed => TestEngine.OwnerNews(_data.Path, listed.Key, listed.Path, _repo.Source));
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
        Directory.Delete(_outside, recursive: true);
    }

    private SpecialistEvents Events => new(_data.Path, TestEngine.Of<LandedWork>(_repo.Source));

    private ConversationState Specialist => ConversationHost.Read(SpecialistRoom.Folder(_data.Path, _listed.Key, Name));

    private string Told => string.Join('\n', Specialist.Lines.Where(l => l.From != ConversationState.Agent).Select(l => l.Text));

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private void Activate()
    {
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(Repository, Name, activations.Look(Repository, Name).Difference!).Refusal);
    }

    private Task<(int ExitCode, string Output)> Salon(params string[] arguments) =>
        InProcessSalon.RunAsync(_repo.Root, _data.Path, _repo.Source, Register, arguments);

    private void Register(IServiceCollection services) =>
        services.AddSingleton<ProviderMaker>((_, _) => new FakeProvider(FakeScript.Load(Path.Combine(_outside, "script.json"))));

    /// <summary>A tick of the server, then another, which must add no turn. How many turns the first gave.</summary>
    private async Task<int> Tick()
    {
        var before = Specialist.Turns;
        await _runner.RunOnceAsync();
        var given = Specialist.Turns - before;
        await _runner.RunOnceAsync();
        Assert.Equal(before + given, Specialist.Turns);
        return given;
    }

    private Driver Driving(FakeAttempt writing)
    {
        var driver = _repo.DriverWithChecks(new FakeProvider(new FakeScript { Steps = { ["write"] = [writing] } }));
        driver.Limit = new SpendingLimit(_repo.Root, _repo.Source, TimeProvider.System, null,
            Path.Combine(_data.Path, SpendingLimit.AllowedFileName), plansFolder: null, new SpecialistFolders(_data.Path, _listed.Key));
        return driver;
    }

    private Task<TaskResult> Dispatch(string id, FakeAttempt writing, bool newConcept = false) =>
        Driving(writing).StartAsync(
            Templates.Load("docs"),
            new TaskOptions { TaskId = id, Specialist = Name, Description = "Document it.", NewAddress = newConcept ? Addresses.Concept : null });

    private void Edit(string file, string text)
    {
        _repo.Write(file, text);
        _repo.CommitPath(file, "An outside edit");
    }

    private static string[] Paths(IEnumerable<SpecialistReason> reasons) => [.. reasons.SelectMany(r => r.Matches).SelectMany(m => m.Paths)];

    private static string[] Heard(IEnumerable<SpecialistReason> reasons) => [.. reasons.SelectMany(r => r.Matches).Select(m => m.Assignment).OfType<string>()];

    private int Tasks => Directory.Exists(_repo.TasksDirectory) ? Directory.GetDirectories(_repo.TasksDirectory).Length : 0;

    [Fact]
    public async Task An_inactive_Migration_hears_nothing_spends_nothing_and_dispatches_nothing()
    {
        Edit(FogOfWar, "Changed before anyone activated it.\n");

        Assert.Equal(0, await Tick());

        Assert.Equal(0, Specialist.Turns);
        Assert.Contains("not active", Assert.Throws<SalonSetupException>(
            () => TestEngine.SpecialistRoom(_data.Path, _listed.Key, _repo.Root, Name, "model-a", _repo.Source)).Message);
        Assert.Equal(0, Tasks);
    }

    [Fact]
    public async Task A_preview_shows_what_was_committed_and_activating_makes_the_activation_alone_the_first_reason()
    {
        var since = _repo.Head();
        Edit(FogOfWar, "Changed before activation.\n");

        Assert.Equal([FogOfWar], Paths(Events.Preview(Repository, Name, since).Reasons));
        Assert.Equal(0, await Tick());

        Activate();
        var scan = Events.Rescan(Repository, Name);

        Assert.Equal(["activated"], Heard(scan.Reasons).Distinct());
        Assert.Empty(Paths(scan.Reasons));
        Assert.Equal(1, await Tick());
    }

    [Fact]
    public async Task Two_source_edits_committed_between_looks_arrive_as_one_batch_and_give_one_turn()
    {
        Activate();
        Assert.Equal(1, await Tick());

        Edit(FogOfWar, "First edit.\n");
        Edit(Channels, "Second edit.\n");

        Assert.Equal(1, await Tick());
        Assert.Equal(2, Specialist.Turns);
        Assert.Contains(FogOfWar, Told);
        Assert.Contains(Channels, Told);
    }

    [Fact]
    public async Task A_landing_of_its_own_task_is_heard_as_the_outcome_alone_and_a_declined_change_is_told_once()
    {
        Activate();
        Assert.Equal(1, await Tick());

        await Dispatch("concept", Adding, newConcept: true);

        // Its task started and waits for a person: neither is a turn.
        Assert.Equal(0, await Tick());
        await Driving(Adding).DecideAsync("concept", approve: true);

        var scan = Events.Rescan(Repository, Name);
        Assert.Contains("task-landed", Heard(scan.Reasons));
        Assert.Empty(Paths(scan.Reasons));
        Assert.Equal(1, await Tick());

        await Dispatch("change", Editing);
        await Driving(Editing).DecideAsync("change", approve: false);

        Assert.Equal(1, await Tick());
        Assert.Equal(1, Told.Split("- task-declined").Length - 1);
        Assert.Contains("Observed state is what a client last heard.", _repo.Show("main", Observed));
        // Another look says nothing more of it.
        Assert.Equal(0, await Tick());
        Assert.Equal(1, Told.Split("- task-declined").Length - 1);
    }

    [Fact]
    public async Task At_its_cap_nothing_is_dispatched_no_turn_is_given_and_what_it_heard_waits()
    {
        Activate();
        Assert.Equal(1, await Tick());
        var definition = $"docs/salon/specialists/{Name}.json";
        _repo.Write(definition, File.ReadAllText(Path.Combine(_repo.Root, definition)).Replace("2000000", "5", StringComparison.Ordinal));
        _repo.CommitPath(definition, "Lower the cap");
        await Dispatch("spends", Editing with { InputTokens = 1000 });

        Edit(FogOfWar, "An edit while at the cap.\n");

        Assert.Equal(0, await Tick());
        Assert.Contains(FogOfWar, Paths(Events.Take(Repository, Name)!.Reasons));
        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Dispatch("more", Editing));
        Assert.Contains("cap of 5", refused.Message);
        Assert.Equal(1, Tasks);
    }

    [Fact]
    public async Task Archive_is_blocked_while_its_task_runs_and_a_gate_it_left_is_still_the_persons()
    {
        Activate();
        var controls = new SpecialistControls(_data.Path, _listed.Key, TestEngine.Of<LandedWork>(_repo.Source));
        SpecialistMove? blocked = null;
        var driver = Driving(Editing);
        driver.Probe = (point, _, _) =>
        {
            if (point == DriverPoint.AfterStepStarted && blocked is null)
            {
                blocked = controls.Archive(Repository, Name);
            }

            return false;
        };
        await driver.StartAsync(Templates.Load("docs"), new TaskOptions { TaskId = "running", Specialist = Name, Description = "Document it." });

        Assert.Contains("has running work", blocked!.Refusal);

        Assert.Null(controls.Archive(Repository, Name).Refusal);
        Assert.True((await Driving(Editing).DecideAsync("running", approve: true)).Merge!.Done);
        Assert.Equal(0, await Tick());
    }

    private sealed class TurnCommands(NovaMigrationRehearsalTests test) : IPlanCommands
    {
        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) => Task.FromResult(new CommandOutcome(false, "no"));

        public async Task<CommandOutcome> SpecialistTurnAsync(string repository, string name)
        {
            await test.Salon("specialist", "turn", repository, name);
            return new CommandOutcome(true, "");
        }
    }
}
