using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>What the server shows of a repository's Specialists: each under the Desk, and nothing of one under another.</summary>
public sealed class SpecialistFeedTests : IDisposable
{
    private const string Key = "one";
    private const string Migration = "migration";
    private const string Docs = "docs";

    private readonly DataFolder _data = new();
    private readonly SimulatedTestRepo _repo;
    private readonly DeskFeed _feed;
    private readonly HandClock _clock = new();

    /// <summary>The Specialists are read again once their look has run out, as the server does every few seconds.</summary>
    private void Look()
    {
        _clock.Advance(DeskFeed.SpecialistLook);
        _feed.Refresh();
    }

    public SpecialistFeedTests()
    {
        _repo = new SimulatedTestRepo(DefaultConfig with
        {
            Scopes = new Dictionary<string, ScopeConfig>(DefaultConfig.Scopes) { ["given"] = new() { Paths = ["src/**"] } },
        });
        _repo.ConfigureUserName("test");
        foreach (var (name, goal) in new[] { (Migration, "Move the data."), (Docs, "Write the pages.") })
        {
            _repo.Write($"docs/salon/specialists/{name}.json", $$"""
                { "name": "{{name}}", "parent": "desk", "goal": "{{goal}}", "progress": "Started.", "territory": "given",
                  "workflows": ["direct"], "cap": 1000000 }
                """);
        }

        _repo.Commit("define");
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        foreach (var name in new[] { Migration, Docs })
        {
            Assert.Null(activations.Activate(repository, name, activations.Look(repository, name).Difference!).Refusal);
        }

        var list = new ChangingList();
        list.Add(_repo, Key);
        var tasks = _repo.Source.FeedOf(list);
        Until.True(() => { tasks.Refresh(); return tasks.LastTimes.Icon > TimeSpan.Zero; }, "the repository to be opened");
        _feed = new DeskFeed(tasks, _data.Path, NullLogger<DeskFeed>.Instance, _clock, TestEngine.Of<CommitHistoryReader>(_repo.Source), specialists: TestEngine.Of<SpecialistPictures>(_repo.Source));
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private ConversationSettings Settings(string name) => new(SpecialistRoom.Folder(_data.Path, Key, name), _repo.Root, "m", "s");

    private static string IdOf(string name) => WorldView.SpecialistNodeId(Key, name);

    [Fact]
    public void Each_specialist_stands_directly_under_the_desk_and_shows_only_its_own_goal_notes_and_conversation()
    {
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Say(Settings(Migration), ConversationState.Human, "The tables are moved.");
        host.Say(Settings(Docs), ConversationState.Human, "The pages are written.");
        Look();

        var children = _feed.World.Children(WorldView.DeskNodeId(Key)).Where(n => n.Kind == NodeKind.Specialist).Select(n => n.Id);
        Assert.Equal([IdOf(Docs), IdOf(Migration)], children.Order(StringComparer.Ordinal));
        Assert.Equal("Move the data.", _feed.Specialist(IdOf(Migration))!.Goal);
        Assert.Equal("Write the pages.", _feed.Specialist(IdOf(Docs))!.Goal);
        Assert.Contains(_feed.Conversation(IdOf(Migration))!.Messages, m => m.Text == "The tables are moved.");
        Assert.DoesNotContain(_feed.Conversation(IdOf(Docs))!.Messages, m => m.Text.Contains("tables", StringComparison.Ordinal));
        Assert.Null(_feed.Specialist(WorldView.DeskNodeId(Key)));
        Assert.Null(_feed.Specialist(IdOf("nobody")));
    }

    [Fact]
    public void A_question_one_specialist_passed_to_the_desk_is_on_the_desks_conversation_and_in_its_own_picture_only()
    {
        new ConversationHost(provider: null, TimeProvider.System).Record(Settings(Migration), new PassedUp { Key = "k1", Title = "Which database", Line = "Two are possible. Ask the person." });
        Look();

        var asked = Assert.Single(_feed.Specialist(IdOf(Migration))!.Questions);
        Assert.Equal("Which database", asked.Title);
        Assert.Empty(_feed.Specialist(IdOf(Docs))!.Questions);
        var onDesk = Assert.Single(_feed.Conversation(WorldView.DeskNodeId(Key))!.Items, i => i.Widget is OtherWidget);
        var widget = (OtherWidget)onDesk.Widget!;
        Assert.Equal("Migration", widget.From, ignoreCase: true);
        Assert.Contains(widget.Arguments, a => a.Value.Contains("Which database", StringComparison.Ordinal));
        Assert.DoesNotContain(_feed.Conversation(IdOf(Docs))!.Items, i => i.Widget is not null);
    }
}
