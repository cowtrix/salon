using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>The project board as a lasting agent has it in its turns, and the tools it has to use it.</summary>
public sealed class RoomBoardTests : IDisposable
{
    private const string Key = "atlas";

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["manual"] = new() { Paths = ["docs/salon/manual/**"] } },
    });

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
        _sessions.Dispose();
    }

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private ProjectBoard Board => new(_data.Path, Key, new BoardConfig(), TimeProvider.System);

    private SpecialistRoom Writer()
    {
        _repo.Write("docs/salon/specialists/writer.json", """
            { "name": "writer", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "manual",
              "workflows": ["docs"], "sources": [], "cap": 800 }
            """);
        _repo.Commit("define");
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(Repository, "writer", activations.Look(Repository, "writer").Difference!).Refusal);
        return TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, "writer", "model-a", _repo.Source);
    }

    private BoardPost Warn(string text, params BoardAgent[] tags) => Board.Post(new BoardDraft(BoardAgent.Person, text) { Tags = tags });

    private async Task<string> Turn(SpecialistRoom room, string said, bool succeeds = true)
    {
        var provider = new FakeProvider(new FakeScript
        {
            Sessions = _sessions.Path,
            Replies = succeeds ? [] : [new FakeReply { When = said, Succeeded = false }],
        });
        var host = TestEngine.Conversations(provider);
        host.Say(room.Settings, ConversationState.Human, said);
        await host.RunTurnAsync(room.Settings);
        return provider.Turns[^1].Message;
    }

    private static Task<ToolCallResult> Post(IStepTools tools, string text, string tags = "") =>
        tools.CallAsync(BoardTools.Post, [text, "", tags, "", "", ""], default);

    [Fact]
    public async Task A_post_left_out_by_the_cut_is_given_later_and_none_is_given_twice()
    {
        var room = Writer();
        var tagged = Warn("tagged words", BoardAgent.Specialist("writer"));
        foreach (var i in Enumerable.Range(1, 14))
        {
            Warn($"plain words {i:00}.");
        }

        var one = await Turn(room, "hello");
        var two = await Turn(room, "again");
        var three = await Turn(room, "more");

        Assert.Contains("tagged words", one);
        Assert.Contains("Tagged for you", one);
        Assert.Contains("5 more unread posts", one);
        Assert.Contains("plain words 14.", one);
        Assert.DoesNotContain("plain words 05.", one);
        Assert.Contains("plain words 05.", two);
        Assert.Contains("plain words 01.", two);
        Assert.DoesNotContain("plain words 14.", two);
        Assert.DoesNotContain("tagged words", two);
        Assert.DoesNotContain("on the project board that you have not been given", three);
        Assert.Empty(Board.Unread(BoardAgent.Specialist("writer")));
        Assert.Equal(tagged.Id, Board.Active()[0].Id);
    }

    [Fact]
    public async Task A_post_told_in_a_turn_that_failed_is_told_again()
    {
        var room = Writer();
        await Turn(room, "hello");
        Warn("the warning");

        var failed = await Turn(room, "first try", succeeds: false);
        var retried = await Turn(room, "second try");
        var after = await Turn(room, "third");

        Assert.Contains("the warning", failed);
        Assert.Contains("the warning", retried);
        Assert.DoesNotContain("the warning", after);
    }

    [Fact]
    public async Task Long_posts_are_cut_to_the_characters_a_turn_may_be_told_and_the_rest_follow()
    {
        var room = Writer();
        foreach (var i in Enumerable.Range(1, 10))
        {
            Warn($"long {i:00}." + new string('x', 480));
        }

        var one = await Turn(room, "hello");
        var two = await Turn(room, "again");

        Assert.Contains("more unread posts", one);
        Assert.All(Enumerable.Range(1, 10), i => Assert.Single(new[] { one, two }, m => m.Contains($"long {i:00}.", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task A_post_read_in_a_turn_that_succeeds_is_not_given_again()
    {
        var room = Writer();
        foreach (var i in Enumerable.Range(1, 12))
        {
            Warn($"plain words {i:00}.");
        }

        var read = "";
        var reading = new Talk.Scripted(_ =>
        {
            read = room.Tools(TestEngine.Conversations()).CallAsync(BoardTools.Read, [""], default).GetAwaiter().GetResult().Text;
            return Talk.Events(new AgentFinished("", Succeeded: true));
        });
        var host = TestEngine.Conversations(reading);
        host.Say(room.Settings, ConversationState.Human, "hello");
        await host.RunTurnAsync(room.Settings);
        var next = await Turn(room, "again");

        Assert.Contains("plain words 01.", read);
        Assert.DoesNotContain("plain words", next);
    }

    [Fact]
    public async Task A_fourth_post_in_a_turn_is_refused_and_the_next_turn_may_post_again()
    {
        var room = Writer();
        var results = new List<ToolCallResult>();
        var provider = new Talk.Scripted(_ =>
        {
            var tools = room.Tools(TestEngine.Conversations());
            foreach (var i in Enumerable.Range(1, 4))
            {
                results.Add(Post(tools, $"post {i}").GetAwaiter().GetResult());
            }

            return Talk.Events(new AgentFinished("", Succeeded: true));
        });
        var host = TestEngine.Conversations(provider);
        host.Say(room.Settings, ConversationState.Human, "hello");
        await host.RunTurnAsync(room.Settings);
        host.Say(room.Settings, ConversationState.Human, "again");
        await host.RunTurnAsync(room.Settings);

        Assert.Equal([false, false, false, true, false, false, false, true], results.Select(r => r.Refused));
        Assert.Equal(6, Board.Active().Count);
    }

    [Fact]
    public async Task The_Desk_and_a_plans_owner_are_told_a_post_in_their_first_turn_and_a_later_one()
    {
        const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
        _repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.Commit("a plan");
        var plan = new Address("TST", "PL", 1);
        PlanApprovals.Approve(_repo.Root, _repo.Source, plan, 1000, ["src/**"], TimeProvider.System);
        var desk = TestEngine.DeskRoom(_data.Path, Key, _repo.Root, ["docs"], "model-a", _repo.Source);
        var owner = TestEngine.OwnerRoom(_data.Path, Key, _repo.Root, plan, "model-a", sourceControl: _repo.Source);
        var provider = new FakeProvider(new FakeScript { Sessions = _sessions.Path });
        var host = TestEngine.Conversations(provider);
        async Task<string> Said(ConversationSettings settings, Func<Task<bool>> turn)
        {
            host.Say(settings, ConversationState.Human, "hello");
            Assert.True(await turn());
            return provider.Turns[^1].Message;
        }

        Warn("first warning");
        var deskFirst = await Said(desk.Settings, () => host.RunTurnAsync(desk.Settings));
        var ownerFirst = await Said(owner.Settings, () => owner.RunTurnAsync(host));
        Warn("second warning");
        var deskLater = await Said(desk.Settings, () => host.RunTurnAsync(desk.Settings));
        var ownerLater = await Said(owner.Settings, () => owner.RunTurnAsync(host));

        Assert.Contains("first warning", deskFirst);
        Assert.Contains("first warning", ownerFirst);
        Assert.Contains("second warning", deskLater);
        Assert.Contains("second warning", ownerLater);
        Assert.DoesNotContain("first warning", deskLater);
        Assert.DoesNotContain("first warning", ownerLater);
    }

    [Fact]
    public async Task A_post_wakes_no_agent_it_tags()
    {
        var writer = Writer();
        var desk = TestEngine.DeskRoom(_data.Path, Key, _repo.Root, ["docs"], "model-a", _repo.Source);
        var provider = new FakeProvider(new FakeScript { Sessions = _sessions.Path });
        var host = TestEngine.Conversations(provider);

        // The turn its activation earns is taken first.
        await writer.TakeTurnAsync(host);
        var turns = provider.Turns.Count;

        Assert.False((await Post(writer.Tools(host), "for the Desk", "desk")).Refused);
        Assert.False((await Post(desk.Tools(host), "for the writer", "writer")).Refused);

        Assert.False(await writer.RunTurnAsync(host));
        Assert.Null(await writer.TakeTurnAsync(host));
        Assert.False(desk.EscalationDue());
        Assert.Empty(ConversationHost.Read(desk.Settings.Directory).Pending);
        Assert.Empty(ConversationHost.Read(writer.Settings.Directory).Pending);
        Assert.Equal(turns, provider.Turns.Count);
    }

    [Fact]
    public async Task The_boards_refusals_and_a_tag_that_names_no_one_are_the_tools_answer()
    {
        var room = Writer();
        var tools = room.Tools(TestEngine.Conversations());
        var theirs = Warn("not yours");

        var withdrawn = await tools.CallAsync(BoardTools.Withdraw, [$"{theirs.Id}"], default);
        var unknown = await Post(tools, "hello", "nobody");
        var longer = await Post(tools, new string('x', 501));

        Assert.Contains("Only its author or the person", withdrawn.Text);
        Assert.Contains("'nobody' is no one", unknown.Text);
        Assert.Contains("at most 500", longer.Text);
        Assert.All([withdrawn, unknown, longer], r => Assert.True(r.Refused));
        Assert.Single(Board.Active());
    }
}
