using Salon.Core;
using Salon.Providers.Fake;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary><c>salon abort</c>: what it ends under each node, and what it records of what it cut.</summary>
public sealed class PauseAbortTests : IDisposable
{
    private static readonly Address Plan = new("TST", "PL", 1);

    private readonly TempFolder _data = new();
    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/**"] } },
    });
    private readonly FakeEnder _processes = new();

    public PauseAbortTests()
    {
        _repo.ConfigureUserName("test");
        _repo.Write("docs/salon/plans/TST-PL-1-a-plan.md", "# A plan\n\n- [ ] [[a]] {gate} One.\n");
        _repo.Write("docs/salon/specialists/migration.json", """
            { "name": "migration", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800 }
            """);
        _repo.Commit("define");
        PlanApprovals.Approve(_repo.Root, _repo.Source, Plan, 1000, ["src/**"], TimeProvider.System);
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(Repository, "migration", activations.Look(Repository, "migration").Difference!).Refusal);
    }

    public void Dispose()
    {
        _processes.Release();
        _repo.Dispose();
        _data.Dispose();
    }

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private PauseFile Pauses => new(_data.Path);

    private string Key => RepositoryList.KeyFor(Path.GetFileName(Path.GetFullPath(Repository.MainRootFolder)), []);

    private PauseMoves Moves => TestEngine.SimulatedPauseMoves(_data.Path, _repo.Root, _repo.Source, _processes);

    private string Turn(string whose) => whose switch
    {
        "desk" => DeskRoom.Folder(_data.Path, Key),
        "owner" => OwnerRoom.Folder(_data.Path, Key, Plan),
        _ => SpecialistRoom.Folder(_data.Path, Key, "migration"),
    };

    /// <summary>A task under way, driven where <paramref name="driven"/>: its driver's lock and mark are held.</summary>
    private string Task(string id, string? plan = null, string? specialist = null, bool driven = true)
    {
        if (plan is not null)
        {
            new PlanLog(_repo.Root, Plan).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = id, Address = "TST-TK-9", Steps = ["a"] });
        }

        var folder = Path.Combine(_repo.TasksDirectory, id);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Templates.Load("reviewed")));
        new EventStore(Path.Combine(folder, "events.jsonl")).Append(new TaskStarted
        {
            TaskId = id, WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = $"salon/{id}", Plan = plan, Specialist = specialist, Seq = 1,
        });
        if (driven)
        {
            var held = TaskLock.Take(folder, id);
            held.BeginDriving();
            _processes.Held.Add(held);
        }

        return folder;
    }

    private void Turning(string whose)
    {
        Directory.CreateDirectory(Turn(whose));
        _processes.Held.Add(TaskLock.Take(Turn(whose), "conversation"));
    }

    [Theory]
    [InlineData("repository", 6)]
    [InlineData("desk", 1)]
    [InlineData("owner TST-PL-1", 1)]
    [InlineData("TST-PL-1", 2)]
    [InlineData("migration", 2)]
    [InlineData("free", 1)]
    public void An_abort_ends_what_runs_under_the_node_after_the_pause_is_recorded(string target, int expected)
    {
        Turning("desk");
        Turning("owner");
        Turning("specialist");
        Task("free");
        Task("planned", plan: Plan.ToString());
        Task("granted", specialist: "migration");
        var (node, _) = Moves.Resolve(target.Split(' '));
        var held = new List<bool>();
        _processes.Ending = () => held.Add(Pauses.Look(Repository, Subject(node!)).Own);

        var move = Moves.Abort(node!);

        Assert.False(move.Failed, string.Join('\n', move.Lines));
        Assert.Equal(expected, held.Count);
        Assert.All(held, Assert.True);
        // What is outside the node is named as not to be ended with what a turn started.
        Assert.All(_processes.Spared, spared => Assert.Equal(expected < 6, spared.Count > 0));
        if (target == "desk" || target.StartsWith("owner", StringComparison.Ordinal))
        {
            Assert.DoesNotContain(new[] { "free", "planned", "granted" }.SelectMany(_repo.Events), e => e is TaskPaused);
        }
    }

    private static PauseSubject Subject(PauseNode node) => node.Kind switch
    {
        PauseKind.Repository => PauseSubject.Repository,
        PauseKind.Desk => PauseSubject.Desk,
        PauseKind.Owner => PauseSubject.Owner(node.Name),
        PauseKind.Plan => PauseSubject.Plan(node.Name),
        PauseKind.Specialist => PauseSubject.Specialist(node.Name),
        _ => PauseSubject.Task(node.Name, null, null),
    };

    [Fact]
    public void A_cut_task_is_paused_and_its_driver_is_not_recorded_as_dead()
    {
        var folder = Task("free");

        var move = Moves.Abort(PauseNode.Task("free"));

        Assert.False(move.Failed, string.Join('\n', move.Lines));
        Assert.True(Assert.IsType<TaskPaused>(_repo.Events("free")[^1]).Aborted);
        Assert.DoesNotContain(_repo.Events("free"), e => e is DriverDied);
        Assert.False(File.Exists(Path.Combine(folder, "task.driving")));
    }

    [Theory]
    [InlineData("desk")]
    [InlineData("owner")]
    [InlineData("specialist")]
    public void A_cut_turn_did_not_fail_and_what_it_was_told_waits_for_the_next(string whose)
    {
        var folder = Turn(whose);
        var settings = new ConversationSettings(folder, _repo.Root, "model", "standing");
        Directory.CreateDirectory(folder);
        var host = new ConversationHost(null, TimeProvider.System);
        var said = host.Say(settings, ConversationState.Human, "Count the files.");
        new EventStore(Path.Combine(folder, ConversationHost.LogFile)).Append(new TurnStarted
        {
            Turn = 1, SessionId = "s", Fresh = true, UpTo = said, Standing = "mark", Provider = "fake", Model = "model", Seq = said + 1,
        });
        Turning(whose);
        var node = whose switch { "desk" => PauseNode.Desk, "owner" => PauseNode.Owner(Plan.ToString()), _ => PauseNode.Specialist("migration") };

        var move = Moves.Abort(node);

        Assert.False(move.Failed, string.Join('\n', move.Lines));
        var after = ConversationHost.Read(folder);
        Assert.Null(after.OpenTurn);
        Assert.Null(after.LastProblem);
        Assert.False(SpecialistTurns.Stopped(after));
        Assert.Equal(said, Assert.Single(after.Pending).Seq);
        // The session the cut turn began may not have been kept, so the next is told everything again.
        Assert.Null(after.SessionId);
        Assert.True(after.Unspent > 0);
    }

    [Fact]
    public void A_process_that_cannot_be_ended_is_named_and_aborting_again_tries_again()
    {
        Turning("specialist");
        Moves.Pause(PauseNode.Specialist("migration"));
        _processes.Ends = false;

        var first = Moves.Abort(PauseNode.Specialist("migration"));

        Assert.True(first.Failed);
        Assert.Contains(first.Lines, l => l.Contains($"process {Environment.ProcessId} could not be ended"));
        Assert.True(new SpecialistActivations(_data.Path).Look(Repository, "migration").Paused);

        _processes.Ends = true;
        var again = Moves.Abort(PauseNode.Specialist("migration"));

        Assert.False(again.Failed, string.Join('\n', again.Lines));
        Assert.Equal(2, _processes.Spared.Count);
    }

    [Fact]
    public void What_an_abort_leaves_running_is_named_and_tried_again_while_its_task_is_recorded_as_cut()
    {
        var folder = Task("free");
        var left = new TaskOwner(1234567, DateTimeOffset.UtcNow);
        _processes.Leftover = left;

        var first = Moves.Abort(PauseNode.Task("free"));
        var second = Moves.Abort(PauseNode.Task("free"));

        Assert.All([first, second], move =>
        {
            Assert.True(move.Failed);
            Assert.Contains("task free: process 1234567 could not be ended.", move.Lines);
        });
        Assert.True(Assert.Single(_repo.Events("free").OfType<TaskPaused>()).Aborted);
        Assert.DoesNotContain(_repo.Events("free"), e => e is DriverDied);
        Assert.False(File.Exists(Path.Combine(folder, "task.driving")));

        _processes.LeftoverRuns = false;
        var third = Moves.Abort(PauseNode.Task("free"));
        _processes.Asked.Clear();
        var fourth = Moves.Abort(PauseNode.Task("free"));

        Assert.False(third.Failed, string.Join('\n', third.Lines));
        Assert.False(fourth.Failed);
        Assert.Empty(_processes.Asked);
    }

    [Fact]
    public void A_driver_gone_only_by_a_second_abort_was_stopped_by_it_and_did_not_die()
    {
        var folder = Task("free");
        _processes.Ends = false;
        Assert.True(Moves.Abort(PauseNode.Task("free")).Failed);
        Assert.True(File.Exists(Path.Combine(folder, "task.driving")));

        _processes.Release();
        _processes.Ends = true;
        var again = Moves.Abort(PauseNode.Task("free"));

        Assert.False(again.Failed, string.Join('\n', again.Lines));
        Assert.True(Assert.IsType<TaskPaused>(_repo.Events("free")[^1]).Aborted);
        Assert.DoesNotContain(_repo.Events("free"), e => e is DriverDied);
    }

    [Fact]
    public void What_a_cut_turn_leaves_running_fails_the_abort_until_it_is_gone()
    {
        Turning("specialist");
        _processes.Leftover = new TaskOwner(1234567, DateTimeOffset.UtcNow);

        var first = Moves.Abort(PauseNode.Specialist("migration"));
        var second = Moves.Abort(PauseNode.Specialist("migration"));
        _processes.LeftoverRuns = false;
        var third = Moves.Abort(PauseNode.Specialist("migration"));

        Assert.All([first, second], move => Assert.True(move.Failed, string.Join('\n', move.Lines)));
        Assert.False(third.Failed, string.Join('\n', third.Lines));
    }

    [Fact]
    public void An_abort_of_the_repository_ends_the_driver_of_a_task_it_cannot_read_and_names_it()
    {
        Task("free");
        var folder = Task("broken");
        File.AppendAllText(Path.Combine(folder, "events.jsonl"), "not an event\n");

        var move = Moves.Abort(PauseNode.Repository);

        Assert.True(move.Failed);
        Assert.Contains("task broken: driver ended, but not recorded as paused, as its log cannot be read.", move.Lines);
        Assert.Equal(2, _processes.Asked.Count);
        // Every driver here is this process, so one to be spared would be named to the ender.
        Assert.All(_processes.Spared, Assert.Empty);
        Assert.True(Assert.IsType<TaskPaused>(_repo.Events("free")[^1]).Aborted);
    }

    [Fact]
    public void An_abort_of_a_plan_spares_the_driver_of_a_task_it_cannot_read()
    {
        Task("planned", plan: Plan.ToString());
        var folder = Task("broken");
        File.AppendAllText(Path.Combine(folder, "events.jsonl"), "not an event\n");

        var move = Moves.Abort(PauseNode.Plan(Plan.ToString()));

        Assert.False(move.Failed, string.Join('\n', move.Lines));
        Assert.NotEmpty(Assert.Single(_processes.Spared));
    }

    [Fact]
    public void What_is_remembered_without_a_start_time_is_named_while_it_runs_and_never_ended()
    {
        Turning("specialist");
        _processes.Leftover = new TaskOwner(1234567, null);
        Assert.True(Moves.Abort(PauseNode.Specialist("migration")).Failed);
        _processes.Asked.Clear();

        var again = Moves.Abort(PauseNode.Specialist("migration"));

        Assert.True(again.Failed);
        Assert.Contains(again.Lines, l => l.Contains("process 1234567 could not be ended"));
        Assert.Empty(_processes.Asked);
        _processes.LeftoverRuns = false;
        Assert.False(Moves.Abort(PauseNode.Specialist("migration")).Failed);
    }

    [Theory]
    [InlineData("task")]
    [InlineData("turn")]
    public void A_damaged_record_of_what_was_left_keeps_nothing_from_being_ended_and_is_named_and_kept(string what)
    {
        var folder = what == "task" ? Task("free") : Turn("specialist");
        if (what == "turn")
        {
            Told(folder);
            Turning("specialist");
        }

        File.WriteAllText(Path.Combine(folder, "abort.left"), "[{");
        var node = what == "task" ? PauseNode.Task("free") : PauseNode.Specialist("migration");

        var move = Moves.Abort(node);

        Assert.True(move.Failed);
        Assert.Single(_processes.Asked);
        Assert.Contains(move.Lines, l => l.Contains(Path.Combine(folder, "abort.left")) && l.Contains("damaged"));
        Assert.Equal("[{", File.ReadAllText(Path.Combine(folder, "abort.left.damaged")));
        if (what == "task")
        {
            Assert.True(Assert.IsType<TaskPaused>(_repo.Events("free")[^1]).Aborted);
        }
        else
        {
            Assert.Null(ConversationHost.Read(folder).OpenTurn);
        }

        var again = Moves.Abort(node);
        Assert.False(again.Failed, string.Join('\n', again.Lines));
    }

    [Fact]
    public async Task A_turn_opened_after_an_abort_that_could_not_end_it_did_not_fail_and_keeps_what_it_was_told()
    {
        var folder = Turn("desk");
        var said = Told(folder);
        Turning("desk");
        _processes.Ends = false;
        Assert.True(Moves.Abort(PauseNode.Desk).Failed);
        _processes.Release();

        var provider = new FakeProvider(new FakeScript { Sessions = Path.Combine(_data.Path, "sessions") });
        await TestEngine.Conversations(provider).RunTurnAsync(new ConversationSettings(folder, _repo.Root, "model", "standing"));

        var events = new EventStore(Path.Combine(folder, ConversationHost.LogFile)).ReadAll();
        var cut = events.OfType<TurnFinished>().First();
        Assert.True(cut.Aborted);
        Assert.Equal("", cut.Problem);
        Assert.Equal(said, events.OfType<TurnStarted>().Last().UpTo);
        Assert.Equal(2, events.OfType<TurnStarted>().Count());
    }

    /// <summary>Leaves a conversation as one is while a turn is being given, and returns the line it was told.</summary>
    private long Told(string folder)
    {
        Directory.CreateDirectory(folder);
        var said = TestEngine.Conversations().Say(new ConversationSettings(folder, _repo.Root, "model", "standing"), ConversationState.Human, "Count the files.");
        new EventStore(Path.Combine(folder, ConversationHost.LogFile)).Append(new TurnStarted
        {
            Turn = 1, SessionId = "s", Fresh = true, UpTo = said, Standing = "mark", Provider = "fake", Model = "model", Seq = said + 1,
        });
        return said;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_cut_step_runs_again_after_resume_as_the_same_attempt(bool ended)
    {
        var script = Path.Combine(_data.Path, "script.json");
        var attempts = SimulatedTestRepo.Script(CommandedRepo.Passing);
        File.WriteAllText(script, attempts.ToJson());
        var options = new Dictionary<string, string> { ["script"] = script };
        _repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { Provider = "fake", ProviderOptions = options });
        var driver = _repo.DriverWithChecks(new FakeProvider(attempts));
        // Leaves the task as a driver ended in the middle of its step does.
        driver.Probe = (point, step, _) => point == DriverPoint.AfterStepStarted && step == "implement";
        await Assert.ThrowsAnyAsync<Exception>(() => driver.StartAsync(CommandedRepo.Unchecked, new TaskOptions { TaskId = "t", ProviderName = "fake", ProviderOptions = options }));
        _processes.Held.Add(TaskLock.Take(Path.Combine(_repo.TasksDirectory, "t"), "t"));

        // Where the driver could not be ended it goes later by itself, and the abort is not repeated.
        _processes.Ends = ended;
        Moves.Abort(PauseNode.Task("t"));
        _processes.Release();
        Pauses.Resume(Repository, PauseNode.Task("t"));
        var (exit, output) = await InProcessSalon.RunAsync(_repo.Root, _data.Path, _repo.Source, "resume", "t", "--wait");

        Assert.True(exit == 0, output);
        var events = _repo.Events("t");
        Assert.DoesNotContain(events, e => e is DriverDied);
        var runs = events.OfType<StepStarted>().Where(e => e.StepId == "implement").ToList();
        Assert.Equal([1, 1], runs.Select(e => e.Attempt));
        Assert.Equal(TaskOutcome.AwaitingGate, TaskState.Fold(events).Outcome);
    }

    internal sealed class FakeEnder : IProcessEnder
    {
        public List<TaskLock> Held { get; } = [];
        public List<IReadOnlyList<TaskOwner>> Spared { get; } = [];
        public bool Ends { get; set; } = true;
        public Action? Ending { get; set; }

        /// <summary>A process each holder started and that outlives it; null where it takes all with it.</summary>
        public TaskOwner? Leftover { get; set; }
        public bool LeftoverRuns { get; set; } = true;
        public List<TaskOwner> Asked { get; } = [];

        public IReadOnlyList<TaskOwner> End(TaskOwner process, IReadOnlyList<TaskOwner> spared)
        {
            Ending?.Invoke();
            Spared.Add(spared);
            Asked.Add(process);
            if (process == Leftover)
            {
                return LeftoverRuns ? [process] : [];
            }

            if (Ends)
            {
                // Every lock of the test is this process's, so all go at the first end.
                Release();
            }

            TaskOwner[] left = Leftover is { } started && LeftoverRuns ? [started] : [];
            return Ends ? left : [process, .. left];
        }

        public bool Runs(TaskOwner process) => LeftoverRuns && process == Leftover;

        public void Release()
        {
            Held.ForEach(held => held.Dispose());
            Held.Clear();
        }
    }
}
