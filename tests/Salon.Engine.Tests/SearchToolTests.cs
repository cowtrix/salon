using System.Text;
using System.Text.Json;
using Salon.Core;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

public sealed class SearchToolTests
{
    private const string Key = "tvly-secret-key";

    private sealed class FakeSearch : IWebSearchTransport
    {
        public List<string> Queries { get; } = [];

        public string Url { get; init; } = "https://docs.example.com/found";

        public Exception? Throws { get; init; }

        /// <summary>Run as a query is sent, with what was sent.</summary>
        public Action<string>? Sending { get; set; }

        public Task<WebSearchResponse> PostAsync(Uri url, string key, string json, CancellationToken cancellation)
        {
            using var sent = JsonDocument.Parse(json);
            var query = sent.RootElement.GetProperty("query").GetString()!;
            Queries.Add(query);
            Sending?.Invoke(query);
            if (Throws is not null)
            {
                throw Throws;
            }

            var answer = JsonSerializer.Serialize(new { results = new[] { new { title = "A page", url = Url } } });
            return Task.FromResult(new WebSearchResponse(200, new MemoryStream(Encoding.UTF8.GetBytes(answer))));
        }
    }

    private static SalonConfig Config(int? queries = null) => SimulatedTestRepo.DefaultConfig with
    {
        Rights = new RightsConfig { Search = new SearchConfig { Provider = "tavily", Queries = queries } },
    };

    private static StepRight Search => new() { Name = Rights.Search };

    private static Step Author(params StepRight[] rights) =>
        new() { Id = "implement", Kind = StepKind.Author, WriteScope = ["src/**"], Rights = rights.Length == 0 ? null : rights };

    private static (StepTools Tools, List<TaskEvent> Log) Make(
        SimulatedTestRepo repo, SalonConfig config, Step step, FakeSearch search, int searched = 0)
    {
        var log = new List<TaskEvent>();
        var source = repo.Source.Open(repo.Root, new Signature("test", "test@localhost"));
        var folder = Directory.CreateTempSubdirectory("salon-search-").FullName;
        var tools = new StepTools(
            config, step, 1, source.AddWorkingCopy(folder, source.Head()),
            source, TimeSpan.FromMinutes(1), _ => [],
            e => { var stamped = e with { Seq = log.Count + 1 }; log.Add(stamped); return stamped; },
            repo.Source, new ShellCommandRunner(repo.Source), TimeProvider.System, resources: null,
            searcher: new WebSearcher(search, TimeProvider.System), searched: searched, searchKey: Key);
        return (tools, log);
    }

    private static Task<ToolCallResult> Send(StepTools tools, string query) =>
        tools.CallAsync(Rights.SearchTool, [query], CancellationToken.None);

    [Fact]
    public async Task A_step_is_offered_search_and_has_a_call_carried_out_only_where_it_holds_the_right()
    {
        using var repo = new SimulatedTestRepo();
        var search = new FakeSearch();
        var (granted, _) = Make(repo, Config(), Author(Search), search);
        await using var first = granted;
        Assert.Contains(Rights.SearchTool, granted.Names);

        Step[] without =
        [
            Author(),
            new() { Id = "review", Kind = StepKind.Verify, Rights = [Search] },
        ];
        foreach (var step in without)
        {
            var (tools, log) = Make(repo, Config(), step, search);
            await using var _ = tools;

            var result = await Send(tools, "a query");

            Assert.DoesNotContain(Rights.SearchTool, tools.Names);
            Assert.True(result.Refused);
            Assert.Empty(log.OfType<ToolCallStarted>());
        }

        Assert.Empty(search.Queries);
    }

    [Fact]
    public async Task A_query_is_on_the_log_whole_before_it_is_sent_and_the_urls_that_come_back_are_kept_whole()
    {
        using var repo = new SimulatedTestRepo();
        var query = new string('q', 400);
        var search = new FakeSearch { Url = "https://docs.example.com/" + new string('a', 5000) };
        var (tools, log) = Make(repo, Config(), Author(Search), search);
        await using var _ = tools;
        IReadOnlyList<string>? logged = null;
        search.Sending = _ => logged = log.OfType<ToolCallStarted>().SingleOrDefault()?.Select;

        var result = await Send(tools, query);

        Assert.Equal(query, Assert.Single(logged!));
        Assert.Equal(query, Assert.Single(search.Queries));
        var finished = Assert.Single(log.OfType<ToolCallFinished>());
        Assert.Equal(search.Url, Assert.Single(finished.Urls));
        Assert.Contains("A page", finished.Output, StringComparison.Ordinal);
        Assert.Contains(search.Url, result.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(401)]
    public async Task An_empty_or_too_long_query_is_refused_and_neither_sent_nor_counted(int length)
    {
        using var repo = new SimulatedTestRepo();
        var search = new FakeSearch();
        var (tools, log) = Make(repo, Config(), Author(Search), search);
        await using var _ = tools;

        var result = await Send(tools, new string('q', length));

        Assert.True(result.Refused);
        Assert.Empty(search.Queries);
        Assert.False(TaskState.Fold(log).Searches.ContainsKey("implement"));
    }

    [Fact]
    public async Task The_query_limit_is_for_the_step_over_all_its_attempts()
    {
        using var repo = new SimulatedTestRepo();
        var search = new FakeSearch();
        var (first, log) = Make(repo, Config(queries: 2), Author(Search), search);
        await using (first)
        {
            await Send(first, "one");
        }

        var (second, secondLog) = Make(repo, Config(queries: 2), Author(Search), search, searched: TaskState.Fold(log).Searches["implement"]);
        await using var _ = second;

        await Send(second, "two");
        var third = await Send(second, "three");

        Assert.True(third.Refused);
        Assert.Contains("2 searches", third.Text, StringComparison.Ordinal);
        Assert.Equal(["one", "two"], search.Queries);
        Assert.Single(secondLog.OfType<ToolCallRefused>());
    }

    [Fact]
    public async Task A_search_that_throws_ends_as_a_failed_call_that_counts_and_names_no_key()
    {
        using var repo = new SimulatedTestRepo();
        var search = new FakeSearch { Throws = new NotSupportedException($"cannot unpack the answer to {Key}") };
        var (tools, log) = Make(repo, Config(), Author(Search), search);
        await using var _ = tools;

        var result = await Send(tools, "a query");

        var finished = Assert.Single(log.OfType<ToolCallFinished>());
        Assert.Equal(ToolCallFinished.Failed, finished.End);
        Assert.Contains("cannot unpack", finished.Output, StringComparison.Ordinal);
        Assert.DoesNotContain(Key, finished.Output, StringComparison.Ordinal);
        Assert.DoesNotContain(Key, result.Text, StringComparison.Ordinal);
        Assert.Equal(1, TaskState.Fold(log).Searches["implement"]);
    }

    private static Workflow Searching() =>
        Templates.Load("direct") is var flow
            ? flow with { Steps = [.. flow.Steps.Select(s => s.Id == "implement" ? s with { Rights = [Search] } : s)] }
            : throw new InvalidOperationException();

    private static Driver DriverOver(SimulatedTestRepo repo, FakeProvider provider, string? searchKey)
    {
        var driver = repo.Driver(provider, searchKey: searchKey);
        driver.Commands = new TableCommandRunner().Answers("echo ok", 0, "ok").Answers(SimulatedTestRepo.PassingTest, 0, "pass");
        return driver;
    }

    [Fact]
    public async Task A_step_holding_search_calls_no_model_while_no_key_is_set_and_runs_on_a_retry_once_it_is()
    {
        using var repo = new SimulatedTestRepo(Config());
        var script = Script(Passing);
        script.Steps["prepare"] = [Writes("src/prepared.txt", "ready")];
        var provider = new FakeProvider(script);
        // A step that holds no search runs first, and needs no key.
        var flow = Searching();
        flow = flow with
        {
            Steps =
            [
                flow.Steps[0] with { Id = "prepare", Rights = null },
                .. flow.Steps.Select(s => s.Kind == StepKind.Author ? s : s with { Verifies = [.. s.Verifies, "prepare"] }),
            ],
        };

        var stopped = await DriverOver(repo, provider, searchKey: null).StartAsync(flow, new TaskOptions());

        Assert.Equal(TaskOutcome.Escalated, stopped.Outcome);
        Assert.Equal("prepare", Assert.Single(provider.Requests).StepId);
        var escalated = Assert.Single(repo.Events(stopped.TaskId).OfType<Escalated>());
        Assert.Equal("implement", escalated.StepId);
        Assert.Contains("Set SALON_SEARCH_KEY and restart the server", escalated.Reason, StringComparison.Ordinal);

        await DriverOver(repo, provider, Key).RetryAsync(stopped.TaskId);

        Assert.Equal([("prepare", 1), ("implement", 1)], provider.Requests.Where(r => r.Kind == AgentStepKind.Author).Select(r => (r.StepId, r.Attempt)));
    }

    [Fact]
    public async Task A_step_a_review_sent_back_is_still_told_why_after_it_stopped_for_the_key_and_was_retried()
    {
        using var repo = new SimulatedTestRepo(Config());
        var script = Script(Passing, Writes("src/ok.txt", "pass\n"));
        // The review uses up the budget, so the task stops before the author runs again, and the key can go meanwhile.
        script.Steps["review"] = [new() { Succeeded = false, Result = "- mend the thing", InputTokens = 1000 }, new()];
        var provider = new FakeProvider(script);
        var flow = Templates.Load("reviewed");
        flow = flow with { Steps = [.. flow.Steps.Select(s => s.Id == "implement" ? s with { Rights = [Search] } : s)] };
        var stopped = await DriverOver(repo, provider, Key).StartAsync(flow, new TaskOptions { Budget = 500 });
        Assert.Equal(TaskOutcome.BudgetExceeded, stopped.Outcome);
        var unkeyed = await DriverOver(repo, provider, searchKey: null).RaiseBudgetAsync(stopped.TaskId, 1_000_000);
        Assert.Equal(TaskOutcome.Escalated, unkeyed.Outcome);

        await DriverOver(repo, provider, Key).RetryAsync(stopped.TaskId);

        var again = provider.Requests.Single(r => r.StepId == "implement" && r.Attempt == 2);
        Assert.Contains("Step `review` did not pass", again.Prompt, StringComparison.Ordinal);
        Assert.Contains("- mend the thing", again.Prompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_retried_step_is_not_given_its_queries_again()
    {
        using var repo = new SimulatedTestRepo(Config(queries: 1));
        List<FakeToolCall> call = [new() { Tool = Rights.SearchTool, Select = ["a query"] }];
        var provider = new FakeProvider(Script(new FakeAttempt { ToolCalls = call, Succeeded = false }, Passing with { ToolCalls = call }));
        var search = new FakeSearch();
        var driver = DriverOver(repo, provider, Key);
        driver.Searcher = new WebSearcher(search, TimeProvider.System);

        var failed = await driver.StartAsync(Searching(), new TaskOptions());
        if (failed.Outcome == TaskOutcome.Escalated)
        {
            await driver.RetryAsync(failed.TaskId);
        }

        Assert.Single(search.Queries);
        var refused = Assert.Single(repo.Events(failed.TaskId).OfType<ToolCallRefused>());
        Assert.Equal(2, refused.Attempt);
    }
}
