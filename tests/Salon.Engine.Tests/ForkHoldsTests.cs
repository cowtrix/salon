using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>Which forks hold a task, a plan or a step, and for how long.</summary>
public sealed class ForkHoldsTests : IDisposable
{
    private const string Key = "atlas";
    private const string Options = """[{"label":"one","leadsTo":"x","costToUndo":"none"},{"label":"two","leadsTo":"y","costToUndo":"none"}]""";

    private static readonly Address One = new("TST", "PL", 1);

    private readonly NoteDesk _desk = new();
    private readonly TempFolder _sessions = new();

    public void Dispose()
    {
        _desk.Dispose();
        _sessions.Dispose();
    }

    [Fact]
    public async Task A_held_step_leaves_the_other_steps_and_the_plan_free()
    {
        ApprovePlan();

        await Choose("TST-PL-1a");

        Assert.Single(Holds().On("TST-PL-1a"));
        Assert.Empty(Holds().On("TST-PL-1b"));
        Assert.Empty(Holds().On("TST-PL-1"));
    }

    [Fact]
    public async Task A_held_plan_holds_each_of_its_steps()
    {
        ApprovePlan();

        await Choose("TST-PL-1");

        Assert.Single(Holds().On("TST-PL-1b"));
    }

    [Theory]
    [InlineData("TST-PL-1", true)]
    [InlineData("TST-PL-1a", true)]
    [InlineData("TST-PL-1b", false)]
    public async Task A_held_plan_or_step_holds_the_task_that_builds_the_step(string holds, bool held)
    {
        ApprovePlan();
        await Choose(holds);

        await StartTask("t", "TST-PL-1a");

        Assert.Equal(held, Holds().OnTask("t").Count == 1);
        Assert.Equal(held, Holds().On("TST-TK-1").Count == 1);
    }

    [Fact]
    public async Task A_held_proposal_holds_the_task_started_from_it()
    {
        Propose("TST-PR-1");
        await Choose("TST-PR-1");

        await StartTask("t");
        _desk.Host.Record(_desk.Room.Settings, new ProposalDecided { Id = "TST-PR-1", Approved = true, TaskId = "t" });

        Assert.Single(Holds().OnTask("t"));
        Assert.Single(Holds().On("TST-TK-1"));
    }

    [Theory]
    [InlineData("TST-PL-1")]
    [InlineData("TST-PL-1a")]
    public async Task A_proposal_is_held_by_what_holds_the_plan_or_step_it_builds(string holds)
    {
        ApprovePlan();
        Propose("TST-PR-1", "TST-PL-1a");

        await Choose(holds);

        Assert.Single(Holds().On("TST-PR-1"));
    }

    [Fact]
    public void A_Specialists_fork_holds_work_and_one_that_is_not_active_is_why_no_turn_is_coming()
    {
        ApprovePlan();
        var folder = SpecialistRoom.Folder(_desk.Data, Key, "migration");
        Directory.CreateDirectory(folder);
        var host = new ConversationHost(null, TimeProvider.System);
        var settings = new ConversationSettings(folder, _desk.Repo.Root, "model-a", "");
        host.Record(settings, new ForkPut
        {
            Id = "TST-PR-1",
            Fork = "Which way?",
            Options = [new ForkOption("a", "one", "x", "none"), new ForkOption("b", "two", "y", "none")],
            Holds = ["TST-PL-1a"],
        });

        var open = Assert.Single(Holds().On("TST-PL-1a"));
        Assert.True(ForkAnswers.Record(host, settings, "TST-PR-1", "a", null, ConversationState.Human, desk: false).Done);
        var answered = Assert.Single(Holds().On("TST-PL-1a"));

        Assert.Equal(("migration", null), (open.Specialist, open.Stall));
        Assert.Equal(ForkStall.NotActive, answered.Stall);
    }

    [Fact]
    public async Task Work_that_has_landed_or_been_turned_down_cannot_be_held()
    {
        ApprovePlan();
        await StartTask("t", "TST-PL-1a");
        Propose("TST-PR-1");
        _desk.Host.Record(_desk.Room.Settings, new ProposalDecided { Id = "TST-PR-1", Approved = false });

        var landed = await _desk.Result(Questions.Choose, "Which?", Options, "", "", "", "", "", "TST-TK-1", "");
        var declined = await _desk.Result(Questions.Choose, "Which?", Options, "", "", "", "", "", "TST-PR-1", "");

        Assert.True(landed.Refused, landed.Text);
        Assert.Contains("TST-TK-1 cannot be held, as its work has landed", landed.Text, StringComparison.Ordinal);
        Assert.True(declined.Refused, declined.Text);
        Assert.Contains("TST-PR-1 cannot be held, as its work has ended", declined.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_spent_budget_is_named_as_why_no_turn_is_coming()
    {
        ApprovePlan();
        await Choose("TST-PL-1a");
        Answer();

        _desk.Repo.WriteConfig(ConfigLoader.Load(_desk.Repo.Root) with { Limit = new LimitConfig { Tokens = 1 } });
        Append(new TurnUsage { Turn = 1, InputTokens = 100, OutputTokens = 100, At = TimeProvider.System.GetUtcNow() });

        Assert.Equal(ForkStall.BudgetSpent, Assert.Single(Holds().On("TST-PL-1a")).Stall);
    }

    [Fact]
    public async Task An_answer_kept_from_a_turn_is_said_again_and_holds_until_a_turn_is_given_it()
    {
        ApprovePlan();
        await Choose("TST-PL-1a");
        Answer();
        Append(new TurnStarted { Turn = 1, SessionId = "s", UpTo = Log().LastSeq, Withheld = [ForkHolds.AnswerLine(Log(), Log().Forks[0])] });
        Append(new TurnFinished { Turn = 1, Succeeded = true });
        Assert.Single(Holds().On("TST-PL-1a"));
        var commands = new Turns(this);

        await Runner(commands).RunOnceAsync();
        await Runner(commands).RunOnceAsync();

        Assert.Equal(1, commands.Given);
        Assert.Empty(Holds().On("TST-PL-1a"));
    }

    [Fact]
    public async Task A_fork_that_holds_nothing_and_blocks_nothing_is_advice_and_counts_nowhere()
    {
        ApprovePlan();

        await Choose("");

        Assert.True(Log().Forks[0].Put.Advice);
        Assert.Empty(Holds().On("TST-PL-1a"));
        Assert.Equal(0, WaitRule.OpenItems(Log(), []));
    }

    [Fact]
    public async Task A_fork_that_blocks_work_not_yet_made_waits_on_the_person()
    {
        ApprovePlan();

        await Choose("", "the release");

        Assert.False(Log().Forks[0].Put.Advice);
        Assert.Equal(1, WaitRule.OpenItems(Log(), []));
    }

    [Theory]
    [InlineData("TST-PL-9", "No plan TST-PL-9 is found")]
    [InlineData("the export", "holds")]
    public async Task A_held_address_that_salon_cannot_find_is_refused_and_the_fork_is_not_put(string holds, string said)
    {
        var refused = await _desk.Result(Questions.Choose, "Which?", Options, "", "", "", "", "", holds, "");

        Assert.True(refused.Refused);
        Assert.Contains(said, refused.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_withdrawn_fork_holds_nothing()
    {
        ApprovePlan();
        await Choose("TST-PL-1a");

        Append(new ForkWithdrawn { Id = Log().Forks[0].Put.Id, Reason = "Not needed." });

        Assert.Empty(Holds().On("TST-PL-1a"));
    }

    [Fact]
    public async Task The_hold_stays_after_the_answer_until_a_turn_given_it_ends_well()
    {
        ApprovePlan();
        await Choose("TST-PL-1a");

        Answer();
        Assert.Single(Holds().On("TST-PL-1a"));

        Turn(1, succeeded: true);
        Assert.Empty(Holds().On("TST-PL-1a"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_hold_stays_after_a_turn_that_failed_or_was_cut_off(bool aborted)
    {
        ApprovePlan();
        await Choose("TST-PL-1a");
        Answer();

        Turn(1, succeeded: false, aborted);

        Assert.Single(Holds().On("TST-PL-1a"));
    }

    [Fact]
    public async Task A_failed_turn_is_named_as_why_no_turn_is_coming()
    {
        ApprovePlan();
        await Choose("TST-PL-1a");
        Answer();

        Turn(1, succeeded: false);

        Assert.Equal(ForkStall.Failed, Assert.Single(Holds().On("TST-PL-1a")).Stall);
    }

    [Fact]
    public async Task A_paused_Desk_is_named_as_why_no_turn_is_coming()
    {
        ApprovePlan();
        await Choose("TST-PL-1a");
        Answer();

        new PauseFile(_desk.Data).Pause(_desk.Repo.Source.Open(_desk.Repo.Root, new("test", "test@localhost")), PauseNode.Desk);

        Assert.Equal(ForkStall.Paused, Assert.Single(Holds().On("TST-PL-1a")).Stall);
    }

    [Fact]
    public async Task The_providers_limit_is_named_as_why_no_turn_is_coming()
    {
        ApprovePlan();
        await Choose("TST-PL-1a");
        Answer();

        Append(new TurnStarted { Turn = 1, SessionId = "s", UpTo = Log().LastSeq });
        Append(new TurnFinished { Turn = 1, Succeeded = false, AtLimit = true, Until = TimeProvider.System.GetUtcNow() + TimeSpan.FromHours(1) });

        Assert.Equal(ForkStall.AtLimit, Assert.Single(Holds().On("TST-PL-1a")).Stall);
    }

    [Fact]
    public async Task The_server_gives_an_answers_turn_that_stopped_with_its_process_and_gives_it_once()
    {
        ApprovePlan();
        await Choose("TST-PL-1a");
        Answer();
        Append(new TurnStarted { Turn = 1, SessionId = "s", UpTo = Log().LastSeq });
        var commands = new Turns(this);

        await Runner(commands).RunOnceAsync();
        await Runner(commands).RunOnceAsync();

        Assert.Equal(1, commands.Given);
        Assert.Empty(Holds().On("TST-PL-1a"));
    }

    [Fact]
    public async Task A_held_step_takes_no_other_steps_room_and_starts_only_once_a_turn_given_the_answer_has_ended_well()
    {
        ApprovePlan("- [ ] [[a]] One.\n- [ ] [[b]] Two.\n- [ ] [[c]] {after a, b; gate} Land.\n");
        _desk.Repo.WriteConfig(ConfigLoader.Load(_desk.Repo.Root) with { Running = 1 });
        await Choose("TST-PL-1a");
        var commands = new Turns(this);
        // With no owners, whose pending turn would hold the steps by itself.
        var runner = TestEngine.Runner(
            new FixedRepositories(new ListedRepository(Key, _desk.Repo.Root)), commands, _desk.Repo.Source, dataFolder: _desk.Data);

        await runner.RunOnceAsync();
        Answer();
        Turn(1, succeeded: false);
        await runner.RunOnceAsync();
        Assert.Equal(["TST-PL-1b"], commands.Started);

        Turn(2, succeeded: true);
        await runner.RunOnceAsync();
        Assert.Equal(["TST-PL-1b", "TST-PL-1a"], commands.Started);
    }

    [Fact]
    public async Task A_task_whose_log_cannot_be_read_is_held_and_no_other_task_with_it()
    {
        await StartTask("t");
        await StartTask("u");
        File.AppendAllText(Path.Combine(_desk.Repo.TasksDirectory, "t", "events.jsonl"), "not a record\n");
        var holds = Holds();

        var look = holds.TaskLook();

        Assert.True(look.Holds("t"));
        Assert.False(look.Holds("u"));
        var refused = Assert.Throws<SalonSetupException>(() => holds.StoppingTask("t"));
        Assert.Contains("its log cannot be read", refused.Message, StringComparison.Ordinal);
    }

    private void Propose(string id, params string[] builds) => _desk.Host.Record(
        _desk.Room.Settings, new TaskProposed { Id = id, Name = "n", Description = "d", Workflow = "direct", Builds = builds });

    /// <summary>A task run as far as its workflow takes it unasked: one of a plan's step lands in the plan's branch.</summary>
    private async Task StartTask(string id, params string[] steps)
    {
        _desk.Repo.ConfigureUserName("test");
        await _desk.Repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = id, Steps = steps });
    }

    private async Task Choose(string holds, string blocks = "")
    {
        var put = await _desk.Result(Questions.Choose, "Which?", Options, "", "", "", "", "", holds, blocks);
        Assert.False(put.Refused, put.Text);
    }

    private void Answer() => Assert.True(ForkAnswers.Record(
        new ConversationHost(null, TimeProvider.System), _desk.Room.Settings, Log().Forks[0].Put.Id, "a", null, ConversationState.Human, desk: true).Done);

    private void Turn(int turn, bool succeeded, bool aborted = false)
    {
        Append(new TurnStarted { Turn = turn, SessionId = "s", UpTo = Log().LastSeq });
        Append(new TurnFinished { Turn = turn, Succeeded = succeeded, Aborted = aborted });
    }

    private void Append(TaskEvent e) =>
        new EventStore(Path.Combine(_desk.Folder, ConversationHost.LogFile)).Append(e with { Seq = Log().LastSeq + 1 });

    private ConversationState Log() => ConversationState.Fold(new EventStore(Path.Combine(_desk.Folder, ConversationHost.LogFile)).ReadAll());

    private ForkHolds Holds() => TestEngine.SimulatedForkHolds(_desk.Data, Key, _desk.Repo.Root, _desk.Repo.Source);

    private void ApprovePlan(string steps = "- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n")
    {
        var document = $"docs/salon/plans/{One}-a-plan.md";
        _desk.Repo.Write(document, $"# A plan\n\n{steps}");
        _desk.Repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(_desk.Repo.Root, _desk.Repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
    }

    private PlanRunner Runner(Turns commands) => TestEngine.Runner(
        new FixedRepositories(new ListedRepository(Key, _desk.Repo.Root)), commands, _desk.Repo.Source,
        owners: _ => TestEngine.OwnerNews(_desk.Data, Key, _desk.Repo.Root, _desk.Repo.Source), dataFolder: _desk.Data);

    /// <summary>Gives the Desk the turn asked for, as the server's own process would, and counts them.</summary>
    private sealed class Turns(ForkHoldsTests world) : IPlanCommands
    {
        public int Given { get; private set; }

        public List<string> Started { get; } = [];

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step)
        {
            Started.Add(step.Step);
            return Task.FromResult(new CommandOutcome(false, "not here"));
        }

        public async Task<CommandOutcome> DeskTurnAsync(string repository)
        {
            Given++;
            var room = world._desk.Room;
            var host = TestEngine.Conversations(new FakeProvider(new FakeScript { Sessions = world._sessions.Path }));
            return new CommandOutcome(await host.RunTurnAsync(room.Settings, room.Tools(host), first: () => room.ReportTasks(host), wakes: room.EscalationDue), "");
        }
    }
}
