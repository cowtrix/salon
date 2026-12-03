using System.Net;
using System.Text;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

public sealed class FetchToolTests
{
    private sealed class FakeResolver : IHostResolver
    {
        public Task<IReadOnlyList<IPAddress>> ResolveAsync(string host, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<IPAddress>>([IPAddress.Parse("93.184.216.34")]);
    }

    private sealed class FakeTransport : IWebTransport
    {
        public int Calls { get; private set; }

        public string? RedirectTo { get; init; }

        public Task<WebTransportResponse> GetAsync(Uri url, IPAddress address, CancellationToken cancellation)
        {
            Calls++;
            if (RedirectTo is not null && Calls == 1)
                return Task.FromResult(new WebTransportResponse(302, RedirectTo, new MemoryStream()));
            return Task.FromResult(new WebTransportResponse(200, null, new MemoryStream(Encoding.UTF8.GetBytes("page text"))));
        }
    }

    private static SalonConfig Config(int? fetches = null) => SimulatedTestRepo.DefaultConfig with
    {
        Rights = new RightsConfig { WebRead = new WebReadConfig { Hosts = ["docs.example.com", "other.example.com"], Fetches = fetches } },
    };

    private static Step Author(params StepRight[] rights) =>
        new() { Id = "implement", Kind = StepKind.Author, WriteScope = ["src/**"], Rights = rights.Length == 0 ? null : rights };

    private static StepRight Web(params string[] hosts) => new() { Name = Rights.WebRead, Hosts = hosts };

    [Fact]
    public async Task The_count_limit_is_for_the_step_over_all_its_attempts()
    {
        using var repo = new SimulatedTestRepo();
        var (first, log, _) = Make(repo, Config(fetches: 2), Author(Web("docs.example.com")));
        await using (first)
        {
            await first.CallAsync(Rights.FetchTool, ["https://docs.example.com/a"], CancellationToken.None);
        }

        var (second, _, transport) = Make(repo, Config(fetches: 2), Author(Web("docs.example.com")), fetched: TaskState.Fold(log).Fetches["implement"]);
        await using var _ = second;

        await second.CallAsync(Rights.FetchTool, ["https://docs.example.com/b"], CancellationToken.None);
        var third = await second.CallAsync(Rights.FetchTool, ["https://docs.example.com/c"], CancellationToken.None);

        Assert.True(third.Refused);
        Assert.Contains("2 fetches", third.Text, StringComparison.Ordinal);
        Assert.Equal(1, transport.Calls);
    }

    private static (StepTools Tools, List<TaskEvent> Log, FakeTransport Transport) Make(SimulatedTestRepo repo, SalonConfig config, Step step, string? redirectTo = null, int fetched = 0)
    {
        var log = new List<TaskEvent>();
        var transport = new FakeTransport { RedirectTo = redirectTo };
        var source = repo.Source.Open(repo.Root, new Signature("test", "test@localhost"));
        var folder = Directory.CreateTempSubdirectory("salon-fetch-").FullName;
        var tools = new StepTools(
            config, step, 1, source.AddWorkingCopy(folder, source.Head()),
            source, TimeSpan.FromMinutes(1), _ => [],
            e =>
            {
                var stamped = e with { Seq = log.Count + 1 };
                log.Add(stamped);
                return stamped;
            },
            fetcher: new WebFetcher(transport, new FakeResolver()),
            fetched: fetched);
        return (tools, log, transport);
    }

    [Fact]
    public async Task Names_include_fetch_only_with_the_right()
    {
        using var repo = new SimulatedTestRepo();
        var (without, _, _) = Make(repo, Config(), Author());
        var (with, _, _) = Make(repo, Config(), Author(Web("docs.example.com")));
        var (notOffered, _, _) = Make(repo, SimulatedTestRepo.DefaultConfig, Author(Web("docs.example.com")));
        await using var a = without;
        await using var b = with;
        await using var c = notOffered;

        Assert.DoesNotContain(Rights.FetchTool, without.Names);
        Assert.Contains(Rights.FetchTool, with.Names);
        Assert.DoesNotContain(Rights.FetchTool, notOffered.Names);
    }

    [Fact]
    public async Task A_verifier_is_never_offered_fetch()
    {
        using var repo = new SimulatedTestRepo();
        var step = new Step { Id = "review", Kind = StepKind.Verify, Rights = [Web("docs.example.com")] };
        var (tools, _, transport) = Make(repo, Config(), step);
        await using var _ = tools;

        var result = await tools.CallAsync(Rights.FetchTool, ["https://docs.example.com/a"], CancellationToken.None);

        Assert.DoesNotContain(Rights.FetchTool, tools.Names);
        Assert.True(result.Refused);
        Assert.Equal(0, transport.Calls);
    }

    [Fact]
    public async Task A_step_without_the_right_is_refused_and_it_is_recorded()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, log, transport) = Make(repo, Config(), Author());
        await using var _ = tools;

        var result = await tools.CallAsync(Rights.FetchTool, ["https://docs.example.com/a"], CancellationToken.None);

        Assert.True(result.Refused);
        Assert.Contains(Rights.WebRead, result.Text, StringComparison.Ordinal);
        Assert.Equal(Rights.FetchTool, Assert.Single(log.OfType<ToolCallRefused>()).Tool);
        Assert.Equal(0, transport.Calls);
    }

    [Fact]
    public async Task A_granted_call_returns_wrapped_text_and_appends_both_events()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, log, transport) = Make(repo, Config(), Author(Web("docs.example.com")));
        await using var _ = tools;

        var result = await tools.CallAsync(Rights.FetchTool, ["https://docs.example.com/a"], CancellationToken.None);

        Assert.False(result.Refused);
        Assert.Equal(0, result.ExitCode);
        Assert.StartsWith("<untrusted-content", result.Text, StringComparison.Ordinal);
        Assert.Contains("page text", result.Text, StringComparison.Ordinal);
        Assert.Equal(1, transport.Calls);
        var started = Assert.Single(log.OfType<ToolCallStarted>());
        Assert.Equal(Rights.FetchTool, started.Tool);
        Assert.Equal("https://docs.example.com/a", Assert.Single(started.Select));
        var finished = Assert.Single(log.OfType<ToolCallFinished>());
        Assert.Equal(started.Seq, finished.Call);
        Assert.Contains("Status: 200", finished.Output, StringComparison.Ordinal);
        Assert.Contains("Size: ", finished.Output, StringComparison.Ordinal);
        Assert.Contains("page text", finished.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_host_off_the_granted_list_is_refused_though_the_repository_offers_it()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, log, transport) = Make(repo, Config(), Author(Web("docs.example.com")));
        await using var _ = tools;

        var result = await tools.CallAsync(Rights.FetchTool, ["https://other.example.com/a"], CancellationToken.None);

        Assert.Contains("not on the list", result.Text, StringComparison.Ordinal);
        Assert.NotEqual(0, result.ExitCode);
        Assert.Equal(0, transport.Calls);
        Assert.Single(log.OfType<ToolCallFinished>());
    }

    [Fact]
    public async Task Any_is_refused_while_the_repository_does_not_allow_it()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, transport) = Make(repo, Config(), Author(new StepRight { Name = Rights.WebRead, Any = true }));
        await using var _ = tools;

        var result = await tools.CallAsync(Rights.FetchTool, ["https://docs.example.com/a"], CancellationToken.None);

        Assert.Contains("any host", result.Text, StringComparison.Ordinal);
        Assert.Equal(0, transport.Calls);
    }

    [Fact]
    public async Task The_count_limit_stops_a_call()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, log, transport) = Make(repo, Config(fetches: 2), Author(Web("docs.example.com")));
        await using var _ = tools;

        await tools.CallAsync(Rights.FetchTool, ["https://docs.example.com/a"], CancellationToken.None);
        await tools.CallAsync(Rights.FetchTool, ["https://docs.example.com/b"], CancellationToken.None);
        var third = await tools.CallAsync(Rights.FetchTool, ["https://docs.example.com/c"], CancellationToken.None);

        Assert.True(third.Refused);
        Assert.Contains("2 fetches", third.Text, StringComparison.Ordinal);
        Assert.Equal(2, transport.Calls);
        Assert.Equal(2, log.OfType<ToolCallFinished>().Count());
        Assert.Single(log.OfType<ToolCallRefused>());
    }

    private static SalonConfig AnyConfig() => SimulatedTestRepo.DefaultConfig with
    {
        Rights = new RightsConfig { WebRead = new WebReadConfig { Hosts = ["docs.example.com"], Any = true } },
    };

    private static StepRight AnyHost() => new() { Name = Rights.WebRead, Any = true };

    [Fact]
    public async Task Any_fetches_an_arbitrary_public_host_when_the_repository_offers_it()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, transport) = Make(repo, AnyConfig(), Author(AnyHost()));
        await using var _ = tools;

        var result = await tools.CallAsync(Rights.FetchTool, ["https://anywhere.example.org/a"], CancellationToken.None);

        Assert.False(result.Refused);
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("page text", result.Text, StringComparison.Ordinal);
        Assert.Equal(1, transport.Calls);
    }

    [Fact]
    public async Task A_grant_of_a_host_the_repository_does_not_offer_is_not_widened_by_any_being_offered_elsewhere()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, transport) = Make(repo, Config(), Author(Web("anywhere.example.org")));
        await using var _ = tools;

        var result = await tools.CallAsync(Rights.FetchTool, ["https://anywhere.example.org/a"], CancellationToken.None);

        Assert.NotEqual(0, result.ExitCode);
        Assert.Equal(0, transport.Calls);
    }

    [Theory]
    [InlineData("http://10.0.0.5/a")]
    [InlineData("http://127.0.0.1/a")]
    [InlineData("http://169.254.169.254/latest")]
    [InlineData("http://localhost/a")]
    public async Task Any_still_refuses_private_addresses(string url)
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, transport) = Make(repo, AnyConfig(), Author(AnyHost()));
        await using var _ = tools;

        var result = await tools.CallAsync(Rights.FetchTool, [url], CancellationToken.None);

        Assert.NotEqual(0, result.ExitCode);
        Assert.Equal(0, transport.Calls);
    }

    [Fact]
    public async Task Any_still_refuses_a_redirect_to_a_private_address()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, transport) = Make(repo, AnyConfig(), Author(AnyHost()), redirectTo: "http://192.168.1.10/inside");
        await using var _ = tools;

        var result = await tools.CallAsync(Rights.FetchTool, ["https://anywhere.example.org/a"], CancellationToken.None);

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("private", result.Text, StringComparison.Ordinal);
        Assert.Equal(1, transport.Calls);
    }

    [Fact]
    public void A_fetch_claims_nothing_from_the_resource_queue()
    {
        Assert.Empty(ToolCommands.Claims(Config(), Rights.FetchTool));
    }
}
