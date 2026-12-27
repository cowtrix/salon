using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public sealed class ConversationHostRunTests : IDisposable
{
    private const string Standing = "You are the desk. Be brief.";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "salon-tests", Guid.NewGuid().ToString("N")[..12]);

    public ConversationHostRunTests()
    {
        Directory.CreateDirectory(Work);
        Settings = new ConversationSettings(Conversation, Work, "model-a", Standing);
    }

    private ConversationSettings Settings { get; }

    private string Conversation => Path.Combine(_root, "conversation");

    private string Work => Path.Combine(_root, "work");

    private string Sessions => Path.Combine(_root, "sessions");

    private string LogPath => Path.Combine(Conversation, ConversationHost.LogFile);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private FakeProvider Fake(params FakeReply[] replies) => new(new FakeScript { Sessions = Sessions, Replies = [.. replies] });

    private IReadOnlyList<TaskEvent> Log() => new EventStore(LogPath).ReadAll();

    private ConversationState State() => ConversationHost.Read(Conversation);

    private static string[] Kinds(IEnumerable<TaskEvent> events) => [.. events.Select(e => e switch
    {
        Said s => $"said:{s.From}",
        TurnStarted t => $"started:{t.Turn}{(t.Fresh ? ":fresh" : "")}",
        TurnFinished f => $"finished:{f.Turn}:{(f.Succeeded ? "ok" : "failed")}",
        TurnUsage u => $"usage:{u.Turn}",
        SessionLost => "lost",
        _ => e.GetType().Name,
    })];

    private string[] TextsOf(string from) => [.. Log().OfType<Said>().Where(s => s.From == from).Select(s => s.Text)];

    private void Append(params TaskEvent[] events)
    {
        var store = new EventStore(LogPath);
        var seq = Log().Count;
        foreach (var e in events)
        {
            store.Append(e with { Seq = ++seq, At = DateTimeOffset.UnixEpoch.AddSeconds(seq) });
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_turn_ended_at_the_providers_limit_keeps_what_it_was_told_and_no_turn_follows_before_the_reset(bool resetKnown)
    {
        var clock = new TestClock(new DateTimeOffset(2026, 3, 10, 2, 0, 0, TimeSpan.Zero));
        DateTimeOffset? resets = resetKnown ? clock.GetUtcNow().AddHours(3) : null;
        var provider = Fake(new FakeReply { When = "", Limit = new FakeLimit { ResetsAt = resets } });
        var host = TestEngine.Conversations(provider, clock);
        host.Say(Settings, ConversationState.Human, "Hello.");

        Assert.True(await host.RunTurnAsync(Settings));
        var logged = Log().Count;

        Assert.False(await host.RunTurnAsync(Settings, refusal: () => "not to be recorded"));
        Assert.Equal(logged, Log().Count);
        Assert.Single(provider.Turns);
        Assert.Equal(["Hello."], State().Pending.Select(l => l.Text));
        Assert.Equal(0, State().FailedUpTo);
        Assert.True(State().HeldAtLimit(clock.GetUtcNow()));

        // Where the provider named no time, the person saying something ends the wait.
        host.Say(Settings, ConversationState.Human, "Still there?");
        Assert.Equal(resetKnown, State().HeldAtLimit(clock.GetUtcNow()));
        Assert.False(State().HeldAtLimit(resets ?? clock.GetUtcNow() + ConversationState.UnknownLimitPause));
    }

    [Fact]
    public async Task Say_then_a_turn_writes_what_was_said_the_turn_started_the_agents_answer_and_the_turn_finished()
    {
        var provider = Fake();
        var host = TestEngine.Conversations(provider);

        host.Say(Settings, ConversationState.Human, "hello");
        var ran = await host.RunTurnAsync(Settings);

        Assert.True(ran);
        Assert.Equal(["said:human", "started:1:fresh", "said:agent", "finished:1:ok"], Kinds(Log()));
        Assert.Equal([1L, 2, 3, 4], Log().Select(e => e.Seq));
        var started = Assert.IsType<TurnStarted>(Log()[1]);
        Assert.Equal((1, true, 1L), (started.Turn, started.Fresh, started.UpTo));
        Assert.True(Guid.TryParse(started.SessionId, out _));
        Assert.StartsWith("fake turn 1: heard ", Assert.Single(TextsOf("agent")));
        var state = State();
        Assert.Empty(state.Pending);
        Assert.Equal((1, (int?)null, started.SessionId), (state.Turns, state.OpenTurn, state.SessionId));
        Assert.Equal(started.SessionId, provider.Turns[0].SessionId);
        Assert.True(provider.Turns[0].First);
        Assert.StartsWith(Standing, provider.Turns[0].Message);
        Assert.EndsWith("hello\n", provider.Turns[0].Message);
        Assert.Equal((Work, "model-a"), (provider.Turns[0].WorkingDirectory, provider.Turns[0].Model));
    }

    [Fact]
    public async Task Nothing_is_written_when_a_turn_has_nothing_to_answer()
    {
        var provider = Fake();
        var host = TestEngine.Conversations(provider);

        Assert.False(await host.RunTurnAsync(Settings));
        Assert.Empty(Log());
        Assert.Empty(provider.Turns);

        host.Say(Settings, ConversationState.Human, "hello");
        await host.RunTurnAsync(Settings);
        var before = File.ReadAllBytes(LogPath);

        Assert.False(await host.RunTurnAsync(Settings));
        Assert.Equal(before, File.ReadAllBytes(LogPath));
        Assert.Single(provider.Turns);
    }

    [Fact]
    public async Task Several_things_said_before_a_turn_are_answered_by_one_turn_in_order_and_marked_when_salon_said_one()
    {
        var provider = Fake();
        var host = TestEngine.Conversations(provider);
        host.Say(Settings, ConversationState.Human, "first");
        host.Say(Settings, ConversationState.Salon, "the build is red");
        host.Say(Settings, ConversationState.Human, "third");

        await host.RunTurnAsync(Settings);

        Assert.Single(provider.Turns);
        Assert.Single(Log().OfType<TurnStarted>());
        Assert.Equal(3, Log().OfType<TurnStarted>().Single().UpTo);
        Assert.EndsWith("[Salon]\n  the build is red\n\n[The user]\n  first\n\n[The user]\n  third\n", provider.Turns[0].Message);
        Assert.Equal(1, Log().OfType<Said>().Count(s => s.From == ConversationState.Agent));
        Assert.Empty(State().Pending);
    }

    [Fact]
    public async Task A_later_turn_continues_the_session_and_is_not_told_what_the_agent_is_again()
    {
        var provider = Fake();
        var host = TestEngine.Conversations(provider);
        host.Say(Settings, ConversationState.Human, "one");
        await host.RunTurnAsync(Settings);
        host.Say(Settings, ConversationState.Human, "two");

        await TestEngine.Conversations(Fake()).RunTurnAsync(Settings);

        var started = Log().OfType<TurnStarted>().ToList();
        Assert.Equal([1, 2], started.Select(t => t.Turn));
        Assert.Equal([true, false], started.Select(t => t.Fresh));
        Assert.Equal(started[0].SessionId, started[1].SessionId);
        Assert.Equal(["fake turn 1: heard", "fake turn 2: heard"], TextsOf("agent").Select(t => t[..(t.IndexOf("heard", StringComparison.Ordinal) + 5)]));
        Assert.Equal([1L, 5L], started.Select(t => t.UpTo));
    }

    [Fact]
    public async Task The_models_a_turn_reports_are_written_with_its_number()
    {
        var host = TestEngine.Conversations(Fake(new FakeReply { Say = "ok", Models = ["model-b"] }));
        host.Say(Settings, ConversationState.Human, "hello");

        await host.RunTurnAsync(Settings);

        var ran = Assert.Single(Log().OfType<TurnModelsReported>());
        Assert.Equal(1, ran.Turn);
        Assert.Equal(["model-b"], ran.Models);
    }

    [Fact]
    public async Task The_agents_usage_is_written_and_counted()
    {
        var host = TestEngine.Conversations(Fake(new FakeReply { Say = "ok", InputTokens = 100, OutputTokens = 20 }));
        host.Say(Settings, ConversationState.Human, "hello");

        await host.RunTurnAsync(Settings);

        Assert.Equal(["said:human", "started:1:fresh", "said:agent", "usage:1", "finished:1:ok"], Kinds(Log()));
        Assert.Equal(120, State().TokensUsed);
    }

    [Fact]
    public async Task Something_said_during_a_turn_gets_the_next_free_number_is_not_answered_by_that_turn_and_is_pending_for_the_next()
    {
        var host = TestEngine.Conversations(Fake(new FakeReply { When = "ask", Say = "ok", ToolCalls = [new FakeToolCall { Tool = "tool" }] }));
        var tools = new Talk.Tools(_ =>
        {
            host.Say(Settings, ConversationState.Human, "said during");
            return Task.FromResult("fine");
        });
        host.Say(Settings, ConversationState.Human, "ask");

        await host.RunTurnAsync(Settings, tools);

        Assert.Equal(["said:human", "started:1:fresh", "said:human", "said:agent", "said:agent", "finished:1:ok"], Kinds(Log()));
        Assert.Equal([1L, 2, 3, 4, 5, 6], Log().Select(e => e.Seq));
        Assert.Equal(["said during"], State().Pending.Select(l => l.Text));
        Assert.Equal(1, State().AnsweredUpTo);

        var next = Fake();
        await TestEngine.Conversations(next).RunTurnAsync(Settings);

        Assert.Equal("said during\n", next.Turns.Single().Message);
        Assert.Empty(State().Pending);
        Assert.Equal(3, Log().OfType<TurnStarted>().Last().UpTo);
    }

    [Fact]
    public async Task A_second_turn_while_one_holds_the_conversation_is_refused_as_busy_and_writes_nothing()
    {
        var host = TestEngine.Conversations(Fake(new FakeReply { Say = "ok", ToolCalls = [new FakeToolCall { Tool = "tool" }] }));
        var inside = new TaskCompletionSource();
        var release = new TaskCompletionSource();
        var tools = new Talk.Tools(async _ =>
        {
            inside.SetResult();
            await release.Task;
            return "fine";
        });
        host.Say(Settings, ConversationState.Human, "ask");
        var turn = Task.Run(() => host.RunTurnAsync(Settings, tools));
        await Talk.Within(inside.Task);
        host.Say(Settings, ConversationState.Human, "and another");
        var before = File.ReadAllBytes(LogPath);

        var other = TestEngine.Conversations(Fake());
        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => other.RunTurnAsync(Settings));

        Assert.Equal(SetupError.TaskBusy, refused.Error);
        Assert.StartsWith("This conversation's agent is already taking a turn", refused.Message);
        Assert.DoesNotContain("Task '", refused.Message);
        Assert.Equal(before, File.ReadAllBytes(LogPath));
        release.SetResult();
        Assert.True(await Talk.Within(turn));

        Assert.True(await other.RunTurnAsync(Settings));
        Assert.Empty(State().Pending);
    }

    [Fact]
    public async Task A_turn_cut_off_is_closed_as_failed_at_the_next_run_and_what_it_was_told_is_answered_then()
    {
        var host = TestEngine.Conversations(Fake());
        host.Say(Settings, ConversationState.Human, "unanswered");
        Append(new TurnStarted { Turn = 1, SessionId = Talk.Session, Fresh = true, UpTo = 1 });
        Assert.Equal(1, State().OpenTurn);

        var provider = Fake();
        Assert.True(await TestEngine.Conversations(provider).RunTurnAsync(Settings));

        var log = Log();
        Assert.Equal(["said:human", "started:1:fresh", "finished:1:failed", "started:2", "lost", "finished:2:failed", "started:3:fresh", "said:agent", "finished:3:ok"], Kinds(log));
        Assert.Contains("cut off", log.OfType<TurnFinished>().First().Problem);
        Assert.Empty(State().Pending);
        var again = provider.Turns.Last();
        Assert.True(again.First);
        Assert.DoesNotContain("has changed", again.Message);
        Assert.Equal(1, again.Message.Split(Standing).Length - 1);
    }

    [Fact]
    public async Task A_turn_cut_off_in_a_session_the_provider_still_holds_is_continued_and_the_provider_is_told_twice_the_second_time_with_a_warning()
    {
        Directory.CreateDirectory(Sessions);
        var told = $"{Standing}\n\nunanswered\n";
        File.WriteAllLines(Path.Combine(Sessions, Talk.Session + ".txt"), [told.ReplaceLineEndings(" ")]);
        var host = TestEngine.Conversations(Fake());
        host.Say(Settings, ConversationState.Human, "unanswered");
        Append(new TurnStarted { Turn = 1, SessionId = Talk.Session, Fresh = true, UpTo = 1 });

        var provider = Fake();
        await TestEngine.Conversations(provider).RunTurnAsync(Settings);

        Assert.Equal(["said:human", "started:1:fresh", "finished:1:failed", "started:2", "said:agent", "finished:2:ok"], Kinds(Log()));
        var turn = provider.Turns.Single();
        Assert.False(turn.First);
        Assert.Equal(Talk.Session, turn.SessionId);
        Assert.StartsWith("[Salon]\n  ", turn.Message);
        // Each stands for one of salon's two notes being there: the standing text changed, and the last turn was lost.
        Assert.Contains("has changed", turn.Message);
        Assert.Contains("failed or did not finish", turn.Message);
        Assert.EndsWith("\n\n[The user]\n  unanswered\n", turn.Message);
        var held = File.ReadAllLines(Path.Combine(Sessions, Talk.Session + ".txt"));
        Assert.Equal(2, held.Length);
        Assert.All(held, line => Assert.Contains("unanswered", line));
        Assert.DoesNotContain("did not finish", held[0]);
        Assert.Contains("failed or did not finish", held[1]);
        Assert.StartsWith("fake turn 2:", TextsOf("agent").Single());
    }

    [Fact]
    public async Task A_turn_cut_off_after_the_agent_spoke_leaves_what_it_said_and_still_answers_what_it_was_told()
    {
        var host = TestEngine.Conversations(Fake());
        host.Say(Settings, ConversationState.Human, "question");
        Append(new TurnStarted { Turn = 1, SessionId = Talk.Session, Fresh = true, UpTo = 1 }, new Said { From = ConversationState.Agent, Text = "half an answer" });

        await TestEngine.Conversations(Fake()).RunTurnAsync(Settings);

        Assert.Equal("half an answer", TextsOf("agent")[0]);
        Assert.Equal(2, TextsOf("agent").Length);
        Assert.Empty(State().Pending);
    }

    [Fact]
    public async Task A_lost_session_is_written_down_then_the_turn_is_given_again_to_a_fresh_one_seeded_from_the_log()
    {
        var host = TestEngine.Conversations(Fake());
        host.Say(Settings, ConversationState.Human, "first question");
        await host.RunTurnAsync(Settings);
        var old = State().SessionId!;
        File.Delete(Path.Combine(Sessions, old + ".txt"));
        host.Say(Settings, ConversationState.Human, "second question");

        var provider = Fake();
        Assert.True(await TestEngine.Conversations(provider).RunTurnAsync(Settings));

        Assert.Equal(
            ["said:human", "started:1:fresh", "said:agent", "finished:1:ok", "said:human", "started:2", "lost", "finished:2:failed", "started:3:fresh", "said:agent", "finished:3:ok"],
            Kinds(Log()));
        Assert.Equal(old, Log().OfType<SessionLost>().Single().SessionId);
        var fresh = Log().OfType<TurnStarted>().Last();
        Assert.NotEqual(old, fresh.SessionId);
        Assert.Equal(fresh.SessionId, State().SessionId);
        Assert.Equal([false, true], provider.Turns.Select(t => t.First));
        Assert.Equal([old, fresh.SessionId], provider.Turns.Select(t => t.SessionId));
        var message = provider.Turns[1].Message;
        Assert.StartsWith(Standing, message);
        Assert.Contains("What was said before", message);
        Assert.Contains("The user:\n  first question", message);
        Assert.EndsWith("## Now\n\nsecond question\n", message);
        Assert.Empty(State().Pending);
        Assert.Equal(3, State().Turns);

        // The conversation goes on in the new session.
        host.Say(Settings, ConversationState.Human, "third question");
        var next = Fake();
        await TestEngine.Conversations(next).RunTurnAsync(Settings);

        var turn = next.Turns.Single();
        Assert.False(turn.First);
        Assert.Equal(fresh.SessionId, turn.SessionId);
        Assert.Equal("third question\n", turn.Message);
        Assert.StartsWith("fake turn 2:", TextsOf("agent").Last());
        Assert.Single(Log().OfType<SessionLost>());
    }

    [Fact]
    public async Task A_provider_that_keeps_losing_the_session_is_given_the_turn_twice_and_no_more_in_one_run()
    {
        var provider = new Talk.Scripted(_ => Talk.Events(new AgentSessionLost(), new AgentFinished("gone", Succeeded: false)));
        var host = TestEngine.Conversations(provider);
        host.Say(Settings, ConversationState.Human, "hello");

        Assert.True(await host.RunTurnAsync(Settings));

        Assert.Equal(2, provider.Turns.Count);
        Assert.Equal(["said:human", "started:1:fresh", "lost", "finished:1:failed", "started:2:fresh", "lost", "finished:2:failed"], Kinds(Log()));
        Assert.Equal(["hello"], State().Pending.Select(l => l.Text));
        Assert.True(await host.RunTurnAsync(Settings));
        Assert.Equal(4, provider.Turns.Count);
        // One try of each run: the first failure of each is given again at once.
        Assert.Equal(2, State().FailedTries.Count);
    }

    [Fact]
    public async Task A_provider_that_throws_ends_the_turn_as_failed_with_the_message_and_leaves_the_messages_pending()
    {
        var provider = new Talk.Scripted(_ => Talk.Throwing("part of an answer", new InvalidOperationException("the harness fell over")));
        var host = TestEngine.Conversations(provider);
        host.Say(Settings, ConversationState.Human, "hello");

        Assert.True(await host.RunTurnAsync(Settings));

        Assert.Equal(["said:human", "started:1:fresh", "said:agent", "finished:1:failed"], Kinds(Log()));
        Assert.Equal("the harness fell over", Log().OfType<TurnFinished>().Single().Problem);
        Assert.Equal(["hello"], State().Pending.Select(l => l.Text));
        Assert.Equal("the harness fell over", State().LastProblem);
        Assert.Null(State().OpenTurn);
        Assert.Equal(State().SessionId, Log().OfType<TurnStarted>().Single().SessionId);
        Assert.Single(provider.Turns);
    }

    [Fact]
    public async Task A_failed_turn_is_answered_by_the_next_run_with_the_same_messages()
    {
        var calls = 0;
        var provider = new Talk.Scripted(_ => ++calls == 1
            ? Talk.Events(new AgentFinished("no", Succeeded: false))
            : Talk.Events(new AgentText("fine"), new AgentFinished("", Succeeded: true)));
        var host = TestEngine.Conversations(provider);
        host.Say(Settings, ConversationState.Human, "hello");

        await host.RunTurnAsync(Settings);
        Assert.Equal("no", State().LastProblem);
        host.Say(Settings, ConversationState.Human, "more");
        await host.RunTurnAsync(Settings);

        Assert.Empty(State().Pending);
        Assert.Null(State().LastProblem);
        Assert.StartsWith("[Salon]\n  ", provider.Turns[1].Message);
        Assert.Contains("failed or did not finish", provider.Turns[1].Message);
        Assert.DoesNotContain("has changed", provider.Turns[1].Message);
        Assert.EndsWith("[The user]\n  hello\n\n[The user]\n  more\n", provider.Turns[1].Message);
        Assert.False(provider.Turns[1].First);
    }

    [Fact]
    public async Task A_finish_never_sent_still_ends_the_turn_as_failed()
    {
        var provider = new Talk.Scripted(_ => Talk.Events(new AgentText("hm")));
        var host = TestEngine.Conversations(provider);
        host.Say(Settings, ConversationState.Human, "hello");

        await host.RunTurnAsync(Settings);

        var finished = Assert.Single(Log().OfType<TurnFinished>());
        Assert.False(finished.Succeeded);
        Assert.NotEmpty(finished.Problem);
        Assert.Equal(["hello"], State().Pending.Select(l => l.Text));
    }

    [Fact]
    public async Task A_cancelled_turn_is_closed_as_failed_and_the_next_run_loses_nothing()
    {
        var provider = new Talk.Scripted(_ => Talk.Throwing("x", new OperationCanceledException()));
        var host = TestEngine.Conversations(provider);
        host.Say(Settings, ConversationState.Human, "hello");

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => host.RunTurnAsync(Settings));

        Assert.Null(State().OpenTurn);
        Assert.False(Assert.Single(Log().OfType<TurnFinished>()).Succeeded);
        Assert.Equal(["hello"], State().Pending.Select(l => l.Text));
        var next = Fake();
        Assert.True(await TestEngine.Conversations(next).RunTurnAsync(Settings));
        Assert.Empty(State().Pending);
        Assert.Null(State().OpenTurn);
        Assert.Equal("failed", Kinds(Log()).First(k => k.StartsWith("finished", StringComparison.Ordinal)).Split(':')[2]);
    }

    [Fact]
    public async Task A_provider_without_resume_or_without_conversations_is_refused_before_anything_is_written()
    {
        foreach (IAgentProvider provider in new IAgentProvider[] { new Talk.Scripted(_ => Talk.Events(), ProviderCapabilities.None), new Talk.WithoutConversations() })
        {
            var host = TestEngine.Conversations(provider);
            host.Say(Settings, ConversationState.Human, "hello");
            var before = File.ReadAllBytes(LogPath);

            var refused = await Assert.ThrowsAsync<SalonSetupException>(() => host.RunTurnAsync(Settings));

            Assert.Equal(SetupError.ConfigInvalid, refused.Error);
            Assert.Equal(before, File.ReadAllBytes(LogPath));
            File.Delete(LogPath);
        }
    }

    [Fact]
    public async Task A_provider_without_conversations_is_refused_with_the_registered_ones_that_have_them_and_a_cut_off_turn_is_left_as_it_was()
    {
        var host = TestEngine.Conversations(new Talk.WithoutConversations(), thatHold: ["claude-code", "fake"]);
        host.Say(Settings, ConversationState.Human, "hello");
        Append(new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, UpTo = 1, Provider = "plain" });
        var before = File.ReadAllBytes(LogPath);

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => host.RunTurnAsync(Settings));

        Assert.Contains("'plain' cannot hold a conversation", refused.Message);
        Assert.Contains("claude-code, fake", refused.Message);
        Assert.Equal(before, File.ReadAllBytes(LogPath));
    }

    [Fact]
    public async Task A_session_is_not_given_to_another_provider_when_the_role_moves_and_a_new_one_begins_there()
    {
        var first = new Talk.Scripted(_ => Talk.Events(new AgentText("one"), new AgentFinished("", true)), name: "a");
        var second = new Talk.Scripted(_ => Talk.Events(new AgentText("two"), new AgentFinished("", true)), name: "b");
        var host = TestEngine.Conversations(first);
        host.Say(Settings, ConversationState.Human, "first question");
        await host.RunTurnAsync(Settings);
        var old = State().SessionId!;
        host.Say(Settings, ConversationState.Human, "second question");

        await TestEngine.Conversations(second).RunTurnAsync(Settings);

        var turn = second.Turns.Single();
        Assert.True(turn.First);
        Assert.NotEqual(old, turn.SessionId);
        Assert.Contains("first question", turn.Message);
        var lost = Log().OfType<SessionLost>().Single();
        Assert.Equal((old, "b"), (lost.SessionId, lost.MovedTo));
        Assert.Equal(turn.SessionId, State().SessionId);

        host.Say(Settings, ConversationState.Human, "third question");
        await TestEngine.Conversations(second).RunTurnAsync(Settings);

        Assert.Equal([true, false], second.Turns.Select(t => t.First));
        Assert.Single(Log().OfType<SessionLost>());
    }

    [Fact]
    public async Task A_session_whose_turns_name_no_provider_goes_on_under_whichever_provider_the_role_has()
    {
        var older = new Talk.Scripted(_ => Talk.Events(new AgentText("one"), new AgentFinished("", true)), name: "");
        var host = TestEngine.Conversations(older);
        host.Say(Settings, ConversationState.Human, "first question");
        await host.RunTurnAsync(Settings);
        var kept = State().SessionId!;
        host.Say(Settings, ConversationState.Human, "second question");
        var current = new Talk.Scripted(_ => Talk.Events(new AgentText("two"), new AgentFinished("", true)), name: "b");

        await TestEngine.Conversations(current).RunTurnAsync(Settings);

        var turn = current.Turns.Single();
        Assert.False(turn.First);
        Assert.Equal(kept, turn.SessionId);
        Assert.Empty(Log().OfType<SessionLost>());
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("Human")]
    public void Only_the_person_and_salon_say_things_to_the_agent_and_nothing_is_written_otherwise(string from)
    {
        var host = TestEngine.Conversations(Fake());

        Assert.Throws<ArgumentException>(() => host.Say(Settings, from, "x"));
        Assert.Empty(Log());
    }

    [Fact]
    public void The_person_and_salon_may_say_things_and_each_is_its_own_line()
    {
        var host = TestEngine.Conversations(Fake());

        host.Say(Settings, ConversationState.Human, "a");
        host.Say(Settings, ConversationState.Salon, "b");

        Assert.Equal([("human", "a"), ("salon", "b")], State().Lines.Select(l => (l.From, l.Text)));
    }

    [Fact]
    public async Task Numbers_are_strictly_increasing_with_none_twice_even_with_things_said_from_several_threads_during_a_turn()
    {
        var host = TestEngine.Conversations(Fake(new FakeReply { Say = "ok", ToolCalls = [new FakeToolCall { Tool = "tool" }] }));
        var inside = new TaskCompletionSource();
        var release = new TaskCompletionSource();
        var tools = new Talk.Tools(async _ =>
        {
            inside.SetResult();
            await release.Task;
            return "fine";
        });
        host.Say(Settings, ConversationState.Human, "ask");
        var turn = Task.Run(() => host.RunTurnAsync(Settings, tools));
        await Talk.Within(inside.Task);

        const int Threads = 4;
        const int Each = 60;
        var speakers = Enumerable.Range(0, Threads).Select(t => Task.Run(() =>
        {
            for (var i = 0; i < Each; i++)
            {
                host.Say(Settings, i % 2 == 0 ? ConversationState.Human : ConversationState.Salon, $"t{t}-{i}");
                if (t == 0 && i == 5)
                {
                    release.TrySetResult();
                }
            }
        })).ToList();
        await Talk.Within(Task.WhenAll(speakers));
        release.TrySetResult();
        await Talk.Within(turn);

        var seqs = Log().Select(e => e.Seq).ToList();
        Assert.Equal(Enumerable.Range(1, seqs.Count).Select(i => (long)i), seqs);
        var said = Log().OfType<Said>().Select(s => s.Text).ToList();
        Assert.Equal(Threads * Each, said.Count(t => t.StartsWith('t')));
        Assert.Equal(said.Count, said.Distinct().Count());
        Assert.Equal(Threads * Each, State().Pending.Count());
        Assert.Single(Log().OfType<TurnFinished>());
    }

    [Fact]
    public async Task The_log_can_be_read_while_things_are_being_said_without_an_error()
    {
        var host = TestEngine.Conversations(Fake());
        host.Say(Settings, ConversationState.Human, "seed");
        var stop = false;
        var errors = new List<Exception>();
        var reader = Task.Run(() =>
        {
            while (!Volatile.Read(ref stop))
            {
                try
                {
                    ConversationHost.Read(Conversation);
                }
                catch (Exception e)
                {
                    errors.Add(e);
                }
            }
        });

        for (var i = 0; i < 150; i++)
        {
            host.Say(Settings, ConversationState.Human, $"line {i}");
        }

        Volatile.Write(ref stop, true);
        await reader;

        Assert.Empty(errors.Select(e => e.GetType().Name + ": " + e.Message).Distinct());
    }

    [Fact]
    public async Task The_log_can_be_read_by_a_turn_while_things_are_said_from_another_thread_without_an_error()
    {
        var provider = Fake();
        var host = TestEngine.Conversations(provider);
        var stop = false;
        var speaker = Task.Run(() =>
        {
            for (var i = 0; !Volatile.Read(ref stop) && i < 400; i++)
            {
                host.Say(Settings, ConversationState.Human, $"line {i}");
            }
        });

        var ran = 0;
        var errors = new List<string>();
        while (!speaker.IsCompleted)
        {
            try
            {
                if (await host.RunTurnAsync(Settings))
                {
                    ran++;
                }
            }
            catch (Exception e)
            {
                errors.Add(e.GetType().Name + ": " + e.Message);
            }
        }

        Volatile.Write(ref stop, true);
        await speaker;
        Assert.Empty(errors.Distinct());
        Assert.True(ran > 0);
        var seqs = Log().Select(e => e.Seq).ToList();
        Assert.Equal(Enumerable.Range(1, seqs.Count).Select(i => (long)i), seqs);
    }

    [Fact]
    public void A_final_line_cut_short_by_a_crash_mid_append_is_ignored_and_the_next_event_repairs_the_log()
    {
        var host = TestEngine.Conversations(Fake());
        host.Say(Settings, ConversationState.Human, "one");
        File.AppendAllText(LogPath, "{\"type\":\"said\",\"seq\":2,\"from\":\"human\",\"te");
        Assert.Equal(["one"], State().Lines.Select(l => l.Text));

        host.Say(Settings, ConversationState.Human, "two");

        Assert.Equal([("human", "one"), ("human", "two")], State().Lines.Select(l => (l.From, l.Text)));
        Assert.Equal([1L, 2], Log().Select(e => e.Seq));
        Assert.All(File.ReadAllLines(LogPath), line => SalonJson.ParseEvent(line));
    }

    [Fact]
    public void A_last_line_that_was_whole_but_for_its_newline_is_kept_by_the_next_event()
    {
        var host = TestEngine.Conversations(Fake());
        host.Say(Settings, ConversationState.Human, "one");
        var whole = SalonJson.SerializeEvent(new Said { From = ConversationState.Human, Text = "two", Seq = 2 });
        File.AppendAllText(LogPath, whole);

        host.Say(Settings, ConversationState.Human, "three");

        Assert.Equal(["one", "two", "three"], State().Lines.Select(l => l.Text));
        Assert.Equal([1L, 2, 3], Log().Select(e => e.Seq));
    }

    [Fact]
    public async Task Nothing_is_written_outside_the_conversations_folder_and_the_provider_sessions_and_only_the_log_and_its_locks_are_in_it()
    {
        var provider = Fake(new FakeReply { Say = "ok", InputTokens = 5, OutputTokens = 5 });
        var host = TestEngine.Conversations(provider);
        host.Say(Settings, ConversationState.Human, "hello");
        await host.RunTurnAsync(Settings);
        File.Delete(Directory.GetFiles(Sessions).Single());
        host.Say(Settings, ConversationState.Salon, "again");
        await host.RunTurnAsync(Settings);

        var outside = Directory.EnumerateFileSystemEntries(_root, "*", SearchOption.AllDirectories)
            .Select(p => Path.GetRelativePath(_root, p))
            .Where(p => !p.StartsWith("conversation", StringComparison.Ordinal) && !p.StartsWith("sessions", StringComparison.Ordinal))
            .ToList();
        Assert.Equal(["work"], outside);
        Assert.Empty(Directory.EnumerateFileSystemEntries(Work));
        Assert.Equal(
            [ConversationHost.LogFile, "log.lock", TaskLock.LockFile],
            Directory.GetFileSystemEntries(Conversation).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task The_lock_is_let_go_after_a_turn_whether_it_succeeded_or_threw()
    {
        var throwing = TestEngine.Conversations(new Talk.Scripted(_ => Talk.Throwing("x", new InvalidOperationException("boom"))));
        throwing.Say(Settings, ConversationState.Human, "hello");

        await throwing.RunTurnAsync(Settings);
        using (TaskLock.Take(Conversation, "probe"))
        {
        }

        Assert.True(await TestEngine.Conversations(Fake()).RunTurnAsync(Settings));
    }

    [Fact]
    public async Task The_tools_are_registered_with_a_server_for_the_turn_and_taken_down_after_when_the_provider_accepts_a_server()
    {
        var server = new RecordingServer();
        var provider = new Talk.Scripted(request => Talk.Events(new AgentText(request.ToolEndpoint is null ? "no endpoint" : "endpoint"), new AgentFinished("", true)), ProviderCapabilities.Resume | ProviderCapabilities.AcceptsToolServer);
        var host = TestEngine.Conversations(provider, toolServer: server);
        host.Say(Settings, ConversationState.Human, "hello");

        await host.RunTurnAsync(Settings, new Talk.Tools(_ => Task.FromResult("x")));

        Assert.Equal(1, server.Registered);
        Assert.Equal(1, server.Unregistered);
        Assert.Equal(["endpoint"], TextsOf("agent"));
        Assert.NotNull(provider.Turns.Single().Tools);
    }

    [Fact]
    public async Task Without_tools_or_without_the_capability_no_server_is_used_and_a_registered_endpoint_is_still_taken_down_when_the_turn_throws()
    {
        var server = new RecordingServer();
        var accepting = ProviderCapabilities.Resume | ProviderCapabilities.AcceptsToolServer;
        var host = TestEngine.Conversations(new Talk.Scripted(_ => Talk.Events(new AgentFinished("", true)), accepting), toolServer: server);
        host.Say(Settings, ConversationState.Human, "hello");
        await host.RunTurnAsync(Settings);
        Assert.Equal(0, server.Registered);

        var plain = TestEngine.Conversations(new Talk.Scripted(_ => Talk.Events(new AgentFinished("", true))), toolServer: server);
        plain.Say(Settings, ConversationState.Human, "again");
        await plain.RunTurnAsync(Settings, new Talk.Tools(_ => Task.FromResult("x")));
        Assert.Equal(0, server.Registered);

        var throwing = TestEngine.Conversations(new Talk.Scripted(_ => Talk.Throwing("x", new InvalidOperationException("boom")), accepting), toolServer: server);
        throwing.Say(Settings, ConversationState.Human, "third");
        await throwing.RunTurnAsync(Settings, new Talk.Tools(_ => Task.FromResult("x")));
        Assert.Equal((1, 1), (server.Registered, server.Unregistered));
    }

    private sealed class RecordingServer : IToolServer
    {
        public int Registered { get; private set; }

        public int Unregistered { get; private set; }

        public ToolEndpoint Register(IStepTools tools)
        {
            Registered++;
            return new ToolEndpoint(new Uri("http://127.0.0.1:1/mcp"), "t");
        }

        public void Unregister(ToolEndpoint endpoint) => Unregistered++;
    }
}
