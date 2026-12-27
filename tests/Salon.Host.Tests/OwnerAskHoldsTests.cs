using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>A step that its plan's owner has asked to change is not started, from the asking on.</summary>
public sealed class OwnerAskHoldsTests : IDisposable
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] Two.\n- [ ] [[c]] {after a, b; gate} Land.\n";
    private const string AltersA = "- [ ] [[a]] One, and more.";
    private const string AltersB = "- [ ] [[b]] Two, and more.";

    private static readonly Address One = new("TST", "PL", 1);

    private readonly SimulatedTestRepo _repo = new();
    private readonly DataFolder _data = new();
    private readonly DataFolder _sessions = new();
    private readonly ListedRepository _listed;
    private readonly StartedSteps _commands = new();

    public OwnerAskHoldsTests()
    {
        _repo.ConfigureUserName("test");
        _repo.Write(Document, Text);
        _repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        _listed = new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root);
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
        _sessions.Dispose();
    }

    [Fact]
    public async Task A_step_its_owner_asked_to_change_is_not_started_before_the_change_is_put_nor_while_it_waits()
    {
        _commands.Turn = () => OwnerProposes(AltersA);
        var runner = Runner();
        await runner.RunOnceAsync();
        Assert.Empty(_commands.Started);

        await runner.RunOnceAsync();

        Assert.Equal(["TST-PL-1b"], _commands.Started);
        Assert.Equal(1, State.Change?.Number);

        await runner.RunOnceAsync();

        Assert.DoesNotContain("TST-PL-1a", _commands.Started);
    }

    [Fact]
    public async Task A_step_its_owner_asked_to_change_is_not_started_after_a_pause_of_the_plan()
    {
        _commands.Turn = () => OwnerProposes(AltersA);
        var runner = Runner();
        await runner.RunOnceAsync();
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var plan = PauseNode.Plan(One.ToString());
        new PauseFile(_data.Path).Pause(repository, plan);
        await runner.RunOnceAsync();
        Assert.Empty(_commands.Started);
        Assert.Null(State.Change);

        new PauseFile(_data.Path).Resume(repository, plan);
        await runner.RunOnceAsync();

        Assert.Equal(["TST-PL-1b"], _commands.Started);
        Assert.Equal(1, State.Change?.Number);
    }

    [Fact]
    public async Task A_refused_ask_frees_its_step_and_the_owner_is_told()
    {
        _commands.Turn = () => OwnerTurn();
        var runner = Runner();
        await runner.RunOnceAsync();
        // Recorded as it stands: the owner's tool would refuse it, and the put refuses one the plan has moved from under.
        Asks($"{AltersA}\n- [ ] [[c]] {{human}} Land.");

        await runner.RunOnceAsync();

        Assert.Equal(["TST-PL-1b"], _commands.Started);
        Assert.Contains(Conversation.Lines, line => line.Text.StartsWith("Your change to the plan was not put to the user: ", StringComparison.Ordinal));

        await runner.RunOnceAsync();

        Assert.Contains("TST-PL-1a", _commands.Started);
    }

    [Fact]
    public void A_briefed_step_is_held_once_its_owner_asks_to_change_it()
    {
        var news = News();
        var (a, b) = Ready();
        Assert.True(news.Holds(a));
        Assert.True(news.Holds(b));
        Record(new OwnerBriefed { Step = a.Step, Text = "Do it." });
        Record(new OwnerBriefed { Step = b.Step, Text = "Do it." });
        Assert.False(news.Holds(a));

        Asks(AltersA);

        Assert.True(news.Holds(a));
        Assert.False(news.Holds(b));
    }

    [Fact]
    public void A_step_named_only_as_what_new_territory_is_for_is_held()
    {
        var news = News();
        var (a, b) = Ready();
        news.Holds(a);
        news.Holds(b);
        Record(new OwnerBriefed { Step = a.Step, Text = "Do it." });
        Record(new OwnerBriefed { Step = b.Step, Text = "Do it." });

        Asks("For: b", "src/**, tests/**, lib/**");

        Assert.False(news.Holds(a));
        Assert.True(news.Holds(b));
    }

    [Fact]
    public void A_part_of_a_step_its_owner_asked_to_change_is_held()
    {
        var (a, _) = Ready();
        Asks(AltersA);

        Assert.True(News().Holds(a with { Step = "TST-PL-1a.1", Of = a.Text }));
    }

    [Fact]
    public void A_touched_step_is_put_to_its_owner_only_once_the_ask_no_longer_holds_it()
    {
        var news = News();
        var (a, _) = Ready();
        var first = Asks(AltersA);
        Assert.True(news.Holds(a));
        Assert.DoesNotContain(Conversation.Lines, line => line.Text.StartsWith("Step TST-PL-1a ", StringComparison.Ordinal));

        // Replaced by one that touches another step.
        Record(new OwnerAskSettled { Ask = first, Message = "Another takes its place." });
        Asks(AltersB);

        Assert.True(news.Holds(a));
        Assert.Contains(Conversation.Lines, line => line.Text.StartsWith("Step TST-PL-1a ", StringComparison.Ordinal));
    }

    [Fact]
    public void An_owner_paused_on_its_own_holds_only_what_its_ask_touches()
    {
        var (a, b) = Ready();
        new PauseFile(_data.Path).Pause(_repo.Source.Open(_repo.Root, new("test", "test@localhost")), PauseNode.Owner(One.ToString()));
        Asks(AltersA);
        var news = News();

        Assert.True(news.Holds(a));
        Assert.False(news.Holds(b));
    }

    [Fact]
    public void An_ask_already_put_holds_nothing_by_itself()
    {
        var news = News();
        var (a, _) = Ready();
        news.Holds(a);
        Record(new OwnerBriefed { Step = a.Step, Text = "Do it." });
        var ask = Asks(AltersA);
        // Put and decided, and the server stopped before it settled the ask.
        var log = new PlanLog(_repo.Root, One);
        log.Append(TimeProvider.System, _ => new ChangeProposed { Change = 1, Ask = ask, Lines = AltersA, Touches = ["a"] });
        log.Append(TimeProvider.System, _ => new ChangeRejected { Change = 1 });

        Assert.False(news.Holds(a));
    }

    [Fact]
    public void The_plans_steps_are_held_where_what_an_ask_touches_cannot_be_read()
    {
        var (a, b) = Ready();
        Asks(AltersA);
        _repo.Write("docs/salon/salon.json", "{ not json");
        var news = News();

        Assert.True(news.Holds(a));
        Assert.True(news.Holds(b));
    }

    private PlanState State => new PlanLog(_repo.Root, One).State();

    private string Folder => OwnerRoom.Folder(_data.Path, _listed.Key, One);

    private ConversationState Conversation => ConversationHost.Read(Folder);

    private OwnerNews News() => TestEngine.OwnerNews(_data.Path, _listed.Key, _repo.Root, _repo.Source);

    private OwnerRoom Room() => TestEngine.OwnerRoom(_data.Path, _listed.Key, _repo.Root, One, "model-a", sourceControl: _repo.Source);

    private static (StepToStart A, StepToStart B) Ready() =>
        (new(One, "TST-PL-1a", "direct", "One.") { Text = "One." }, new(One, "TST-PL-1b", "direct", "Two.") { Text = "Two." });

    private void Record(TaskEvent e) => TestEngine.Conversations().Record(Room().Settings, e);

    /// <summary>Records an ask of the owner's, and gives its number.</summary>
    private long Asks(string lines, string territory = "")
    {
        Record(new OwnerAsked { Kind = Owner.ProposeChange, Task = Owner.ChangeSubject, Note = lines, Territory = territory, Why = "It is needed." });
        return Conversation.Asks[^1].Seq;
    }

    /// <summary>A turn of the owner's that, told of a ready step, makes those calls.</summary>
    private Task<bool> OwnerTurn(params FakeToolCall[] calls) => Room().RunTurnAsync(TestEngine.Conversations(new FakeProvider(new FakeScript
    {
        Sessions = _sessions.Path,
        Replies = [new FakeReply { When = "is ready", ToolCalls = [.. calls] }],
    })));

    /// <summary>A turn that asks for the change and briefs nothing.</summary>
    private Task<bool> OwnerProposes(string lines) =>
        OwnerTurn(new FakeToolCall { Tool = Owner.ProposeChange, Select = [lines, "It is needed.", "", ""] });

    private PlanRunner Runner() => new(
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
        owners: of => TestEngine.OwnerNews(_data.Path, of.Key, of.Path, _repo.Source))
    {
        Gone = _ => false,
        Scheduling = scheduler => scheduler.AnswerChecks(),
    };

    /// <summary>Notes the steps asked to be started, and gives the owner the turn a test sets.</summary>
    private sealed class StartedSteps : IPlanCommands
    {
        public List<string> Started { get; } = [];

        public Func<Task<bool>> Turn { get; set; } = () => Task.FromResult(true);

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step)
        {
            Started.Add(step.Step);
            return Task.FromResult(new CommandOutcome(true, ""));
        }

        public async Task<CommandOutcome> OwnerTurnAsync(string repository, Address plan) => new(await Turn(), "");
    }
}
