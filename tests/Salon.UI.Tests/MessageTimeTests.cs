using System.Globalization;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.UI.Components;
using Salon.UI.World;

namespace Salon.UI.Tests;

/// <summary>A message in a conversation, and a reply in a thread, says how long ago it was said.</summary>
public class MessageTimeTests : BunitContext
{
    private static readonly DateTimeOffset Said = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private sealed class Clock : IPageClock
    {
        private readonly List<Action> _ticks = [];

        public DateTimeOffset Now { get; set; } = Said;

        public int Ticking => _ticks.Count;

        public IDisposable Every(TimeSpan period, Action tick)
        {
            _ticks.Add(tick);
            return new Stop(() => _ticks.Remove(tick));
        }

        public void Pass(TimeSpan span)
        {
            Now += span;
            foreach (var tick in _ticks.ToList())
            {
                tick();
            }
        }

        private sealed class Stop(Action stop) : IDisposable
        {
            public void Dispose() => stop();
        }
    }

    /// <summary>Two messages, and a question and a choice that each have a reply.</summary>
    private IRenderedComponent<ConversationView> View()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<IWorldFeed>(new OneConversationFeed(new Conversation(
        [
            new ConversationItem("m1", new WorldMessage("you", "hello", Said, true)),
            new ConversationItem("m2", new WorldMessage("Desk", "**hello**", Said)),
            new ConversationItem("q1", Widget: new AskWidget("Desk", Said, "Why?", "", "", AskState.Open, [new WorldMessage("you", "Because.", Said, true)])),
            new ConversationItem("f1", Widget: new ChooseWidget("Desk", Said, "Which way?", [new ChoiceOption("a", "Left", "There", "Low")], null, "", "", false, ChooseState.Open, null, null)
            {
                Replies = [new WorldMessage("you", "Wait.", Said, true)],
            }),
        ])));
        var cut = Render<ConversationView>(p => p.Add(x => x.Id, "r/@desk"));
        foreach (var item in new[] { "q1", "f1" })
        {
            cut.Find($"li[data-item={item}] button.thread-toggle").Click();
        }

        return cut;
    }

    private static List<string> Times(IRenderedComponent<ConversationView> cut) => [.. cut.FindAll("time").Select(t => t.TextContent)];

    [Theory]
    [InlineData(-300, "just now")]
    [InlineData(59, "just now")]
    [InlineData(60, "1 minute ago")]
    [InlineData(119, "1 minute ago")]
    [InlineData(300, "5 minutes ago")]
    [InlineData(3599, "59 minutes ago")]
    [InlineData(3600, "1 hour ago")]
    [InlineData(3 * 3600 + 3599, "3 hours ago")]
    [InlineData(86399, "23 hours ago")]
    [InlineData(86400, "1 day ago")]
    [InlineData(3 * 86400 - 1, "2 days ago")]
    [InlineData(7 * 86400 - 1, "6 days ago")]
    public void An_age_is_cut_to_its_largest_whole_unit(int seconds, string words) =>
        Assert.Equal(words, Format.Age(Said, Said.AddSeconds(seconds)));

    [Fact]
    public void From_seven_days_on_an_age_is_the_date_and_time() =>
        Assert.Equal(Said.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), Format.Age(Said, Said.AddDays(7)));

    [Fact]
    public void Every_time_of_a_conversation_moves_with_one_timer_and_the_messages_are_not_drawn_again()
    {
        var clock = new Clock();
        Services.AddSingleton<IPageClock>(clock);
        var cut = View();
        var drawn = cut.FindComponents<MarkdownText>().Select(m => (m, m.RenderCount)).ToList();

        // Two messages, the two rows that no message heads, and the two replies.
        Assert.Equal(Enumerable.Repeat("just now", 6), Times(cut));
        Assert.Equal(1, clock.Ticking);

        // Only the clock moves: the feed says nothing.
        clock.Pass(TimeSpan.FromMinutes(5));

        cut.WaitForAssertion(() => Assert.Equal(Enumerable.Repeat("5 minutes ago", 6), Times(cut)));
        Assert.NotEmpty(drawn);
        Assert.All(drawn, was => Assert.Equal(was.RenderCount, was.m.RenderCount));
    }

    [Fact]
    public async Task A_conversation_that_is_closed_lets_the_clock_go()
    {
        var clock = new Clock();
        Services.AddSingleton<IPageClock>(clock);
        View();

        await DisposeComponentsAsync();

        Assert.Equal(0, clock.Ticking);
    }

    [Fact]
    public void The_exact_date_and_time_are_in_a_tip_the_keyboard_reaches_and_a_passing_time_is_not_announced()
    {
        Services.AddSingleton<IPageClock>(new Clock());

        var time = View().Find("time");

        Assert.Equal(Said.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), time.GetAttribute("data-tip"));
        Assert.Equal("0", time.GetAttribute("tabindex"));
        Assert.Equal("off", time.GetAttribute("aria-live"));
    }

    [Fact]
    public void Without_a_page_clock_each_time_is_its_date_and_time()
    {
        var cut = View();

        Assert.Equal(Enumerable.Repeat(Said.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), 6), Times(cut));
    }
}
