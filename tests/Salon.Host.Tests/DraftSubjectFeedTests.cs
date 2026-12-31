using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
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

    private void Append(TaskEvent e, string task = "t")
    {
        var store = new EventStore(Path.Combine(_world.Repo.TasksDirectory, task, "events.jsonl"));
        store.Append(e with { Seq = store.ReadAll()[^1].Seq + 1 });
    }

    private static readonly string Plan = ClaimLogs.One.ToString();

    private PlanLog PlanLog => new(_world.Repo.Root, ClaimLogs.One);

    /// <summary>A plan whose step a has task u, which waits escalated; gives the key of that occurrence.</summary>
    private async Task<string> EscalatedPlan()
    {
        var document = $"docs/salon/plans/{Plan}-a-plan.md";
        _world.Repo.Write(document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _world.Repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(_world.Repo.Root, _world.Repo.Source, ClaimLogs.One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        await _world.Repo.DriverWithChecks(new FakeProvider(Script(Failing))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "u", Steps = [$"{Plan}a"] });
        return PlanEscalations.Current(_world.Repo.Source.ArchiveAt(_world.Repo.Root), PlanLog.State(), spent: null).Single().Key;
    }

    private void Retry() =>
        Append(new Retried { StepId = _world.Repo.Events("u").OfType<Escalated>().Last().StepId, From = "implement", By = "person" }, "u");

    private bool Read(Func<PlanView, bool> seen)
    {
        _tasks.Refresh();
        return _tasks.Plans.Any(p => p.Plan.EscalationsRead && seen(p.Plan));
    }

    [Fact]
    public async Task A_tied_message_waits_while_its_problem_stands_and_has_moved_on_once_it_is_settled_or_a_later_one_takes_its_place()
    {
        var key = await EscalatedPlan();
        Draft(DraftActs.Message, Plan, DraftActs.RecipientSubject(Plan, key));
        Draft(DraftActs.Message, "other", DraftActs.RecipientSubject("other"), id: "untied");
        Open();
        Until.True(() => Read(p => p.Escalations.Count == 1), "the escalation to be read");
        Assert.Equal(DraftState.Open, State());

        PlanLog.Append(TimeProvider.System, _ => new EscalationPassed { Key = key, From = Escalations.Owner, Line = "Why." });
        PlanLog.Append(TimeProvider.System, _ => new EscalationPassed { Key = key, From = Escalations.Desk, Line = "Yours." });
        Until.True(() => Read(p => p.Escalations.Single().With == Escalations.User), "the problem to be with the person");
        Assert.Equal(DraftState.Open, State());

        var step = _world.Repo.Events("u").OfType<Escalated>().Last().StepId;
        Retry();
        Moves(DraftState.Moved, "the message to be seen to be out of date");

        var attempt = _world.Repo.Events("u").OfType<StepStarted>().Count(s => s.StepId == step) + 1;
        Append(new StepStarted { StepId = step, Attempt = attempt, BaseCommit = _world.Repo.Events("u").OfType<StepStarted>().Last().BaseCommit }, "u");
        Append(new Escalated { StepId = step, Reason = "Again." }, "u");
        Until.True(() => Read(p => p.Escalations.Count == 1), "the later escalation to be read");
        Assert.Equal(DraftState.Moved, State());
        Assert.Equal(DraftState.Open, State("untied"));
    }

    [Fact]
    public async Task A_tied_message_has_moved_on_once_its_task_stops_again_with_no_new_attempt()
    {
        var key = await EscalatedPlan();
        Draft(DraftActs.Message, Plan, DraftActs.RecipientSubject(Plan, key));
        Open();
        Until.True(() => Read(p => p.Escalations.Count == 1), "the escalation to be read");
        Assert.Equal(DraftState.Open, State());

        var step = _world.Repo.Events("u").OfType<Escalated>().Last().StepId;
        Retry();
        Append(new Escalated { StepId = step, Reason = "Again." }, "u");

        Moves(DraftState.Moved, "the message to be seen to be out of date");
    }

    [Fact]
    public async Task A_tied_message_is_not_out_of_date_while_a_task_of_its_plan_cannot_be_read()
    {
        await EscalatedPlan();
        Draft(DraftActs.Message, Plan, DraftActs.RecipientSubject(Plan, "task:u:escalated:999"));
        File.AppendAllText(Path.Combine(_world.Repo.TasksDirectory, "u", "events.jsonl"), "garbage\n");
        Open();
        Until.True(() => { _tasks.Refresh(); return _tasks.Plans.Count > 0; }, "the plan to be read");

        Assert.Equal(DraftState.Open, State());
    }

    [Fact]
    public async Task A_tied_message_is_sent_while_its_problem_stands_and_is_refused_and_left_unsent_once_it_is_settled()
    {
        var key = await EscalatedPlan();
        var machine = new MachineCommands(new RepositoryList(_world.Home, _world.Repo.Source), null, _world.Repo.Source, TestEngine.Of<OwnerRoomFactory>(_world.Repo.Source), TestEngine.Of<DeskRoomFactory>(_world.Repo.Source), TestEngine.Of<SpecialistRoomFactory>(_world.Repo.Source),
            TestEngine.Of<SpendingLimitFactory>(_world.Repo.Source), "never-started", [], null, _world.Home, new PauseFile(_world.Home), TimeProvider.System);
        Draft(DraftActs.Message, Plan, DraftActs.RecipientSubject(Plan, key));
        var sent = await machine.SendDraftAsync(Node, Id, "Name the check.");
        Draft(DraftActs.Message, Plan, DraftActs.RecipientSubject(Plan, key), id: "TST-DR-2");
        Retry();

        var refused = await machine.SendDraftAsync(Node, "TST-DR-2", "Name the check.");

        Assert.True(sent.Done, sent.Message);
        Assert.False(refused.Done);
        Assert.Contains("no longer stands", refused.Message, StringComparison.Ordinal);
        Assert.True(ConversationHost.Read(_world.Folder).Drafts.Single(d => d.Made.Id == "TST-DR-2").Sendable);
        Assert.False(ConversationHost.HoldsDraft(OwnerRoom.Folder(_world.Home, _world.Key, ClaimLogs.One), "TST-DR-2"));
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
    public async Task A_draft_made_in_a_turn_stands_beside_the_last_message_of_the_turn()
    {
        var last = await DraftsInAndOutOfATurn();

        var conversation = _feed.Conversation(Node)!;

        var draft = conversation.Drafts.Single(d => d.Id == "in-turn");
        Assert.Equal(($"m{last}", null), (draft.Row, draft.Belongs));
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
