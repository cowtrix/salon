using System.Runtime.CompilerServices;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

internal static class Talk
{
    public const string Session = "6f1c2f3e-4b5a-4c6d-8e7f-0123456789ab";

    public static TurnRequest Turn(string session, bool first, string message = "hello", IStepTools? tools = null) => new()
    {
        SessionId = session,
        First = first,
        Message = message,
        Model = "model-a",
        WorkingDirectory = Path.GetTempPath(),
        HomeDirectory = Path.GetTempPath(),
        Tools = tools,
    };

    public static async Task<List<AgentEvent>> Run(IConversationProvider provider, TurnRequest request)
    {
        var events = new List<AgentEvent>();
        await foreach (var e in provider.RunTurnAsync(request, CancellationToken.None))
        {
            events.Add(e);
        }

        return events;
    }

    public static Task<T> Within<T>(Task<T> task) => task.WaitAsync(TimeSpan.FromSeconds(30));

    public static async Task Within(Task task) => await task.WaitAsync(TimeSpan.FromSeconds(30));

    public sealed class Tools(Func<string, Task<string>> call, params string[] names) : IStepTools
    {
        public IReadOnlyList<string> Names { get; } = names.Length == 0 ? ["tool"] : names;

        public List<string> Calls { get; } = [];

        public async Task<ToolCallResult> CallAsync(string tool, IReadOnlyList<string> select, CancellationToken cancellationToken)
        {
            Calls.Add(tool);
            return new ToolCallResult(await call(tool), 0);
        }
    }

    public sealed class Scripted(Func<TurnRequest, IAsyncEnumerable<AgentEvent>> turn, ProviderCapabilities capabilities = ProviderCapabilities.Resume) : IAgentProvider, IConversationProvider
    {
        public string Name => "scripted";

        public ProviderCapabilities Capabilities => capabilities;

        public List<TurnRequest> Turns { get; } = [];

        public IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public IAsyncEnumerable<AgentEvent> RunTurnAsync(TurnRequest request, CancellationToken cancellationToken)
        {
            Turns.Add(request);
            return turn(request);
        }
    }

    public sealed class WithoutConversations : IAgentProvider
    {
        public string Name => "plain";

        public ProviderCapabilities Capabilities => ProviderCapabilities.Resume;

        public IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    public static async IAsyncEnumerable<AgentEvent> Events(params AgentEvent[] events)
    {
        foreach (var e in events)
        {
            yield return e;
        }

        await Task.CompletedTask;
    }

    public static async IAsyncEnumerable<AgentEvent> Throwing(string text, Exception error, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        yield return new AgentText(text);
        await Task.Yield();
        throw error;
    }
}

public sealed class FakeConversationTests : IDisposable
{
    private readonly string _sessions = Path.Combine(Path.GetTempPath(), "salon-tests", Guid.NewGuid().ToString("N")[..12]);

    public void Dispose()
    {
        if (Directory.Exists(_sessions))
        {
            Directory.Delete(_sessions, recursive: true);
        }
    }

    private FakeProvider Provider(params FakeReply[] replies) => new(new FakeScript { Sessions = _sessions, Replies = [.. replies] });

    private static string Said(IEnumerable<AgentEvent> events) => string.Join("|", events.OfType<AgentText>().Select(t => t.Text));

    [Fact]
    public void The_fake_holds_conversations_and_calls_tools_and_says_so()
    {
        var provider = Provider();

        Assert.IsAssignableFrom<IConversationProvider>(provider);
        Assert.Equal(ProviderCapabilities.CallsTools | ProviderCapabilities.Resume, provider.Capabilities);
    }

    [Fact]
    public async Task A_session_begun_by_one_instance_is_continued_by_a_new_one_over_the_same_folder_and_the_turn_number_goes_up()
    {
        var first = await Talk.Run(Provider(), Talk.Turn(Talk.Session, first: true, "one"));
        var second = await Talk.Run(Provider(), Talk.Turn(Talk.Session, first: false, "two"));
        var third = await Talk.Run(Provider(), Talk.Turn(Talk.Session, first: false, "three"));

        Assert.Equal("fake turn 1: heard one", Said(first));
        Assert.Equal("fake turn 2: heard two", Said(second));
        Assert.Equal("fake turn 3: heard three", Said(third));
        Assert.All(new[] { first, second, third }, events => Assert.Equal(new AgentFinished("", true), events[^1]));
        Assert.Equal(["one", "two", "three"], File.ReadAllLines(Path.Combine(_sessions, Talk.Session + ".txt")));
    }

    [Fact]
    public async Task Sessions_count_their_turns_apart_and_a_message_over_several_lines_is_one_turn()
    {
        var provider = Provider();
        var other = Guid.NewGuid().ToString();

        await Talk.Run(provider, Talk.Turn(Talk.Session, true, "a\nb\r\nc"));
        await Talk.Run(provider, Talk.Turn(other, true, "x"));
        var again = await Talk.Run(provider, Talk.Turn(Talk.Session, false, "d"));
        var otherAgain = await Talk.Run(provider, Talk.Turn(other, false, "y"));

        Assert.StartsWith("fake turn 2:", Said(again));
        Assert.StartsWith("fake turn 2:", Said(otherAgain));
        Assert.Single(File.ReadAllLines(Path.Combine(_sessions, other + ".txt")).Skip(1));
    }

    [Fact]
    public async Task A_continue_with_the_session_file_deleted_is_lost_then_a_failed_finish_and_nothing_is_kept()
    {
        await Talk.Run(Provider(), Talk.Turn(Talk.Session, true));
        File.Delete(Path.Combine(_sessions, Talk.Session + ".txt"));

        var events = await Talk.Run(Provider(), Talk.Turn(Talk.Session, false, "again"));

        Assert.Equal([new AgentSessionLost(), new AgentFinished("the fake does not hold this session", Succeeded: false, NoAnswer: true)], events);
        Assert.False(File.Exists(Path.Combine(_sessions, Talk.Session + ".txt")));
    }

    [Fact]
    public async Task A_continue_with_a_session_never_begun_is_lost_too()
    {
        var events = await Talk.Run(Provider(), Talk.Turn(Guid.NewGuid().ToString(), false));

        Assert.IsType<AgentSessionLost>(events[0]);
        Assert.False(Assert.IsType<AgentFinished>(events[^1]).Succeeded);
        Assert.Empty(Directory.Exists(_sessions) ? Directory.GetFiles(_sessions) : []);
    }

    [Fact]
    public async Task With_no_sessions_folder_every_session_is_held_and_every_turn_is_the_first()
    {
        var provider = new FakeProvider(new FakeScript());

        var first = await Talk.Run(provider, Talk.Turn(Talk.Session, true, "one"));
        var later = await Talk.Run(provider, Talk.Turn("never-begun", false, "two"));

        Assert.Equal("fake turn 1: heard one", Said(first));
        Assert.Equal("fake turn 1: heard two", Said(later));
        Assert.DoesNotContain(later, e => e is AgentSessionLost);
    }

    [Fact]
    public async Task The_first_reply_whose_when_the_message_holds_is_said_and_with_none_the_fake_says_what_it_heard()
    {
        var provider = Provider(
            new FakeReply { When = "weather", Say = "sunny" },
            new FakeReply { When = "wea", Say = "never" },
            new FakeReply { When = "build", Say = "red" });

        Assert.Equal("fake turn 1: sunny", Said(await Talk.Run(provider, Talk.Turn(Talk.Session, true, "what is the weather and the build"))));
        Assert.Equal("fake turn 2: red", Said(await Talk.Run(provider, Talk.Turn(Talk.Session, false, "the build?"))));
        Assert.Equal("fake turn 3: heard nothing relevant", Said(await Talk.Run(provider, Talk.Turn(Talk.Session, false, "nothing relevant"))));
        Assert.Equal("fake turn 4: heard WEATHER", Said(await Talk.Run(provider, Talk.Turn(Talk.Session, false, "WEATHER"))));
    }

    [Fact]
    public async Task A_reply_with_no_when_answers_anything_that_no_earlier_reply_does()
    {
        var provider = Provider(new FakeReply { When = "x", Say = "ex" }, new FakeReply { Say = "anything" });

        Assert.Equal("fake turn 1: ex", Said(await Talk.Run(provider, Talk.Turn(Talk.Session, true, "x"))));
        Assert.Equal("fake turn 2: anything", Said(await Talk.Run(provider, Talk.Turn(Talk.Session, false, "y"))));
    }

    [Fact]
    public async Task A_reply_may_cost_tokens_and_fail_and_says_what_it_says_either_way()
    {
        var provider = Provider(
            new FakeReply { When = "costly", Say = "paid", InputTokens = 100, OutputTokens = 20 },
            new FakeReply { When = "broken", Say = "sorry", Succeeded = false },
            new FakeReply { When = "wordy", Say = "blah", OutputTokens = 7 },
            new FakeReply { When = "curious", Say = "hm", InputTokens = 9 });

        var costly = await Talk.Run(provider, Talk.Turn(Talk.Session, true, "costly"));
        var broken = await Talk.Run(provider, Talk.Turn(Talk.Session, false, "broken"));
        var free = await Talk.Run(provider, Talk.Turn(Talk.Session, false, "free"));

        Assert.Equal([new AgentText("fake turn 1: paid"), new AgentUsage(100, 20), new AgentFinished("", true)], costly);
        Assert.Equal([new AgentText("fake turn 2: sorry"), new AgentFinished("", false)], broken);
        Assert.DoesNotContain(free, e => e is AgentUsage);
        Assert.Contains(new AgentUsage(0, 7), await Talk.Run(provider, Talk.Turn(Talk.Session, false, "wordy")));
        Assert.Contains(new AgentUsage(9, 0), await Talk.Run(provider, Talk.Turn(Talk.Session, false, "curious")));
    }

    [Fact]
    public async Task A_reply_may_give_no_answer_and_one_at_the_limit_gives_none()
    {
        var provider = Provider(
            new FakeReply { When = "silent", Say = "um", NoAnswer = true },
            new FakeReply { When = "spent", Say = "no more", Limit = new FakeLimit() });

        var silent = await Talk.Run(provider, Talk.Turn(Talk.Session, true, "silent"));
        var spent = await Talk.Run(provider, Talk.Turn(Talk.Session, false, "spent"));

        Assert.Equal(new AgentFinished("", false, NoAnswer: true), silent[^1]);
        Assert.True(Assert.IsType<AgentFinished>(spent[^1]).NoAnswer);
    }

    [Fact]
    public async Task A_reply_calls_tools_through_the_request_and_says_what_each_answered()
    {
        var tools = new Talk.Tools(tool => Task.FromResult($"{tool} answered"), "build", "test");
        var provider = Provider(new FakeReply { When = "go", Say = "done", ToolCalls = [new FakeToolCall { Tool = "build" }, new FakeToolCall { Tool = "test", Select = ["A"] }] });

        var events = await Talk.Run(provider, Talk.Turn(Talk.Session, true, "go", tools));

        Assert.Equal(["build", "test"], tools.Calls);
        Assert.Equal(["fake: build said: build answered", "fake: test said: test answered", "fake turn 1: done"], events.OfType<AgentText>().Select(t => t.Text));
    }

    [Fact]
    public async Task A_tool_call_with_no_tools_offered_says_so()
    {
        var provider = Provider(new FakeReply { Say = "done", ToolCalls = [new FakeToolCall { Tool = "build" }] });

        var events = await Talk.Run(provider, Talk.Turn(Talk.Session, true, "go"));

        Assert.Equal(["fake: build said: no tools were offered", "fake turn 1: done"], events.OfType<AgentText>().Select(t => t.Text));
    }

    [Fact]
    public async Task The_turns_it_was_given_are_kept_in_order()
    {
        var provider = Provider();

        await Talk.Run(provider, Talk.Turn(Talk.Session, true, "a"));
        await Talk.Run(provider, Talk.Turn(Talk.Session, false, "b"));

        Assert.Equal([("a", true), ("b", false)], provider.Turns.Select(t => (t.Message, t.First)));
    }
}
