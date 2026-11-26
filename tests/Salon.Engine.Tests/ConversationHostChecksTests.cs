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

    [Fact]
    public async Task The_provider_is_given_the_conversations_own_folder_as_home_and_the_working_directory_to_read_and_the_compression_size()
    {
        var provider = new Talk.Scripted(_ => Talk.Events(new AgentFinished("", true)));
        var host = new ConversationHost(provider);
        var settings = Settings with { CompressAt = 250_000 };
        host.Say(settings, ConversationState.Human, "hello");

        await host.RunTurnAsync(settings);

        var request = provider.Turns.Single();
        Assert.Equal(Conversation, request.HomeDirectory);
        Assert.Equal(Work, request.WorkingDirectory);
        Assert.Equal(250_000, request.CompressAt);
    }

    [Fact]
    public async Task Without_a_compression_size_the_provider_is_given_none()
    {
        var provider = new Talk.Scripted(_ => Talk.Events(new AgentFinished("", true)));
        var host = new ConversationHost(provider);
        host.Say(Settings, ConversationState.Human, "hello");

        await host.RunTurnAsync(Settings);

        Assert.Null(provider.Turns.Single().CompressAt);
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
        var host = new ConversationHost(provider);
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
    public async Task A_second_turn_at_once_is_refused_with_a_message_about_the_conversation()
    {
        var inside = new TaskCompletionSource();
        var release = new TaskCompletionSource();
        var tools = new Talk.Tools(async _ =>
        {
            inside.SetResult();
            await release.Task;
            return "fine";
        });
        var host = new ConversationHost(new FakeProvider(new FakeScript { Replies = [new FakeReply { Say = "ok", ToolCalls = [new FakeToolCall { Tool = "tool" }] }] }));
        host.Say(Settings, ConversationState.Human, "ask");
        var turn = Task.Run(() => host.RunTurnAsync(Settings, tools));
        await Talk.Within(inside.Task);

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => new ConversationHost(Fake()).RunTurnAsync(Settings));

        Assert.Equal(SetupError.TaskBusy, refused.Error);
        Assert.StartsWith("This conversation's agent is already taking a turn", refused.Message);
        Assert.DoesNotContain("Task '", refused.Message);
        release.SetResult();
        await Talk.Within(turn);
    }

    [Fact]
    [Trait("Cost", "ten seconds")]
    public void An_append_that_cannot_get_the_log_lock_in_time_is_refused_as_busy()
    {
        var host = new ConversationHost(Fake());
        host.Say(Settings, ConversationState.Human, "one");
        var before = File.ReadAllBytes(LogPath);
        using var held = new FileStream(Path.Combine(Conversation, "log.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

        var clock = Stopwatch.StartNew();
        var refused = Assert.Throws<SalonSetupException>(() => host.Say(Settings, ConversationState.Human, "two"));
        clock.Stop();

        Assert.Equal(SetupError.TaskBusy, refused.Error);
        Assert.Contains("held by another process", refused.Message);
        Assert.InRange(clock.Elapsed, ConversationHost.LogWait - TimeSpan.FromSeconds(1), ConversationHost.LogWait + TimeSpan.FromSeconds(8));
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

        Assert.Equal([new AgentFinished("the fake already holds a session of this id", Succeeded: false)], events);
        Assert.Equal(["earlier"], File.ReadAllLines(file));
    }

    public static TheoryData<string> CutOffs() => new() { "no-session-file", "session-file", "failed-fresh", "cut-off-after-lost", "second-cut-off" };

    [Theory]
    [MemberData(nameof(CutOffs))]
    public async Task After_any_cut_off_the_next_run_resumes_the_recorded_id_or_begins_a_new_id_and_never_begins_an_id_used_before(string scenario)
    {
        var host = new ConversationHost(Fake());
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
        Assert.True(await new ConversationHost(provider).RunTurnAsync(Settings));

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

public class StylesheetTests
{
    private static string Css()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "src", "Salon.UI", "wwwroot", "salon.css")))
        {
            dir = dir.Parent;
        }

        return System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(Path.Combine(dir!.FullName, "src", "Salon.UI", "wwwroot", "salon.css")), @"/\*.*?\*/", "", System.Text.RegularExpressions.RegexOptions.Singleline);
    }

    [Theory]
    [InlineData(".column-head h2")]
    [InlineData(".task-head h1")]
    [InlineData(".what")]
    [InlineData(".column-crumbs li")]
    [InlineData(".waiting-list li")]
    [InlineData(".bar-list button")]
    [InlineData(".mark .label")]
    public void Every_place_a_name_is_drawn_isolates_it_for_direction(string selector)
    {
        var rule = System.Text.RegularExpressions.Regex.Matches(Css(), @"([^{}]+)\{([^}]*)\}")
            .Select(m => (Selectors: m.Groups[1].Value.Split(',').Select(s => s.Trim()), Body: m.Groups[2].Value))
            .Where(r => r.Selectors.Contains(selector) && r.Body.Contains("unicode-bidi: isolate"));

        Assert.NotEmpty(rule);
    }
}
