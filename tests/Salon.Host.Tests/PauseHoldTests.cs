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
    private readonly SimulatedTestRepo _repo = new();
    private readonly ListedRepository _listed;
    private readonly Asked _commands = new();

    public PauseHoldTests()
    {
        _repo.ConfigureUserName("test");
        _repo.Write(Document, Plan);
        _repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        _listed = new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root);
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private PlanRunner Server() => new(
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
    };

    private void Pause(PauseNode node) =>
        Assert.True(new PauseFile(_data.Path).Pause(_repo.Source.Open(_repo.Root, new("test", "test@localhost")), node));

    private void Resume(PauseNode node) =>
        Assert.True(new PauseFile(_data.Path).Resume(_repo.Source.Open(_repo.Root, new("test", "test@localhost")), node));

    private ConversationState Owners => ConversationHost.Read(OwnerRoom.Folder(_data.Path, _listed.Key, One));

    /// <summary>A task whose log says only what is given: of the plan's step a, or of no plan.</summary>
    private void Task(string id, string? plan, params TaskEvent[] events)
    {
        if (plan is not null)
        {
            new PlanLog(_repo.Root, One).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = id, Address = "TST-TK-1", Steps = ["a"] });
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
    public async Task A_stalled_task_and_one_whose_limit_reset_are_resumed_once_after_resume()
    {
        Task("stalled", One.ToString());
        Task("limited", null, new ProviderLimitReached { StepId = "implement", Attempt = 1, Until = DateTimeOffset.UtcNow.AddHours(-1) });
        Pause(PauseNode.Repository);
        var server = Server();

        await server.RunOnceAsync();
        await server.RunOnceAsync();

        Assert.Empty(_commands.Made);

        Resume(PauseNode.Repository);
        await server.RunOnceAsync();
        await server.RunOnceAsync();

        Assert.Equal(["resume limited", "resume stalled"], _commands.Made.Where(m => m.StartsWith("resume", StringComparison.Ordinal)).Order());
    }

    [Fact]
    public async Task What_an_owner_asked_for_is_done_after_resume()
    {
        Task("failed", One.ToString(), new Escalated { StepId = "implement", Reason = "It failed." });
        new ConversationHost(provider: null, TimeProvider.System).Record(
            new ConversationSettings(OwnerRoom.Folder(_data.Path, _listed.Key, One), _repo.Root, "model-a", ""),
            new OwnerAsked { Kind = Owner.RetryTask, Task = "failed", Note = "Try again." });
        Pause(PauseNode.Task("failed"));
        var server = Server();

        await server.RunOnceAsync();

        Assert.DoesNotContain("retry failed", _commands.Made);

        Resume(PauseNode.Task("failed"));
        await server.RunOnceAsync();
        await server.RunOnceAsync();

        Assert.Single(_commands.Made, "retry failed");
    }

    [Fact]
    public async Task A_pauses_file_that_cannot_be_read_stops_new_work()
    {
        File.WriteAllText(Path.Combine(_data.Path, PauseFile.FileName), "not json");

        await Server().RunOnceAsync();

        Assert.Empty(_commands.Made);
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
        var server = TestEngine.Runner(
            new FixedRepositories(listed),
            _commands,
            world.Repo.Source,
            owners: r => TestEngine.OwnerNews(world.Home, r.Key, r.Path, world.Repo.Source),
            dataFolder: world.Home);

        var (exit, output) = await world.RunAsync("desk", "say", world.Key, "hello");
        await server.RunOnceAsync();

        Assert.NotEqual(Program.Ok, exit);
        Assert.Contains("paused", output);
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

    [Fact]
    public async Task A_held_owner_keeps_what_is_said_to_it_and_records_nothing_as_refused()
    {
        Pause(PauseNode.Repository);

        var (exit, output) = await InProcessSalon.RunAsync(_repo.Root, _data.Path, _repo.Source, "plan", "owner", One.ToString(), "hello");

        Assert.NotEqual(Program.Ok, exit);
        Assert.Contains("paused", output);
        Assert.Equal("hello", Assert.Single(Owners.Pending).Text);
        Assert.Equal(0, Owners.Turns);
        Assert.Null(Owners.LastProblem);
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

        public System.Threading.Tasks.Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) => Make($"start {step.Step}");

        public System.Threading.Tasks.Task<CommandOutcome> ResumeTaskAsync(string repository, string taskId) => Make($"resume {taskId}");

        public System.Threading.Tasks.Task<CommandOutcome> RetryTaskAsync(string repository, string taskId, string note) => Make($"retry {taskId}");

        public System.Threading.Tasks.Task<CommandOutcome> DeskTurnAsync(string repository) => Make("desk");

        public System.Threading.Tasks.Task<CommandOutcome> OwnerTurnAsync(string repository, Address plan) => Make("owner");
    }
}
