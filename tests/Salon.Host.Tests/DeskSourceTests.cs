using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;
using Salon.UI.World;

namespace Salon.Host.Tests;

public sealed class DeskSourceTests : Bunit.BunitContext
{
    private const string Earlier = "Earlier source: the landing has changed since.";

    private static readonly Address One = new("TST", "PL", 1);

    private readonly SimulatedDesk _world = new(new Providers.Fake.FakeReply { When = "Is that all?", Say = "That is all there was." });
    private readonly ChangingList _list = new();
    private readonly QuoteReference _first;
    private FolderTaskFeed? _tasks;

    public DeskSourceTests()
    {
        _first = AskDeskTests.Shown(_world.Repo, _world.Key).Reference;
        _list.Add(_world.Repo, _world.Key);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<SentMoves>().AddScoped<OptionalParts>();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _world.Dispose();
        }
    }

    private string Id => WorldView.DeskNodeId(_world.Key);

    private PlanLog Plan => new(_world.Repo.Root, One);

    private DeskFeed Feed()
    {
        var tasks = _tasks = _world.Repo.Source.FeedOf(_list, dataFolder: _world.Home);
        Until.True(() => { tasks.Refresh(); return tasks.LastTimes.Icon > TimeSpan.Zero; }, "the repository to be opened");
        var feed = new DeskFeed(tasks, _world.Home, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_world.Repo.Source));
        feed.Refresh();
        return feed;
    }

    private void Ask(QuoteReference about, string question, TimeProvider? time = null) => Assert.Null(
        new DeskQuestions(new RepositoryList(_world.Home, _world.Repo.Source), _world.Repo.Source, time ?? TimeProvider.System, _world.Home).Accept(about, question));

    /// <summary>A clock set back past the time a turn has to begin, so that what is said by it has waited too long.</summary>
    private sealed class LongAgo : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => base.GetUtcNow() - DeskFeed.Grace - TimeSpan.FromSeconds(30);
    }

    private void Write(params TaskEvent[] events)
    {
        Directory.CreateDirectory(_world.Folder);
        var store = new EventStore(Path.Combine(_world.Folder, ConversationHost.LogFile));
        foreach (var e in events)
        {
            store.Append(e with { Seq = store.ReadAll().Count + 1, At = DateTimeOffset.UnixEpoch });
        }
    }

    private void Turn(int turn, string? answer, bool succeeded = true, params long[] withheld)
    {
        Write(new TurnStarted { Turn = turn, SessionId = "s", UpTo = _world.State.LastSeq, Withheld = withheld, Quoting = _first.Checkout });
        if (answer is not null)
        {
            Write(new Said { From = ConversationState.Agent, Text = answer });
        }

        Write(new TurnFinished { Turn = turn, Succeeded = succeeded, Problem = succeeded ? "" : "It broke." });
    }

    /// <summary>Records the landing's quotation again, and gives the reference to the new record.</summary>
    private QuoteReference Requote(string words, int left = 0)
    {
        Plan.Append(TimeProvider.System, _ => new GateQuoted { Gate = "b", Commit = _first.Commit, Quotes = [new("Claim", words, true, left)] });
        Plan.Append(TimeProvider.System, _ => new LandingChecked { Gate = "b", Commit = _first.Commit });
        return _first with { Seq = Plan.Read().OfType<GateQuoted>().Last().Seq };
    }

    private static List<long[]> Linked(DeskFeed feed, string id) =>
        feed.Conversation(id)!.Items.Select(i => i.Message!.Sources?.Select(s => s.Question).ToArray() ?? []).ToList();

    private IRenderedComponent<ConversationView> View(DeskFeed feed)
    {
        Services.AddSingleton<IWorldFeed>(feed);
        return Render<ConversationView>(p => p.Add(x => x.Id, Id));
    }

    /// <summary>Opens the source of the message said with these words, and gives the dialog's text.</summary>
    private static string Open(IRenderedComponent<ConversationView> view, string said, int which = 0)
    {
        view.FindAll("li").First(li => li.TextContent.Contains(said, StringComparison.Ordinal))
            .QuerySelectorAll(".quote-source button.long-open")[which].Click();
        return view.Find("[role=dialog]").TextContent;
    }

    private static void Close(IRenderedComponent<ConversationView> view)
    {
        view.Find("button.long-close").Click();
        Assert.Empty(view.FindAll("[role=dialog]"));
    }

    [Theory]
    [InlineData("It holds.")]
    [InlineData("Something else.")]
    public void A_reply_gives_the_way_to_each_question_it_answered_and_opens_what_was_quoted_then(string requoted)
    {
        Ask(_first, "First?");
        _world.Say("And a plain word.");
        Ask(Requote(requoted), "Second?");
        Turn(1, "Both answered.");
        _world.Say("Thanks.");
        Turn(2, "Welcome.");
        var written = (_world.Log.Count, Plan.Read().Count);

        var feed = Feed();

        // Each question beside itself, the reply with both, and nothing on the plain messages.
        List<long[]> linked = [[1], [], [3], [1, 3], [], []];
        Assert.Equal(linked, Linked(feed, Id));
        Assert.Equal(linked, Linked(Feed(), Id));
        var view = View(feed);
        var first = Open(view, "Both answered.");
        Assert.Contains("It holds.", first);
        Assert.Contains(_first.Commit[..12], first);
        Assert.Contains(Earlier, first);
        Close(view);
        var second = Open(view, "Both answered.", 1);
        Assert.Contains(requoted, second);
        Assert.Contains("The landing still quotes this.", second);
        Close(view);
        Assert.Equal(written, (_world.Log.Count, Plan.Read().Count));
    }

    [Fact]
    public async Task A_cut_quotation_asked_about_reaches_the_Desk_and_opens_from_its_reply()
    {
        Plan.Append(TimeProvider.System, _ => new GateQuoted
        {
            Gate = "b",
            Commit = _first.Commit,
            Quotes = [new("Claim", "It holds", true, 40), new("Gone", "", false)],
        });
        Plan.Append(TimeProvider.System, _ => new LandingChecked { Gate = "b", Commit = _first.Commit });
        var cut = _first with { Seq = Plan.Read().OfType<GateQuoted>().Last().Seq };
        var asking = new DeskQuestions(new RepositoryList(_world.Home, _world.Repo.Source), _world.Repo.Source, TimeProvider.System, _world.Home);

        Assert.Equal("Not sent. There was nothing to quote there.", asking.Accept(cut with { Position = 1 }, "And that?"));
        Ask(cut, "Is that all?");
        var (exit, output) = await _world.RunAsync("desk", "turn", _world.Key);

        Assert.True(exit == Salon.Cli.Program.Ok, output);
        foreach (var given in new[] { "Is that all?", "It holds", "Salon cut 40 characters from the end of this passage." })
        {
            Assert.Contains(_world.Sessioned, line => line.Contains(given, StringComparison.Ordinal));
        }

        Assert.DoesNotContain(_world.Sessioned, line => line.Contains("And that?", StringComparison.Ordinal));
        var opened = Open(View(Feed()), "That is all there was.");
        Assert.Contains("It holds", opened);
        Assert.Contains("40 characters are left off", opened);
    }

    [Fact]
    public void Neither_a_failed_turn_nor_one_a_question_was_held_from_links_a_reply_to_it()
    {
        Ask(_first, "First?");
        Turn(1, "Broke off.", succeeded: false);
        Turn(2, "Answered now.");
        Ask(_first, "Held?");
        var held = _world.State.LastSeq;
        Turn(3, "About something else.", withheld: held);

        var linked = Linked(Feed(), Id);

        Assert.Equal([[1], [], [1], [held], []], linked);
    }

    [Fact]
    public void A_cut_quotation_says_how_much_is_missing_and_an_unreadable_branch_leaves_its_standing_unknown()
    {
        Ask(Requote("It holds", left: 40), "Cut?");
        var view = View(Feed());
        _world.Repo.DeleteBranch("tst/pl-1");

        var opened = Open(view, "Cut?");

        Assert.Contains("40 characters are left off", opened);
        Assert.Contains("Unknown whether the landing still quotes this.", opened);
        Assert.DoesNotContain("Earlier source", opened);
    }

    [Fact]
    public void Each_opening_reads_the_record_again_and_one_that_cannot_be_read_leaves_the_answer()
    {
        Ask(_first, "First?");
        Turn(1, "Answered.");
        var view = View(Feed());
        Assert.Contains("It holds.", Open(view, "Answered."));
        Close(view);
        File.AppendAllText(Plan.File, "{}\n");

        var opened = Open(view, "Answered.");

        Assert.Contains("The plan's record cannot be read.", opened);
        Assert.DoesNotContain("It holds.", opened);
        Assert.Contains("Answered.", view.Markup);
        Assert.Contains("First?", view.Markup);
    }

    [Theory]
    [InlineData(false, false, "The repository is no longer listed.")]
    [InlineData(true, true, "Another checkout now has this repository's key.")]
    public void Access_withdrawn_since_the_page_was_drawn_refuses_the_opening_and_leaves_the_answer(bool openedBefore, bool keyTaken, string why)
    {
        Ask(_first, "First?");
        Turn(1, "Answered.");
        var view = View(Feed());
        if (openedBefore)
        {
            Assert.Contains("It holds.", Open(view, "Answered."));
            Close(view);
        }

        using var clone = new SimulatedTestRepo(beside: _world.Repo);
        _list.Items.Clear();
        if (keyTaken)
        {
            _list.Add(clone, _world.Key);
        }

        var opened = Open(view, "Answered.");

        Assert.Contains(why, opened);
        Assert.DoesNotContain("It holds.", opened);
        Assert.Contains("Answered.", view.Markup);
        Assert.Contains("First?", view.Markup);
    }

    [Fact]
    public void A_hand_over_keeps_one_row_through_its_states_and_its_note_is_not_told_to_another_checkout()
    {
        _world.Say("Plain.");
        Write(new HandoverAsked());
        var asked = _world.State.LastSeq;
        var feed = Feed();
        (string Id, HandoverState State, string Note) Line()
        {
            var item = Assert.Single(feed.Conversation(Id)!.Items, i => i.Widget is HandoverWidget);
            var widget = (HandoverWidget)item.Widget!;
            return (item.Id, widget.State, widget.Note);
        }

        var row = Line().Id;
        Assert.Equal((row, HandoverState.Waiting, ""), Line());

        Write(new TurnStarted { Turn = 1, SessionId = "s", UpTo = asked, Quoting = _first.Checkout, Handover = asked });
        using var turn = TaskLock.Take(_world.Folder, "conversation");
        feed.Refresh();
        Assert.Equal((row, HandoverState.UnderWay, ""), Line());

        Write(new HandedOver { Turn = 1, Note = "Kept for the next session." }, new TurnFinished { Turn = 1, Succeeded = true });
        feed.Refresh();
        Assert.Equal((row, HandoverState.Done, "Kept for the next session."), Line());
        Assert.Empty(feed.Conversation(Id)!.OpenWidgets);

        using var clone = new SimulatedTestRepo(beside: _world.Repo);
        _list.Items.Clear();
        _list.Add(clone, _world.Key);
        Until.True(() => { _tasks!.Refresh(); feed.Refresh(); return Line().Note.Length == 0; }, "the note to be withheld");
        Assert.Equal((row, HandoverState.Done, ""), Line());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_clone_that_takes_the_key_is_shown_nothing_of_the_exchange_and_an_old_page_is_refused(bool turnFailed)
    {
        _world.Say("Plain.");
        Ask(_first, "Answered?");
        Turn(1, "Secret words.");
        Ask(_first, "Waiting?", new LongAgo());
        if (turnFailed)
        {
            Turn(2, null, succeeded: false);
        }

        var feed = Feed();
        var view = View(feed);
        var before = feed.Conversation(Id)!;
        Assert.Equal((!turnFailed, turnFailed ? "It broke." : null), (before.Unanswered, before.Problem));
        using var clone = new SimulatedTestRepo(beside: _world.Repo);
        _list.Items.Clear();

        // The page still holds what it drew before the key moved.
        _list.Add(clone, _world.Key);
        Until.True(() => { _tasks!.Refresh(); feed.Refresh(); return feed.Conversation(Id) is { Items.Count: 1 }; }, "the exchange to be left out");
        var shown = feed.Conversation(Id)!;

        Assert.Equal("Plain.", Assert.Single(shown.Items).Message!.Text);
        Assert.False(shown.Unanswered);
        Assert.Null(shown.Problem);
        Assert.Equal(QuoteRefusal.OtherCheckout, feed.Source(Id, 2)!.Refusal);
        Assert.DoesNotContain("It holds.", view.Markup);
    }
}
