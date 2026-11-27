using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public sealed class StandingChangeTests : IDisposable
{
    private const string Old = "You are the desk. Be brief.";
    private const string New = "You are the desk. A new workflow exists.";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "salon-tests", Guid.NewGuid().ToString("N")[..12]);

    public StandingChangeTests() => Directory.CreateDirectory(Work);

    private string Conversation => Path.Combine(_root, "conversation");

    private string Work => Path.Combine(_root, "work");

    private ConversationSettings Settings(string standing) => new(Conversation, Work, "model-a", standing);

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

    private IReadOnlyList<TaskEvent> Log() => new EventStore(Path.Combine(Conversation, ConversationHost.LogFile)).ReadAll();

    private static async Task Ask(ConversationHost host, ConversationSettings settings, string text)
    {
        host.Say(settings, ConversationState.Human, text);
        Assert.True(await host.RunTurnAsync(settings));
    }

    private static int Count(string text, string part) => text.Split(part).Length - 1;

    private static FakeProvider Fake(params FakeReply[] replies) => new(new FakeScript { Replies = [.. replies] });

    [Fact]
    public async Task The_first_turn_gives_the_standing_once_with_no_notice_of_a_change()
    {
        var provider = Fake();
        var host = new ConversationHost(provider);

        await Ask(host, Settings(Old), "hello");

        var message = provider.Turns[0].Message;
        Assert.Equal(1, Count(message, Old));
        Assert.DoesNotContain("has changed", message);
        Assert.NotEmpty(Assert.IsType<TurnStarted>(Log().OfType<TurnStarted>().Single()).Standing);
        Assert.Equal(Log().OfType<TurnStarted>().Single().Standing, ConversationHost.Read(Conversation).StandingMark);
    }

    [Fact]
    public async Task A_second_turn_under_the_same_standing_does_not_give_it_again()
    {
        var provider = Fake();
        var host = new ConversationHost(provider);

        await Ask(host, Settings(Old), "one");
        await Ask(host, Settings(Old), "two");

        Assert.Equal("two\n", provider.Turns[1].Message);
        var marks = Log().OfType<TurnStarted>().Select(t => t.Standing).ToList();
        Assert.Equal(marks[0], marks[1]);
    }

    [Fact]
    public async Task A_second_turn_after_the_standing_changed_is_given_the_new_text_once_and_the_turn_after_is_not()
    {
        var provider = Fake();
        var host = new ConversationHost(provider);

        await Ask(host, Settings(Old), "one");
        await Ask(host, Settings(New), "two");
        await Ask(host, Settings(New), "three");

        var second = provider.Turns[1].Message;
        Assert.Contains("has changed", second);
        Assert.Equal(1, Count(second, New));
        Assert.DoesNotContain(Old, second);
        Assert.Contains("[The person]\n  two\n", second);
        Assert.Equal("three\n", provider.Turns[2].Message);
        var marks = Log().OfType<TurnStarted>().Select(t => t.Standing).ToList();
        Assert.NotEqual(marks[0], marks[1]);
        Assert.Equal(marks[1], marks[2]);
    }

    [Fact]
    public async Task A_log_whose_turns_carry_no_mark_is_told_the_standing_again_once()
    {
        var provider = Fake();
        var host = new ConversationHost(provider);
        var store = new EventStore(Path.Combine(Conversation, ConversationHost.LogFile));
        Directory.CreateDirectory(Conversation);
        TaskEvent[] earlier =
        [
            new Said { From = ConversationState.Human, Text = "earlier" },
            new TurnStarted { Turn = 1, SessionId = "11111111-1111-4111-8111-111111111111", Fresh = true, UpTo = 1 },
            new Said { From = ConversationState.Agent, Text = "answer" },
            new TurnFinished { Turn = 1, Succeeded = true },
        ];
        for (var i = 0; i < earlier.Length; i++)
        {
            store.Append(earlier[i] with { Seq = i + 1, At = DateTimeOffset.UnixEpoch.AddSeconds(i) });
        }

        await Ask(host, Settings(Old), "two");
        await Ask(host, Settings(Old), "three");

        Assert.Contains("has changed", provider.Turns[0].Message);
        Assert.Equal(1, Count(provider.Turns[0].Message, Old));
        Assert.Equal("three\n", provider.Turns[1].Message);
    }

    [Fact]
    public async Task A_turn_that_gave_the_new_standing_and_failed_leaves_it_to_be_given_again()
    {
        var failing = Fake(new FakeReply { Say = "sorry", Succeeded = false });
        var provider = Fake();

        await Ask(new ConversationHost(provider), Settings(Old), "one");
        await Ask(new ConversationHost(failing), Settings(New), "two");
        await Ask(new ConversationHost(provider), Settings(New), "three");
        await Ask(new ConversationHost(provider), Settings(New), "four");

        Assert.Contains("has changed", failing.Turns[0].Message);
        Assert.Contains("has changed", provider.Turns[1].Message);
        Assert.Equal(1, Count(provider.Turns[1].Message, New));
        Assert.DoesNotContain("has changed", provider.Turns[2].Message);
    }
}
