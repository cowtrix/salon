using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>The server's runner gives an active Specialist its turns, each run by `salon specialist turn` inside the test.</summary>
public sealed class SpecialistTurnTests : IDisposable
{
    private const string Name = "migration";

    private readonly string _outside = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "salon-tests", "turns-" + Guid.NewGuid().ToString("N")[..12])).FullName;
    private readonly DataFolder _data = new();
    private readonly SimulatedTestRepo _repo;
    private readonly ListedRepository _listed;
    private readonly TurnCommands _commands;
    private readonly PlanRunner _runner;

    public SpecialistTurnTests()
    {
        var script = Path.Combine(_outside, "script.json");
        Answering();
        _repo = new SimulatedTestRepo(DefaultConfig with
        {
            ProviderOptions = new Dictionary<string, string> { ["script"] = script },
            Scopes = new Dictionary<string, ScopeConfig>(DefaultConfig.Scopes) { ["given"] = new() { Paths = ["src/**"] } },
        });
        _repo.ConfigureUserName("test");
        Define();
        _listed = new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root);
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(repository, Name, activations.Look(repository, Name).Difference!).Refusal);
        _commands = new TurnCommands(this);
        _runner = NewRunner();
    }

    private void Define(string goal = "Document.", string workflows = "\"direct\"", string samples = "")
    {
        _repo.Write($"docs/salon/specialists/{Name}.json", $$"""
            { "name": "{{Name}}", "parent": "desk", "goal": "{{goal}}", "progress": "Covered.", "territory": "given",
              "workflows": [{{workflows}}], "cap": 1000000, {{samples}} "listeners": [{ "name": "sources", "paths": ["src/**"] }] }
            """);
        _repo.Commit("define");
    }

    private readonly Later _time = new();

    /// <summary>The machine's time, moved on by what a test says.</summary>
    private sealed class Later : TimeProvider
    {
        public TimeSpan By { get; set; }

        public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + By;
    }

    /// <summary>Samples of landed work, a day apart, accepted by the person.</summary>
    private void AskForSamples()
    {
        Define(samples: """ "samples": { "everyHours": 24 }, """);
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        if (activations.Look(repository, Name).Pending is { } pending)
        {
            Assert.Null(activations.Confirm(repository, Name, pending).Refusal);
        }
    }

    /// <summary>A task of no plan lands, and the turn its paths give is over.</summary>
    private async Task LandWork()
    {
        var driver = Driving(Passing);
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Description = "Write it." });
        await driver.DecideAsync("t", true);
        Assert.Equal(1, await Tick());
    }

    private int SamplesTold => Told.Split("a sample of landed work").Length - 1;

    [Theory]
    [InlineData("the server's round")]
    [InlineData("salon specialist turn")]
    public async Task Landed_work_gives_one_turn_on_a_sample_which_names_it(string from)
    {
        AskForSamples();
        Assert.Equal(1, await Tick());
        await LandWork();
        _time.By = TimeSpan.FromHours(25);

        if (from == "salon specialist turn")
        {
            await Salon(TaskLauncher.Detached, "specialist", "turn", _listed.Key, Name);
        }
        else
        {
            Assert.Equal(1, await Tick());
        }

        var merged = _repo.Events("t").OfType<Merged>().Single().Commit;
        Assert.Contains($"a sample of landed work: TST-TK-1 \"Write it.\", merged as {merged}", Told);
        Assert.Matches(@"Changed: .*src/ok\.txt", Told);
        _time.By = TimeSpan.FromHours(100);
        Assert.Equal(0, await Tick());
        Assert.Equal(1, SamplesTold);
    }

    [Theory]
    [InlineData("paused")]
    [InlineData("spent")]
    public async Task No_sample_is_drawn_while_no_turn_may_be_given_and_one_turn_is_given_afterwards(string hold)
    {
        AskForSamples();
        Assert.Equal(1, await Tick());
        await LandWork();
        var file = Path.Combine(_data.Path, SpecialistActivations.FileName);
        if (hold == "paused")
        {
            File.WriteAllText(file, File.ReadAllText(file).Replace("\"paused\": false", "\"paused\": true", StringComparison.Ordinal));
        }
        _time.By = TimeSpan.FromHours(25);
        if (hold == "spent")
        {
            _repo.WriteConfig(ConfigLoader.Load(_repo.Root) with { Limit = new LimitConfig { Tokens = 1 } });
            var log = Path.Combine(SpecialistRoom.Folder(_data.Path, _listed.Key, Name), ConversationHost.LogFile);
            new EventStore(log).Append(
                new TurnUsage { Turn = Specialist.Turns, InputTokens = 100, OutputTokens = 100, Seq = Specialist.LastSeq + 1, At = _time.GetUtcNow() });
            // The limit counts only logs written within its period, and the clock is ahead of the file's.
            File.SetLastWriteTimeUtc(log, _time.GetUtcNow().UtcDateTime);
        }

        Assert.Equal(0, await Tick());
        await Salon(TaskLauncher.Detached, "specialist", "turn", _listed.Key, Name);
        Assert.DoesNotContain("salon:sample", File.ReadAllText(file));

        if (hold == "paused")
        {
            File.WriteAllText(file, File.ReadAllText(file).Replace("\"paused\": true", "\"paused\": false", StringComparison.Ordinal));
        }
        else
        {
            _repo.WriteConfig(ConfigLoader.Load(_repo.Root) with { Limit = null });
        }

        Assert.Equal(1, await Tick());
        _time.By = TimeSpan.FromHours(100);
        Assert.Equal(0, await Tick());
        Assert.Equal(1, SamplesTold);
    }

    private PlanRunner NewRunner() => new(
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
        owners: listed => TestEngine.OwnerNews(_data.Path, listed.Key, listed.Path, _repo.Source, _time));

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
        Directory.Delete(_outside, recursive: true);
    }

    private void Answering(bool succeeds = true) => File.WriteAllText(
        Path.Combine(_outside, "script.json"),
        (Script(Passing) with { Sessions = Path.Combine(_outside, "sessions"), Replies = [new FakeReply { Say = "seen", Succeeded = succeeds }] }).ToJson());

    private ConversationState Specialist => ConversationHost.Read(SpecialistRoom.Folder(_data.Path, _listed.Key, Name));

    private string Told => string.Join('\n', Specialist.Lines.Where(l => l.From != ConversationState.Agent).Select(l => l.Text));

    private Task<(int ExitCode, string Output)> Salon(params string[] arguments) =>
        InProcessSalon.RunAsync(_repo.Root, _data.Path, _repo.Source, Register, arguments);

    private void Register(IServiceCollection services) =>
        services.AddSingleton<TimeProvider>(_time).AddSingleton<ProviderMaker>((_, _) => new Interrupted(
            new FakeProvider(FakeScript.Load(Path.Combine(_outside, "script.json"))), _commands));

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

    private Driver Driving(FakeAttempt verdict)
    {
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(verdict)));
        driver.Limit = new SpendingLimit(_repo.Root, _repo.Source, TimeProvider.System, null,
            Path.Combine(_data.Path, SpendingLimit.AllowedFileName), plansFolder: null, new SpecialistFolders(_data.Path, _listed.Key));
        return driver;
    }

    private void CommitOutside(string file)
    {
        _repo.Write(file, "changed");
        _repo.CommitPath(file, "An outside change");
    }

    [Fact]
    public async Task Activation_and_a_later_commit_each_give_a_turn_and_what_arrives_during_one_waits_for_the_next()
    {
        Assert.Equal(1, await Tick());
        Assert.Contains("activated", Told);

        CommitOutside("src/outside.txt");
        _commands.During = () => new ConversationHost(provider: null, TimeProvider.System).Say(
            new ConversationSettings(SpecialistRoom.Folder(_data.Path, _listed.Key, Name), _repo.Root, "model-a", ""), ConversationState.Human, "An answer for you.");
        await _runner.RunOnceAsync();

        Assert.Equal(2, Specialist.Turns);
        Assert.Contains("src/outside.txt", Told);
        Assert.Equal("An answer for you.", Assert.Single(Specialist.Pending).Text);
        Assert.Equal(1, await Tick());
        Assert.Empty(Specialist.Pending);
    }

    [Fact]
    public async Task A_specialist_activated_again_after_its_activation_was_deleted_is_told_so()
    {
        Assert.Equal(1, await Tick());
        var before = Told.Length;
        File.Delete(Path.Combine(_data.Path, SpecialistActivations.FileName));
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(repository, Name, activations.Look(repository, Name).Difference!).Refusal);

        Assert.Equal(1, await Tick());

        Assert.Contains("activated", Told[before..]);
    }

    [Fact]
    public async Task A_confirmed_change_of_the_definition_gives_a_turn_that_names_what_changed()
    {
        Assert.Equal(1, await Tick());
        Define(goal: "Rewrite.");
        Assert.Equal(0, await Tick());
        var before = Told.Length;

        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Confirm(repository, Name, activations.Look(repository, Name).Pending!).Refusal);

        Assert.Equal(1, await Tick());
        Assert.Matches(@"Goal.*Document\..*Rewrite\.", Told[before..]);
    }

    [Fact]
    public async Task A_definition_that_takes_something_away_gives_one_turn_that_names_it()
    {
        Assert.Equal(1, await Tick());
        var before = Told.Length;

        Define(workflows: "");

        Assert.Equal(1, await Tick());
        Assert.Matches("Workflows.*direct.*None", Told[before..]);
    }

    [Fact]
    public async Task A_completed_objective_and_a_declined_task_each_give_a_turn()
    {
        Assert.Equal(1, await Tick());

        var passing = Driving(Passing);
        await passing.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "done", Specialist = Name, Description = "Write it." });
        await passing.DecideAsync("done", true);

        Assert.Equal(1, await Tick());
        Assert.Contains("task-landed", Told);

        // Something else to write: the first task's files are on the branch now.
        var more = Driving(Passing with { Files = new Dictionary<string, string> { ["src/more.txt"] = "more\n", ["src/ok.txt"] = "pass\n" } });
        await more.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "no", Specialist = Name, Description = "Write more." });
        await more.DecideAsync("no", false);

        Assert.Equal(1, await Tick());
        Assert.Contains("task-declined", Told);
    }

    /// <summary>A fork the Specialist puts about the address given, put as its `choose` puts it. Returns its address.</summary>
    private async Task<string> ForkAbout(string about, string blocks = "the release")
    {
        const string options = """[{"label":"one","leadsTo":"x","costToUndo":"none"},{"label":"two","leadsTo":"y","costToUndo":"none"}]""";
        var put = await TestEngine.SpecialistRoom(_data.Path, _listed.Key, _repo.Root, Name, "model-a", _repo.Source)
            .Tools(TestEngine.Conversations()).CallAsync(Questions.Choose, ["Which?", options, "", "", "", "", about, "", blocks], CancellationToken.None);
        Assert.False(put.Refused, put.Text);
        return Specialist.Forks[^1].Put.Id;
    }

    [Theory]
    [InlineData(null)]
    [InlineData(Name)]
    public async Task Work_an_open_fork_is_about_gives_one_turn_when_it_ends_names_the_fork_once_and_none_before(string? owner)
    {
        Assert.Equal(1, await Tick());
        var driver = Driving(Passing);
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Specialist = owner, Description = "Write it." });
        var fork = await ForkAbout("TST-TK-1");
        // Its own task's start is heard here, so that what follows is of the end alone.
        await Tick();
        var before = Told.Length;
        Assert.Equal(0, await Tick());

        await driver.DecideAsync("t", false);

        Assert.Equal(1, await Tick());
        Assert.Single(Told[before..].Split('\n'), line => line.Contains(fork, StringComparison.Ordinal));
        var turns = Specialist.Turns;
        await NewRunner().RunOnceAsync();
        Assert.Equal(turns, Specialist.Turns);
        Assert.True(Specialist.Forks.Single().Open);
    }

    [Fact]
    public async Task The_end_of_work_that_advice_is_about_gives_no_turn()
    {
        Assert.Equal(1, await Tick());
        var driver = Driving(Passing);
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Description = "Write it." });
        var fork = await ForkAbout("TST-TK-1", blocks: "");

        await driver.DecideAsync("t", false);

        Assert.Equal(0, await Tick());
        Assert.Contains(Specialist.Lines, line => line.Text.Contains(fork, StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_wait_beside_advice_about_one_task_still_gives_its_turn_which_names_the_fork_once()
    {
        Assert.Equal(1, await Tick());
        var driver = Driving(Passing);
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Description = "Write it." });
        var opened = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var waited = new SpecialistEvents(_data.Path, TestEngine.Of<LandedWork>(_repo.Source)).Wait(opened, Name, "TST-TK-1", drop: false);
        Assert.True(waited.Done, waited.Answer);
        var fork = await ForkAbout("TST-TK-1", blocks: "");
        Assert.Equal(0, await Tick());
        var before = Told.Length;

        await driver.DecideAsync("t", false);

        Assert.Equal(1, await Tick());
        await NewRunner().RunOnceAsync();
        var told = Told[before..].Split('\n');
        Assert.Single(told, line => line.Contains("which you waited on", StringComparison.Ordinal));
        Assert.Single(told, line => line.Contains(fork, StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_turn_started_the_servers_way_with_detached_first_is_run()
    {
        var (exit, output) = await Salon(TaskLauncher.Detached, "specialist", "turn", _listed.Key, Name);

        Assert.True(exit == Program.Ok, output);
        Assert.Equal(1, Specialist.Turns);
        Assert.Contains("activated", Told);
    }

    [Fact]
    public async Task A_paused_specialist_is_given_no_turn_and_loses_nothing()
    {
        var file = Path.Combine(_data.Path, SpecialistActivations.FileName);
        File.WriteAllText(file, File.ReadAllText(file).Replace("\"paused\": false", "\"paused\": true", StringComparison.Ordinal));
        CommitOutside("src/outside.txt");

        Assert.Equal(0, await Tick());

        File.WriteAllText(file, File.ReadAllText(file).Replace("\"paused\": true", "\"paused\": false", StringComparison.Ordinal));
        Assert.Equal(1, await Tick());
        Assert.Contains("activated", Told);
        Assert.Contains("src/outside.txt", Told);
    }

    [Fact]
    public async Task A_specialist_under_a_paused_repository_is_given_no_turn_until_it_is_resumed()
    {
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var pauses = new PauseFile(_data.Path);
        pauses.Pause(repository, PauseNode.Repository);

        Assert.Equal(0, await Tick());
        var (exit, output) = await Salon("specialist", "turn", _listed.Key, Name);

        Assert.NotEqual(Program.Ok, exit);
        Assert.Contains("paused", output);
        var said = await Salon("specialist", "say", _listed.Key, Name, "Read the notes.");
        Assert.NotEqual(Program.Ok, said.ExitCode);
        Assert.Contains("paused", said.Output);
        // A new server holds it too.
        await NewRunner().RunOnceAsync();
        Assert.Equal(0, Specialist.Turns);
        Assert.Null(Specialist.LastProblem);

        pauses.Resume(repository, PauseNode.Repository);
        Assert.Equal(1, await Tick());
        Assert.Contains("activated", Told);
        Assert.Contains("Read the notes.", Told);
    }

    [Fact]
    public async Task A_failed_turn_keeps_its_reasons_until_the_person_retries_it()
    {
        Answering(succeeds: false);
        Assert.Equal(1, await Tick());
        CommitOutside("src/outside.txt");

        Assert.Equal(0, await Tick());
        var shown = await Salon("specialist", "show", _listed.Key, Name);
        Assert.Contains("activated", shown.Output);

        Answering();
        var (exit, output) = await Salon("specialist", "retry", _listed.Key, Name);

        Assert.True(exit == Program.Ok, output);
        Assert.Empty(Specialist.Pending);
        Assert.Equal(1, Told.Split("- activated").Length - 1);
        // The commit that arrived while it waited is the next turn's, not lost.
        Assert.Equal(1, await Tick());
        Assert.Contains("src/outside.txt", Told);
    }

    private SpecialistCommands PageMoves => new(new FixedRepositories(_listed), _repo.Source, _data.Path, TimeProvider.System, TestEngine.Of<SpendingLimitFactory>(_repo.Source), TestEngine.Of<LandedWork>(_repo.Source), tasks: null, turns: () => _commands, TestEngine.Of<PauseMovesFactory>(_repo.Source));

    [Fact]
    public async Task The_page_retries_a_failed_turn_through_the_same_command_as_salon_specialist_retry()
    {
        Answering(succeeds: false);
        Assert.Equal(1, await Tick());
        Assert.NotNull(Specialist.LastProblem);

        Answering();
        var outcome = await PageMoves.RetryTurnAsync(_listed.Key, Name);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Null(Specialist.LastProblem);
        Assert.Empty(Specialist.Pending);
    }

    [Fact]
    public async Task The_page_cannot_retry_a_turn_that_did_not_fail()
    {
        Assert.Equal(1, await Tick());

        var outcome = await PageMoves.RetryTurnAsync(_listed.Key, Name);

        Assert.False(outcome.Done);
        Assert.Contains("did not fail", outcome.Message);
        Assert.Equal(1, Specialist.Turns);
    }

    [Fact]
    public async Task The_page_cannot_retry_a_turn_of_a_paused_specialist_and_says_why()
    {
        Answering(succeeds: false);
        Assert.Equal(1, await Tick());
        var file = Path.Combine(_data.Path, SpecialistActivations.FileName);
        File.WriteAllText(file, File.ReadAllText(file).Replace("\"paused\": false", "\"paused\": true", StringComparison.Ordinal));
        var turns = Specialist.Turns;

        var outcome = await PageMoves.RetryTurnAsync(_listed.Key, Name);

        Assert.False(outcome.Done);
        Assert.Contains("paused", outcome.Message);
        Assert.Equal(turns, Specialist.Turns);
    }

    [Fact]
    public async Task The_page_cannot_retry_a_turn_while_the_repository_is_at_its_limit_and_names_the_limit()
    {
        Answering(succeeds: false);
        Assert.Equal(1, await Tick());
        _repo.WriteConfig(ConfigLoader.Load(_repo.Root) with { Limit = new LimitConfig { Tokens = 1 } });
        new EventStore(Path.Combine(SpecialistRoom.Folder(_data.Path, _listed.Key, Name), ConversationHost.LogFile)).Append(
            new TurnUsage { Turn = Specialist.Turns, InputTokens = 100, OutputTokens = 100, Seq = Specialist.LastSeq + 1, At = DateTimeOffset.UtcNow });
        var turns = Specialist.Turns;

        var outcome = await PageMoves.RetryTurnAsync(_listed.Key, Name);

        Assert.False(outcome.Done);
        Assert.Contains("weighted tokens", outcome.Message);
        Assert.Equal(turns, Specialist.Turns);
        Assert.NotNull(Specialist.LastProblem);
    }

    /// <summary>Ends a turn as the provider's usage limit does, which a fake provider does not.</summary>
    private void EndedAtLimit(DateTimeOffset? until, DateTimeOffset? ended = null)
    {
        var folder = SpecialistRoom.Folder(_data.Path, _listed.Key, Name);
        var said = new ConversationHost(provider: null, TimeProvider.System).Say(new ConversationSettings(folder, _repo.Root, "model-a", ""), ConversationState.Human, "Carry on.");
        var store = new EventStore(Path.Combine(folder, ConversationHost.LogFile));
        var (turn, seq, now) = (Specialist.Turns + 1, Specialist.LastSeq, ended ?? DateTimeOffset.UtcNow);
        store.Append(new TurnStarted { Turn = turn, SessionId = "limited", UpTo = said, Seq = seq + 1, At = now });
        store.Append(new TurnFinished { Turn = turn, Succeeded = false, Problem = "The provider's usage limit was reached.", AtLimit = true, Until = until, Seq = seq + 2, At = now });
    }

    [Fact]
    public async Task The_page_cannot_retry_a_turn_while_the_provider_holds_it_at_its_limit_and_says_until_when()
    {
        Assert.Equal(1, await Tick());
        EndedAtLimit(DateTimeOffset.UtcNow.AddHours(1));
        var turns = Specialist.Turns;

        var outcome = await PageMoves.RetryTurnAsync(_listed.Key, Name);
        var command = await Salon("specialist", "retry", _listed.Key, Name);
        var shown = await Salon("specialist", "show", _listed.Key, Name);

        Assert.False(outcome.Done);
        Assert.Contains("usage limit until", outcome.Message);
        Assert.NotEqual(Program.Ok, command.ExitCode);
        Assert.Contains("usage limit until", command.Output);
        Assert.Contains($"{Name}: held at the provider's usage limit until", shown.Output);
        Assert.Equal(turns, Specialist.Turns);
    }

    [Fact]
    public async Task The_page_retries_a_turn_the_providers_limit_ended_once_the_limit_has_passed()
    {
        Assert.Equal(1, await Tick());
        EndedAtLimit(DateTimeOffset.UtcNow.AddHours(-1), ended: DateTimeOffset.UtcNow.AddHours(-2));
        var turns = Specialist.Turns;

        var outcome = await PageMoves.RetryTurnAsync(_listed.Key, Name);

        Assert.True(outcome.Done, outcome.Message);
        Assert.True(Specialist.Turns > turns);
        Assert.Null(Specialist.LastProblem);
    }

    [Fact]
    public async Task Show_gives_a_short_reason_for_a_problem_that_carries_usage_text_and_the_log_keeps_it_whole()
    {
        await Tick();
        var problem = "salon refused the command.\nsalon validate <workflow>\nsalon task <workflow> --provider fake";
        var folder = SpecialistRoom.Folder(_data.Path, _listed.Key, Name);
        new ConversationHost(provider: null, TimeProvider.System).Refuse(new ConversationSettings(folder, _repo.Root, "model-a", ""), problem);

        var shown = await Salon("specialist", "show", _listed.Key, Name);

        Assert.Contains($"{Name}: last turn failed: salon refused the command.", shown.Output);
        Assert.DoesNotContain("salon validate", shown.Output);
        Assert.Equal(problem, Specialist.LastProblem);
        Assert.Contains("salon validate", File.ReadAllText(Path.Combine(folder, ConversationHost.LogFile)));
    }

    [Fact]
    public async Task Show_says_a_held_specialist_waits_when_only_what_its_listeners_heard_waits()
    {
        Assert.Equal(1, await Tick());
        var file = Path.Combine(_data.Path, SpecialistActivations.FileName);
        File.WriteAllText(file, File.ReadAllText(file).Replace("\"paused\": false", "\"paused\": true", StringComparison.Ordinal));
        CommitOutside("src/outside.txt");
        var opened = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        new SpecialistEvents(_data.Path, TestEngine.Of<LandedWork>(_repo.Source)).Rescan(opened, Name);

        var shown = await Salon("specialist", "show", _listed.Key, Name);

        Assert.Contains($"{Name}: waiting, 1 matter waits", shown.Output);
    }

    [Fact]
    public async Task Show_says_a_name_that_is_not_active_is_not_idle()
    {
        var shown = await Salon("specialist", "show", _listed.Key, "no-such-one");

        Assert.Contains("not active", shown.Output);
        Assert.DoesNotContain("idle", shown.Output);
    }

    [Fact]
    public async Task Show_says_why_the_last_turn_failed_in_one_line_and_otherwise_how_the_specialist_stands()
    {
        Answering(succeeds: false);
        await Tick();
        var failed = await Salon("specialist", "show", _listed.Key, Name);

        Assert.Contains($"{Name}: last turn failed: ", failed.Output);

        Answering();
        await Salon("specialist", "retry", _listed.Key, Name);
        var idle = await Salon("specialist", "show", _listed.Key, Name);

        Assert.Contains($"{Name}: idle", idle.Output);
        Assert.DoesNotContain("failed", idle.Output);
    }

    /// <summary>The page's commands, with a salon that cannot be started: an answer that names it shows a turn was asked for.</summary>
    private MachineCommands Page => new(new FixedRepositories(_listed), null, _repo.Source, TestEngine.Of<OwnerRoomFactory>(_repo.Source), TestEngine.Of<DeskRoomFactory>(_repo.Source), TestEngine.Of<SpecialistRoomFactory>(_repo.Source),
        TestEngine.Of<SpendingLimitFactory>(_repo.Source), "no-such-salon", [], archive: null, _data.Path, new PauseFile(_data.Path), TimeProvider.System);

    private string Node => WorldView.SpecialistNodeId(_listed.Key, Name);

    private string Folder => SpecialistRoom.Folder(_data.Path, _listed.Key, Name);

    [Fact]
    public async Task A_message_from_the_page_is_kept_and_a_turn_is_asked_for_which_answers_it()
    {
        var outcome = await Page.SendAsync(Node, "  Carry on.  ");

        Assert.True(outcome.Done, outcome.Message);
        Assert.Contains("no-such-salon", outcome.Message);
        var said = Assert.Single(Specialist.Pending);
        Assert.Equal((ConversationState.Human, "Carry on."), (said.From, said.Text));

        var (exit, output) = await Salon(TaskLauncher.Detached, "specialist", "turn", _listed.Key, Name);

        Assert.True(exit == Program.Ok, output);
        Assert.Empty(Specialist.Pending);
    }

    [Theory]
    [InlineData("paused", "is paused")]
    [InlineData("busy", "A turn is under way")]
    [InlineData("failed", "waits to be retried")]
    [InlineData("spent", "weighted tokens")]
    [InlineData("provider", "usage limit until")]
    public async Task A_message_no_turn_can_be_taken_on_is_kept_and_the_answer_says_why(string state, string why)
    {
        TaskLock? held = null;
        switch (state)
        {
            case "paused":
                var file = Path.Combine(_data.Path, SpecialistActivations.FileName);
                File.WriteAllText(file, File.ReadAllText(file).Replace("\"paused\": false", "\"paused\": true", StringComparison.Ordinal));
                break;
            case "busy":
                Directory.CreateDirectory(Folder);
                held = TaskLock.Take(Folder, "conversation");
                break;
            case "failed":
                Answering(succeeds: false);
                Assert.Equal(1, await Tick());
                break;
            case "spent":
                _repo.WriteConfig(ConfigLoader.Load(_repo.Root) with { Limit = new LimitConfig { Tokens = 1 } });
                Directory.CreateDirectory(Folder);
                new EventStore(Path.Combine(Folder, ConversationHost.LogFile)).Append(
                    new TurnUsage { Turn = 1, InputTokens = 100, OutputTokens = 100, Seq = 1, At = DateTimeOffset.UtcNow });
                break;
            case "provider":
                Assert.Equal(1, await Tick());
                EndedAtLimit(DateTimeOffset.UtcNow.AddHours(1));
                break;
        }

        using (held)
        {
            var outcome = await Page.SendAsync(Node, "Keep this.");

            Assert.True(outcome.Done, outcome.Message);
            Assert.StartsWith($"Said. {Name} has not taken its turn: ", outcome.Message);
            Assert.Contains(why, outcome.Message);
            Assert.DoesNotContain("no-such-salon", outcome.Message);
            Assert.Contains(Specialist.Pending, l => l.Text == "Keep this.");
        }
    }

    [Fact]
    public async Task An_empty_message_and_one_to_a_specialist_that_is_not_active_or_is_archived_are_refused_and_not_kept()
    {
        var empty = await Page.SendAsync(Node, "  ");
        var inactive = await Page.SendAsync(WorldView.SpecialistNodeId(_listed.Key, "no-such-one"), "hello");
        var opened = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        Assert.Null(new SpecialistControls(_data.Path, _listed.Key, TestEngine.Of<LandedWork>(_repo.Source)).Archive(opened, Name).Refusal);
        var archived = await Page.SendAsync(Node, "hello");

        Assert.Equal((false, "Say something first."), (empty.Done, empty.Message));
        Assert.False(inactive.Done);
        Assert.Contains("not active", inactive.Message);
        Assert.False(archived.Done);
        Assert.Contains("archived", archived.Message);
        Assert.Empty(Specialist.Lines);
    }

    [Fact]
    public async Task A_hand_over_whose_turn_cannot_be_started_is_closed_with_the_reason()
    {
        SimulatedDesk.LeftASession(Folder);

        var outcome = await Page.HandOverAsync(Node, "");

        Assert.False(outcome.Done, outcome.Message);
        Assert.Contains("no-such-salon", outcome.Message);
        Assert.Null(Specialist.HandoverRequest);
        Assert.Equal(outcome.Message, Assert.Single(Specialist.Handovers).Reason);
        var line = Assert.Single(Read().Items.Select(i => i.Widget).OfType<HandoverWidget>());
        Assert.Equal((HandoverState.Failed, outcome.Message), (line.State, line.Reason));
    }

    [Fact]
    public void The_page_offers_the_hand_over_of_a_specialist_that_may_run_and_says_why_of_one_that_is_paused()
    {
        SimulatedDesk.LeftASession(Folder);
        Assert.Null(Offered());

        var file = Path.Combine(_data.Path, SpecialistActivations.FileName);
        File.WriteAllText(file, File.ReadAllText(file).Replace("\"paused\": false", "\"paused\": true", StringComparison.Ordinal));

        Assert.Contains("is paused", Offered());
    }

    /// <summary>Why the page's feed says the Specialist cannot hand over, or null where it can.</summary>
    private string? Offered() => Read().HandoverRefused;

    /// <summary>The Specialist's conversation, as a page that has just read it shows it.</summary>
    private Conversation Read()
    {
        var tasks = _repo.Source.FeedOf(new FixedRepositories(_listed), dataFolder: _data.Path);
        var page = new DeskFeed(tasks, _data.Path, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_repo.Source),
            specialists: TestEngine.Of<SpecialistPictures>(_repo.Source));
        Conversation? conversation = null;
        Until.True(
            () =>
            {
                tasks.Refresh();
                page.Refresh();
                return (conversation = page.Conversation(Node)) is not null;
            },
            "the Specialist to be read");
        return conversation!;
    }

    private sealed class TurnCommands(SpecialistTurnTests test) : IPlanCommands
    {
        public async Task<CommandOutcome> SpecialistRetryAsync(string repository, string name)
        {
            await test.Salon(TaskLauncher.Detached, "specialist", "retry", repository, name);
            return new CommandOutcome(true, "");
        }

        /// <summary>Done once, while the next turn is under way.</summary>
        public Action? During { get; set; }

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) => Task.FromResult(new CommandOutcome(false, "no"));

        public async Task<CommandOutcome> SpecialistTurnAsync(string repository, string name)
        {
            await test.Salon(TaskLauncher.Detached, "specialist", "turn", repository, name);
            return new CommandOutcome(true, "");
        }
    }

    private sealed class Interrupted(FakeProvider inner, TurnCommands commands) : IAgentProvider, IConversationProvider
    {
        public string Name => inner.Name;

        public ProviderCapabilities Capabilities => inner.Capabilities;

        public IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken) =>
            inner.RunStepAsync(request, cancellationToken);

        public async IAsyncEnumerable<AgentEvent> RunTurnAsync(TurnRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var during = commands.During;
            commands.During = null;
            during?.Invoke();
            await foreach (var e in inner.RunTurnAsync(request, cancellationToken))
            {
                yield return e;
            }
        }
    }
}
