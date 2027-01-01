using Salon.Core;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class StepToolAccountTests : IDisposable
{
    private static readonly StepRight Web = new() { Name = Rights.WebRead, Hosts = ["docs.example.com"] };

    private readonly SimulatedTestRepo _repo = new();

    public void Dispose() => _repo.Dispose();

    [Theory]
    [InlineData(ProviderCapabilities.CallsTools)]
    [InlineData(ProviderCapabilities.CallsTools | ProviderCapabilities.NeedsFileTools)]
    [InlineData(ProviderCapabilities.None)]
    [InlineData(ProviderCapabilities.AcceptsToolServer)]
    public async Task Eligibility_today_is_what_reaches_the_provider(ProviderCapabilities capabilities)
    {
        var config = DefaultConfig with
        {
            Scopes = new Dictionary<string, ScopeConfig> { ["code"] = new() { Paths = ["src/**"] } },
            Rights = new RightsConfig { WebRead = new WebReadConfig { Hosts = ["docs.example.com"], Fetches = 5 } },
        };
        _repo.WriteConfig(config);
        _repo.ConfigureUserName("test");
        _repo.Write("docs/salon/plans/TST-PL-1-a-plan.md", "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.Commit("A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, new("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
        var assembled = Assembly.Build(
            """
            { "id": "w", "steps": [
              { "id": "write", "step": "implement", "model": "strong", "territories": ["code"],
                "rights": [ { "name": "web-read", "hosts": ["docs.example.com"] } ] },
              { "id": "check", "step": "check" },
              { "id": "review", "step": "review", "model": "verifier", "verifies": ["write"] },
              { "id": "approve", "step": "approve" } ],
              "loops": [ { "from": "check", "backTo": "write", "limit": 3 } ] }
            """,
            config,
            Assembly.Id).Workflow!;
        var provider = new Capturing(new FakeProvider(new FakeScript { Steps = { ["write"] = [Failing, Passing] } }), capabilities);

        await Driven(provider).StartAsync(
            assembled, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"], Description = "Carry on from TST-TK-99." });

        var requests = provider.Requests.ToList();
        Assert.Equal([("write", 1), ("write", 2), ("review", 1)], requests.Select(r => (r.StepId, r.Attempt)));
        foreach (var request in requests)
        {
            var today = Assert.Single(Explain("t", request.StepId, request.Attempt, provider).ToolsToday);
            Assert.Equal(request.Tools?.Names ?? [], today.Eligible);
            // Whether the repository had a submodule is not in the records, so a step that writes may have had the tool.
            Assert.Equal(request is { Tools: not null, StepId: "write" } ? [MoveSubmodule.Tool] : [], today.Undecided);
        }

        // The names docs/salon/manual/plugins/design.md lists in "A worked comparison", with copy and move beside delete.
        if (capabilities == ProviderCapabilities.CallsTools)
        {
            string[] worked =
            [
                "delete", "copy", "move", "build", "test", "report", "name_task", "cannot_do", "describe_change", "plan_step",
                "send_report", "report_friction", "post", "read_board", "withdraw_post", "fetch", "read_log",
            ];
            Assert.Equal(worked, requests[0].Tools!.Names);
            Assert.Equal(worked.Where(name => name != "name_task"), requests[1].Tools!.Names);
            Assert.Contains(Rights.ReadSourcesTool, requests[2].Tools!.Names);
            Assert.Contains(Texts.Template("web-sources-review"), requests[2].Prompt, StringComparison.Ordinal);
        }
        else if (capabilities == ProviderCapabilities.None)
        {
            Assert.All(requests, request => Assert.Empty(request.Tools?.Names ?? []));
        }

        // Naming is for a first attempt alone, where anything is carried at all.
        var carried = capabilities.HasFlag(ProviderCapabilities.CallsTools);
        Assert.Equal(carried, Today("write", 1).Eligible.Contains(TaskNames.Tool));
        Assert.DoesNotContain(TaskNames.Tool, Today("write", 2).Eligible);
        Assert.Equal((true, false), (Holds(Today("write", 1), ToolCondition.Naming), Holds(Today("write", 2), ToolCondition.Naming)));
        Assert.Equal(carried, Holds(Today("write", 1), ToolCondition.Transport));

        ToolsToday Today(string step, int attempt) => Assert.Single(Explain("t", step, attempt, provider).ToolsToday);
    }

    [Fact]
    public async Task Each_start_keeps_its_own_calls_and_refusals_and_a_refusal_adds_to_no_grant_or_offer()
    {
        FakeToolCall Call(string tool) => new() { Tool = tool, Select = tool == TaskNames.Tool ? ["A name", "🔧"] : [] };
        var script = new FakeScript
        {
            Steps =
            {
                ["implement"] =
                [
                    Failing with { ToolCalls = [Call(TaskNames.Tool), Call(ToolCommands.Build), Call(Rights.FetchTool)] },
                    Passing with { ToolCalls = [Call(ToolCommands.Test)] },
                ],
            },
        };
        var provider = new Capturing(new FakeProvider(script), ProviderCapabilities.CallsTools);
        var interrupted = Driven(provider);
        interrupted.Probe = (point, step, _) => point == DriverPoint.AfterProvider && step == "implement";
        await Assert.ThrowsAsync<DriverInterruptedException>(
            () => interrupted.StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "t" }));
        await Driven(provider).ResumeAsync("t");

        var first = Explain("t", "implement", 1, provider);
        var second = Explain("t", "implement", 2, provider);

        var starts = _repo.Events("t").OfType<StepStarted>().Where(s => s.StepId == "implement").ToList();
        Assert.Equal([1, 1, 2], starts.Select(s => s.Attempt));
        Assert.Equal([starts[0].Seq, starts[1].Seq], first.Tools.Select(t => t.Start));
        // Naming leaves a TaskNamed and no call. The name is there for the second start, so the same call is refused it.
        Assert.Single(_repo.Events("t").OfType<TaskNamed>());
        Assert.Equal([ToolCommands.Build], first.Tools[0].Calls.Select(c => c.Tool));
        Assert.Equal([Rights.FetchTool], first.Tools[0].Refusals.Select(r => r.Tool));
        Assert.Equal([ToolCommands.Build], first.Tools[1].Calls.Select(c => c.Tool));
        Assert.Equal([TaskNames.Tool, Rights.FetchTool], first.Tools[1].Refusals.Select(r => r.Tool));
        Assert.Equal([ToolCommands.Test], Assert.Single(second.Tools).Calls.Select(c => c.Tool));
        Assert.Empty(second.Tools[0].Refusals);
        Assert.All(first.Tools[0].Calls, c => Assert.Equal((ToolCallFinished.Completed, 1), (c.End, c.Source.Attempt)));
        var logged = _repo.Events("t").OfType<ToolCallRefused>().First();
        Assert.Equal(new FactSource("events.jsonl", nameof(ToolCallRefused), logged.Seq, 1), first.Tools[0].Refusals[0].Source);

        Assert.All(first.Writing.Grants, grant => Assert.Empty(grant.Rights));
        Assert.All(first.ToolsToday, today => Assert.DoesNotContain(Rights.FetchTool, today.Eligible.Concat(today.Undecided)));
        var requests = provider.Requests.Where(r => r.StepId == "implement").ToList();
        Assert.Equal(requests.Take(2).Select(r => r.Tools!.Names), first.ToolsToday.Select(t => t.Eligible));
    }

    [Fact]
    public void An_old_log_with_no_calls_or_grants_leaves_the_offer_unknown_and_names_what_is_missing()
    {
        var task = new SavedTask(
            "old",
            new Workflow { Id = "w", Steps = [new Step { Id = "write", Kind = StepKind.Author, WriteScope = ["src/**"], Rights = [Web, new() { Name = Rights.Search }] }] },
            null,
            [new StepStarted { Seq = 2, StepId = "write", Attempt = 1, BaseCommit = "abc" }]);
        _repo.Write(SalonConfig.RelativePath, "not json");

        var explanation = Explain(task, "write", null, TodaysTools.Inputs(_repo.Root, provider: null, toolServer: false));

        Assert.Empty(Assert.Single(explanation.Tools).Calls);
        Assert.Equal(2, Assert.Single(explanation.Unknown, u => u.Fact == Fact.ToolOffer).Seq);
        var today = Assert.Single(explanation.ToolsToday);
        Assert.Empty(today.Eligible);
        Assert.Contains(DescribeChange.Tool, today.Undecided);
        Assert.Contains(Rights.SearchTool, today.Undecided);
        Assert.All(
            [
                ToolCondition.Naming, ToolCondition.PlanSteps, ToolCondition.CitedLogs, ToolCondition.FileTools, ToolCondition.WebRead, ToolCondition.Search,
                ToolCondition.ProjectCommands, ToolCondition.AddressRequests, ToolCondition.Transport, ToolCondition.FollowUps,
            ],
            condition => Assert.Null(Holds(today, condition)));
        Assert.True(Holds(today, ToolCondition.Checks));
    }

    [Fact]
    public void A_step_holding_only_search_has_fetch_undecided_while_the_configuration_cannot_be_read()
    {
        var task = new SavedTask(
            "old",
            new Workflow { Id = "w", Steps = [new Step { Id = "write", Kind = StepKind.Author, WriteScope = ["src/**"], Rights = [new() { Name = Rights.Search }] }] },
            null,
            [new StepStarted { Seq = 2, StepId = "write", Attempt = 1, BaseCommit = "abc" }]);
        _repo.Write(SalonConfig.RelativePath, "not json");

        var explanation = Explain(task, "write", null, TodaysTools.Inputs(_repo.Root, provider: null, toolServer: false));

        Assert.Single(Assert.Single(explanation.ToolsToday).Undecided, tool => tool == Rights.FetchTool);
    }

    [Fact]
    public void A_check_beside_build_and_test_gives_project_commands_to_an_author_and_not_to_a_reviewer()
    {
        _repo.WriteConfig(DefaultConfig with { Checks = new Dictionary<string, string> { ["web"] = "echo web" } });
        var task = new SavedTask(
            "t",
            new Workflow
            {
                Id = "w",
                Steps =
                [
                    new Step { Id = "write", Kind = StepKind.Author, WriteScope = ["src/**"] },
                    new Step { Id = "check", Kind = StepKind.Check, Checks = ["web"] },
                    new Step { Id = "review", Kind = StepKind.Verify, Verifies = ["write"] },
                ],
            },
            null,
            []);
        var tools = TodaysTools.Inputs(_repo.Root, provider: null, toolServer: false);

        bool? Commands(string step) => Holds(Assert.Single(Explain(task, step, null, tools).ToolsToday), ToolCondition.ProjectCommands);

        Assert.Equal((true, false), (Commands("write"), Commands("review")));
    }

    private static bool? Holds(ToolsToday today, ToolCondition condition) => today.Conditions.Single(c => c.Condition == condition).Holds;

    private Driver Driven(IAgentProvider provider)
    {
        var driver = _repo.Driver(provider);
        driver.Commands = new SimulatedChecks();
        return driver;
    }

    private StepExplanation Explain(string taskId, string stepId, int attempt, IAgentProvider provider) =>
        Explain(_repo.Saved(taskId), stepId, attempt, TodaysTools.Inputs(_repo.Root, provider, toolServer: false));

    private static StepExplanation Explain(SavedTask task, string stepId, int? attempt, TodaysToolInputs tools) =>
        StepExplanation.Of(
            task, StepSelection.Select(task, stepId, attempt, out _)!, [], new(Policy.BuiltInProtectedPaths, TodaysInput.Build, null),
            tools, withRole: false);

    /// <summary>The fake under other capabilities: what each request carries is what the real driver made of them.</summary>
    private sealed class Capturing(FakeProvider fake, ProviderCapabilities capabilities) : IAgentProvider
    {
        public string Name => fake.Name;

        public ProviderCapabilities Capabilities => capabilities;

        public IReadOnlyList<StepRequest> Requests => fake.Requests;

        public IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken) =>
            fake.RunStepAsync(request, cancellationToken);
    }
}
