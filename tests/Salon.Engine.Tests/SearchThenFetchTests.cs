using System.Net;
using System.Text;
using System.Text.Json;
using Salon.Core;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

public sealed class SearchThenFetchTests
{
    private const string Found = "https://found.example.net/guide";

    private sealed class FakeResolver : IHostResolver
    {
        public Task<IReadOnlyList<IPAddress>> ResolveAsync(string host, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<IPAddress>>(
                [IPAddress.Parse(host == "private.example.net" ? "192.168.1.10" : "93.184.216.34")]);
    }

    /// <summary>Answers with each of the <see cref="Redirects"/> in turn, and then with a page.</summary>
    private sealed class FakeTransport : IWebTransport
    {
        public List<string> Asked { get; } = [];

        public Queue<string> Redirects { get; } = new();

        public Task<WebTransportResponse> GetAsync(Uri url, IPAddress address, CancellationToken cancellation)
        {
            Asked.Add(url.AbsoluteUri);
            if (Redirects.TryDequeue(out var target))
                return Task.FromResult(new WebTransportResponse(302, target, new MemoryStream()));
            return Task.FromResult(new WebTransportResponse(200, null, new MemoryStream(Encoding.UTF8.GetBytes("page text"))));
        }
    }

    /// <summary>Answers each query with the one URL that is the query.</summary>
    private sealed class FakeSearch : IWebSearchTransport
    {
        public Task<WebSearchResponse> PostAsync(Uri url, string key, string json, CancellationToken cancellation)
        {
            using var sent = JsonDocument.Parse(json);
            var query = sent.RootElement.GetProperty("query").GetString()!;
            var answer = JsonSerializer.Serialize(new { results = new[] { new { title = "A page", url = query } } });
            return Task.FromResult(new WebSearchResponse(200, new MemoryStream(Encoding.UTF8.GetBytes(answer))));
        }
    }

    private static SalonConfig Config(WebReadConfig? web = null) => SimulatedTestRepo.DefaultConfig with
    {
        Rights = new RightsConfig { WebRead = web, Search = new SearchConfig { Provider = "tavily" } },
    };

    private static WebReadConfig Offered(bool any = false, int? fetches = null) =>
        new() { Hosts = ["docs.example.com"], Any = any, Fetches = fetches };

    private static StepRight Search => new() { Name = Rights.Search };

    private static StepRight Web => new() { Name = Rights.WebRead, Hosts = ["docs.example.com"] };

    private static StepRight AnyHost => new() { Name = Rights.WebRead, Any = true };

    private static Step Author(params StepRight[] rights) =>
        new() { Id = "implement", Kind = StepKind.Author, WriteScope = ["src/**"], Rights = rights };

    private static (StepTools Tools, List<TaskEvent> Log, FakeTransport Transport) Make(
        SimulatedTestRepo repo, SalonConfig config, Step step, int fetched = 0, IReadOnlyCollection<string>? found = null)
    {
        var log = new List<TaskEvent>();
        var transport = new FakeTransport();
        var source = repo.Source.Open(repo.Root, new Signature("test", "test@localhost"));
        var folder = Directory.CreateTempSubdirectory("salon-found-").FullName;
        var tools = new StepTools(
            config, step, 1, source.AddWorkingCopy(folder, source.Head()),
            source, TimeSpan.FromMinutes(1), _ => [],
            e => { var stamped = e with { Seq = log.Count + 1 }; log.Add(stamped); return stamped; },
            repo.Source, new ShellCommandRunner(repo.Source), TimeProvider.System, resources: null,
            fetcher: new WebFetcher(transport, new FakeResolver()), fetched: fetched,
            searcher: new WebSearcher(new FakeSearch(), TimeProvider.System), searchKey: "tvly-key", found: found);
        return (tools, log, transport);
    }

    private static Task<ToolCallResult> SearchFor(StepTools tools, string url) =>
        tools.CallAsync(Rights.SearchTool, [url], CancellationToken.None);

    private static Task<ToolCallResult> Fetch(StepTools tools, string url) =>
        tools.CallAsync(Rights.FetchTool, [url], CancellationToken.None);

    [Fact]
    public async Task A_step_holding_only_search_reads_a_url_its_search_returned_where_the_repository_offers_no_web_read()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, transport) = Make(repo, Config(), Author(Search));
        await using var _ = tools;
        await SearchFor(tools, Found);

        var result = await Fetch(tools, Found);

        Assert.Single(tools.Names, name => name == Rights.FetchTool);
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("page text", result.Text, StringComparison.Ordinal);
        Assert.Equal([Found], transport.Asked);
    }

    [Fact]
    public async Task A_step_holding_both_rights_is_offered_fetch_once()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, _) = Make(repo, Config(Offered()), Author(Search, Web));
        await using var _ = tools;

        Assert.Single(tools.Names, name => name == Rights.FetchTool);
    }

    [Theory]
    [InlineData("https://found.example.net/guidf")]
    [InlineData("https://found.example.net/Guide")]
    [InlineData("https://found.example.net/guide/")]
    [InlineData("http://found.example.net/guide")]
    [InlineData("https://found.example.net/gu%69de")]
    public async Task A_url_that_differs_from_the_found_one_is_not_read(string altered)
    {
        using var repo = new SimulatedTestRepo();
        var (tools, log, transport) = Make(repo, Config(), Author(Search));
        await using var _ = tools;
        await SearchFor(tools, Found);

        var result = await Fetch(tools, altered);

        Assert.True(result.Refused);
        Assert.Empty(transport.Asked);
        Assert.False(TaskState.Fold(log).Fetches.ContainsKey("implement"));
    }

    [Fact]
    public async Task A_url_only_another_steps_search_returned_is_not_read()
    {
        using var repo = new SimulatedTestRepo();
        var (first, log, _) = Make(repo, Config(), Author(Search) with { Id = "plan" });
        await using (first)
        {
            await SearchFor(first, Found);
        }

        var state = TaskState.Fold(log);
        var (second, _, transport) = Make(repo, Config(), Author(Search), found: state.FoundUrls.GetValueOrDefault("implement", []));
        await using var _ = second;

        var result = await Fetch(second, Found);

        Assert.True(result.Refused);
        Assert.Empty(transport.Asked);
    }

    [Fact]
    public async Task A_url_found_in_an_earlier_attempt_is_still_found_on_a_retry()
    {
        using var repo = new SimulatedTestRepo(Config());
        // The local host has the fetch stop before any request, so the driver's own fetcher reaches no network.
        const string found = "http://localhost/guide";
        List<FakeToolCall> search = [new() { Tool = Rights.SearchTool, Select = [found] }];
        List<FakeToolCall> fetch = [new() { Tool = Rights.FetchTool, Select = [found] }];
        var provider = new FakeProvider(Script(new FakeAttempt { ToolCalls = search, Succeeded = false }, Passing with { ToolCalls = fetch }));
        var driver = repo.Driver(provider, searchKey: "tvly-key");
        driver.Commands = new TableCommandRunner().Answers("echo ok", 0, "ok").Answers(SimulatedTestRepo.PassingTest, 0, "pass");
        driver.Searcher = new WebSearcher(new FakeSearch(), TimeProvider.System);
        var flow = Templates.Load("direct");
        flow = flow with { Steps = [.. flow.Steps.Select(s => s.Id == "implement" ? s with { Rights = [Search] } : s)] };

        var failed = await driver.StartAsync(flow, new TaskOptions());
        if (failed.Outcome == TaskOutcome.Escalated)
        {
            await driver.RetryAsync(failed.TaskId);
        }

        // A fetch of a URL that is not found is refused, and leaves no start.
        Assert.Equal(2, Assert.Single(repo.Events(failed.TaskId).OfType<ToolCallStarted>(), c => c.Tool == Rights.FetchTool).Attempt);
    }

    [Fact]
    public async Task A_found_url_with_a_query_string_is_read_and_one_with_a_character_changed_is_not()
    {
        const string found = Found + "?page=2";
        using var repo = new SimulatedTestRepo();
        var (tools, _, transport) = Make(repo, Config(), Author(Search));
        await using var _ = tools;
        await SearchFor(tools, found);

        var read = await Fetch(tools, found);
        var altered = await Fetch(tools, Found + "?page=3");

        Assert.Equal(0, read.ExitCode);
        Assert.Contains($"source=\"{found}\"", read.Text, StringComparison.Ordinal);
        Assert.True(altered.Refused);
        Assert.Equal([found], transport.Asked);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_url_with_a_query_string_that_no_search_returned_is_refused_whatever_the_grant(bool any)
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, transport) = Make(repo, Config(Offered(any)), Author(Search, any ? AnyHost : Web));
        await using var _ = tools;
        await SearchFor(tools, Found);

        var result = await Fetch(tools, "https://docs.example.com/guide?page=2");

        Assert.Contains("query string", result.Text, StringComparison.Ordinal);
        Assert.Empty(transport.Asked);
    }

    [Theory]
    [InlineData(Found, "https://found.example.net/elsewhere")]
    [InlineData(Found, "https://found.example.net/guide?page=2")]
    [InlineData(Found, "?page=2")]
    [InlineData(Found, "https://docs.example.com/guide?page=2")]
    [InlineData(Found, "/elsewhere")]
    [InlineData(Found, "https://www.found.example.net/guide")]
    [InlineData("https://www.found.example.net/guide", "https://found.example.net/guide")]
    [InlineData(Found, "https://docs.example.com/guide")]
    public async Task A_redirect_of_a_found_url_to_its_own_host_or_a_granted_one_is_followed(string found, string target)
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, transport) = Make(repo, Config(Offered()), Author(Search, Web));
        await using var _ = tools;
        await SearchFor(tools, found);
        transport.Redirects.Enqueue(target);

        var result = await Fetch(tools, found);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(2, transport.Asked.Count);
    }

    [Theory]
    [InlineData("https://other.example.net/guide")]
    [InlineData("https://docs.found.example.net/guide")]
    [InlineData("https://www.www.found.example.net/guide")]
    [InlineData("https://example.net/guide")]
    [InlineData("http://localhost/guide")]
    [InlineData("https://private.example.net/guide")]
    [InlineData("https://login.example.org/start?return=guide")]
    [InlineData("https://private.example.net/guide?page=2")]
    public async Task A_redirect_of_a_found_url_elsewhere_is_refused_and_names_the_target(string target)
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, transport) = Make(repo, Config(Offered()), Author(Search, Web));
        await using var _ = tools;
        await SearchFor(tools, Found);
        transport.Redirects.Enqueue(target);

        var result = await Fetch(tools, Found);

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains(target, result.Text, StringComparison.Ordinal);
        Assert.Single(transport.Asked);
    }

    [Theory]
    [InlineData("https://name:s3cret@found.example.net/guide?page=2", "credentials", Found + "?page=2")]
    [InlineData("ftp://found.example.net/guide", "http and https", "ftp://found.example.net/guide")]
    public async Task A_redirect_of_a_found_url_to_its_own_host_is_still_held_to_the_url_rules(string target, string why, string named)
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, transport) = Make(repo, Config(), Author(Search));
        await using var _ = tools;
        await SearchFor(tools, Found);
        transport.Redirects.Enqueue(target);

        var result = await Fetch(tools, Found);

        Assert.Contains(why, result.Text, StringComparison.Ordinal);
        Assert.Contains($"redirect to {named} is", result.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("s3cret", result.Text, StringComparison.Ordinal);
        Assert.Single(transport.Asked);
    }

    [Fact]
    public async Task A_second_redirect_of_a_found_url_is_measured_against_the_url_first_asked_for()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, transport) = Make(repo, Config(Offered()), Author(Search, Web));
        await using var _ = tools;
        await SearchFor(tools, Found);
        transport.Redirects.Enqueue("https://docs.example.com/guide");
        transport.Redirects.Enqueue("https://www.docs.example.com/guide");

        var result = await Fetch(tools, Found);

        Assert.NotEqual(0, result.ExitCode);
        Assert.Equal(2, transport.Asked.Count);
    }

    [Theory]
    [InlineData("https://name:word@found.example.net/guide?page=2", "credentials")]
    [InlineData("https://private.example.net/guide?page=2", "private")]
    public async Task A_found_url_is_still_held_to_the_url_and_address_rules(string url, string why)
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, transport) = Make(repo, Config(), Author(Search));
        await using var _ = tools;
        await SearchFor(tools, url);

        var result = await Fetch(tools, url);

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains(why, result.Text, StringComparison.Ordinal);
        Assert.Empty(transport.Asked);
    }

    [Fact]
    public async Task A_page_reached_by_a_redirect_does_not_make_its_url_a_found_one()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, transport) = Make(repo, Config(), Author(Search));
        await using var _ = tools;
        await SearchFor(tools, Found);
        transport.Redirects.Enqueue("https://found.example.net/moved");
        await Fetch(tools, Found);

        var result = await Fetch(tools, "https://found.example.net/moved");

        Assert.True(result.Refused);
        Assert.Equal(2, transport.Asked.Count);
    }

    [Fact]
    public async Task A_url_that_was_not_found_is_redirected_only_to_a_granted_host()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, transport) = Make(repo, Config(Offered()), Author(Search, Web));
        await using var _ = tools;
        transport.Redirects.Enqueue("https://www.docs.example.com/a");

        var result = await Fetch(tools, "https://docs.example.com/a");

        Assert.NotEqual(0, result.ExitCode);
        Assert.Single(transport.Asked);
    }

    [Fact]
    public async Task A_found_url_redirected_to_a_private_address_is_refused_with_any_host_granted()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, transport) = Make(repo, Config(Offered(any: true)), Author(Search, AnyHost));
        await using var _ = tools;
        await SearchFor(tools, Found);
        transport.Redirects.Enqueue("https://private.example.net/guide?page=2");

        var result = await Fetch(tools, Found);

        Assert.Contains("private", result.Text, StringComparison.Ordinal);
        Assert.NotEqual(0, result.ExitCode);
        Assert.Single(transport.Asked);
    }

    [Fact]
    public async Task A_step_granted_any_host_has_a_found_url_redirected_anywhere()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, transport) = Make(repo, Config(Offered(any: true)), Author(Search, AnyHost));
        await using var _ = tools;
        await SearchFor(tools, Found);
        transport.Redirects.Enqueue("https://other.example.net/guide");

        var result = await Fetch(tools, Found);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(2, transport.Asked.Count);
    }

    [Fact]
    public async Task A_found_url_is_still_read_after_the_repository_stops_offering_any_host_but_goes_no_further()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, transport) = Make(repo, Config(Offered()), Author(Search, AnyHost));
        await using var _ = tools;
        await SearchFor(tools, Found);

        var read = await Fetch(tools, Found);
        transport.Asked.Clear();
        transport.Redirects.Enqueue("https://other.example.net/guide");
        var redirected = await Fetch(tools, Found);

        Assert.Equal(0, read.ExitCode);
        Assert.NotEqual(0, redirected.ExitCode);
        Assert.Single(transport.Asked);
    }

    [Theory]
    [InlineData(null, WebReadConfig.DefaultFetches)]
    [InlineData(2, 2)]
    public async Task Found_and_granted_fetches_count_toward_one_limit(int? offered, int limit)
    {
        using var repo = new SimulatedTestRepo();
        var config = Config(offered is null ? null : Offered(fetches: offered));
        var (tools, _, transport) = Make(repo, config, Author(Search, Web), fetched: limit - 1, found: [Found]);
        await using var _ = tools;

        var last = await Fetch(tools, Found);
        var over = await Fetch(tools, Found);

        Assert.Equal(0, last.ExitCode);
        Assert.True(over.Refused);
        Assert.Single(transport.Asked);
    }
}
