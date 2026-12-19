using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>The page's pause moves, against the records the commands make.</summary>
public sealed class PauseCommandsTests : IDisposable
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "TST-PL-1";

    private readonly DataFolder _data = new();
    private readonly SimulatedTestRepo _repo = new();
    private readonly ListedRepository _listed;
    private int _read;

    public PauseCommandsTests()
    {
        _repo.ConfigureUserName("test");
        _repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, new Address("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
        _listed = new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root);
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private PauseCommands Page => new(
        new FixedRepositories(_listed), _repo.Source, _data.Path, turns: null, TestEngine.Of<PauseMovesFactory>(_repo.Source), () => _read++);

    private IReadOnlyList<PauseNode> Recorded => new PauseFile(_data.Path).Recorded(PlanLandings.Open(_repo.Root, _repo.Source));

    public static TheoryData<PauseKind> Kinds => [PauseKind.Repository, PauseKind.Desk, PauseKind.Plan, PauseKind.Owner];

    private static PauseNode Node(PauseKind kind) => kind switch
    {
        PauseKind.Repository => PauseNode.Repository,
        PauseKind.Desk => PauseNode.Desk,
        PauseKind.Plan => PauseNode.Plan(Plan),
        _ => PauseNode.Owner(Plan),
    };

    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task Pause_resume_and_abort_record_the_node_itself_and_no_other(PauseKind kind)
    {
        var node = Node(kind);

        var paused = await Page.PauseAsync(_listed.Key, node);
        Assert.True(paused.Done, paused.Message);
        Assert.Equal([node], Recorded);

        var resumed = await Page.ResumeAsync(_listed.Key, node);
        Assert.True(resumed.Done, resumed.Message);
        Assert.Empty(Recorded);

        var aborted = await Page.AbortAsync(_listed.Key, node);
        Assert.True(aborted.Done, aborted.Message);
        Assert.Equal([node], Recorded);
        Assert.Equal(3, _read);
    }

    [Fact]
    public async Task A_tasks_pause_and_abort_record_the_task_and_no_other()
    {
        Task("one", plan: null);
        var node = PauseNode.Task("one");

        var paused = await Page.PauseAsync(_listed.Key, node);
        Assert.True(paused.Done, paused.Message);
        Assert.Equal([node], Recorded);

        new PauseFile(_data.Path).Resume(PlanLandings.Open(_repo.Root, _repo.Source), node);
        var aborted = await Page.AbortAsync(_listed.Key, node);
        Assert.True(aborted.Done, aborted.Message);
        Assert.Equal([node], Recorded);
    }

    [Fact]
    public async Task A_finished_task_is_refused_in_the_commands_words()
    {
        Task("done", plan: null, new Escalated { StepId = "implement", Reason = "It failed." }, new GivenUp { By = "sean" });

        foreach (var outcome in new[]
        {
            await Page.PauseAsync(_listed.Key, PauseNode.Task("done")),
            await Page.AbortAsync(_listed.Key, PauseNode.Task("done")),
        })
        {
            Assert.False(outcome.Done);
            Assert.Equal("Task 'done' is finished.", outcome.Message);
        }

        Assert.Empty(Recorded);
    }

    [Fact]
    public async Task A_Specialists_pause_resume_and_abort_are_kept_with_its_activation()
    {
        const string name = "migration";
        _repo.WriteConfig(SimulatedTestRepo.DefaultConfig with
        {
            Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/**"] } },
        });
        _repo.Write($"docs/salon/specialists/{name}.json", """
            { "name": "migration", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800 }
            """);
        _repo.Commit("define");
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(repository, name, activations.Look(repository, name).Difference!).Refusal);
        var page = new SpecialistCommands(
            new FixedRepositories(_listed), _repo.Source, _data.Path, TimeProvider.System,
            TestEngine.Of<SpendingLimitFactory>(_repo.Source), TestEngine.Of<LandedWork>(_repo.Source), tasks: null, turns: null,
            TestEngine.Of<PauseMovesFactory>(_repo.Source));

        var paused = await page.PauseAsync(_listed.Key, name);
        Assert.True(paused.Done, paused.Message);
        Assert.True(activations.Look(repository, name).Paused);

        var resumed = await page.ResumeAsync(_listed.Key, name);
        Assert.True(resumed.Done, resumed.Message);
        Assert.False(activations.Look(repository, name).Paused);

        var aborted = await page.AbortAsync(_listed.Key, name);
        Assert.True(aborted.Done, aborted.Message);
        Assert.True(activations.Look(repository, name).Paused);
        Assert.Empty(Recorded);
    }

    [Fact]
    public async Task Resuming_a_plan_leaves_the_own_pause_of_one_of_its_tasks_in_place()
    {
        Task("one", Plan, new TaskPaused { Held = [] });
        Task("two", Plan, new TaskPaused { Held = [] });
        new PauseFile(_data.Path).Pause(PlanLandings.Open(_repo.Root, _repo.Source), PauseNode.Task("one"));
        await Page.PauseAsync(_listed.Key, PauseNode.Plan(Plan));
        var turns = new Resuming();

        var resumed = await new PauseCommands(
            new FixedRepositories(_listed), _repo.Source, _data.Path, () => turns, TestEngine.Of<PauseMovesFactory>(_repo.Source), () => { })
            .ResumeAsync(_listed.Key, PauseNode.Plan(Plan));

        Assert.True(resumed.Done, resumed.Message);
        Assert.Equal(["two"], turns.Asked);
        Assert.Equal([PauseNode.Task("one")], Recorded);
    }

    [Fact]
    public async Task A_refusal_reaches_the_page_with_its_reason()
    {
        await Page.PauseAsync(_listed.Key, PauseNode.Repository);

        var held = await Page.ResumeAsync(_listed.Key, PauseNode.Desk);
        var unknown = await Page.PauseAsync(_listed.Key, PauseNode.Plan("TST-PL-9"));

        Assert.False(held.Done);
        Assert.Equal("The Desk is held by the repository. Resume that instead.", held.Message);
        Assert.False(unknown.Done);
        Assert.Contains("TST-PL-9", unknown.Message);
    }

    [Fact]
    public async Task An_abort_from_the_page_spares_the_server()
    {
        var ender = new Ender();
        using var turn = DeskAtItsTurn();

        await Aborting(ender).AbortAsync(_listed.Key, PauseNode.Desk);

        Assert.Contains(ender.Spared, one => one.ProcessId == Environment.ProcessId);
    }

    [Fact]
    public async Task An_abort_that_leaves_a_process_running_fails_and_names_it()
    {
        using var turn = DeskAtItsTurn();

        var aborted = await Aborting(new Ender { Survives = true }).AbortAsync(_listed.Key, PauseNode.Desk);

        Assert.False(aborted.Done);
        Assert.Contains($"process {Environment.ProcessId} could not be ended", aborted.Message);
    }

    private PauseCommands Aborting(IProcessEnder ender) => new(
        new FixedRepositories(_listed), _repo.Source, _data.Path, turns: null, TestEngine.SimulatedPauseMovesFactory(_repo.Source, ender), () => { });

    private IDisposable DeskAtItsTurn()
    {
        var folder = DeskRoom.Folder(_data.Path, _listed.Key);
        Directory.CreateDirectory(folder);
        return TaskLock.Take(folder, "desk");
    }

    private void Task(string id, string? plan, params TaskEvent[] events)
    {
        if (plan is not null)
        {
            new PlanLog(_repo.Root, new Address("TST", "PL", 1)).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = id, Address = "TST-TK-1", Steps = ["a"] });
        }

        var folder = Path.Combine(_repo.TasksDirectory, id);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Templates.Load("reviewed")));
        var log = new EventStore(Path.Combine(folder, "events.jsonl"));
        log.Append(new TaskStarted { TaskId = id, WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = $"salon/{id}", Plan = plan, Seq = 1 });
        var seq = 1;
        foreach (var e in events)
        {
            log.Append(e with { Seq = ++seq });
        }
    }

    private sealed class Resuming : IPlanCommands
    {
        public List<string> Asked { get; } = [];

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) =>
            System.Threading.Tasks.Task.FromResult(new CommandOutcome(false, "no"));

        public Task<CommandOutcome> ResumeTaskAsync(string repository, string taskId)
        {
            Asked.Add(taskId);
            return System.Threading.Tasks.Task.FromResult(new CommandOutcome(true, ""));
        }
    }

    private sealed class Ender : IProcessEnder
    {
        public bool Survives { get; init; }

        public List<TaskOwner> Spared { get; } = [];

        public IReadOnlyList<TaskOwner> End(TaskOwner process, IReadOnlyList<TaskOwner> spared)
        {
            Spared.AddRange(spared);
            return Survives ? [process] : [];
        }

        public bool Runs(TaskOwner process) => Survives;
    }
}
