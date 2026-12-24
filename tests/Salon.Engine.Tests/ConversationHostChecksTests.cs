using System.Diagnostics;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public sealed class ConversationHostChecksTests : IDisposable
{
    private const string Standing = "You are the desk. Be brief.";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "salon-tests", Guid.NewGuid().ToString("N")[..12]);

    public ConversationHostChecksTests()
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

    private FakeProvider Fake() => new(new FakeScript { Sessions = Sessions });

    private IReadOnlyList<TaskEvent> Log() => new EventStore(LogPath).ReadAll();

    private void Append(params TaskEvent[] events)
    {
        var store = new EventStore(LogPath);
        var seq = Log().Count;
        foreach (var e in events)
        {
            store.Append(e with { Seq = ++seq, At = DateTimeOffset.UnixEpoch.AddSeconds(seq) });
        }
    }

    private Task<bool> GiveTurn(Talk.Scripted provider, bool human, string? cause, string? subject)
    {
        var host = TestEngine.Conversations(provider);
        if (human)
        {
            host.Say(Settings, ConversationState.Human, "hello");
        }

        return host.RunTurnAsync(Settings, first: () => host.Say(Settings, ConversationState.Salon, "Told."), wakes: () => true, needsAct: () => cause, subject: () => subject);
    }

    [Fact]
    public async Task A_turn_with_a_cause_and_a_subject_writes_both_and_one_on_the_persons_words_writes_neither()
    {
        await GiveTurn(new Talk.Scripted(_ => Talk.Events(new AgentFinished("", true))), human: false, ActCauses.Escalation, "SAL-TK-7");
        await GiveTurn(new Talk.Scripted(_ => Talk.Events(new AgentFinished("", true))), human: true, ActCauses.Escalation, "SAL-TK-7");

        var turns = Log().OfType<TurnStarted>().ToList();
        Assert.Equal((ActCauses.Escalation, "SAL-TK-7"), (turns[0].Cause, turns[0].Subject));
        Assert.Equal(ActCauses.Nudge, turns[1].Cause);
        Assert.Equal("SAL-TK-7", turns[1].Subject);
        Assert.Null(turns[^1].Cause);
        Assert.Null(turns[^1].Subject);
    }

    [Fact]
    public async Task A_turn_with_a_subject_and_no_cause_that_ends_with_no_act_is_not_warned_where_an_escalation_turn_is()
    {
        await GiveTurn(new Talk.Scripted(_ => Talk.Events(new AgentText("Seen."), new AgentFinished("", true))), human: false, cause: null, "SAL-PL-3");

        Assert.Empty(Log().OfType<ActNudged>());
        Assert.Single(Log().OfType<TurnStarted>());

        await GiveTurn(new Talk.Scripted(_ => Talk.Events(new AgentText("Seen."), new AgentFinished("", true))), human: false, ActCauses.Escalation, "SAL-PL-3");

        Assert.Single(Log().OfType<ActNudged>());
    }

    [Fact]
    public async Task The_provider_is_given_the_conversations_own_folder_as_home_and_the_working_directory_to_read_and_the_compression_size()
    {
        var provider = new Talk.Scripted(_ => Talk.Events(new AgentFinished("", true)));
        var host = TestEngine.Conversations(provider);
        var settings = Settings with { CompressAt = 250_000 };
        host.Say(settings, ConversationState.Human, "hello");

        await host.RunTurnAsync(settings);

        var request = provider.Turns.Single();
        Assert.Equal(Conversation, request.HomeDirectory);
        Assert.Equal(Work, request.WorkingDirectory);
        Assert.Equal(250_000, request.CompressAt);

        // Without a compression size the provider is given none.
        host.Say(Settings, ConversationState.Human, "again");
        await host.RunTurnAsync(Settings);
        Assert.Null(provider.Turns[1].CompressAt);
    }

    [Fact]
    public async Task Tool_calls_and_compressions_of_a_turn_are_in_the_log_in_order_with_the_turn_number()
    {
        var provider = new Talk.Scripted(_ => Talk.Events(
            new AgentToolCall("Read", "{\"file\":\"a.txt\"}"),
            new AgentText("looked"),
            new AgentSessionCompressed(CompressionTrigger.Requested, 150_000),
            new AgentToolCall("Grep", "x"),
            new AgentSessionCompressed(CompressionTrigger.Auto, 200_000),
            new AgentFinished("", true)));
        var host = TestEngine.Conversations(provider);
        host.Say(Settings, ConversationState.Human, "go");

        await host.RunTurnAsync(Settings);

        var log = Log();
        Assert.Equal(
            ["Said", "TurnStarted", "TurnToolCall", "Said", "TurnCompressed", "TurnToolCall", "TurnCompressed", "TurnFinished"],
            log.Select(e => e.GetType().Name));
        var calls = log.OfType<TurnToolCall>().ToList();
        Assert.Equal([("Read", "{\"file\":\"a.txt\"}", 1), ("Grep", "x", 1)], calls.Select(c => (c.Name, c.Input, c.Turn)));
        var compressed = log.OfType<TurnCompressed>().ToList();
        Assert.Equal([(150_000L, true, 1), (200_000L, false, 1)], compressed.Select(c => (c.TokensBefore, c.Requested, c.Turn)));
        Assert.Equal(2, ConversationHost.Read(Conversation).Compressions);
        Assert.Equal(log.Select(e => e.Seq).Order(), log.Select(e => e.Seq));
    }

    [Fact]
    public async Task The_turn_after_a_compression_is_given_the_standing_text_again_and_the_one_after_that_is_not()
    {
        var turns = 0;
        var provider = new Talk.Scripted(_ => ++turns == 1
            ? Talk.Events(new AgentSessionCompressed(CompressionTrigger.Auto, 200_000), new AgentText("one"), new AgentFinished("", true))
            : Talk.Events(new AgentText("more"), new AgentFinished("", true)));
        var host = TestEngine.Conversations(provider);

        foreach (var said in (string[])["first", "second", "third"])
        {
            host.Say(Settings, ConversationState.Human, said);
            await host.RunTurnAsync(Settings);
        }

        Assert.Equal(3, provider.Turns.Count);
        Assert.StartsWith("[Salon]\n  ", provider.Turns[1].Message);
        Assert.Contains(Standing, provider.Turns[1].Message);
        Assert.EndsWith("\n\n[The user]\n  second\n", provider.Turns[1].Message);
        Assert.False(provider.Turns[1].First);
        Assert.Equal("third\n", provider.Turns[2].Message);
    }

    [Fact]
    public async Task The_size_a_provider_gives_is_kept_with_the_turns_usage_and_the_aside_is_told_at_the_turn_after()
    {
        var provider = new Talk.Scripted(_ => Talk.Events(new AgentText("ok"), new AgentUsage(10, 2, 0, SessionTokens: 4321), new AgentFinished("", true)));
        var host = TestEngine.Conversations(provider);
        var settings = Settings with { Aside = state => state.SessionTokens > 0 ? $"it holds {state.SessionTokens}" : null };

        host.Say(settings, ConversationState.Human, "first");
        await host.RunTurnAsync(settings);
        host.Say(settings, ConversationState.Human, "second");
        await host.RunTurnAsync(settings);

        Assert.Equal(4321, Log().OfType<TurnUsage>().First().SessionTokens);
        Assert.DoesNotContain("it holds", provider.Turns[0].Message);
        Assert.Equal("[Salon]\n  it holds 4321\n\n[The user]\n  second\n", provider.Turns[1].Message);
    }

    [Fact]
    [Trait("Tier", "process")]
    public void An_append_that_cannot_get_the_log_lock_in_time_is_refused_as_busy()
    {
        var host = TestEngine.Conversations(Fake());
        host.Say(Settings, ConversationState.Human, "one");
        var before = File.ReadAllBytes(LogPath);
        using var held = new FileStream(Path.Combine(Conversation, "log.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

        var clock = Stopwatch.StartNew();
        var refused = Assert.Throws<SalonSetupException>(() => host.Say(Settings, ConversationState.Human, "two"));
        clock.Stop();

        Assert.Equal(SetupError.TaskBusy, refused.Error);
        Assert.Contains("held by another process", refused.Message);
        Assert.InRange(clock.Elapsed, ConversationHost.LogWait - TimeSpan.FromSeconds(1), ConversationHost.LogWait * 6);
        held.Dispose();
        Assert.Equal(before, File.ReadAllBytes(LogPath));
        host.Say(Settings, ConversationState.Human, "three");
        Assert.Equal(["one", "three"], Log().OfType<Said>().Select(s => s.Text));
    }

    [Fact]
    public async Task A_fake_first_turn_for_a_session_already_held_fails_without_saying_the_session_is_lost()
    {
        Directory.CreateDirectory(Sessions);
        var file = Path.Combine(Sessions, Talk.Session + ".txt");
        File.WriteAllLines(file, ["earlier"]);

        var events = await Talk.Run(Fake(), Talk.Turn(Talk.Session, first: true, "again"));

        Assert.Equal([new AgentFinished("the fake already holds a session of this id", Succeeded: false, NoAnswer: true)], events);
        Assert.Equal(["earlier"], File.ReadAllLines(file));
    }

    public static TheoryData<string> CutOffs() => new() { "no-session-file", "session-file", "failed-fresh", "cut-off-after-lost", "second-cut-off" };

    [Theory]
    [MemberData(nameof(CutOffs))]
    public async Task After_any_cut_off_the_next_run_resumes_the_recorded_id_or_begins_a_new_id_and_never_begins_an_id_used_before(string scenario)
    {
        var host = TestEngine.Conversations(Fake());
        host.Say(Settings, ConversationState.Human, "unanswered");
        var id = Guid.NewGuid().ToString();
        Directory.CreateDirectory(Sessions);
        switch (scenario)
        {
            case "no-session-file":
                Append(new TurnStarted { Turn = 1, SessionId = id, Fresh = true, UpTo = 1 });
                break;
            case "session-file":
                File.WriteAllLines(Path.Combine(Sessions, id + ".txt"), ["told"]);
                Append(new TurnStarted { Turn = 1, SessionId = id, Fresh = true, UpTo = 1 });
                break;
            case "failed-fresh":
                File.WriteAllLines(Path.Combine(Sessions, id + ".txt"), ["told"]);
                Append(new TurnStarted { Turn = 1, SessionId = id, Fresh = true, UpTo = 1 }, new TurnFinished { Turn = 1, Succeeded = false, Problem = "x" });
                break;
            case "cut-off-after-lost":
                Append(
                    new TurnStarted { Turn = 1, SessionId = id, Fresh = true, UpTo = 1 },
                    new SessionLost { SessionId = id },
                    new TurnFinished { Turn = 1, Succeeded = false, Problem = "lost" },
                    new TurnStarted { Turn = 2, SessionId = Guid.NewGuid().ToString(), Fresh = true, UpTo = 1 });
                break;
            case "second-cut-off":
                File.WriteAllLines(Path.Combine(Sessions, id + ".txt"), ["told"]);
                Append(
                    new TurnStarted { Turn = 1, SessionId = id, Fresh = true, UpTo = 1 },
                    new TurnFinished { Turn = 1, Succeeded = false, Problem = "x" },
                    new TurnStarted { Turn = 2, SessionId = id, Fresh = false, UpTo = 1 });
                break;
        }

        var used = Log().OfType<TurnStarted>().Select(t => t.SessionId).ToHashSet();
        var recorded = ConversationState.Fold(Log()).SessionId;
        var provider = Fake();
        Assert.True(await TestEngine.Conversations(provider).RunTurnAsync(Settings));

        Assert.NotEmpty(provider.Turns);
        var seen = new HashSet<string>(used);
        foreach (var request in provider.Turns)
        {
            if (request.First)
            {
                Assert.DoesNotContain(request.SessionId, seen);
            }
            else
            {
                Assert.Contains(request.SessionId, seen);
            }

            seen.Add(request.SessionId);
        }

        Assert.Equal(recorded is null, provider.Turns[0].First);
        if (recorded is not null)
        {
            Assert.Equal(recorded, provider.Turns[0].SessionId);
        }

        Assert.Empty(ConversationHost.Read(Conversation).Pending);
        Assert.True(Log().OfType<TurnFinished>().Last().Succeeded);
    }
}
