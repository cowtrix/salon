using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>A change to a plan in its owner's conversation, and deciding it there.</summary>
public sealed class PlanChangeChatTests : IDisposable
{
    private static readonly Address One = new("TST", "PL", 1);

    private const string Key = "repo";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
    private const string Lines = "- [ ] [[c]] Two.\n- [ ] [[b]] {after a, c; gate} Land.\n";

    private readonly SimulatedTestRepo _repo = new();
    private readonly string _home = TempFolder.Make();
    private readonly FixedRepositories _list;

    public PlanChangeChatTests()
    {
        _list = new FixedRepositories(new ListedRepository(Key, _repo.Root));
        _repo.ConfigureUserName("test");
        _repo.Write(Document, Text);
        _repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
    }

    public void Dispose()
    {
        _repo.Dispose();
        TempFolder.Remove(_home);
    }

    private static string Node => WorldView.PlanNodeId(Key, One);

    private Salon.SourceControl.IRepository Source() => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private void Put(long ask = 0, string why = "It needs a second step.", string lines = Lines)
    {
        var (change, refusals) = TestEngine.Of<PlanChanges>(_repo.Source).Propose(Source(), One, lines, null, 0, why, ask: ask);
        Assert.True(change is not null, string.Join(" ", refusals));
    }

    private void Reject(int number, string? reason) => PlanChanges.Reject(Source(), One, number, reason, TimeProvider.System);

    /// <summary>A turn of the owner's in which it asked for a change and said so. Gives the numbers of the ask and of the message.</summary>
    private (long Ask, long Message) Asked()
    {
        var folder = OwnerRoom.Folder(_home, Key, One);
        Directory.CreateDirectory(folder);
        var store = new EventStore(Path.Combine(folder, ConversationHost.LogFile));
        TaskEvent[] events =
        [
            new TurnStarted { Turn = 1, SessionId = "11111111-1111-4111-8111-111111111111", Fresh = true },
            new OwnerAsked { Kind = Owner.ProposeChange, Task = Owner.ChangeSubject, Note = Lines, Why = "It needs a second step." },
            new Said { From = ConversationState.Agent, Text = "I asked for a change." },
            new TurnFinished { Turn = 1, Succeeded = true },
        ];
        foreach (var e in events)
        {
            store.Append(e with { Seq = store.ReadAll().Count + 1, At = DateTimeOffset.UtcNow });
        }

        return (2, 3);
    }

    private DeskFeed Page(FolderTaskFeed? read = null)
    {
        var tasks = read ?? _repo.Source.FeedOf(_list, dataFolder: _home);
        var page = new DeskFeed(tasks, _home, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_repo.Source));
        Until.True(
            () =>
            {
                tasks.Refresh();
                page.Refresh();
                return tasks.Plans.Any(p => p.Repository == Key);
            },
            "the plan to be read");
        return page;
    }

    private Conversation Conversation() => Page().Conversation(Node)!;

    private static ChangeWidget Change(Conversation conversation, int number) =>
        Assert.IsType<ChangeWidget>(Assert.Single(conversation.Items, i => i.Id == $"change-{number}").Widget);

    private PlanMoves Moves()
    {
        var machine = new MachineCommands(_list, null, _repo.Source, TestEngine.Of<OwnerRoomFactory>(_repo.Source), TestEngine.Of<DeskRoomFactory>(_repo.Source), TestEngine.Of<SpecialistRoomFactory>(_repo.Source), TestEngine.Of<SpendingLimitFactory>(_repo.Source), "no-such-salon", [], archive: null, dataFolder: _home, new PauseFile(_home), TimeProvider.System);
        return new PlanMoves(_list, machine, _repo.Source, TestEngine.Of<PlanBranchesFactory>(_repo.Source), TestEngine.Of<SpendingLimitFactory>(_repo.Source),
            TestEngine.Of<PlanApprovals>(_repo.Source), TestEngine.Of<PlanMarksDone>(_repo.Source), TestEngine.Of<FollowUpMarks>(_repo.Source), TestEngine.Of<PlanLandings>(_repo.Source),
            TestEngine.Of<PlanChanges>(_repo.Source), TestEngine.Of<PlanBudgets>(_repo.Source), TestEngine.Of<PlanDeclines>(_repo.Source),
            _home, resources: null);
    }

    [Fact]
    public void An_owners_hand_overs_are_shown_and_a_note_that_reached_another_checkout_is_not()
    {
        Asked();
        var waiting = Conversation().OpenWidgets.Count();
        var store = new EventStore(Path.Combine(OwnerRoom.Folder(_home, Key, One), ConversationHost.LogFile));
        void Write(TaskEvent e) => store.Append(e with { Seq = store.ReadAll().Count + 1, At = DateTimeOffset.UtcNow });
        Write(new HandoverAsked());
        var asked = store.ReadAll().Count;
        Write(new TurnStarted { Turn = 2, SessionId = "11111111-1111-4111-8111-111111111111", Quoting = "another checkout", Handover = asked });
        Write(new HandedOver { Turn = 2, Note = "Not for this checkout." });
        Write(new TurnFinished { Turn = 2, Succeeded = true });
        Write(new HandoverAsked());
        Write(new HandoverUnmade { Why = "The server stopped." });

        var shown = Conversation();

        Assert.Equal(
            [(HandoverState.Done, "", ""), (HandoverState.Failed, "", "The server stopped.")],
            shown.Items.Select(i => i.Widget).OfType<HandoverWidget>().Select(w => (w.State, w.Note, w.Reason)));
        Assert.Equal(waiting, shown.OpenWidgets.Count());
    }

    [Fact]
    public async Task An_owner_offers_the_hand_over_and_one_whose_turn_could_not_start_is_closed_with_the_reason()
    {
        Asked();
        Assert.Null(Conversation().HandoverRefused);
        var machine = new MachineCommands(_list, null, _repo.Source, TestEngine.Of<OwnerRoomFactory>(_repo.Source), TestEngine.Of<DeskRoomFactory>(_repo.Source), TestEngine.Of<SpecialistRoomFactory>(_repo.Source), TestEngine.Of<SpendingLimitFactory>(_repo.Source), "no-such-salon", [], archive: null, dataFolder: _home, new PauseFile(_home), TimeProvider.System);

        var outcome = await machine.HandOverAsync(Node, "");

        Assert.False(outcome.Done, outcome.Message);
        var state = ConversationHost.Read(OwnerRoom.Folder(_home, Key, One));
        Assert.Null(state.HandoverRequest);
        Assert.Equal(outcome.Message, Assert.Single(state.Handovers).Reason);
    }

    // The launch has answered well by then, so the move cannot close the request: the turn must.
    [Fact]
    public async Task A_pause_set_before_the_owners_turn_closes_the_hand_over_that_waited()
    {
        // The command reads the machine's own list of repositories, which names the folder of the conversation.
        var listed = new RepositoryList(_home, _repo.Source).Add(_repo.Root);
        var settings = new ConversationSettings(OwnerRoom.Folder(_home, listed.Key, One), _repo.Root, "model-a", "");
        Directory.CreateDirectory(settings.Directory);
        new ConversationHost(provider: null, TimeProvider.System).Record(settings, new HandoverAsked { Keep = "" });
        Assert.True(new PauseFile(_home).Pause(Source(), PauseNode.Repository));

        await InProcessSalon.RunAsync(_repo.Root, _home, _repo.Source, "plan", "owner", One.ToString());

        var state = ConversationHost.Read(settings.Directory);
        Assert.Null(state.HandoverRequest);
        Assert.Contains("held by the repository", Assert.Single(state.Handovers).Reason);
    }

    [Fact]
    public void A_waiting_change_stands_beside_the_owners_message_of_the_turn_that_asked_for_it_and_is_counted_once()
    {
        var (ask, message) = Asked();
        Put(ask);

        var page = Page();
        var conversation = page.Conversation(Node)!;

        var item = Assert.Single(conversation.Items, i => i.Id == "change-1");
        Assert.Equal(($"m{message}", null), (item.Row, item.Belongs));
        var change = Change(conversation, 1);
        Assert.Equal((ChangeState.Open, "It needs a second step."), (change.State, change.Why));
        Assert.Contains("Added: - [ ] [[c]] Two.", change.Difference);
        Assert.Equal("change-1", Assert.Single(conversation.OpenWidgets).Id);
        Assert.Single(page.World.Nodes, n => n.Repository == Key && WaitRule.Counted(n));
    }

    [Fact]
    public void Each_past_change_keeps_how_it_ended_and_none_of_them_waits()
    {
        Put();
        Put(why: "A better one.");
        Reject(2, "Not this week.");
        Put();
        PlanChanges.Approve(Source(), One, 3, TimeProvider.System);
        Put(lines: Lines.Replace("Two.", "Two, sorted."));
        PlanChanges.Withdraw(new PlanLog(_repo.Root, One), TimeProvider.System, One, "A mistake.", () => [], _ => { });

        var conversation = Conversation();

        Assert.Empty(conversation.OpenWidgets);
        Assert.Equal((ChangeState.TakenBack, "A mistake."), (Change(conversation, 4).State, Change(conversation, 4).Reason));
        Assert.Equal((ChangeState.Replaced, 2), (Change(conversation, 1).State, Change(conversation, 1).ReplacedBy));
        Assert.Equal((ChangeState.Declined, "Not this week."), (Change(conversation, 2).State, Change(conversation, 2).Reason));
        Assert.Equal(ChangeState.Approved, Change(conversation, 3).State);
        // No message of the owner asked for it, so it has a row of its own.
        var item = Assert.Single(conversation.Items, i => i.Id == "change-1");
        Assert.Equal((null, "Change 1 of TST-PL-1"), (item.Row, item.Belongs));
    }

    [Fact]
    public async Task A_change_that_no_longer_waits_is_refused_by_its_number_and_the_one_that_does_keeps_waiting()
    {
        Put();
        Put(why: "A better one.");

        var outcome = await Moves().ApproveChangeAsync(Key, One, 1);

        Assert.False(outcome.Done, outcome.Message);
        Assert.Equal(ChangeState.Open, Change(Conversation(), 2).State);
    }

    [Fact]
    public void A_change_put_and_declined_between_two_reads_of_the_feed_reaches_the_page()
    {
        var tasks = _repo.Source.FeedOf(_list, dataFolder: _home);
        var page = Page(tasks);
        Assert.DoesNotContain(page.Conversation(Node)!.Items, i => i.Widget is ChangeWidget);

        Put();
        Reject(1, "Not this week.");
        tasks.Refresh();
        page.Refresh();

        Assert.Equal(ChangeState.Declined, Change(page.Conversation(Node)!, 1).State);
    }
}
