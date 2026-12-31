using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>The proposals and forks of a Desk whose repository's key goes to a clone.</summary>
public sealed class ProposalCheckoutTests : IDisposable
{
    private const string Hidden = "That is not a proposal that waits on you.";

    private readonly SimulatedDesk _world = new();
    private readonly ChangingList _list = new();
    private readonly string _first;
    private FolderTaskFeed? _tasks;

    public ProposalCheckoutTests()
    {
        _first = GateSources.CheckoutOf(_world.Repo.Root);
        _list.Add(_world.Repo, _world.Key);
    }

    public void Dispose() => _world.Dispose();

    private string Id => WorldView.DeskNodeId(_world.Key);

    private byte[] Log => File.ReadAllBytes(Path.Combine(_world.Folder, ConversationHost.LogFile));

    private MachineCommands Machine => new(_list, null, _world.Repo.Source, TestEngine.Of<OwnerRoomFactory>(_world.Repo.Source), TestEngine.Of<DeskRoomFactory>(_world.Repo.Source), TestEngine.Of<SpecialistRoomFactory>(_world.Repo.Source),
        TestEngine.Of<SpendingLimitFactory>(_world.Repo.Source), "never-started", [], null, _world.Home, new PauseFile(_world.Home), TimeProvider.System);

    private DeskFeed Feed()
    {
        var tasks = _tasks = _world.Repo.Source.FeedOf(_list, dataFolder: _world.Home);
        Until.True(() => { tasks.Refresh(); return tasks.LastTimes.Icon > TimeSpan.Zero; }, "the repository to be opened");
        var feed = new DeskFeed(tasks, _world.Home, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_world.Repo.Source));
        feed.Refresh();
        return feed;
    }

    /// <summary>One turn that put two proposals and two forks, in a session told of a passage of <paramref name="quoting"/>.</summary>
    private void Put(string? quoting)
    {
        Directory.CreateDirectory(_world.Folder);
        var store = new EventStore(Path.Combine(_world.Folder, ConversationHost.LogFile));
        TaskProposed Proposal(string id) => new() { Id = id, Name = "Secret name", Description = "Secret words.", Workflow = "direct" };
        ForkPut Choice(string id) => new() { Id = id, Fork = "Secret choice?", Options = [new("a", "Secret option", "x", "y"), new("b", "Other", "x", "y")] };
        TaskEvent[] events =
        [
            new TurnStarted { Turn = 1, SessionId = "s", Quoting = quoting },
            Proposal("TST-PR-1"), Proposal("TST-PR-2"), Choice("TST-PR-3"), Choice("TST-PR-4"),
            new TurnFinished { Turn = 1, Succeeded = true },
        ];
        foreach (var e in events)
        {
            store.Append(e with { Seq = store.ReadAll().Count + 1, At = DateTimeOffset.UnixEpoch });
        }
    }

    private async Task AnswerTwoAsync()
    {
        Assert.True((await Machine.AnswerAsync(Id, "TST-PR-2", Widgets.Decline, "Secret note")).Done);
        Assert.True((await Machine.AnswerAsync(Id, "TST-PR-3", "a", null)).Done);
    }

    private static string[] Items(DeskFeed feed, string id) => [.. feed.Conversation(id)!.Items.Select(i => i.Message?.Text ?? i.Id)];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task What_was_put_after_a_passage_is_gone_for_another_checkout_and_takes_no_answer(bool unreadable)
    {
        Put(_first);
        await AnswerTwoAsync();
        var feed = Feed();
        var whole = Items(feed, Id);
        Assert.Equal(6, whole.Length);
        Assert.True(feed.World.Find(Id)!.WaitsOnHuman);
        // The lines that tell of the answered ones are this checkout's to tell, and mark the session that is told them.
        Assert.True(_world.State.ToldTo(_first).TellsQuotation(first: false));

        using var clone = new SimulatedTestRepo(beside: _world.Repo);
        if (unreadable)
        {
            _list.Unreadable = "The list cannot be read.";
        }
        else
        {
            _list.Items.Clear();
            _list.Add(clone, _world.Key);
        }

        Until.True(() => { _tasks!.Refresh(); feed.Refresh(); return feed.Conversation(Id) is { Items.Count: 0 }; }, "all of it to be left out");
        Assert.False(feed.World.Find(Id)!.WaitsOnHuman);
        var holder = new DeskQuestions(_list, _world.Repo.Source, TimeProvider.System, _world.Home).Holder(_world.Key, _world.Repo.Root);
        var told = _world.State.ToldTo(unreadable ? holder : GateSources.CheckoutOf(clone.Root));
        Assert.DoesNotContain("Secret", told.Message(first: true, "standing"));
        Assert.Empty(told.Pending);

        var written = Log;
        foreach (var (item, option) in new[] { ("TST-PR-1", Widgets.Approve), ("TST-PR-1", Widgets.Decline), ("TST-PR-4", "a") })
        {
            var refused = await Machine.AnswerAsync(Id, item, option, null);
            Assert.False(refused.Done);
            Assert.DoesNotContain("Secret", refused.Message);
            if (!unreadable)
            {
                Assert.Equal(Hidden, refused.Message);
            }
        }

        Assert.Equal(written, Log);

        _list.Unreadable = null;
        _list.Items.Clear();
        _list.Add(_world.Repo, _world.Key);
        Until.True(() => { _tasks!.Refresh(); feed.Refresh(); return feed.Conversation(Id) is { Items.Count: 6 }; }, "it to be shown again");
        Assert.Equal(whole, Items(feed, Id));
        Assert.True(feed.World.Find(Id)!.WaitsOnHuman);
        Assert.True((await Machine.AnswerAsync(Id, "TST-PR-4", "b", null)).Done);
        Assert.True((await Machine.AnswerAsync(Id, "TST-PR-1", Widgets.Decline, null)).Done);
    }

    [Fact]
    public async Task What_was_put_after_no_passage_is_shown_to_any_checkout_and_answered_there()
    {
        Put(null);
        await AnswerTwoAsync();
        using var clone = new SimulatedTestRepo(beside: _world.Repo);
        _list.Items.Clear();
        _list.Add(clone, _world.Key);

        Assert.Equal(6, Items(Feed(), Id).Length);
        Assert.True((await Machine.AnswerAsync(Id, "TST-PR-4", "b", null)).Done);
        Assert.True((await Machine.AnswerAsync(Id, "TST-PR-1", Widgets.Decline, null)).Done);
    }

    [Fact]
    public void A_specialists_fork_and_its_answer_stay_for_any_checkout()
    {
        // A Specialist is told no passage, and its answer is written by the code that writes the Desk's.
        Put(null);
        var settings = new ConversationSettings(_world.Folder, _world.Repo.Root, "", "");
        Assert.True(ForkAnswers.Record(new ConversationHost(provider: null, TimeProvider.System), settings, "TST-PR-4", "a", null, ConversationState.Human).Done);

        var told = _world.State.ToldTo("another");
        Assert.Equal(2, told.Forks.Count);
        Assert.Contains(told.Pending, l => l.Text.Contains("TST-PR-4", StringComparison.Ordinal));
    }
}
