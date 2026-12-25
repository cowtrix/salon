using System.Net;
using System.Text;
using System.Text.Json;
using Salon.Core;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

public sealed class KeptSourcesTests
{
    internal const string TaskId = "20261225-1200-reviewed";
    private const string Asked = "https://found.example.net/guide";
    private const string Moved = "https://found.example.net/moved/guide";
    private const string Time = "Time: 2026-12-25T14:20:05Z";

    private sealed class FakeResolver : IHostResolver
    {
        public Task<IReadOnlyList<IPAddress>> ResolveAsync(string host, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<IPAddress>>([IPAddress.Parse("93.184.216.34")]);
    }

    /// <summary>Answers with each of the <see cref="Redirects"/> in turn, and then with <see cref="Page"/>.</summary>
    internal sealed class FakeTransport : IWebTransport
    {
        public Queue<string> Redirects { get; } = new();

        public string Page { get; set; } = "page text";

        public int Status { get; set; } = 200;

        public int Requests { get; private set; }

        public Task<WebTransportResponse> GetAsync(Uri url, IPAddress address, CancellationToken cancellation)
        {
            Requests++;
            return Task.FromResult(Redirects.TryDequeue(out var target)
                ? new WebTransportResponse(302, target, new MemoryStream())
                : new WebTransportResponse(Status, null, new MemoryStream(Encoding.UTF8.GetBytes(Page))));
        }
    }

    /// <summary>Answers each query with the one URL that is the query.</summary>
    internal sealed class FakeSearch : IWebSearchTransport
    {
        public string Title { get; set; } = "A page";

        public int Status { get; set; } = 200;

        public bool Nothing { get; set; }

        public Task<WebSearchResponse> PostAsync(Uri url, string key, string json, CancellationToken cancellation)
        {
            using var sent = JsonDocument.Parse(json);
            var query = sent.RootElement.GetProperty("query").GetString()!;
            object[] results = Nothing ? [] : [new { title = Title, url = query }];
            var answer = JsonSerializer.Serialize(new { results });
            return Task.FromResult(new WebSearchResponse(Status, new MemoryStream(Encoding.UTF8.GetBytes(answer))));
        }
    }

    internal static (StepTools Tools, FakeTransport Transport, FakeSearch Search) Make(
        SimulatedTestRepo repo, List<TaskEvent> log, IReadOnlyCollection<string>? found = null, string id = "implement")
    {
        var config = SimulatedTestRepo.DefaultConfig with
        {
            Rights = new RightsConfig { Search = new SearchConfig { Provider = "tavily" } },
        };
        var step = new Step { Id = id, Kind = StepKind.Author, WriteScope = ["src/**"], Rights = [new() { Name = Rights.Search }] };
        var transport = new FakeTransport();
        var search = new FakeSearch();
        var time = new HardeningTests.FixedTime(new(2026, 12, 25, 14, 20, 5, TimeSpan.Zero));
        var source = repo.Source.Open(repo.Root, new Signature("test", "test@localhost"));
        var folder = Directory.CreateTempSubdirectory("salon-kept-").FullName;
        var tools = new StepTools(
            config, step, 1, source.AddWorkingCopy(folder, source.Head()),
            source, TimeSpan.FromMinutes(1), _ => [],
            e => { var stamped = e with { Seq = log.Count + 1 }; log.Add(stamped); return stamped; },
            repo.Source, new ShellCommandRunner(repo.Source), time, resources: null, taskId: TaskId,
            fetcher: new WebFetcher(transport, new FakeResolver()),
            searcher: new WebSearcher(search, TimeProvider.System), searchKey: "tvly-key", found: found);
        return (tools, transport, search);
    }

    private static Task<ToolCallResult> SearchFor(StepTools tools, string query) =>
        tools.CallAsync(Rights.SearchTool, [query], CancellationToken.None);

    private static Task<ToolCallResult> Fetch(StepTools tools, string url) =>
        tools.CallAsync(Rights.FetchTool, [url], CancellationToken.None);

    private static string Sources(SimulatedTestRepo repo) => Path.Combine(repo.TasksDirectory, TaskId, "sources");

    private static Dictionary<string, string> Kept(SimulatedTestRepo repo) =>
        Directory.Exists(Sources(repo))
            ? Directory.GetFiles(Sources(repo)).ToDictionary(path => Path.GetFileName(path), File.ReadAllText)
            : [];

    [Fact]
    public async Task A_page_longer_than_the_log_keeps_is_kept_whole()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, transport, _) = Make(repo, [], found: [Asked]);
        await using var _ = tools;
        transport.Page = new string('a', StepTools.FetchLogLimit * 3) + "the last words";

        var result = await Fetch(tools, Asked);

        Assert.Contains("the last words", result.Text, StringComparison.Ordinal);
        Assert.Equal($"URL: {Asked}\nFinal URL: {Asked}\n{Time}\n\n{transport.Page}", Kept(repo)["implement-1.txt"]);
    }

    [Fact]
    public async Task The_whole_answer_of_a_search_is_kept_with_its_query()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, search) = Make(repo, []);
        await using var _ = tools;
        search.Title = new string('t', StepTools.FetchLogLimit * 2);

        var result = await SearchFor(tools, Asked);

        Assert.Equal($"Query: {Asked}\n{Time}\n\n{result.Text}", Kept(repo)["implement-1.txt"]);
    }

    [Fact]
    public async Task A_redirected_fetch_is_recorded_under_the_url_it_ended_at_too()
    {
        using var repo = new SimulatedTestRepo();
        var log = new List<TaskEvent>();
        var (tools, transport, _) = Make(repo, log, found: [Asked]);
        await using var _ = tools;
        transport.Redirects.Enqueue(Moved);

        await Fetch(tools, Asked);

        var both = $"URL: {Asked}\nFinal URL: {Moved}\n";
        Assert.StartsWith(both, Kept(repo)["implement-1.txt"], StringComparison.Ordinal);
        Assert.StartsWith(both, Assert.Single(log.OfType<ToolCallFinished>()).Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_resumed_attempt_adds_files_and_leaves_those_written_before()
    {
        using var repo = new SimulatedTestRepo();
        var log = new List<TaskEvent>();
        var (first, _, _) = Make(repo, log);
        await using (first)
        {
            await SearchFor(first, Asked);
            await Fetch(first, Asked);
        }
        var before = Kept(repo);

        // It keeps its number, so only the call's number tells its files from the earlier ones.
        var (second, transport, _) = Make(repo, log, found: [Asked]);
        await using var _ = second;
        transport.Page = "another text";
        await Fetch(second, Asked);

        var after = Kept(repo);
        Assert.Equal(2, before.Count);
        Assert.Equal(3, after.Count);
        Assert.All(before, file => Assert.Equal(file.Value, after[file.Key]));
    }

    [Fact]
    public async Task A_call_that_returned_no_text_from_the_web_leaves_no_file()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, transport, search) = Make(repo, [], found: [Asked]);
        await using var _ = tools;
        transport.Status = 404;
        await Fetch(tools, Asked);
        search.Nothing = true;
        await SearchFor(tools, "nothing to find");
        search.Status = 500;
        await SearchFor(tools, "no service");

        Assert.Empty(Kept(repo));
    }

    [Theory]
    [InlineData(Rights.SearchTool)]
    [InlineData(Rights.FetchTool)]
    public async Task A_call_whose_file_cannot_be_written_fails_and_what_is_there_stays(string tool)
    {
        using var repo = new SimulatedTestRepo();
        var log = new List<TaskEvent>();
        var (tools, _, _) = Make(repo, log, found: tool == Rights.FetchTool ? [Asked] : []);
        await using var _ = tools;
        Directory.CreateDirectory(Sources(repo));
        File.WriteAllText(Path.Combine(Sources(repo), "implement-1.txt"), "already there");

        var result = await tools.CallAsync(tool, [Asked], CancellationToken.None);

        Assert.Null(result.ExitCode);
        Assert.DoesNotContain(WebFetcher.UntrustedTag, result.Text, StringComparison.Ordinal);
        Assert.Equal("already there", Assert.Single(Kept(repo)).Value);
        Assert.Equal(ToolCallFinished.Failed, Assert.Single(log.OfType<ToolCallFinished>()).End);
        // A search that failed found nothing that may be read.
        if (tool == Rights.SearchTool)
            Assert.True((await Fetch(tools, Asked)).Refused);
    }
}
