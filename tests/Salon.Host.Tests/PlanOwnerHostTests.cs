using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;

namespace Salon.Host.Tests;

// An owner's turn starts the stand-in, and is then taken inside the test.
[Trait("Tier", "process")]
public sealed class PlanOwnerHostTests : IDisposable
{
    private static readonly Address One = new("TST", "PL", 1);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";

    private readonly DeskWorld _world = new(new FakeReply { When = "ping-owner", Say = "The owner answers" });

    public PlanOwnerHostTests()
    {
        _world.Repo.Write(Document, Text);
        _world.Repo.Commit("A plan");
        PlanApprovals.Approve(_world.Repo.Root, _world.Repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
    }

    public void Dispose()
    {
        var plans = PlanNoteFile.Folder(_world.Home, _world.Key);
        _world.Dispose();
        try
        {
            Directory.Delete(plans, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or DirectoryNotFoundException)
        {
        }
    }

    private string Node => WorldView.PlanNodeId(_world.Key, One);

    private string Folder => OwnerRoom.Folder(_world.Home, _world.Key, One);

    private ConversationState State => ConversationHost.Read(Folder);

    private DeskFeed Feed()
    {
        var tasks = _world.Repo.Source.FeedOf(_world.List, dataFolder: _world.Home);
        Until.True(
            () =>
            {
                tasks.Refresh();
                return tasks.Plans.Any(p => p.Repository == _world.Key);
            },
            "the plan to be read");
        return new DeskFeed(tasks, _world.Home, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_world.Repo.Source));
    }

    [Fact]
    public async Task A_message_to_a_plans_node_is_said_to_its_owner_which_takes_a_turn_and_the_page_shows_both()
    {
        var outcome = await _world.Machine.SendAsync(Node, "  ping-owner  ");

        Assert.Equal((true, ""), (outcome.Done, outcome.Message));
        var (exitCode, output) = await _world.RunLastAsync();
        Assert.True(exitCode == Program.Ok, output);
        Assert.Contains(State.Lines, l => l.From == ConversationState.Agent);
        Assert.Empty(State.Pending);
        Assert.Empty(_world.Log);

        var feed = Feed();
        Assert.True(feed.World.Find(Node)!.MayBeTalkedTo);
        var said = feed.Conversation(Node)!.Messages;
        Assert.Equal(("you", "ping-owner", true), (said[0].From, said[0].Text, said[0].Mine));
        Assert.Equal(("Owner", false), (said[^1].From, said[^1].Mine));
        Assert.Contains("The owner answers", said[^1].Text);
    }

    [Fact]
    public async Task What_is_said_is_kept_when_no_turn_is_given_and_the_answer_says_so()
    {
        _world.StandIn.Says("", exitCode: Program.SetupFailed, complains: "The owner cannot start.\n");

        var outcome = await _world.Machine.SendAsync(Node, "keep this");

        Assert.True(outcome.Done, outcome.Message);
        Assert.StartsWith("Said. The owner has not taken its turn: ", outcome.Message);
        Assert.Equal("keep this", Assert.Single(State.Pending).Text);
    }

    [Fact]
    public async Task An_empty_message_and_a_plan_with_no_owner_are_refused_and_nothing_is_written()
    {
        var empty = await _world.Machine.SendAsync(Node, "  ");
        var unapproved = await _world.Machine.SendAsync(WorldView.PlanNodeId(_world.Key, new Address("TST", "PL", 9)), "hello");
        var step = await _world.Machine.SendAsync($"{Node}/a", "hello");

        Assert.Equal((false, "Say something first."), (empty.Done, empty.Message));
        Assert.Equal((false, "Plan TST-PL-9 is not approved, and has no owner until it is."), (unapproved.Done, unapproved.Message));
        Assert.Equal((false, "That cannot be talked to."), (step.Done, step.Message));
        Assert.False(File.Exists(Path.Combine(Folder, ConversationHost.LogFile)));
    }

    [Fact]
    public async Task A_declined_plan_may_not_be_talked_to_and_refuses_with_its_reason()
    {
        var moves = new PlanMoves(_world.List, _world.Machine, _world.Repo.Source, TestEngine.Of<PlanBranchesFactory>(_world.Repo.Source), TestEngine.Of<SpendingLimitFactory>(_world.Repo.Source),
            TestEngine.Of<PlanApprovals>(_world.Repo.Source), TestEngine.Of<PlanMarksDone>(_world.Repo.Source), TestEngine.Of<PlanLandings>(_world.Repo.Source),
            TestEngine.Of<PlanChanges>(_world.Repo.Source), TestEngine.Of<PlanBudgets>(_world.Repo.Source), TestEngine.Of<PlanDeclines>(_world.Repo.Source),
            _world.Home, resources: null, () => { });
        var declined = await moves.DeclineAsync(_world.Key, One, "not wanted");
        Assert.True(declined.Done, declined.Message);
        var lines = State.Lines.Count;

        var outcome = await _world.Machine.SendAsync(Node, "hello");

        Assert.Equal((false, "Plan TST-PL-1 was declined, which ended its owner."), (outcome.Done, outcome.Message));
        Assert.Equal(lines, State.Lines.Count);
        var feed = Feed();
        Assert.False(feed.World.Find(Node)!.MayBeTalkedTo);
        // What the owner put to the person stays to be read, ended; this plan put nothing.
        Assert.Empty(Assert.IsType<Conversation>(feed.Conversation(Node)).Items);
    }
}

/// <summary>What the page is shown of a plan's owner, over a repository of the simulation.</summary>
public sealed class PlanOwnerFeedTests : IDisposable
{
    private static readonly Address One = new("TST", "PL", 1);

    private const string Key = "repo";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[n]] {at b; choice, unawaited} Which colour?\n  - a) (recommended) Red | warm | low\n  - b) Blue | cool | low\n  - Why: it is warm.\n"
        + "- [ ] [[b]] {after a; gate} Land.\n";

    private readonly SimulatedTestRepo _repo = new();
    private readonly string _home = Directory.CreateTempSubdirectory("salon-owner-").FullName;

    public PlanOwnerFeedTests()
    {
        _repo.Write(Document, Text);
        _repo.Commit("A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
    }

    public void Dispose()
    {
        _repo.Dispose();
        Directory.Delete(_home, recursive: true);
    }

    private static string Node => WorldView.PlanNodeId(Key, One);

    private string Folder => OwnerRoom.Folder(_home, Key, One);

    private DeskFeed Feed()
    {
        var tasks = _repo.Source.FeedOf(new FixedRepositories(new ListedRepository(Key, _repo.Root)), dataFolder: _home);
        Until.True(
            () =>
            {
                tasks.Refresh();
                return tasks.Plans.Any(p => p.Repository == Key);
            },
            "the plan to be read");
        return new DeskFeed(tasks, _home, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_repo.Source));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_plan_whose_owner_has_something_open_waits_on_the_person_and_no_other_node_does(bool proposal)
    {
        Assert.DoesNotContain(Feed().World.Nodes, WaitRule.Counted);
        var settings = new ConversationSettings(Folder, _repo.Root, "m", "s");
        var host = new ConversationHost(provider: null, TimeProvider.System);
        if (proposal)
        {
            host.Record(settings, new TaskProposed { Id = "P1", Name = "n", Description = "d", Workflow = "direct" });
        }
        else
        {
            host.Record(settings, new ForkPut { Id = "TST-PR-1", Fork = "Which database?", Options = [] });
        }

        Assert.Equal([Node], Feed().World.Nodes.Where(WaitRule.Counted).Select(n => n.Id));
    }

    [Fact]
    public void An_owners_conversation_carries_its_last_turns_context_and_when_the_turn_under_way_began()
    {
        var none = Feed().Conversation(Node)!;
        Assert.Equal((null, null), (none.ContextTokens, none.TurnSince));

        Directory.CreateDirectory(Folder);
        var store = new EventStore(Path.Combine(Folder, ConversationHost.LogFile));
        var began = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        store.Append(new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, Seq = 1, At = began });
        store.Append(new TurnUsage { Turn = 1, InputTokens = 90, SessionTokens = 40, Seq = 2, At = began });

        var open = Feed().Conversation(Node)!;

        Assert.Equal(((long?)40, (DateTimeOffset?)began), (open.ContextTokens, open.TurnSince));
    }

    private void Record(string folder, params TaskEvent[] events)
    {
        Directory.CreateDirectory(folder);
        var store = new EventStore(Path.Combine(folder, ConversationHost.LogFile));
        var at = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        for (var seq = 1; seq <= events.Length; seq++)
        {
            store.Append(events[seq - 1] with { Seq = seq, At = at.AddMinutes(seq) });
        }
    }

    private static TurnStarted Began(int turn, string? cause = null, string? subject = null) =>
        new() { Turn = turn, SessionId = "s", Fresh = turn == 1, Cause = cause, Subject = subject };

    private static Said Agent(string text) => new() { From = ConversationState.Agent, Text = text };

    private static Said Person(string text) => new() { From = ConversationState.Human, Text = text };

    private static TaskProposed Proposal(string id) => new() { Id = id, Name = "n", Description = "d", Workflow = "direct" };

    private static ForkPut Fork(string id) => new() { Id = id, Fork = "Which database?", Options = [] };

    [Fact]
    public void An_action_stands_beside_the_last_message_of_its_turn_and_those_of_one_turn_stack()
    {
        Record(Folder, Began(1), Agent("First."), Proposal("P1"), Agent("Second."), Fork("TST-PR-1"), Proposal("P2"));

        var items = Feed().Conversation(Node)!.Items;

        var second = items.Single(i => i.Message?.Text == "Second.").Id;
        Assert.Equal([second, second, second], items.Where(i => i.Widget is not null).Select(i => i.Row));
        Assert.All(items.Where(i => i.Widget is not null), i => Assert.Null(i.Belongs));
    }

    private sealed class StoppedAt(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public void A_gates_choice_has_the_time_the_gate_recorded_it_whether_open_or_answered()
    {
        var log = new PlanLog(_repo.Root, One);
        var tip = _repo.Source.Open(_repo.Root, new("test", "test@localhost")).ResolveBranch("tst/pl-1");
        var recorded = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        var choice = new GateChoice("n", "Which colour?", [new PlanOption("a", true, "Red", "warm", "low")]) { Text = "Which colour?" };
        log.Append(new StoppedAt(recorded), _ => new GateQuoted { Gate = "b", Commit = tip, Quotes = [], Choices = [choice] });
        log.Append(new StoppedAt(recorded), _ => new LandingChecked { Gate = "b", Commit = tip });
        ChooseWidget Shown() => Assert.IsType<ChooseWidget>(Feed().Conversation(Node)!.Items.Single(i => i.Id == "TST-PL-1n").Widget);

        var open = Shown();
        log.Append(new StoppedAt(recorded.AddHours(1)), _ => new ChoiceAnswered { Gate = "b", Choice = choice, Option = "a", By = "you" });
        var answered = Shown();

        Assert.Equal((ChooseState.Open, recorded), (open.State, open.At));
        Assert.Equal((ChooseState.Chosen, recorded), (answered.State, answered.At));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_gates_choice_keeps_its_time_and_gate_when_its_plan_ends(bool answered)
    {
        var log = new PlanLog(_repo.Root, One);
        var tip = _repo.Source.Open(_repo.Root, new("test", "test@localhost")).ResolveBranch("tst/pl-1")!;
        var recorded = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        // As the document writes it, which is what an ended choice is shown from and an answer must fit.
        var choice = GateChoice.Of(Plans.Read(One, Text).Find("n")!);
        log.Append(new StoppedAt(recorded), _ => new GateQuoted { Gate = "b", Commit = tip, Quotes = [], Choices = [choice] });
        log.Append(new StoppedAt(recorded), _ => new LandingChecked { Gate = "b", Commit = tip });
        if (answered)
        {
            log.Append(new StoppedAt(recorded.AddHours(1)), _ => new ChoiceAnswered { Gate = "b", Choice = choice, Option = "a", By = "you" });
        }

        (string? Belongs, ChooseWidget Widget) Shown()
        {
            var item = Feed().Conversation(Node)!.Items.Single(i => i.Id == "TST-PL-1n");
            return (item.Belongs, Assert.IsType<ChooseWidget>(item.Widget));
        }

        var waiting = Shown();
        log.Append(new StoppedAt(recorded.AddHours(2)), _ => new PlanDeclined { Commit = tip, Tag = "declined" });
        var ended = Shown();

        Assert.Equal(("Gate b of TST-PL-1", recorded), (waiting.Belongs, waiting.Widget.At));
        Assert.Equal(("Gate b of TST-PL-1", recorded), (ended.Belongs, ended.Widget.At));
        Assert.Equal(answered ? ChooseState.Chosen : ChooseState.Withdrawn, ended.Widget.State);
    }

    [Fact]
    public void A_turn_that_made_an_act_and_said_nothing_leaves_it_with_no_row_and_says_who_it_is_from()
    {
        Record(Folder, Began(1), Proposal("P1"), Fork("TST-PR-1"));

        var items = Feed().Conversation(Node)!.Items;

        Assert.Equal([(null, "Proposed by TST-PL-1"), (null, "Asked by TST-PL-1")], items.Select(i => (i.Row, i.Belongs)));
    }

    [Fact]
    public void An_owners_messages_are_prompted_by_their_turns_subject_and_the_persons_are_not()
    {
        Record(Folder, Began(1), Person("Hello."), Agent("Hi."), Began(2, subject: "TST-TK-1"), Agent("Looked."), Began(3), Agent("Again."));

        var messages = Feed().Conversation(Node)!.Messages.ToList();

        Assert.Equal([null, null, "About TST-TK-1", null], messages.Select(m => m.Prompt));
    }

    [Fact]
    public void The_desks_turn_is_prompted_by_its_cause_and_its_conversation_is_in_rows()
    {
        Record(DeskRoom.Folder(_home, Key), Began(1, ActCauses.Escalation, "TST-TK-9"), Agent("Seen."), Began(2, ActCauses.Gate, "TST-TK-9"), Agent("Waiting."), Proposal("P1"));

        var feed = Feed();
        feed.Refresh();
        var desk = feed.Conversation(WorldView.DeskNodeId(Key))!;

        Assert.Equal(["Escalated by TST-TK-9", "Waiting at a gate of TST-TK-9"], desk.Messages.Select(m => m.Prompt));
        Assert.Equal(desk.Items.Single(i => i.Message?.Text == "Waiting.").Id, desk.Items.Single(i => i.Widget is not null).Row);
    }

    [Fact]
    public void An_older_log_with_no_subject_gives_rows_by_the_same_rule()
    {
        Directory.CreateDirectory(Folder);
        var store = new EventStore(Path.Combine(Folder, ConversationHost.LogFile));
        var at = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        store.Append(new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, Seq = 1, At = at });
        store.Append(new Said { From = ConversationState.Agent, Text = "Done.", Seq = 2, At = at });
        store.Append(Proposal("P1") with { Seq = 3, At = at });

        var items = Feed().Conversation(Node)!.Items;

        Assert.Equal(("m2", null), (items.Single(i => i.Widget is not null).Row, items.Single(i => i.Message is not null).Message!.Prompt));
    }

    [Fact]
    public void The_note_left_for_the_owner_is_read_again_and_one_that_cannot_be_read_says_why()
    {
        var feed = Feed();
        Assert.Null(feed.OwnerNote(Node));
        var told = 0;
        feed.Changed += () => told++;
        var note = new PlanNoteFile(PlanNoteFile.Folder(_home, Key), One);

        note.Write("Mind the scheduler.");

        Assert.True(feed.Refresh());
        Assert.Equal(new OwnerNoteView("Mind the scheduler."), feed.OwnerNote(Node));
        Assert.Equal(1, told);
        Assert.False(feed.Refresh());

        File.Delete(note.FilePath);
        Directory.CreateDirectory(note.FilePath);

        Assert.True(feed.Refresh());
        var unread = feed.OwnerNote(Node)!;
        Assert.Null(unread.Text);
        Assert.Contains("could not be read", unread.Problem);
    }
}
