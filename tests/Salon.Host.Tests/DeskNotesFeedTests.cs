using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>The server's feed gives the Desk's notes as the file holds them at the last refresh, a hand edit included.</summary>
public class DeskNotesFeedTests : IDisposable
{
    private const string Key = "one";
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "notes-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly SimulatedTestRepo _repo = new();
    private readonly ChangingList _list = new();

    public void Dispose()
    {
        _repo.Dispose();
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }

    private string Folder => DeskRoom.Folder(_data, Key);

    private DeskFeed Feed()
    {
        _list.Add(_repo, Key);
        var tasks = _repo.Source.FeedOf(_list);
        // The repository must have been opened before a test reads: until then its look is one more change.
        Until.True(() => { tasks.Refresh(); return tasks.LastTimes.Icon > TimeSpan.Zero; }, "the repository to be opened");
        return new DeskFeed(tasks, _data, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_repo.Source));
    }

    [Fact]
    public void The_conversation_the_feed_gives_carries_a_report_on_the_message_that_it_belongs_to_only()
    {
        var feed = Feed();
        Directory.CreateDirectory(Folder);
        var store = new EventStore(Path.Combine(Folder, ConversationHost.LogFile));
        TaskEvent[] events =
        [
            new Said { From = ConversationState.Human, Text = "how is it?" },
            new TurnStarted { Turn = 1, SessionId = "11111111-1111-4111-8111-111111111111", Fresh = true },
            new Said { From = ConversationState.Agent, Text = "I'll look." },
            new MessageReported { Turn = 1, Verdict = ReportVerdict.NeedsYou, Findings = [new Finding(FindingKind.ToFix, "A title", "")] },
            new Said { From = ConversationState.Agent, Text = "The account." },
            new TurnFinished { Turn = 1, Succeeded = true },
        ];
        foreach (var e in events)
        {
            store.Append(e with { Seq = store.ReadAll().Count + 1, At = DateTimeOffset.UtcNow });
        }

        feed.Refresh();

        var messages = feed.Conversation(WorldView.DeskNodeId(Key))!.Items.Select(i => i.Message!).ToList();
        Assert.Equal([null, null, "A title"], messages.Select(m => m.Report?.Findings[0].Title));
    }

    [Fact]
    public void A_warned_reply_carries_how_its_warning_ended_and_no_other_message_does()
    {
        var feed = Feed();
        Directory.CreateDirectory(Folder);
        var store = new EventStore(Path.Combine(Folder, ConversationHost.LogFile));
        TaskEvent[] events =
        [
            new Said { From = ConversationState.Human, Text = "go" },
            new TurnStarted { Turn = 1, SessionId = "11111111-1111-4111-8111-111111111111", Fresh = true, Cause = ActCauses.Escalation },
            new Said { From = ConversationState.Agent, Text = "Looking." },
            new Said { From = ConversationState.Agent, Text = "Settled, I think." },
            new TurnFinished { Turn = 1, Succeeded = true },
            new ActNudged { Turn = 1, FollowUp = 2 },
            new TurnStarted { Turn = 2, SessionId = "11111111-1111-4111-8111-111111111111", Cause = ActCauses.Nudge },
            new NoActionNeeded { Turn = 2, Line = "Nothing is left to do." },
            new Said { From = ConversationState.Agent, Text = "Noted." },
            new TurnFinished { Turn = 2, Succeeded = true },
            new TurnStarted { Turn = 3, SessionId = "11111111-1111-4111-8111-111111111111", Cause = ActCauses.Escalation },
            new Said { From = ConversationState.Agent, Text = "Another." },
            new TurnFinished { Turn = 3, Succeeded = true },
            new ActNudged { Turn = 3, FollowUp = 4 },
            new TurnStarted { Turn = 4, SessionId = "11111111-1111-4111-8111-111111111111", Cause = ActCauses.Nudge },
            new Said { From = ConversationState.Agent, Text = "Words only." },
            new TurnFinished { Turn = 4, Succeeded = true },
        ];
        foreach (var e in events)
        {
            store.Append(e with { Seq = store.ReadAll().Count + 1, At = DateTimeOffset.UtcNow });
        }

        feed.Refresh();

        var messages = feed.Conversation(WorldView.DeskNodeId(Key))!.Items.Select(i => i.Message!).ToDictionary(m => m.Text);
        Assert.Equal(new MessageActOutcome(ActOutcomeKind.Confirmed, "Nothing is left to do."), messages["Settled, I think."].ActOutcome);
        Assert.Equal(new MessageActOutcome(ActOutcomeKind.Unanswered), messages["Another."].ActOutcome);
        Assert.Equal(["Looking.", "Noted.", "Words only.", "go"], messages.Values.Where(m => m.ActOutcome is null).Select(m => m.Text).Order());
    }

    [Fact]
    public void No_notes_file_gives_no_entries_and_no_problem()
    {
        var notes = Feed().Notes(WorldView.DeskNodeId(Key))!;

        Assert.Empty(notes.Entries);
        Assert.Null(notes.Problem);
        Assert.Equal(DeskNotes.Heading, notes.Heading);
    }

    [Fact]
    public void Notes_made_through_the_store_show_at_the_next_refresh_and_the_page_is_told()
    {
        var feed = Feed();
        var raised = 0;
        feed.Changed += () => raised++;
        Directory.CreateDirectory(Folder);
        var id = new DeskNotes(Folder, TimeProvider.System).Add(DeskNotes.Rules, "List the files first");

        Assert.Empty(feed.Notes(WorldView.DeskNodeId(Key))!.Entries);
        Assert.True(feed.Refresh());

        var notes = feed.Notes(WorldView.DeskNodeId(Key))!;
        var entry = Assert.Single(notes.Entries);
        Assert.Equal((id, DeskNotes.Rules, "List the files first"), (entry.Id, entry.Section, entry.Text));
        Assert.True(raised > 0);
        Assert.False(feed.Refresh());
    }

    [Fact]
    public void A_file_edited_by_hand_shows_at_the_next_refresh_without_a_restart()
    {
        var feed = Feed();
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Path.Combine(Folder, DeskNotes.FileName),
            """{"entries":[{"id":"hand01","section":"facts","text":"written by hand","at":"2026-11-29T10:00:00+00:00"}]}""");

        feed.Refresh();

        var entry = Assert.Single(feed.Notes(WorldView.DeskNodeId(Key))!.Entries);
        Assert.Equal(("hand01", "facts", "written by hand"), (entry.Id, entry.Section, entry.Text));
        Assert.Equal(new DateTimeOffset(2026, 11, 29, 10, 0, 0, TimeSpan.Zero), entry.At);
    }

    [Fact]
    public void A_file_that_cannot_be_understood_shows_its_message_and_mending_it_clears_it()
    {
        var feed = Feed();
        Directory.CreateDirectory(Folder);
        var path = Path.Combine(Folder, DeskNotes.FileName);
        File.WriteAllText(path, "{ not json");

        feed.Refresh();

        var notes = feed.Notes(WorldView.DeskNodeId(Key))!;
        Assert.Empty(notes.Entries);
        Assert.Contains("cannot be understood", notes.Problem);

        File.WriteAllText(path, """{"entries":[]}""");
        feed.Refresh();
        Assert.Null(feed.Notes(WorldView.DeskNodeId(Key))!.Problem);
    }

    [Fact]
    public void A_node_that_is_no_desk_has_no_notes()
    {
        Assert.Null(Feed().Notes("not-a-desk"));
    }
}
