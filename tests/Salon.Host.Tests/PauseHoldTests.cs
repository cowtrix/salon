using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>What the server and the commands do for a repository under a pause, and after Resume.</summary>
public sealed class PauseHoldTests : IDisposable
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] Two.\n- [ ] [[c]] {after a, b; gate} Land.\n";

    private static readonly Address One = new("TST", "PL", 1);

    private readonly DataFolder _data = new();
    // No interval, so that a plan just approved takes main in as soon as main moves.
    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with { TakeInIntervalMinutes = 0 });
    private readonly ListedRepository _listed;
    private readonly Asked _commands = new();

    public PauseHoldTests()
    {
        _repo.ConfigureUserName("test");
        _repo.Write(Document, Plan);
        _repo.CommitPath(Document, "A plan");
        // What the made-up test check passes on.
        _repo.Write("src/ok.txt", "pass\n");
        _repo.CommitPath("src/ok.txt", "Passes its checks");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        _listed = new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root);
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private PlanRunner Server(Action<PlanScheduler>? scheduling = null) => new(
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
        owners: listed => TestEngine.OwnerNews(_data.Path, listed.Key, listed.Path, _repo.Source))
    {
        Gone = _ => true,
        Scheduling = scheduling ?? (scheduler => scheduler.AnswerChecks()),
    };

    /// <summary>Two looks of a server, with the checks the first began ended before the second.</summary>
    private static async System.Threading.Tasks.Task Look(PlanRunner server)
    {
        await server.RunOnceAsync();
        await server.Checks;
        await server.RunOnceAsync();
        await server.Checks;
    }

    private PlanState State(Address plan) => new PlanLog(_repo.Root, plan).State();

    private void CommitOnMain()
    {
        _repo.Write("notes.txt", "moved\n");
        _repo.CommitPath("notes.txt", "Change notes");
    }

    [Theory]
    [InlineData(PauseKind.Repository)]
    [InlineData(PauseKind.Plan)]
    public async Task The_checks_of_a_plans_branch_wait_through_a_pause_and_run_once_after_resume(PauseKind kind)
    {
        var node = kind == PauseKind.Repository ? PauseNode.Repository : PauseNode.Plan(One.ToString());
        CommitOnMain();
        // The plan's branch takes the commit in, and nothing has run its checks yet.
        var scheduler = TestEngine.Of<PlanSchedulerFactory>(_repo.Source).For(
            _repo.Root, resources: null, _data.Path, root => TestEngine.Of<SpendingLimitFactory>(_repo.Source).For(root));
        scheduler.AnswerChecks();
        scheduler.Next(DateTimeOffset.UtcNow);
        var owed = State(One).Owed;
        Assert.NotNull(owed);
        Pause(node);
        var server = Server();

        await Look(server);
        await Look(Server());

        Assert.Equal(owed, State(One).Owed);
        Assert.Empty(new PlanLog(_repo.Root, One).Read().OfType<BranchChecked>());

        Resume(node);
        await Look(server);
        await Look(server);

        var ran = Assert.Single(new PlanLog(_repo.Root, One).Read().OfType<BranchChecked>());
        Assert.Null(ran.Failed);
        Assert.Null(State(One).Escalation);
    }

    // Process tier: the abort is seen by a watch that waits two seconds on the real clock.
    [Fact]
    [Trait("Tier", "process")]
    public async Task A_check_the_server_runs_is_cancelled_by_an_abort_and_runs_again_after_resume()
    {
        CommitOnMain();
        var checks = new SimulatedChecks();
        var held = checks.Table.Holds(DefaultConfig.Checks["build"]);
        var server = Server(scheduler => scheduler.Commands = checks);

        await server.RunOnceAsync();
        await checks.Table.ArrivedAsync(TimeSpan.FromSeconds(30));
        var (aborted, output) = await InProcessSalon.RunAsync(_repo.Root, _data.Path, _repo.Source, "abort", One.ToString());
        Assert.True(aborted == Program.Ok, output);
        await server.Checks.WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Empty(new PlanLog(_repo.Root, One).Read().OfType<BranchChecked>());

        held.Release();
        var (resumed, said) = await InProcessSalon.RunAsync(_repo.Root, _data.Path, _repo.Source, "resume", One.ToString());
        Assert.True(resumed == Program.Ok, said);
        await Look(server);
        await Look(server);

        Assert.Null(Assert.Single(new PlanLog(_repo.Root, One).Read().OfType<BranchChecked>()).Failed);
    }

    [Theory]
    [InlineData(PauseKind.Repository)]
    [InlineData(PauseKind.Plan)]
    public async Task A_landings_checks_and_its_gate_wait_through_a_pause_and_an_approved_landing_still_merges(PauseKind kind)
    {
        const string document = "docs/salon/plans/TST-PL-2-a-gate.md";
        var two = new Address("TST", "PL", 2);
        _repo.Write(document, "# A gate\n\n- [ ] [[a]] {gate} Land.\n");
        _repo.CommitPath(document, "Another plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, two, 1000, ["src/**", "tests/**"], TimeProvider.System);
        var node = kind == PauseKind.Repository ? PauseNode.Repository : PauseNode.Plan(two.ToString());
        Pause(node);
        var server = Server();

        await Look(server);
        await Look(Server());

        Assert.Empty(new PlanLog(_repo.Root, two).Read().OfType<LandingChecked>());

        Resume(node);
        await Look(server);

        Assert.Null(Assert.Single(new PlanLog(_repo.Root, two).Read().OfType<LandingChecked>()).Failed);
        Assert.NotNull(State(two).HeldGate);

        // Held for its owner's turn, which a pause of the plan or the repository keeps it waiting for.
        Pause(node);
        await Look(server);
        await Look(Server());

        Assert.NotNull(State(two).HeldGate);
        Assert.Null(State(two).Landing);

        // An owner paused on its own is not waited for.
        Resume(node);
        Pause(PauseNode.Owner(two.ToString()));
        await Look(Server());

        Assert.NotNull(State(two).Landing);

        Pause(node);
        PlanLandings.Approve(_repo.Source.Open(_repo.Root, new("test", "test@localhost")), two, TimeProvider.System, _repo.Source);
        await Look(server);

        Assert.Single(State(two).Landed);
    }

    [Fact]
    public async Task A_pause_between_the_owner_being_told_and_its_turn_keeps_the_step_waiting_for_the_brief()
    {
        var server = Server();
        await server.RunOnceAsync();
        Assert.Equal(["owner"], _commands.Made);
        Pause(PauseNode.Plan(One.ToString()));

        await Look(server);
        await Look(Server());

        Assert.Equal(["owner"], _commands.Made);

        Resume(PauseNode.Plan(One.ToString()));
        await server.RunOnceAsync();

        Assert.Equal(["owner", "owner"], _commands.Made);

        new ConversationHost(provider: null, TimeProvider.System).Record(
            new ConversationSettings(OwnerRoom.Folder(_data.Path, _listed.Key, One), _repo.Root, "model-a", ""),
            new OwnerBriefed { Step = "TST-PL-1a", Text = "Mind the notes." });
        await server.RunOnceAsync();

        Assert.Contains(_commands.Started, step => step.Step == "TST-PL-1a" && step.Description.Contains("Mind the notes.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_desk_paused_on_its_own_gets_no_turn_while_the_repositorys_tasks_go_on()
    {
        Task("stalled", One.ToString());
        Pause(PauseNode.Desk);
        await InProcessSalon.RunAsync(_repo.Root, _data.Path, _repo.Source, "desk", "say", _listed.Key, "hello");
        var server = Server();

        await Look(server);
        await Look(Server());

        Assert.Contains("resume stalled", _commands.Made);
        Assert.DoesNotContain("desk", _commands.Made);

        Resume(PauseNode.Desk);
        await Look(server);

        Assert.Single(_commands.Made, "desk");
    }

    [Theory]
    [InlineData(PauseKind.Owner, true)]
    [InlineData(PauseKind.Plan, false)]
    [InlineData(PauseKind.Repository, false)]
    public async Task A_matter_passes_up_from_an_owner_paused_on_its_own_and_waits_under_a_paused_parent(PauseKind kind, bool passes)
    {
        var server = Server();
        await Look(server);
        // What stood before the owner was first told anything is never passed up.
        Task("failed", One.ToString(), new Escalated { StepId = "implement", Reason = "It failed." });
        await Look(server);
        Assert.Empty(State(One).Passes);

        Pause(kind switch
        {
            PauseKind.Owner => PauseNode.Owner(One.ToString()),
            PauseKind.Plan => PauseNode.Plan(One.ToString()),
            _ => PauseNode.Repository,
        });
        await Look(server);

        Assert.Equal(passes, State(One).Passes.Any(pass => pass.From == Escalations.Owner));
    }

    [Theory]
    [InlineData(PauseKind.Desk, true)]
    [InlineData(PauseKind.Repository, false)]
    public async Task A_matter_passes_up_from_a_desk_paused_on_its_own_and_waits_under_a_paused_repository(PauseKind kind, bool passes)
    {
        var server = Server();
        await Look(server);
        Task("failed", One.ToString(), new Escalated { StepId = "implement", Reason = "It failed." });
        await Look(server);
        // The owner's own pause takes the matter to the Desk.
        Pause(PauseNode.Owner(One.ToString()));
        await Look(server);
        Assert.DoesNotContain(State(One).Passes, pass => pass.From == Escalations.Desk);

        Pause(kind == PauseKind.Desk ? PauseNode.Desk : PauseNode.Repository);
        await Look(server);

        Assert.Equal(passes, State(One).Passes.Any(pass => pass.From == Escalations.Desk));
    }

    [Theory]
    [InlineData(PauseKind.Specialist, true)]
    [InlineData(PauseKind.Repository, false)]
    public async Task A_matter_passes_up_from_a_specialist_paused_on_its_own_and_waits_under_a_paused_repository(PauseKind kind, bool passes)
    {
        _repo.WriteConfig(DefaultConfig with { Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/**"] } } });
        _repo.Write("docs/salon/specialists/migration.json", """
            { "name": "migration", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800 }
            """);
        _repo.Commit("define");
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(repository, "migration", activations.Look(repository, "migration").Difference!).Refusal);
        var server = Server();
        await Look(server);
        Task("failed", One.ToString(), "migration", new Escalated { StepId = "implement", Reason = "It failed." });
        await Look(server);
        if (kind == PauseKind.Repository)
        {
            // Passed to the Specialist by its owner's own pause, before the repository's holds them all.
            Pause(PauseNode.Owner(One.ToString()));
            Pause(PauseNode.Repository);
        }
        else
        {
            var (exit, output) = await InProcessSalon.RunAsync(_repo.Root, _data.Path, _repo.Source, "pause", "migration");
            Assert.True(exit == Program.Ok, output);
            Pause(PauseNode.Owner(One.ToString()));
        }

        await Look(server);
        await Look(server);

        Assert.Equal(passes, State(One).Passes.Any(pass => pass.From == Escalations.Specialist));
    }

    [Fact]
    public async Task A_paused_repository_is_left_alone_until_resume_and_an_abort_of_its_plan_leaves_the_other_work_running()
    {
        var script = Path.Combine(_data.Path, "script.json");
        var options = new Dictionary<string, string> { ["script"] = script };
        _repo.WriteConfig(DefaultConfig with
        {
            Provider = "fake",
            ProviderOptions = options,
            Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["src/notes/**"] } },
        });
        _repo.Write("docs/salon/specialists/migration.json", """
            { "name": "migration", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["direct"], "cap": 800 }
            """);
        _repo.Commit("define");
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(repository, "migration", activations.Look(repository, "migration").Difference!).Refusal);
        var pauses = new PauseFile(_data.Path);

        // Three tasks, each stopped at a safe point: one of the plan, one of the Specialist, one of neither.
        async System.Threading.Tasks.Task Stopped(TaskOptions task, string writes)
        {
            var attempts = Script(Writes(writes, "pass"));
            File.WriteAllText(script, attempts.ToJson());
            var driver = _repo.DriverWithChecks(new FakeProvider(attempts));
            driver.Pauses = pauses;
            driver.Limit = TestEngine.Spending(_repo.Root, _data.Path, _repo.Source);
            driver.Probe = (point, step, _) =>
            {
                if (point == DriverPoint.AfterStepStarted && step == "implement")
                {
                    pauses.Pause(repository, PauseNode.Repository);
                }

                return false;
            };
            // The Specialist's grant permits the one workflow; a plan's territory needs a checked one.
            await driver.StartAsync(Templates.Load(task.Specialist is null ? "reviewed" : "direct"), task with { ProviderName = "fake", ProviderOptions = options });
            pauses.Resume(repository, PauseNode.Repository);
        }

        await Stopped(new TaskOptions { TaskId = "planned", Steps = ["TST-PL-1a"] }, "src/planned.txt");
        await Stopped(new TaskOptions { TaskId = "granted", Specialist = "migration" }, "src/notes/granted.md");
        await Stopped(new TaskOptions { TaskId = "free" }, "src/free.txt");
        Pause(PauseNode.Repository);

        await Look(Server());
        await Look(Server());

        Assert.Empty(_commands.Made);

        var processes = new EndsOne();
        var moves = TestEngine.SimulatedPauseMoves(_data.Path, _repo.Root, _repo.Source, processes);
        Task<(bool, string)> Drive(string id)
        {
            var held = TaskLock.Take(Path.Combine(_repo.TasksDirectory, id), id);
            held.BeginDriving();
            processes.Held[id] = held;
            // What its driver records first as it goes on.
            var log = new EventStore(Path.Combine(_repo.TasksDirectory, id, "events.jsonl"));
            log.Append(new TaskResumed { Seq = TaskState.Fold(_repo.Events(id)).LastSeq + 1 });
            return System.Threading.Tasks.Task.FromResult((true, ""));
        }

        // Every task is taken in hand again, then the plan alone is aborted.
        Assert.False((await moves.ResumeAsync(PauseNode.Repository, Drive)).Failed);
        Assert.Equal(["free", "granted", "planned"], processes.Held.Keys.Order());
        processes.Ends = "planned";
        var aborted = moves.Abort(PauseNode.Plan(One.ToString()));

        Assert.False(aborted.Failed, string.Join('\n', aborted.Lines));
        Assert.True(Assert.IsType<TaskPaused>(_repo.Events("planned")[^1]).Aborted);
        Assert.All(["granted", "free"], id => Assert.NotNull(TaskLock.Driver(Path.Combine(_repo.TasksDirectory, id))));

        // What the stand-ins for their drivers hold goes, and each runs for real.
        async Task<(bool, string)> Run(string id)
        {
            var writes = id switch { "planned" => "src/planned.txt", "granted" => "src/notes/granted.md", _ => "src/free.txt" };
            File.WriteAllText(script, Script(Writes(writes, "pass")).ToJson());
            var (exit, output) = await InProcessSalon.RunAsync(
                _repo.Root, _data.Path, _repo.Source, services => services.AddSingleton<ICommandRunner>(new SimulatedChecks()),
                ["resume", id, "--keep-pause", "--wait"]);
            return (exit == Program.Ok, output);
        }

        foreach (var id in new[] { "granted", "free" })
        {
            processes.Held[id].EndDriving();
            processes.Held[id].Dispose();
            var (done, output) = await Run(id);
            Assert.True(done, output);
        }

        var resumed = await moves.ResumeAsync(PauseNode.Plan(One.ToString()), Run);

        Assert.False(resumed.Failed, string.Join('\n', resumed.Lines));
        Assert.All(["planned", "granted", "free"], id =>
            Assert.DoesNotContain(TaskState.Fold(_repo.Events(id)).Outcome, new[] { TaskOutcome.Running, TaskOutcome.Paused, TaskOutcome.Escalated }));
    }

    [Theory]
    [InlineData("the desk, on a word of the person's")]
    [InlineData("the desk, on its task's escalation")]
    [InlineData("an owner")]
    [InlineData("a specialist")]
    public async Task A_cut_turn_is_given_again_after_resume_with_what_it_was_told(string whose)
    {
        _repo.WriteConfig(DefaultConfig with { Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/**"] } } });
        _repo.Write("docs/salon/specialists/migration.json", """
            { "name": "migration", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800 }
            """);
        _repo.Commit("define");
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(repository, "migration", activations.Look(repository, "migration").Difference!).Refusal);
        var sessions = Path.Combine(_data.Path, "sessions");
        var script = Script(Passing) with { Sessions = sessions, Replies = [new FakeReply { Say = "seen" }] };
        var host = new ConversationHost(provider: null, TimeProvider.System);
        var (node, folder, turn, command) = whose switch
        {
            "an owner" => (PauseNode.Owner(One.ToString()), OwnerRoom.Folder(_data.Path, _listed.Key, One), "owner", new[] { "plan", "owner", One.ToString() }),
            "a specialist" => (PauseNode.Specialist("migration"), SpecialistRoom.Folder(_data.Path, _listed.Key, "migration"), "specialist", ["specialist", "turn", _listed.Key, "migration"]),
            _ => (PauseNode.Desk, DeskRoom.Folder(_data.Path, _listed.Key), "desk", ["desk", "turn", _listed.Key]),
        };
        var settings = new ConversationSettings(folder, _repo.Root, "model-a", "");
        var told = "Count the files.";
        switch (whose)
        {
            case "the desk, on a word of the person's":
                host.Say(settings, ConversationState.Human, told);
                break;
            case "the desk, on its task's escalation":
                told = "It could not count the files.";
                Task("dispatched", null, new Escalated { StepId = "implement", Reason = told });
                var log = Path.Combine(_repo.TasksDirectory, "dispatched", "events.jsonl");
                var events = new EventStore(log).ReadAll();
                File.Delete(log);
                var rewritten = new EventStore(log);
                foreach (var e in events)
                {
                    rewritten.Append(e is TaskStarted started ? started with { DispatchedBy = Desk.Dispatcher } : e);
                }

                var room = TestEngine.Of<DeskRoomFactory>(_repo.Source).For(_data.Path, _listed.Key, _repo.Root, ["reviewed"], "model-a", ConfigLoader.Load(_repo.Root));
                Assert.True(room.EscalationDue());
                room.ReportTasks(host);
                break;
            default:
                var line = host.Say(settings, ConversationState.Salon, told);
                host.Record(settings, new OwnerTold { Key = "matter", Line = line });
                break;
        }

        // The turn is under way, and its process holds the conversation.
        var said = ConversationHost.Read(folder);
        new EventStore(Path.Combine(folder, ConversationHost.LogFile)).Append(new TurnStarted
        {
            Turn = 1, SessionId = "s", Fresh = true, UpTo = said.Pending.Last().Seq, Standing = "mark", Provider = "fake", Model = "model-a", Seq = said.LastSeq + 1,
        });
        var processes = new EndsOne { Ends = "turn" };
        processes.Held["turn"] = TaskLock.Take(folder, "conversation");
        var moves = TestEngine.SimulatedPauseMoves(_data.Path, _repo.Root, _repo.Source, processes);

        var aborted = moves.Abort(node);
        Assert.False(aborted.Failed, string.Join('\n', aborted.Lines));
        Assert.False((await moves.ResumeAsync(node, _ => System.Threading.Tasks.Task.FromResult((true, "")))).Failed);
        await Look(Server());

        Assert.Contains(turn, _commands.Made);
        var (exit, output) = await InProcessSalon.RunAsync(
            _repo.Root, _data.Path, _repo.Source, services => services.AddSingleton<ProviderMaker>((_, _) => new FakeProvider(script)), command);
        Assert.True(exit == Program.Ok, output);
        Assert.Contains(told, string.Join('\n', Directory.GetFiles(sessions).SelectMany(File.ReadAllLines)));
        Assert.Empty(ConversationHost.Read(folder).Pending);
    }

    /// <summary>Ends the one task named, whose driver's lock a test holds.</summary>
    private sealed class EndsOne : IProcessEnder
    {
        public Dictionary<string, TaskLock> Held { get; } = [];

        public string Ends { get; set; } = "";

        public IReadOnlyList<TaskOwner> End(TaskOwner process, IReadOnlyList<TaskOwner> spared)
        {
            Held[Ends].Dispose();
            return [];
        }

        public bool Runs(TaskOwner process) => false;
    }

    private void Pause(PauseNode node) =>
        Assert.True(new PauseFile(_data.Path).Pause(_repo.Source.Open(_repo.Root, new("test", "test@localhost")), node));

    private void Resume(PauseNode node) =>
        Assert.True(new PauseFile(_data.Path).Resume(_repo.Source.Open(_repo.Root, new("test", "test@localhost")), node));

    private ConversationState Owners => ConversationHost.Read(OwnerRoom.Folder(_data.Path, _listed.Key, One));

    /// <summary>A task whose log says only what is given: of the plan's step a, or of no plan.</summary>
    private void Task(string id, string? plan, params TaskEvent[] events) => Task(id, plan, specialist: null, events);

    private void Task(string id, string? plan, string? specialist, params TaskEvent[] events)
    {
        if (plan is not null)
        {
            new PlanLog(_repo.Root, One).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = id, Address = "TST-TK-1", Steps = ["a"] });
        }

        var folder = Path.Combine(_repo.TasksDirectory, id);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Templates.Load("reviewed")));
        var log = new EventStore(Path.Combine(folder, "events.jsonl"));
        log.Append(new TaskStarted { TaskId = id, WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = $"salon/{id}", Plan = plan, Specialist = specialist, Seq = 1 });
        var seq = 1;
        foreach (var e in events)
        {
            log.Append(e with { Seq = ++seq });
        }
    }

    [Theory]
    [InlineData(PauseKind.Repository)]
    [InlineData(PauseKind.Plan)]
    public async Task A_ready_step_and_its_owners_turn_wait_through_a_pause_and_happen_after_resume(PauseKind kind)
    {
        var node = kind == PauseKind.Repository ? PauseNode.Repository : PauseNode.Plan(One.ToString());
        Pause(node);

        var server = Server();
        await server.RunOnceAsync();
        await server.RunOnceAsync();
        await Server().RunOnceAsync();

        Assert.Empty(_commands.Made);
        Assert.Empty(Owners.Lines);

        Resume(node);
        await server.RunOnceAsync();
        await server.RunOnceAsync();

        // The step waits for its owner's brief, as it would have, and the owner is asked once.
        Assert.Equal(["owner"], _commands.Made);
        Assert.Null(Owners.LastProblem);
    }

    [Fact]
    public async Task A_step_of_a_paused_owner_is_started_with_its_line_and_the_owner_is_given_no_turn()
    {
        Pause(PauseNode.Owner(One.ToString()));

        await Server().RunOnceAsync();

        Assert.Contains("start TST-PL-1a", _commands.Made);
        Assert.DoesNotContain("owner", _commands.Made);
    }

    [Fact]
    public async Task A_paused_owner_is_given_its_turn_once_after_salon_resumes_it()
    {
        var (paused, output) = await InProcessSalon.RunAsync(_repo.Root, _data.Path, _repo.Source, "pause", "owner", One.ToString());
        Assert.True(paused == Program.Ok, output);
        var server = Server();
        await server.RunOnceAsync();
        Task("failed", One.ToString(), new Escalated { StepId = "implement", Reason = "It failed." });
        await server.RunOnceAsync();
        Assert.DoesNotContain("owner", _commands.Made);

        var (resumed, said) = await InProcessSalon.RunAsync(_repo.Root, _data.Path, _repo.Source, "resume", "owner", One.ToString());
        Assert.True(resumed == Program.Ok, said);
        await server.RunOnceAsync();
        await server.RunOnceAsync();

        Assert.Single(_commands.Made, "owner");
        Assert.Single(Owners.Lines, l => l.From == ConversationState.Salon && l.Text.Contains("escalated", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_stalled_task_and_one_whose_limit_reset_are_resumed_once_after_resume()
    {
        Task("stalled", null);
        Task("limited", null, new ProviderLimitReached { StepId = "implement", Attempt = 1, Until = DateTimeOffset.UtcNow.AddHours(-1) });
        Pause(PauseNode.Repository);
        var server = Server();

        await server.RunOnceAsync();
        await server.RunOnceAsync();
        await Server().RunOnceAsync();

        Assert.Empty(_commands.Made);

        Resume(PauseNode.Repository);
        await server.RunOnceAsync();
        await server.RunOnceAsync();

        Assert.Equal(["resume limited", "resume stalled"], _commands.Made.Where(m => m.StartsWith("resume", StringComparison.Ordinal)).Order());
    }

    [Fact]
    public async Task A_new_server_resumes_no_task_of_no_plan_that_waits_for_something()
    {
        Task("stalled", null);
        Task("gate", null, new GateOpened { StepId = "approve" });
        Task("escalated", null, new Escalated { StepId = "implement", Reason = "It failed." });
        Task(
            "asking",
            null,
            new QuestionAsked { StepId = "implement", Attempt = 1, Question = "Which?", Blocks = "All of it." },
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Asking = true });
        Task("budget", null, new BudgetExceeded { Used = 100, Budget = 50 });
        Task("limited", null, new ProviderLimitReached { StepId = "implement", Attempt = 1, Until = DateTimeOffset.UtcNow.AddHours(1) });
        Task("given-up", null, new Escalated { StepId = "implement", Reason = "It failed." }, new GivenUp { By = "test" });
        // Paused while its step ran, and the computer went down before the task came to where it records that.
        Task("paused", null);
        Pause(PauseNode.Task("paused"));

        await Look(Server());

        Assert.Equal(["resume stalled"], _commands.Made.Where(m => m.StartsWith("resume", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_new_server_has_the_places_of_the_tasks_it_resumes_before_it_resumes_them(bool fails)
    {
        Task("first", null);
        Task("second", null);
        var queues = new MergeQueueFile(_data.Path);
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        // What a server that has gone left: the second task's place ahead of the first's.
        var root = JsonSerializer.Serialize(Path.GetFullPath(repository.MainRootFolder));
        var places = new[] { "second", "first" }.Select(task =>
            $$"""{ "repository": {{root}}, "branch": "main", "holder": "{{task}}", "processId": {{int.MaxValue}} }""");
        File.WriteAllText(Path.Combine(_data.Path, MergeQueueFile.FileName), $$"""{ "places": [ {{string.Join(", ", places)}} ] }""");
        (string, int)[] Places() => [.. queues.Read(repository).SelectMany(q => q.Places).Select(p => (p.Holder, p.ProcessId))];
        (string, int)[]? atResume = null;
        _commands.Resuming = _ => atResume ??= Places();
        _commands.ResumeFails = fails;

        await Server().RunOnceAsync();

        Assert.Equal([("second", Environment.ProcessId), ("first", Environment.ProcessId)], atResume!);
        // A task that was not resumed after all holds nobody up.
        Assert.Equal(fails ? 0 : 2, Places().Length);
    }

    [Theory]
    [InlineData(PauseKind.Repository)]
    [InlineData(PauseKind.Plan)]
    [InlineData(PauseKind.Task)]
    public async Task What_an_owner_asked_for_is_done_after_resume(PauseKind kind)
    {
        // The task names no plan unless it is paused by itself, so that the plan's pause is what holds the request.
        Task("failed", kind == PauseKind.Task ? One.ToString() : null, new Escalated { StepId = "implement", Reason = "It failed." });
        new ConversationHost(provider: null, TimeProvider.System).Record(
            new ConversationSettings(OwnerRoom.Folder(_data.Path, _listed.Key, One), _repo.Root, "model-a", ""),
            new OwnerAsked { Kind = Owner.RetryTask, Task = "failed", Note = "Try again." });
        var node = kind switch
        {
            PauseKind.Repository => PauseNode.Repository,
            PauseKind.Plan => PauseNode.Plan(One.ToString()),
            _ => PauseNode.Task("failed"),
        };
        Pause(node);
        var server = Server();

        await server.RunOnceAsync();
        await Server().RunOnceAsync();

        Assert.DoesNotContain("retry failed", _commands.Made);
        Assert.Single(Owners.Asks);

        Resume(node);
        await server.RunOnceAsync();
        await server.RunOnceAsync();

        Assert.Single(_commands.Made, "retry failed");
        Assert.Empty(Owners.Asks);
    }

    [Fact]
    public async Task A_pauses_file_that_cannot_be_read_stops_new_work()
    {
        File.WriteAllText(Path.Combine(_data.Path, PauseFile.FileName), "not json");

        await Server().RunOnceAsync();

        Assert.Empty(_commands.Made);
    }

    [Fact]
    public async Task A_specialists_file_that_cannot_be_read_keeps_the_task_a_Specialist_delegated_from_starting()
    {
        var activations = Path.Combine(_data.Path, SpecialistActivations.FileName);
        File.WriteAllText(activations, "not json");
        // A stalled task of the plan, which the server would resume.
        Task("delegated", One.ToString(), "migration");
        var server = Server();

        await server.RunOnceAsync();
        await server.RunOnceAsync();

        Assert.DoesNotContain("resume delegated", _commands.Made);
        var hold = TestEngine.Of<PauseChecksFactory>(_repo.Source).For(_data.Path, _repo.Root).OnTask("delegated");
        Assert.Contains(activations, hold?.Why);

        File.Delete(activations);
        await server.RunOnceAsync();
        await server.RunOnceAsync();

        Assert.Contains("resume delegated", _commands.Made);
    }

    [Theory]
    [InlineData(PauseKind.Repository)]
    [InlineData(PauseKind.Desk)]
    public async Task What_is_said_to_a_held_desk_is_kept_and_the_server_gives_the_turn_after_resume(PauseKind kind)
    {
        using var world = new SimulatedDesk(new FakeReply { When = "hello", Say = "Hello yourself" });
        var listed = new ListedRepository(world.Key, world.Repo.Root);
        var repository = world.Repo.Source.Open(world.Repo.Root, new("test", "test@localhost"));
        var node = kind == PauseKind.Desk ? PauseNode.Desk : PauseNode.Repository;
        var pauses = new PauseFile(world.Home);
        pauses.Pause(repository, node);
        PlanRunner Serving() => TestEngine.Runner(
            new FixedRepositories(listed),
            _commands,
            world.Repo.Source,
            owners: r => TestEngine.OwnerNews(world.Home, r.Key, r.Path, world.Repo.Source),
            dataFolder: world.Home);
        var server = Serving();

        var (exit, output) = await world.RunAsync("desk", "say", world.Key, "hello");
        var held = await world.RunAsync("desk", "turn", world.Key);
        await server.RunOnceAsync();
        await Serving().RunOnceAsync();

        Assert.NotEqual(Program.Ok, exit);
        Assert.Contains("paused", output);
        Assert.NotEqual(Program.Ok, held.ExitCode);
        Assert.Contains("paused", held.Output);
        Assert.Equal("hello", Assert.Single(world.State.Pending).Text);
        Assert.Equal(0, world.State.Turns);
        Assert.Null(world.State.LastProblem);
        Assert.Empty(_commands.Made);

        pauses.Resume(repository, node);
        await server.RunOnceAsync();
        await server.RunOnceAsync();

        Assert.Equal(["desk"], _commands.Made);
        var turn = await world.RunAsync("desk", "turn", world.Key);
        Assert.True(turn.ExitCode == Program.Ok, turn.Output);
        Assert.Empty(world.State.Pending);
    }

    [Theory]
    [InlineData(PauseKind.Repository)]
    [InlineData(PauseKind.Owner)]
    public async Task A_held_owner_keeps_what_is_said_to_it_and_answers_it_after_resume(PauseKind kind)
    {
        var node = kind == PauseKind.Owner ? PauseNode.Owner(One.ToString()) : PauseNode.Repository;
        var sessions = Path.Combine(_data.Path, "sessions");
        var script = Script(Passing) with { Sessions = sessions, Replies = [new FakeReply { Say = "seen" }] };
        Task<(int ExitCode, string Output)> Salon(params string[] arguments) => InProcessSalon.RunAsync(
            _repo.Root, _data.Path, _repo.Source,
            services => services.AddSingleton<ProviderMaker>((_, _) => new FakeProvider(script)), arguments);
        Pause(node);

        var (exit, output) = await Salon("plan", "owner", One.ToString(), "hello");

        Assert.NotEqual(Program.Ok, exit);
        Assert.Contains("paused", output);
        Assert.Equal("hello", Assert.Single(Owners.Pending).Text);
        Assert.Equal(0, Owners.Turns);
        Assert.Null(Owners.LastProblem);

        Resume(node);
        var turn = await Salon("plan", "owner", One.ToString());

        Assert.True(turn.ExitCode == Program.Ok, turn.Output);
        Assert.Empty(Owners.Pending);
        Assert.Contains("hello", string.Join('\n', Directory.GetFiles(sessions).SelectMany(File.ReadAllLines)));
    }

    /// <summary>What the server asked for, in order.</summary>
    private sealed class Asked : IPlanCommands
    {
        public List<string> Made { get; } = [];

        private System.Threading.Tasks.Task<CommandOutcome> Make(string what)
        {
            Made.Add(what);
            return System.Threading.Tasks.Task.FromResult(new CommandOutcome(true, ""));
        }

        public List<StepToStart> Started { get; } = [];

        public System.Threading.Tasks.Task<CommandOutcome> StartStepAsync(string repository, StepToStart step)
        {
            Started.Add(step);
            return Make($"start {step.Step}");
        }

        public Action<string>? Resuming { get; set; }

        public bool ResumeFails { get; set; }

        public System.Threading.Tasks.Task<CommandOutcome> ResumeTaskAsync(string repository, string taskId)
        {
            Resuming?.Invoke(taskId);
            var made = Make($"resume {taskId}");
            return ResumeFails ? System.Threading.Tasks.Task.FromResult(new CommandOutcome(false, "It did not start.")) : made;
        }

        public System.Threading.Tasks.Task<CommandOutcome> RetryTaskAsync(string repository, string taskId, string note) => Make($"retry {taskId}");

        public System.Threading.Tasks.Task<CommandOutcome> DeskTurnAsync(string repository) => Make("desk");

        public System.Threading.Tasks.Task<CommandOutcome> OwnerTurnAsync(string repository, Address plan) => Make("owner");

        public System.Threading.Tasks.Task<CommandOutcome> SpecialistTurnAsync(string repository, string name) => Make("specialist");
    }
}
