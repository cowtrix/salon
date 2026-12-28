using Salon.Core;
using Salon.Providers.Fake;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary><c>salon pause</c> and <c>salon resume</c>: what they take, refuse, record and start.</summary>
public sealed class PauseMovesTests : IDisposable
{
    private const string Plan = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";

    private readonly TempFolder _data = new();
    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/**"] } },
    });
    private readonly List<string> _started = [];

    public PauseMovesTests()
    {
        _repo.ConfigureUserName("test");
        Write(1);
        PlanApprovals.Approve(_repo.Root, _repo.Source, new Address("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private PauseMoves Moves => TestEngine.Of<PauseMovesFactory>(_repo.Source).For(_data.Path, _repo.Root);

    private PauseFile Pauses => new(_data.Path);

    private Task<(int ExitCode, string Output)> Salon(params string[] arguments) =>
        InProcessSalon.RunAsync(_repo.Root, _data.Path, _repo.Source, arguments);

    private void Write(int number, string folder = "docs/salon/plans")
    {
        var path = $"{folder}/TST-PL-{number}-a-plan.md";
        _repo.Write(path, Plan);
        _repo.CommitPath(path, "A plan");
    }

    /// <param name="activate">False for a name no definition may have, which is listed all the same.</param>
    private void Specialist(string name, bool activate = true)
    {
        _repo.Write($"docs/salon/specialists/{name}.json", $$"""
            { "name": "{{name}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800 }
            """);
        _repo.Commit("define");
        if (!activate)
        {
            return;
        }

        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(Repository, name, activations.Look(Repository, name).Difference!).Refusal);
    }

    /// <summary>A task whose log says only what is given: of the plan's step a, or of no plan.</summary>
    private string Task(string id, bool ofPlan, params TaskEvent[] events) => Task(id, ofPlan, specialist: null, events);

    private string Task(string id, bool ofPlan, string? specialist, params TaskEvent[] events)
    {
        var plan = ofPlan ? "TST-PL-1" : null;
        if (ofPlan)
        {
            new PlanLog(_repo.Root, new Address("TST", "PL", 1)).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = id, Address = "TST-TK-9", Steps = ["a"] });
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

        return folder;
    }

    private static TaskPaused Held => new() { Held = [] };

    private Task<PauseMove> Resume(PauseNode node) => Moves.ResumeAsync(node, id =>
    {
        _started.Add(id);
        return System.Threading.Tasks.Task.FromResult((id != "unstartable", "It would not."));
    });

    private bool Paused(PauseSubject subject) => Pauses.Look(Repository, subject).Own;

    [Theory]
    [InlineData("repository")]
    [InlineData("desk")]
    [InlineData("owner", "TST-PL-1")]
    [InlineData("TST-PL-1")]
    [InlineData("migration")]
    public async Task Each_kind_of_target_is_paused_and_resumed_by_the_command(params string[] target)
    {
        Specialist("migration");
        var subject = target switch
        {
            ["repository"] => PauseSubject.Repository,
            ["desk"] => PauseSubject.Desk,
            ["owner", var plan] => PauseSubject.Owner(plan),
            ["TST-PL-1"] => PauseSubject.Plan("TST-PL-1"),
            _ => PauseSubject.Specialist("migration"),
        };

        var (paused, pauseOutput) = await Salon(["pause", .. target]);

        Assert.True(paused == 0, pauseOutput);
        Assert.True(Paused(subject), pauseOutput);

        var (resumed, resumeOutput) = await Salon(["resume", .. target]);

        Assert.True(resumed == 0, resumeOutput);
        Assert.False(Paused(subject), resumeOutput);
    }

    [Fact]
    public async Task A_task_paused_by_itself_goes_on_at_the_persons_resume_and_at_no_other()
    {
        // A task the repository's pause stopped, which is then lifted: nothing drives it, and nothing holds it.
        var script = Path.Combine(_data.Path, "script.json");
        // No check step, so that the resume in the test runs no process.
        var attempts = SimulatedTestRepo.Script(CommandedRepo.Passing);
        File.WriteAllText(script, attempts.ToJson());
        _repo.WriteConfig(SimulatedTestRepo.DefaultConfig with
        {
            Provider = "fake",
            ProviderOptions = new Dictionary<string, string> { ["script"] = script },
        });
        var driver = _repo.DriverWithChecks(new FakeProvider(attempts));
        driver.Pauses = Pauses;
        driver.Probe = (point, step, _) =>
        {
            if (point == DriverPoint.AfterStepStarted && step == "implement")
            {
                Pauses.Pause(Repository, PauseNode.Repository);
            }

            return false;
        };
        await driver.StartAsync(CommandedRepo.Unchecked, new TaskOptions { TaskId = "t", ProviderName = "fake", ProviderOptions = new Dictionary<string, string> { ["script"] = script } });
        Pauses.Resume(Repository, PauseNode.Repository);

        var (paused, output) = await Salon("pause", "t");

        Assert.True(paused == 0, output);
        Assert.True(Paused(PauseSubject.Task("t", null, null)));

        var (resumed, refusal) = await Salon("resume", "t", "--keep-pause", "--wait");

        Assert.NotEqual(0, resumed);
        Assert.Contains("is paused", refusal);
        Assert.True(Paused(PauseSubject.Task("t", null, null)));
        Assert.DoesNotContain(_repo.Events("t"), e => e is TaskResumed);

        var (went, said) = await Salon("resume", "t", "--wait");

        Assert.True(went == 0, said);
        Assert.False(Paused(PauseSubject.Task("t", null, null)));
        Assert.Contains(_repo.Events("t"), e => e is TaskResumed);
        Assert.Equal(TaskOutcome.AwaitingGate, TaskState.Fold(_repo.Events("t")).Outcome);

        var (again, byAddress) = await Salon("pause", "TST-TK-1");

        Assert.True(again == 0, byAddress);
        Assert.True(Paused(PauseSubject.Task("t", null, null)));
    }

    [Theory]
    [InlineData("pause", "nothing", "names no task")]
    [InlineData("pause", "over", "is finished")]
    [InlineData("pause", "TST-PL-7", "No plan")]
    [InlineData("pause", "TST-PL-2", "not approved")]
    [InlineData("resume", "TST-PL-2", "not approved")]
    [InlineData("pause", "TST-PL-3", "is finished")]
    [InlineData("pause", "desk", "names both")]
    [InlineData("resume", "desk", "names both")]
    public async Task A_target_that_cannot_be_meant_is_refused_with_the_reason(string command, string target, string why)
    {
        Specialist("desk", activate: false);
        Write(2);
        Write(3, "docs/salon/plans/done");
        Task("over", ofPlan: false, new TaskFinished { Outcome = TaskOutcome.Approved });

        var (exit, output) = await Salon(command, target);

        Assert.NotEqual(0, exit);
        Assert.Contains(why, output);
        Assert.False(File.Exists(Path.Combine(_data.Path, PauseFile.FileName)));
    }

    /// <summary>One who raises while the pause holds the task is told it is kept for the holder to record.</summary>
    [Fact]
    public async Task A_raise_kept_while_a_pause_is_recorded_is_recorded_by_the_pause()
    {
        var folder = Task("t", ofPlan: false);
        new KeptReplies(folder).Keep(new BudgetAdded { Tokens = 100, By = "test", At = DateTimeOffset.UnixEpoch, KeptAs = "kept" });

        var (exit, output) = await Salon("pause", "t");

        Assert.True(exit == 0, output);
        Assert.Equal(100, Assert.Single(_repo.Events("t").OfType<BudgetAdded>()).Tokens);
    }

    [Fact]
    public async Task A_declined_plan_is_refused()
    {
        new PlanLog(_repo.Root, new Address("TST", "PL", 1)).Append(TimeProvider.System, _ => new PlanDeclined { By = "test", Commit = "1111111111", Tag = "declined" });

        var (exit, output) = await Salon("pause", "owner", "TST-PL-1");

        Assert.NotEqual(0, exit);
        Assert.Contains("is declined", output);
    }

    [Fact]
    public async Task A_pauses_file_that_cannot_be_read_refuses_the_command()
    {
        File.WriteAllText(Path.Combine(_data.Path, PauseFile.FileName), "not json");

        var (exit, output) = await Salon("pause", "repository");

        Assert.NotEqual(0, exit);
        Assert.Contains("cannot be understood", output);
    }

    [Fact]
    public async Task Resume_gives_the_reason_pause_gives_when_the_target_cannot_be_looked_up()
    {
        File.WriteAllText(Path.Combine(_data.Path, SpecialistActivations.FileName), "not json");

        var (paused, pauseSaid) = await Salon("pause", "repository");
        var (resumed, resumeSaid) = await Salon("resume", "repository");

        Assert.NotEqual(0, paused);
        Assert.Equal((paused, pauseSaid), (resumed, resumeSaid));
    }

    [Fact]
    public async Task A_task_whose_own_log_cannot_be_read_is_named_and_the_others_are_seen_to()
    {
        var broken = Task("broken", ofPlan: false);
        File.WriteAllText(Path.Combine(broken, "events.jsonl"), "not json\n");
        Task("free", ofPlan: false);

        var paused = Moves.Pause(PauseNode.Repository);
        var (exit, output) = await Salon("pause", "repository");
        var resumed = await Resume(PauseNode.Repository);

        Assert.All([paused, resumed], move =>
        {
            Assert.True(move.Failed);
            Assert.Contains(move.Lines, l => l.StartsWith("task broken:", StringComparison.Ordinal));
        });
        Assert.NotEqual(0, exit);
        Assert.Contains("task broken:", output);
        Assert.Equal(["free"], _started);
    }

    [Fact]
    public async Task Pausing_and_resuming_a_specialist_again_go_through_its_tasks_again()
    {
        Specialist("migration");
        var node = PauseNode.Specialist("migration");
        Moves.Pause(node);
        Task("granted", ofPlan: false, "migration", Held);
        Task("later", ofPlan: false, "migration");

        var paused = Moves.Pause(node);

        Assert.Null(paused.Refusal);
        Assert.IsType<TaskPaused>(_repo.Events("later")[^1]);

        var starts = false;
        Task<PauseMove> Again() => Moves.ResumeAsync(node, id =>
        {
            _started.Add(id);
            return System.Threading.Tasks.Task.FromResult((starts, "It would not."));
        });
        var first = await Again();
        starts = true;
        _started.Clear();
        var second = await Again();

        Assert.True(first.Failed);
        Assert.False(second.Failed, string.Join('\n', second.Lines));
        Assert.Contains("granted", _started);
    }

    [Fact]
    public void A_stalled_task_is_recorded_as_paused_and_a_driven_one_is_named()
    {
        var stalled = Task("stalled", ofPlan: true);
        Task("waiting", ofPlan: false, new Escalated { StepId = "implement", Reason = "It failed." });
        var driven = Task("driven", ofPlan: true);
        using var held = TaskLock.Take(driven, "driven");

        var move = Moves.Pause(PauseNode.Repository);

        Assert.IsType<TaskPaused>(_repo.Events("stalled")[^1]);
        Assert.False(File.Exists(Path.Combine(stalled, "task.driving")));
        Assert.Contains(move.Lines, l => l.Contains("driven") && l.Contains("safe point"));
        Assert.DoesNotContain(_repo.Events("driven"), e => e is TaskPaused);
        Assert.DoesNotContain(_repo.Events("waiting"), e => e is TaskPaused);
    }

    [Fact]
    public async Task The_repository_neither_pauses_nor_resumes_a_task_of_no_plan_that_died_again()
    {
        Task("left", ofPlan: false, new DriverDied());

        var paused = Moves.Pause(PauseNode.Repository);
        var resumed = await Resume(PauseNode.Repository);

        Assert.DoesNotContain(_repo.Events("left"), e => e is TaskPaused);
        Assert.Empty(_started);
        Assert.All([paused, resumed], move => Assert.Contains("task left: stalled, and waits on you as before.", move.Lines));
    }

    [Fact]
    public async Task Resume_under_a_paused_parent_names_it_and_lifts_nothing()
    {
        Moves.Pause(PauseNode.Repository);
        Moves.Pause(PauseNode.Plan("TST-PL-1"));

        var move = await Resume(PauseNode.Plan("TST-PL-1"));

        Assert.Contains("the repository", move.Refusal);
        Assert.True(Paused(PauseSubject.Plan("TST-PL-1")));
        Assert.Empty(_started);
    }

    [Fact]
    public async Task Resuming_a_plan_starts_its_paused_and_stalled_tasks_and_no_other()
    {
        Task("paused", ofPlan: true, Held);
        Task("stalled", ofPlan: true);
        Task("unstartable", ofPlan: true);
        Task("own", ofPlan: true, Held);
        Task("left", ofPlan: true, new DriverDied());
        Task("budget", ofPlan: true, new BudgetExceeded { Used = 100, Budget = 50 });
        Task("limit", ofPlan: true, new ProviderLimitReached { StepId = "implement", Attempt = 1, Until = DateTimeOffset.UtcNow.AddHours(1) });
        Task("elsewhere", ofPlan: false, Held);
        Pauses.Pause(Repository, PauseNode.Task("own"));
        Pauses.Pause(Repository, PauseNode.Plan("TST-PL-1"));

        var move = await Resume(PauseNode.Plan("TST-PL-1"));

        Assert.Equal(["paused", "stalled", "unstartable"], _started.Order());
        Assert.True(move.Failed);
        Assert.Contains("task unstartable: not resumed: It would not.", move.Lines);
        Assert.True(Paused(PauseSubject.Task("own", null, null)));
        Assert.False(Paused(PauseSubject.Plan("TST-PL-1")));
    }

    [Fact]
    public async Task A_task_whose_plans_log_cannot_be_read_is_named_and_the_others_go_on()
    {
        Task("planned", ofPlan: true, Held);
        Task("free", ofPlan: false, Held);
        File.AppendAllText(new PlanLog(_repo.Root, new Address("TST", "PL", 1)).File, "not json\n");
        Pauses.Pause(Repository, PauseNode.Repository);

        var move = await Resume(PauseNode.Repository);

        Assert.Equal(["free"], _started);
        Assert.True(move.Failed);
        Assert.Contains(move.Lines, l => l.StartsWith("task planned: not resumed:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_task_another_pause_holds_is_not_started_with_the_repository()
    {
        Task("planned", ofPlan: true, Held);
        Task("free", ofPlan: false, Held);
        Pauses.Pause(Repository, PauseNode.Repository);
        Pauses.Pause(Repository, PauseNode.Plan("TST-PL-1"));

        await Resume(PauseNode.Repository);

        Assert.Equal(["free"], _started);
    }
}
