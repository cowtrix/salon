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
    public void A_specialists_conversation_is_in_rows_and_an_act_it_made_with_no_message_says_who_asked()
    {
        Directory.CreateDirectory(Settings(Migration).Directory);
        var store = new EventStore(Path.Combine(Settings(Migration).Directory, ConversationHost.LogFile));
        var at = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        store.Append(new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, Seq = 1, At = at });
        store.Append(new ForkPut { Id = "TST-PR-1", Fork = "Which database?", Options = [], Seq = 2, At = at });
        Look();

        var conversation = _feed.Conversation(IdOf(Migration))!;

        Assert.True(conversation.Rowed);
        Assert.Equal((null, "Asked by migration"), (conversation.Items.Single().Row, conversation.Items.Single().Belongs));
    }

    [Fact]
    public void The_desk_and_a_specialist_are_shown_the_model_salon_json_gives_them_as_it_is_now()
    {
        void Configure(string roleModels) => _repo.Write(SalonConfig.RelativePath, $$"""
            {
              "provider": "claude-code",
              "models": { "small": { "id": "m-small", "weight": 0.1 }, "big": { "id": "m-big", "weight": 3 } },
              "roleModels": {{roleModels}}
            }
            """);

        Configure("""{ "specialist": "small" }""");
        Look();

        Assert.Equal(new AgentModel("m-big", ByDefault: true), _feed.Model(WorldView.DeskNodeId(Key)));
        Assert.Equal(new AgentModel("m-small", ByDefault: false), _feed.Model(IdOf(Migration)));

        Configure("""{ "desk": "small", "specialist": "big" }""");
        Look();

        Assert.Equal(new AgentModel("m-small", ByDefault: false), _feed.Model(WorldView.DeskNodeId(Key)));
        Assert.Equal(new AgentModel("m-big", ByDefault: false), _feed.Model(IdOf(Migration)));
    }

    private void Put(string name, params ForkPut[] puts)
    {
        var host = new ConversationHost(provider: null, TimeProvider.System);
        foreach (var put in puts)
        {
            host.Record(Settings(name), put);
        }
    }

    [Fact]
    public void A_specialists_conversation_gives_the_short_reason_of_a_failed_turn_and_not_the_usage_text_it_recorded()
    {
        new ConversationHost(provider: null, TimeProvider.System).Refuse(Settings(Migration), "salon refused the command.\nsalon validate <workflow>\nsalon task <workflow>");
        Look();

        Assert.Equal("salon refused the command.", _feed.Conversation(IdOf(Migration))!.Problem);
    }

    [Fact]
    public void A_specialists_open_question_and_fork_are_in_its_conversation_with_their_sources_and_the_column_only_counts_them()
    {
        Put(
            Migration,
            new ForkPut { Id = "SAL-PR-1", Fork = "Which database?", Options = [], Background = "Two are possible.", Blocks = "The move", Sources = ["docs/db.md"] },
            new ForkPut
            {
                Id = "SAL-PR-2", Fork = "How to cut over?", Options = [new("a", "At once", "Fast", "A restore"), new("b", "By table", "Slow", "Nothing")],
                Elevated = "b", Sources = ["docs/cutover.md", "src/Cut.cs:3"],
            });
        Look();

        var items = _feed.Conversation(IdOf(Migration))!.Items;
        var question = Assert.IsType<AskWidget>(items.Single(i => i.Id == "SAL-PR-1").Widget);
        Assert.Equal("Migration", question.From, ignoreCase: true);
        Assert.Equal((AskState.Open, "Which database?", "Two are possible.", "The move"), (question.State, question.Question, question.Background, question.Blocks));
        Assert.Equal(["docs/db.md"], question.Sources);
        var fork = Assert.IsType<ChooseWidget>(items.Single(i => i.Id == "SAL-PR-2").Widget);
        Assert.Equal((ChooseState.Open, 2), (fork.State, fork.Options.Count));
        Assert.Equal(["docs/cutover.md", "src/Cut.cs:3"], fork.Sources);
        Assert.Equal(2, _feed.Specialist(IdOf(Migration))!.Waiting);
        Assert.Equal(0, _feed.Specialist(IdOf(Docs))!.Waiting);
        Assert.DoesNotContain(_feed.Conversation(IdOf(Docs))!.Items, i => i.Widget is not null);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void A_desk_or_a_specialist_with_something_open_waits_on_the_person_and_no_other_does(bool desk, bool proposal)
    {
        var settings = desk ? new ConversationSettings(DeskRoom.Folder(_data.Path, Key), _repo.Root, "m", "s") : Settings(Migration);
        var id = desk ? WorldView.DeskNodeId(Key) : IdOf(Migration);
        var host = new ConversationHost(provider: null, TimeProvider.System);
        if (proposal)
        {
            host.Record(settings, new TaskProposed { Id = "P1", Name = "n", Description = "d", Workflow = "direct" });
        }
        else
        {
            host.Record(settings, new ForkPut { Id = "SAL-PR-1", Fork = "Which database?", Options = [] });
        }

        Look();

        Assert.Equal([id], _feed.World.Nodes.Where(WaitRule.Counted).Select(n => n.Id));
    }

    [Fact]
    public void An_answered_or_withdrawn_question_no_longer_waits_in_the_bar_or_the_column()
    {
        Put(
            Migration,
            new ForkPut { Id = "SAL-PR-1", Fork = "Which database?", Options = [] },
            new ForkPut { Id = "SAL-PR-2", Fork = "How to cut over?", Options = [new("a", "At once", "Fast", "A restore"), new("b", "By table", "Slow", "Nothing")] },
            new ForkPut { Id = "SAL-PR-3", Fork = "Rename it?", Options = [] });
        var host = new ConversationHost(provider: null, TimeProvider.System);
        Assert.True(ForkAnswers.Record(host, Settings(Migration), "SAL-PR-1", null, "Postgres.", ConversationState.Human).Done);
        Assert.True(ForkAnswers.Record(host, Settings(Migration), "SAL-PR-2", "b", null, ConversationState.Human).Done);
        Assert.True(ForkAnswers.Withdraw(host, Settings(Migration), "SAL-PR-3").Done);
        Look();

        var items = _feed.Conversation(IdOf(Migration))!.Items;
        var question = Assert.IsType<AskWidget>(items.Single(i => i.Id == "SAL-PR-1").Widget);
        Assert.Equal(AskState.Answered, question.State);
        Assert.Equal("Postgres.", Assert.Single(question.Replies).Text);
        var fork = Assert.IsType<ChooseWidget>(items.Single(i => i.Id == "SAL-PR-2").Widget);
        Assert.Equal(("b", ChooseState.Chosen), (fork.Taken, fork.State));
        Assert.Equal(AskState.Withdrawn, Assert.IsType<AskWidget>(items.Single(i => i.Id == "SAL-PR-3").Widget).State);
        Assert.Equal(0, _feed.Specialist(IdOf(Migration))!.Waiting);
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
