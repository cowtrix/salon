using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using Salon.Engine;

namespace Salon.Engine.Tests;

public sealed class SearchUsageReaderTests
{
    private const string Key = "tvly-secret-key";

    private const string Figures = """
        {
          "key": { "usage": 1, "limit": 2, "search_usage": 7 },
          "account": { "current_plan": "Bootstrap", "plan_usage": 3, "plan_limit": 4, "paygo_usage": 5, "paygo_limit": 6 }
        }
        """;

    private static readonly SearchUsage All = new(1, 2, false, 3, 4, 5, 6);

    private sealed class FakeTransport(Func<WebSearchResponse> answer) : ISearchUsageTransport
    {
        public List<(Uri Url, string Key)> Calls { get; } = [];

        public Task<WebSearchResponse> GetAsync(Uri url, string key, CancellationToken cancellation)
        {
            Calls.Add((url, key));
            return Task.FromResult(answer());
        }
    }

    private sealed class HangingTransport : ISearchUsageTransport
    {
        public async Task<WebSearchResponse> GetAsync(Uri url, string key, CancellationToken cancellation)
        {
            await Task.Delay(Timeout.Infinite, cancellation);
            throw new InvalidOperationException();
        }
    }

    private static FakeTransport Answering(string body, int status = 200) =>
        new(() => new WebSearchResponse(status, new MemoryStream(Encoding.UTF8.GetBytes(body))));

    private static Task<SearchUsageResult> Read(ISearchUsageTransport transport, string key = Key) =>
        new SearchUsageReader(transport, TimeProvider.System).ReadAsync(key);

    private static async Task<SearchUsage> UsageOf(string body)
    {
        var result = await Read(Answering(body));
        Assert.Null(result.Refusal);
        return Assert.IsType<SearchUsage>(result.Usage);
    }

    private static string Changed(string group, string name, bool leftOut)
    {
        var answer = JsonNode.Parse(Figures)!;
        var figures = answer[group]!.AsObject();
        if (leftOut)
            figures.Remove(name);
        else
            figures[name] = null;
        return answer.ToJsonString();
    }

    [Fact]
    public async Task One_request_goes_to_Tavily_alone_with_the_key()
    {
        var transport = Answering(Figures);

        await Read(transport);

        var (url, key) = Assert.Single(transport.Calls);
        Assert.Equal("https://api.tavily.com/usage", url.AbsoluteUri);
        Assert.Equal(Key, key);
    }

    public static TheoryData<string, string, SearchUsage> EachFigureGone => new()
    {
        { "key", "usage", All with { KeyUsage = null } },
        { "key", "limit", All with { KeyLimit = null } },
        { "account", "plan_usage", All with { PlanUsage = null } },
        { "account", "plan_limit", All with { PlanLimit = null } },
        { "account", "paygo_usage", All with { PaygoUsage = null } },
        { "account", "paygo_limit", All with { PaygoLimit = null } },
    };

    [Theory]
    [MemberData(nameof(EachFigureGone))]
    public async Task A_figure_left_out_or_null_stays_absent_and_the_others_are_read(string group, string name, SearchUsage expected)
    {
        Assert.Equal(expected, await UsageOf(Changed(group, name, leftOut: true)));
        // A null limit of the key says something else.
        if ((group, name) != ("key", "limit"))
            Assert.Equal(expected, await UsageOf(Changed(group, name, leftOut: false)));
    }

    [Fact]
    public async Task A_reported_0_is_read_as_0()
    {
        const string zeros = """
            { "key": { "usage": 0, "limit": 0 }, "account": { "plan_usage": 0, "plan_limit": 0, "paygo_usage": 0, "paygo_limit": 0 } }
            """;

        Assert.Equal(new SearchUsage(0, 0, false, 0, 0, 0, 0), await UsageOf(zeros));
    }

    [Fact]
    public async Task No_limit_an_absent_limit_and_a_limit_are_told_apart()
    {
        var unlimited = await UsageOf(Changed("key", "limit", leftOut: false));
        var absent = await UsageOf(Changed("key", "limit", leftOut: true));
        var limited = await UsageOf(Figures);
        var alone = await UsageOf("""{ "key": { "limit": null } }""");

        Assert.Equal((null, true), (unlimited.KeyLimit, unlimited.KeyUnlimited));
        Assert.Equal((null, false), (absent.KeyLimit, absent.KeyUnlimited));
        Assert.Equal((2m, false), (limited.KeyLimit, limited.KeyUnlimited));
        Assert.True(alone.KeyUnlimited);
    }

    [Theory]
    [InlineData(201)]
    [InlineData(302)]
    [InlineData(307)]
    [InlineData(401)]
    [InlineData(429)]
    [InlineData(500)]
    public async Task A_status_other_than_200_is_a_refusal_naming_it_after_one_request(int status)
    {
        // The body would pass for an answer with figures, and echoes the key as an error body might.
        var transport = Answering($$"""{ "key": { "usage": 1 }, "detail": { "error": "bad key {{Key}}" } }""", status);

        var result = await Read(transport);

        Assert.Null(result.Usage);
        Assert.Contains($"status {status}", result.Refusal);
        Assert.DoesNotContain(Key, result.Refusal);
        Assert.Single(transport.Calls);
    }

    [Theory]
    [InlineData("<html>busy</html>")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{ "usage": 1, "limit": 2 }""")]
    [InlineData("""{ "key": null, "account": "none" }""")]
    [InlineData("""{ "key": { "usage": null }, "account": {} }""")]
    [InlineData("""{ "key": { "usage": "1" }, "account": { "plan_usage": 3 } }""")]
    [InlineData("""{ "key": { "usage": 1, "limit": false } }""")]
    [InlineData("""{ "key": { "usage": 1 }, "account": { "paygo_limit": {} } }""")]
    [InlineData("""{ "key": { "usage": 1e400 } }""")]
    public async Task An_answer_that_is_not_the_JSON_expected_is_a_refusal(string body)
    {
        var result = await Read(Answering(body));

        Assert.Null(result.Usage);
        Assert.Contains("not the JSON expected", result.Refusal);
    }

    [Fact]
    public async Task A_body_over_the_size_cap_is_stopped_and_one_at_the_cap_is_read()
    {
        var atCap = await Read(Answering(Figures.PadRight(1_000_000)));
        var over = await Read(Answering(Figures.PadRight(1_000_001)));

        Assert.Equal(All, atCap.Usage);
        Assert.Null(over.Usage);
        Assert.Contains("size cap", over.Refusal);
    }

    [Fact]
    public async Task A_request_is_stopped_at_thirty_seconds()
    {
        var time = new HandTime();
        var read = new SearchUsageReader(new HangingTransport(), time).ReadAsync(Key);

        time.Advance(TimeSpan.FromSeconds(29));
        Assert.False(read.IsCompleted);
        time.Advance(TimeSpan.FromSeconds(1));
        var result = await read;

        Assert.Null(result.Usage);
        Assert.Contains("longer than 30 seconds", result.Refusal);
    }

    [Fact]
    public async Task The_callers_own_cancellation_is_not_told_as_a_time_limit()
    {
        using var caller = new CancellationTokenSource();
        var read = new SearchUsageReader(new HangingTransport(), TimeProvider.System).ReadAsync(Key, caller.Token);

        await caller.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => read);
    }

    [Fact]
    public async Task A_failed_connection_is_a_refusal_that_says_what_happened_without_the_key()
    {
        var transport = new FakeTransport(() => throw new HttpRequestException($"No such host is known, asking with {Key}."));

        var result = await Read(transport);

        Assert.Null(result.Usage);
        Assert.Contains("No such host is known", result.Refusal);
        Assert.DoesNotContain(Key, result.Refusal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("tvly-secret-key\n")]
    [InlineData("tvly-secret key")]
    [InlineData("tvly-secret-kéy")]
    public async Task A_key_that_cannot_be_sent_is_refused_without_quoting_it(string key)
    {
        var transport = Answering(Figures);

        var result = await Read(transport, key);

        Assert.Null(result.Usage);
        Assert.DoesNotContain("tvly", result.Refusal);
        Assert.Empty(transport.Calls);
    }

    // Against a server on this machine, because a fake transport can neither follow a redirect nor show what is sent.
    [Fact]
    public async Task The_real_transport_sends_a_GET_with_the_key_as_bearer_token_and_follows_no_redirect()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var address = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}";
        var asked = new List<string>();
        using var stop = new CancellationTokenSource();
        var serving = Task.Run(async () =>
        {
            while (true)
            {
                using var client = await listener.AcceptTcpClientAsync(stop.Token);
                var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII);
                var head = new StringBuilder();
                while (await reader.ReadLineAsync(stop.Token) is { Length: > 0 } line)
                    head.AppendLine(line);
                asked.Add(head.ToString());
                var status = asked.Count == 1 ? $"302 Found\r\nLocation: {address}/elsewhere" : "200 OK";
                await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"), stop.Token);
            }
        });

        using var response = await new HttpSearchUsageTransport().GetAsync(new Uri($"{address}/usage"), Key, CancellationToken.None);

        Assert.Equal(302, response.Status);
        var request = Assert.Single(asked);
        Assert.StartsWith("GET /usage ", request);
        Assert.Contains($"Authorization: Bearer {Key}", request);
        await stop.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => serving);
    }
}
