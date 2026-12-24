using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>
/// What the page is given of a Desk's draft once its subject has moved on, on real task and plan logs: a draft is open while the gate,
/// escalation or landing it was written for still waits, and has moved on once that is decided, opened again or replaced, whoever did it.
/// </summary>
public sealed class DraftSubjectFeedTests : IDisposable
{
    private const string Id = "TST-DR-1";

    private readonly SimulatedDesk _world = new();
    private readonly ConversationHost _host = new(provider: null, TimeProvider.System);
    private FolderTaskFeed _tasks = null!;
    private DeskFeed _feed = null!;

    public void Dispose() => _world.Dispose();

    private string Node => WorldView.DeskNodeId(_world.Key);

    private async Task StartAtGate()
    {
        var direct = Templates.Load("direct");
        var workflow = direct with
        {
            Steps = [.. direct.Steps.Take(3), new Step { Id = "look", Kind = StepKind.HumanGate }, .. direct.Steps.Skip(3)],
        };
        await _world.Repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(workflow, new TaskOptions { TaskId = "t" });
    }

    private void Open()
    {
        var list = new FixedRepositories(new ListedRepository(_world.Key, _world.Repo.Root));
        _tasks = _world.Repo.Source.FeedOf(list, dataFolder: _world.Home);
        var tasks = _tasks;
        Until.True(() => { tasks.Refresh(); return tasks.LastTimes.Icon > TimeSpan.Zero; }, "the repository to be opened");
        _feed = new DeskFeed(_tasks, _world.Home, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_world.Repo.Source));
        _feed.Refresh();
    }

    private void Draft(string act, string target, string subject, string id = Id, string text = "Original.") =>
        _host.Record(new ConversationSettings(_world.Folder, _world.Repo.Root, "model-a", ""), new DraftMade
        {
            Id = id, Act = act, Target = target, Subject = subject, Text = text, Checkout = GateSources.CheckoutOf(_world.Repo.Root),
        });

    private DraftState State(string id = Id)
    {
        _tasks.Refresh();
        _feed.Refresh();
        return _feed.Conversation(Node)!.Drafts.Single(d => d.Id == id).State;
    }

    private void Moves(DraftState expected, string what) => Until.True(() => State() == expected, what);

    private void Append(TaskEvent e)
    {
        var store = new EventStore(Path.Combine(_world.Repo.TasksDirectory, "t", "events.jsonl"));
        store.Append(e with { Seq = store.ReadAll()[^1].Seq + 1 });
    }

    private long Last<T>() where T : TaskEvent => _world.Repo.Events("t").OfType<T>().Last().Seq;

    [Fact]
    public async Task A_send_back_draft_is_open_while_its_gate_waits_and_has_moved_on_once_the_gate_is_decided()
    {
        await StartAtGate();
        Draft(DraftActs.SendBack, "t", DraftActs.GateSubject("look", Last<GateOpened>()));
        Open();
        Until.True(() => _tasks.Find(_world.Key, "t") is not null, "the task to be read");

        Assert.Equal(DraftState.Open, State());

        Append(new GateDecided { StepId = "look", Approved = true, By = "person" });

        Moves(DraftState.Moved, "the draft to be seen to have moved on");
    }

    /// <summary>A turn of the Desk that said something, then made a draft, and a draft made outside any turn.</summary>
    private async Task<long> DraftsInAndOutOfATurn()
    {
        await StartAtGate();
        var subject = DraftActs.GateSubject("look", Last<GateOpened>());
        var host = new ConversationSettings(_world.Folder, _world.Repo.Root, "model-a", "");
        _host.Say(host, ConversationState.Human, "hello");
        var store = new EventStore(Path.Combine(_world.Folder, ConversationHost.LogFile));
        long Next() => store.ReadAll()[^1].Seq + 1;
        store.Append(new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, UpTo = 1, Seq = Next(), At = DateTimeOffset.UnixEpoch });
        store.Append(new Said { From = ConversationState.Agent, Text = "First.", Seq = Next(), At = DateTimeOffset.UnixEpoch });
        var last = Next();
        store.Append(new Said { From = ConversationState.Agent, Text = "Second.", Seq = last, At = DateTimeOffset.UnixEpoch });
        Draft(DraftActs.SendBack, "t", subject, id: "in-turn");
        store.Append(new TurnFinished { Turn = 1, Succeeded = true, Seq = Next(), At = DateTimeOffset.UnixEpoch });
        Draft(DraftActs.SendBack, "t", subject, id: "outside");
        Open();
        Until.True(() => _tasks.Find(_world.Key, "t") is not null, "the task to be read");
        return last;
    }

    [Fact]
    public async Task A_draft_made_in_a_turn_stands_beside_the_last_message_of_the_turn_and_the_desks_conversation_is_rowed()
    {
        var last = await DraftsInAndOutOfATurn();

        var conversation = _feed.Conversation(Node)!;

        var draft = conversation.Drafts.Single(d => d.Id == "in-turn");
        Assert.Equal(($"m{last}", null), (draft.Row, draft.Belongs));
        Assert.True(conversation.Rowed);
    }

    [Fact]
    public async Task A_draft_made_in_no_turn_has_no_row_and_says_what_it_is_for()
    {
        await DraftsInAndOutOfATurn();

        var draft = _feed.Conversation(Node)!.Drafts.Single(d => d.Id == "outside");

        Assert.Equal((null, "Draft for t"), (draft.Row, draft.Belongs));
    }

    [Fact]
    public async Task A_send_back_draft_has_moved_on_when_the_gate_was_sent_back_and_opened_again()
    {
        await StartAtGate();
        var first = Last<GateOpened>();
        Draft(DraftActs.SendBack, "t", DraftActs.GateSubject("look", first));
        Open();
        Until.True(() => _tasks.Find(_world.Key, "t") is not null, "the task to be read");
        Assert.Equal(DraftState.Open, State());

        Append(new GateSentBack { StepId = "look", BackTo = "implement", By = "person" });
        Append(new GateOpened { StepId = "look" });

        Moves(DraftState.Moved, "the draft to be seen to have moved on");
    }

    [Fact]
    public async Task A_draft_written_for_a_gate_opening_that_is_not_the_one_waiting_is_not_open()
    {
        await StartAtGate();
        Draft(DraftActs.SendBack, "t", DraftActs.GateSubject("look", Last<GateOpened>() - 1));
        Open();
        Until.True(() => _tasks.Find(_world.Key, "t") is not null, "the task to be read");

        Assert.Equal(DraftState.Moved, State());
    }

    [Fact]
    public async Task A_retry_draft_is_open_while_its_escalation_waits_and_has_moved_on_once_retried_or_escalated_again()
    {
        await StartAtGate();
        Append(new Escalated { StepId = "implement", Reason = "The checks failed." });
        Draft(DraftActs.Retry, "t", DraftActs.EscalationSubject(Last<Escalated>()));
        Open();
        Until.True(() => _tasks.Find(_world.Key, "t") is not null, "the task to be read");
        Assert.Equal(DraftState.Open, State());

        Append(new Retried { StepId = "implement", From = "implement", By = "person" });
        Moves(DraftState.Moved, "the draft to be seen to have moved on");

        Append(new Escalated { StepId = "implement", Reason = "The checks failed again." });
        Until.True(() => { _tasks.Refresh(); return _tasks.Find(_world.Key, "t")!.EscalationRecord == Last<Escalated>(); }, "the second escalation to be read");
        Assert.Equal(DraftState.Moved, State());
    }

    [Fact]
    public async Task A_send_back_draft_written_for_another_commit_than_the_landings_is_not_open()
    {
        await ClaimLogs.Landing(_world.Repo, _world.Key);
        Draft(DraftActs.SendBackLanding, ClaimLogs.One.ToString(), DraftActs.LandingSubject("b", "another"));
        Open();
        Until.True(() => _tasks.Plans.Count > 0, "the plan to be read");

        Assert.Equal(DraftState.Moved, State());
    }

    [Fact]
    public async Task A_landing_draft_is_open_while_the_landing_waits_and_moved_on_once_its_checks_fail()
    {
        var about = await ClaimLogs.Landing(_world.Repo, _world.Key);
        Draft(DraftActs.SendBackLanding, ClaimLogs.One.ToString(), DraftActs.LandingSubject("b", about.Commit));
        Open();
        Until.True(() => _tasks.Plans.Count > 0, "the plan to be read");
        Assert.Equal(DraftState.Open, State());

        new PlanLog(_world.Repo.Root, ClaimLogs.One).Append(TimeProvider.System, _ => new LandingChecked { Gate = "b", Commit = about.Commit, Failed = "build" });

        Moves(DraftState.Moved, "the draft to be seen to have moved on");
    }
}
