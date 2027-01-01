using System.Globalization;
using System.Text.RegularExpressions;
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

    private static BoardAgent Agent => BoardAgent.Specialist("writer");

    private string Record(SpecialistRoom room) => Path.Combine(room.Settings.Directory, "board.json");

    private string Stored(string file) => Path.Combine(ProjectBoard.Folder(_data.Path, Key), file);

    /// <summary>Each turn on record with the posts it was shown.</summary>
    private (int Turn, long[] Posts)[] Receipts() =>
        [.. Board.ReadingSince().Receipts.Turns.Select(t => (t.Turn, t.Posts.Select(p => p.Id).ToArray()))];

    /// <summary>A turn that ends as given, with something done while it runs.</summary>
    private static async Task<string> Turn(SpecialistRoom room, Action during, AgentFinished? ends = null)
    {
        var told = "";
        var host = TestEngine.Conversations(new Talk.Scripted(request =>
        {
            told = request.Message;
            during();
            return Talk.Events(ends ?? new AgentFinished("", Succeeded: true));
        }));
        host.Say(room.Settings, ConversationState.Human, "hello");
        await host.RunTurnAsync(room.Settings);
        return told;
    }

    [Fact]
    public async Task Only_a_turn_that_succeeded_is_on_record_once_it_ends_and_its_posts_are_then_given()
    {
        var room = Writer();
        var first = Warn("first warning");
        var running = -1;

        // The first turn begins a session, which is told the board twice over.
        await Turn(room, () => running = Receipts().Length);
        var second = Warn("second warning");
        await Turn(room, "first try", succeeds: false);
        await Turn(room, "second try");

        Assert.Equal(0, running);
        Assert.Equal([(1, [first.Id]), (3, [second.Id])], Receipts());
        Assert.Empty(Board.Unread(Agent));

        await Turn(room, "third");

        Assert.Equal([(1, [first.Id]), (3, [second.Id]), (4, [])], Receipts());
    }

    [Fact]
    public async Task A_turn_stopped_at_the_providers_limit_is_not_on_record_whatever_it_says_of_itself()
    {
        var room = Writer();
        Warn("the warning");

        await Turn(room, () => { }, new AgentFinished("", Succeeded: true) { Limit = new ProviderLimit(null) });

        Assert.Empty(Receipts());
        Assert.Single(Board.Unread(Agent));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_turn_whose_end_a_crash_cut_off_is_recorded_once_by_the_next_turn(bool lineWritten)
    {
        var room = Writer();
        await Turn(room, "hello");
        var post = Warn("the warning");
        var record = "";
        await Turn(room, () => record = File.ReadAllText(Record(room)));

        // As a crash leaves it between the line and the mark, or before both.
        File.WriteAllText(Record(room), record);
        File.Delete(Stored(ProjectBoard.MarksFileName));
        if (!lineWritten)
        {
            var lines = File.ReadAllLines(Stored(ProjectBoard.ReceiptsFileName));
            File.WriteAllLines(Stored(ProjectBoard.ReceiptsFileName), lines[..^1]);
        }

        var next = await Turn(room, "again");

        Assert.DoesNotContain("the warning", next);
        Assert.Equal([(1, []), (2, [post.Id]), (3, [])], Receipts());
    }

    [Fact]
    public async Task A_receipt_that_cannot_be_written_fails_no_turn_and_is_written_by_a_later_one()
    {
        var room = Writer();
        var post = Warn("the warning");
        Directory.CreateDirectory(Stored(ProjectBoard.ReceiptsFileName));

        await Turn(room, "hello");

        Assert.Null(ConversationHost.Read(room.Settings.Directory).LastProblem);
        Assert.Single(Board.Unread(Agent));

        Directory.Delete(Stored(ProjectBoard.ReceiptsFileName));
        var next = await Turn(room, "again");

        Assert.DoesNotContain("the warning", next);
        Assert.Equal([(1, [post.Id]), (2, [])], Receipts());
    }

    [Fact]
    public async Task The_record_of_an_older_build_marks_its_posts_given_and_makes_no_receipt()
    {
        var room = Writer();
        await Turn(room, "hello");
        var post = Warn("the warning");
        File.WriteAllText(Record(room), $$"""{"answered":0,"shown":[{{post.Id}}]}""");

        var next = await Turn(room, "again");

        Assert.DoesNotContain("the warning", next);
        Assert.Empty(Board.Unread(Agent));
        Assert.Equal([(1, []), (2, [])], Receipts());
    }

    [Fact]
    public async Task Both_turns_of_a_hand_over_count_once_each()
    {
        var room = Writer();
        var post = Warn("the warning");
        await Turn(room, "hello");
        var host = TestEngine.Conversations(new FakeProvider(new FakeScript { Sessions = _sessions.Path }));

        Assert.Null(room.AskHandover(host, ""));
        await room.RunTurnAsync(host);

        Assert.Equal([(1, [post.Id]), (2, []), (3, [])], Receipts());
    }

    [Fact]
    public async Task A_hand_overs_first_turn_left_unrecorded_is_recorded_before_its_second()
    {
        var room = Writer();
        var calls = 0;
        FileStream? held = null;
        var host = TestEngine.Conversations(new Talk.Scripted(_ =>
        {
            // The receipts cannot be written as the hand-over's first turn ends, and can again as its second does.
            if (++calls == 2)
            {
                held = new FileStream(Stored(ProjectBoard.ReceiptsFileName), FileMode.Open, FileAccess.Read, FileShare.None);
            }
            else
            {
                held?.Dispose();
            }

            return Talk.Events(new AgentFinished("", Succeeded: true));
        }));
        host.Say(room.Settings, ConversationState.Human, "hello");
        await host.RunTurnAsync(room.Settings);
        var post = Warn("the warning");

        Assert.Null(room.AskHandover(host, ""));
        await room.RunTurnAsync(host);

        Assert.Equal([(1, []), (2, [post.Id]), (3, [])], Receipts());
        var read = Board.ReadingSince();
        Assert.Equal(1, BoardRules.Delivery(post, Agent, read.Receipts.Turns, read.Mark(Agent), DateTimeOffset.UtcNow).TurnsSince);
    }

    [Fact]
    public async Task A_post_is_not_given_by_a_turn_that_could_not_read_the_board_the_last_time_it_was_told()
    {
        var room = Writer();
        var post = Warn("the warning");
        var opening = room.Settings.Opening!;
        var settings = room.Settings with
        {
            // A turn that begins a session is told the board twice, and is given only what the second telling says.
            Opening = state =>
            {
                using var held = new FileStream(Stored(ProjectBoard.LogFileName), FileMode.Open, FileAccess.Read, FileShare.None);
                return opening(state);
            },
        };
        var provider = new FakeProvider(new FakeScript { Sessions = _sessions.Path });
        var host = TestEngine.Conversations(provider);

        host.Say(settings, ConversationState.Human, "hello");
        await host.RunTurnAsync(settings);

        Assert.DoesNotContain("the warning", provider.Turns[^1].Message);
        Assert.Equal([(1, [])], Receipts());
        Assert.Single(Board.Unread(Agent));

        var next = await Turn(room, "again");

        Assert.Contains("the warning", next);
        Assert.Equal([(1, []), (2, [post.Id])], Receipts());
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
    public async Task Reading_the_board_marks_nothing_given()
    {
        var room = Writer();
        await Turn(room, "hello");
        Warn("the warning");

        var read = await Read(room.Tools(TestEngine.Conversations()));
        var next = await Turn(room, "again");

        Assert.Contains("> the warning", read);
        Assert.Contains("> the warning", next);
    }

    private static async Task<string> Read(IStepTools tools, long? before = null, bool expired = false) =>
        (await tools.CallAsync(BoardTools.Read, [expired ? "yes" : "", $"{before}"], default)).Text;

    /// <summary>Reads from the newest page to the last, as an agent does that asks what each answer tells it to.</summary>
    private static async Task<List<string>> Pages(IStepTools tools, bool expired = false)
    {
        var pages = new List<string> { await Read(tools, expired: expired) };
        while (Regex.Match(pages[^1], @"`before` (\d+)") is { Success: true } next)
        {
            Assert.Equal(expired, pages[^1].Contains("`expired` true", StringComparison.Ordinal));
            pages.Add(await Read(tools, long.Parse(next.Groups[1].Value, CultureInfo.InvariantCulture), expired));
        }

        return pages;
    }

    private static int[] Numbers(string page) =>
        [.. Regex.Matches(page, @"words (\d+)\.").Select(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture))];

    [Fact]
    public async Task A_page_holds_the_ten_newest_posts_and_counts_the_rest()
    {
        var tools = Writer().Tools(TestEngine.Conversations());
        foreach (var i in Enumerable.Range(1, 23))
        {
            Warn($"words {i:00}.");
        }

        var pages = await Pages(tools);

        Assert.Equal(Enumerable.Range(14, 10).Reverse(), Numbers(pages[0]));
        Assert.Contains("13 older posts are not shown", pages[0]);
        Assert.Equal(Enumerable.Range(1, 23).Reverse(), pages.SelectMany(Numbers));
        Assert.Equal(3, pages.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Long_posts_come_in_answers_of_at_most_4000_characters_that_reach_every_one(bool expired)
    {
        var tools = Writer().Tools(TestEngine.Conversations());

        // The longest a post can be told: the most lines its text may hold, with full lines of tags and paths.
        var lines = string.Join("\n", Enumerable.Repeat("x", 240));
        var tags = Enumerable.Range(1, 40).Select(i => BoardAgent.Specialist($"specialist-{i:00}")).ToList();
        Board.Post(new BoardDraft(BoardAgent.Person, $"words 01.\n{lines}") { Tags = tags, Paths = [new string('p', 600)] });
        foreach (var i in Enumerable.Range(2, 23))
        {
            var post = Warn($"words {i:00}." + new string('x', 480));
            if (i % 2 == 0)
            {
                Board.Withdraw(post.Id, BoardAgent.Person);
            }
        }

        var pages = await Pages(tools, expired);

        Assert.All(pages, p => Assert.InRange(p.Length, 1, BoardTelling.MostCharacters));
        Assert.Equal(Enumerable.Range(1, 24).Where(i => expired || i == 1 || i % 2 == 1).Reverse(), pages.SelectMany(Numbers));
        Assert.Equal(expired, pages.Any(p => p.Contains("Withdrawn, and so expired.", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task A_post_that_arrives_between_pages_moves_no_post_past_the_next_page()
    {
        var tools = Writer().Tools(TestEngine.Conversations());
        foreach (var i in Enumerable.Range(1, 15))
        {
            Warn($"words {i:00}.");
        }

        await Read(tools);
        Warn("words 16.");
        var second = await Read(tools, before: 6);

        Assert.Equal([5, 4, 3, 2, 1], Numbers(second));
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

    private Address ApprovedPlan()
    {
        const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
        _repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.Commit("a plan");
        var plan = new Address("TST", "PL", 1);
        PlanApprovals.Approve(_repo.Root, _repo.Source, plan, 1000, ["src/**"], TimeProvider.System);
        return plan;
    }

    [Fact]
    public async Task A_turn_of_the_Desk_or_of_a_plans_owner_is_on_record_as_soon_as_it_ends()
    {
        var plan = ApprovedPlan();
        var desk = TestEngine.DeskRoom(_data.Path, Key, _repo.Root, ["docs"], "model-a", _repo.Source);
        var owner = TestEngine.OwnerRoom(_data.Path, Key, _repo.Root, plan, "model-a", sourceControl: _repo.Source);
        var host = TestEngine.Conversations(new FakeProvider(new FakeScript { Sessions = _sessions.Path }));
        var post = Warn("first warning");
        (BoardAgent, long)[] Recorded() => [.. Board.ReadingSince().Receipts.Turns.Select(t => (t.Agent, Assert.Single(t.Posts).Id))];

        host.Say(desk.Settings, ConversationState.Human, "hello");
        Assert.True(await host.RunTurnAsync(desk.Settings));

        Assert.Equal([(BoardAgent.Desk, post.Id)], Recorded());

        host.Say(owner.Settings, ConversationState.Human, "hello");
        Assert.True(await owner.RunTurnAsync(host));

        Assert.Equal([(BoardAgent.Desk, post.Id), (BoardAgent.Owner(plan.ToString()), post.Id)], Recorded());
    }

    [Fact]
    public async Task The_Desk_and_a_plans_owner_are_told_a_post_in_their_first_turn_and_a_later_one()
    {
        var plan = ApprovedPlan();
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
