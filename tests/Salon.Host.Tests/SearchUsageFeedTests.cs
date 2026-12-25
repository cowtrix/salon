using System.Text;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;
using Microsoft.Extensions.Logging;

namespace Salon.Host.Tests;

public sealed class SearchUsageFeedTests
{
    private const string Key = "tvly-secret-key";

    private static readonly DateTimeOffset Noon = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    private readonly HandTime _time = new() { From = Noon };

    private sealed class FakeTransport(Func<Task<WebSearchResponse>> answer) : ISearchUsageTransport
    {
        private int _calls;

        public int Calls => Volatile.Read(ref _calls);

        public Func<Task<WebSearchResponse>> Answer { get; set; } = answer;

        public Task<WebSearchResponse> GetAsync(Uri url, string key, CancellationToken cancellation)
        {
            Interlocked.Increment(ref _calls);
            return Answer();
        }
    }

    private sealed class Log : ILogger<SearchUsageFeed>
    {
        public List<string> Lines { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        void ILogger.Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Lines.Add(formatter(state, exception) + exception);
    }

    private static Task<WebSearchResponse> Answered(int used, int status = 200) => Task.FromResult(new WebSearchResponse(
        status, new MemoryStream(Encoding.UTF8.GetBytes($$"""{ "key": { "usage": {{used}}, "limit": null } }"""))));

    private SearchUsageFeed Feed(ISearchUsageTransport transport, ILogger<SearchUsageFeed>? log = null) =>
        new(new SearchUsageReader(transport, _time), new SearchKey(Key), _time, log);

    private static Task Open(SearchUsageFeed feed)
    {
        feed.Opened();
        return feed.LastAsk;
    }

    [Fact]
    public async Task Tavily_is_not_asked_while_the_page_is_not_opened()
    {
        var transport = new FakeTransport(() => Answered(1));
        var feed = Feed(transport);
        feed.Changed += () => { };

        _ = feed.Figures;
        _time.Advance(TimeSpan.FromHours(1));
        await feed.LastAsk;

        Assert.Equal(0, transport.Calls);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(429)]
    public async Task An_opening_asks_again_only_5_minutes_after_the_last_ask_however_that_ended(int status)
    {
        var transport = new FakeTransport(() =>
        {
            // The answer is slow, and the wait is still counted from the ask.
            _time.Advance(TimeSpan.FromSeconds(20));
            return Answered(1, status);
        });
        var feed = Feed(transport);
        await Open(feed);

        _time.Advance(TimeSpan.FromMinutes(5) - TimeSpan.FromSeconds(21));
        await Open(feed);
        Assert.Equal(1, transport.Calls);

        _time.Advance(TimeSpan.FromSeconds(1));
        await Open(feed);
        Assert.Equal(2, transport.Calls);
    }

    [Fact]
    public async Task Openings_while_an_ask_is_under_way_give_no_second_ask_and_return_at_once()
    {
        var answer = new TaskCompletionSource<WebSearchResponse>();
        var transport = new FakeTransport(() => answer.Task);
        var feed = Feed(transport);
        var told = 0;
        feed.Changed += () => told++;

        Parallel.For(0, 20, _ => feed.Opened());
        // Long past the 5 minutes, with a transport that does not heed its time limit.
        _time.Advance(TimeSpan.FromMinutes(6));
        feed.Opened();

        Assert.False(feed.LastAsk.IsCompleted);
        Assert.Equal(new SearchFigures(null, Failed: false), feed.Figures);
        answer.SetResult(await Answered(1));
        await feed.LastAsk;
        Assert.Equal((1, 1), (transport.Calls, told));
    }

    [Fact]
    public async Task A_failed_ask_keeps_the_earlier_figures_with_the_time_they_were_answered()
    {
        var transport = new FakeTransport(() => Answered(1, status: 500));
        var feed = Feed(transport);
        var told = 0;
        feed.Changed += () => told++;

        await Open(feed);
        Assert.Equal(new SearchFigures(null, Failed: true), feed.Figures);

        transport.Answer = () => Answered(7);
        _time.Advance(SearchUsageFeed.Rest);
        await Open(feed);
        var good = new SearchCredits(Noon + SearchUsageFeed.Rest, 7, null, true, null, null, null, null);
        Assert.Equal(new SearchFigures(good, Failed: false), feed.Figures);

        transport.Answer = () => Answered(9, status: 500);
        _time.Advance(SearchUsageFeed.Rest);
        await Open(feed);
        Assert.Equal(new SearchFigures(good, Failed: true), feed.Figures);
        Assert.Equal(3, told);
    }

    [Fact]
    public async Task An_ask_that_breaks_ends_quietly_keeps_the_key_from_the_log_and_leaves_the_feed_able_to_ask()
    {
        var transport = new FakeTransport(() => throw new InvalidOperationException($"Bad header: Bearer {Key}"));
        var log = new Log();
        var feed = Feed(transport, log);

        await Open(feed);

        Assert.True(feed.Figures.Failed);
        Assert.DoesNotContain(Key, Assert.Single(log.Lines), StringComparison.Ordinal);
        Assert.DoesNotContain(Key, new SearchKey(Key).ToString(), StringComparison.Ordinal);

        transport.Answer = () => Answered(1);
        _time.Advance(SearchUsageFeed.Rest);
        await Open(feed);
        Assert.False(feed.Figures.Failed);
    }
}
