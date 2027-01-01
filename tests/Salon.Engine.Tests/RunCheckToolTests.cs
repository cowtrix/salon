using System.Runtime.CompilerServices;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>The tool an author runs a check of its workflow with, beside build and test.</summary>
public class RunCheckToolTests
{
    private const string Web = "echo web";

    private const string Failed = """
          Failed Some.Tests.A_test [12 ms]
          Error Message:
           the tour broke
          Stack Trace:
             at Some.Tests.A_test() in C:\repo\tests\SomeTests.cs:line 12

        Failed!  - Failed:     1, Passed:     1, Skipped:     0, Total:     2, Duration: 1 s - Some.Tests.dll (net10.0)
        """;

    private static SalonConfig WithWeb => DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = "echo ok", ["test"] = PassingTest, ["web"] = Web },
    };

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_author_of_a_plans_step_is_offered_run_check_only_where_the_repository_has_a_third_check(bool third)
    {
        const string document = "docs/salon/plans/TST-PL-1-a-plan.md";
        using var repo = new SimulatedTestRepo(third ? WithWeb : DefaultConfig);
        repo.ConfigureUserName("test");
        repo.Write(document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 1), 1000, ["src/**", "tests/**"], TimeProvider.System);
        ToolCallResult? called = null;
        var provider = new Probe(async request =>
        {
            File.WriteAllText(Path.Combine(request.WorkingDirectory, "src", "ok.txt"), "pass");
            if (request.Tools!.Names.Contains(ToolCommands.RunCheck))
            {
                called = await request.Tools.CallAsync(ToolCommands.RunCheck, ["web"], CancellationToken.None);
            }
        });
        var checks = new SimulatedChecks();
        checks.Table.Answers(Web, 0, "toured");
        var driver = repo.Driver(provider);
        driver.Commands = checks;

        await driver.StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });

        var author = provider.Requests.First(r => r.Kind == AgentStepKind.Author);
        Assert.Equal(third, author.Tools!.Names.Contains(ToolCommands.RunCheck));
        Assert.Equal(third, author.Prompt.Contains("`web`: `echo web`"));
        Assert.DoesNotContain(ToolCommands.RunCheck, provider.Requests.First(r => r.Kind != AgentStepKind.Author).Tools!.Names);
        if (third)
        {
            Assert.StartsWith("run_check web exited with code 0 after ", called!.Text);
            Assert.Contains("toured", called.Text);
        }
    }

    [Fact]
    public void An_author_of_documentation_is_not_offered_run_check()
    {
        var step = new Step { Id = "implement", Kind = StepKind.Author, WriteScope = ["docs/**"] };
        var workflow = new Workflow { Id = "w", Steps = [step, new Step { Id = "check", Kind = StepKind.Check, Checks = ["web"] }] };

        var tools = Rights.ToolsOf(WithWeb, step, Rights.ChecksOffered(step, workflow), naming: false, runnable: ToolCommands.Runnable(WithWeb, workflow));

        Assert.DoesNotContain(ToolCommands.RunCheck, tools);
    }

    [Theory]
    [InlineData("build")]
    [InlineData("test")]
    [InlineData("slow")]
    [InlineData("unnamed")]
    [InlineData("nope")]
    public async Task A_check_that_run_check_does_not_take_is_refused_and_not_run(string check)
    {
        var config = WithWeb with
        {
            Checks = new Dictionary<string, string>(WithWeb.Checks) { ["slow"] = "echo slow", ["unnamed"] = "echo unnamed" },
            LandingOnly = new HashSet<string> { "slow" },
        };
        using var repo = new SimulatedTestRepo(config);
        var table = new TableCommandRunner();
        var workflow = new Workflow { Id = "w", Steps = [new Step { Id = "check", Kind = StepKind.Check, Checks = ["build", "test", "web", "slow", "nope"] }] };
        var tools = Tools(repo, config, table, runnable: ToolCommands.Runnable(config, workflow));

        var result = await tools.CallAsync(ToolCommands.RunCheck, [check], CancellationToken.None);

        Assert.Equal($"Refused: '{check}' is not a check that run_check runs. It takes: `web`.", result.Text);
        Assert.Empty(table.CommandLines);
    }

    [Fact]
    public async Task A_call_runs_the_checks_own_command_and_claims_what_the_check_declares()
    {
        var config = WithWeb with { CheckClaims = new Dictionary<string, IReadOnlyDictionary<string, int>> { ["web"] = CheckQueueTests.Small } };
        using var repo = new SimulatedTestRepo(config);
        var table = new TableCommandRunner().Answers(Web, 0, "toured");
        var queue = new ToolQueueTests.FakeQueue();
        var tools = Tools(repo, config, table, queue);

        await tools.CallAsync(ToolCommands.RunCheck, ["web"], CancellationToken.None);

        Assert.Equal([Web], table.CommandLines);
        Assert.Equal(CheckQueueTests.Small, Assert.Single(queue.Requests).Claim);
    }

    [Fact]
    public async Task A_check_that_declares_no_claim_is_claimed_for_by_its_kept_runs_and_the_call_adds_to_them()
    {
        using var repo = new SimulatedTestRepo(WithWeb);
        using var folder = new TempFolder();
        var runs = new CommandRuns(folder.Path);
        // As the check step keeps a run of the check.
        runs.Record(repo.Root, CommandKinds.Check("web"), new MeasuredRun(200, 1_000, 1_000));
        var queue = new ToolQueueTests.FakeQueue { Runs = runs };
        var table = new TableCommandRunner().Answers(Web, duration: TimeSpan.FromSeconds(1), usage: new CommandUsage(50, 500));
        var tools = Tools(repo, WithWeb, table, queue);

        await tools.CallAsync(ToolCommands.RunCheck, ["web"], CancellationToken.None);

        // The kept run and a quarter more; a check never measured claims a third of the budget.
        Assert.Equal(250, Assert.Single(queue.Requests).Claim[ResourceNames.Memory]);
        Assert.Equal([200, 50], runs.Of(repo.Root, CommandKinds.Check("web")).Select(run => run.PeakMemoryMb));
    }

    [Fact]
    public async Task Report_gives_a_failed_test_of_a_check_that_has_a_reader()
    {
        var config = WithWeb with { CheckReaders = new Dictionary<string, string?> { ["web"] = "dotnet-test" } };
        using var repo = new SimulatedTestRepo(config);
        var tools = Tools(repo, config, new TableCommandRunner().Answers(Web, 1, Failed));

        var ran = await tools.CallAsync(ToolCommands.RunCheck, ["web"], CancellationToken.None);
        var detail = await tools.CallAsync(ToolCommands.Report, ["Some.Tests.A_test"], CancellationToken.None);

        Assert.Contains("The run failed (dotnet-test).", ran.Text);
        Assert.Contains("This is call 1.", ran.Text);
        Assert.StartsWith("From call 1 (run_check web).", detail.Text);
        Assert.Contains("SomeTests.cs:line 12", detail.Text);
    }

    [Fact]
    public async Task A_check_that_runs_alone_is_not_run_beside_another_run_of_itself()
    {
        var config = WithWeb with { Alone = new HashSet<string> { "web" } };
        using var repo = new SimulatedTestRepo(config);
        using var folder = new TempFolder();
        var data = folder.Path;
        var table = new TableCommandRunner().Answers(Web, 0, "toured");
        var tools = Tools(repo, config, table, data: data, callWait: TimeSpan.FromMilliseconds(200));
        using var other = new CheckTurn(data);
        await other.TakeAsync(repo.Root, "web", () => false, CancellationToken.None);

        var waited = await tools.CallAsync(ToolCommands.RunCheck, ["web"], CancellationToken.None);

        Assert.Contains("another run of `web` is under way", waited.Text);
        Assert.Contains("Nothing ran.", waited.Text);
        Assert.Empty(table.CommandLines);

        other.Dispose();
        await tools.CallAsync(ToolCommands.RunCheck, ["web"], CancellationToken.None);

        Assert.Equal([Web], table.CommandLines);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_turn_of_a_check_that_runs_alone_is_let_go_when_its_run_is_stopped_or_out_of_time(bool stopped)
    {
        var config = WithWeb with { Alone = new HashSet<string> { "web" } };
        using var repo = new SimulatedTestRepo(config);
        using var folder = new TempFolder();
        var data = folder.Path;
        var table = stopped ? new TableCommandRunner().HoldsUntilStopped(Web) : new TableCommandRunner().TimesOut(Web);
        var tools = Tools(repo, config, table, data: data);
        using var stop = new CancellationTokenSource();

        var running = tools.CallAsync(ToolCommands.RunCheck, ["web"], stop.Token);
        await table.ArrivedAsync(TimeSpan.FromSeconds(120));
        if (stopped)
        {
            await stop.CancelAsync();
        }

        await Record.ExceptionAsync(() => running.WaitAsync(TimeSpan.FromSeconds(120)));

        using (var next = new CheckTurn(data))
        {
            await next.TakeAsync(repo.Root, "web", () => false, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(30));
        }
    }

    internal static StepTools Tools(
        SimulatedTestRepo repo, SalonConfig config, ICommandRunner runner, IResourceQueue? queue = null,
        IReadOnlyList<string>? runnable = null, string? data = null, TimeSpan? callWait = null, Action<TaskEvent>? appended = null)
    {
        var (repository, copy) = repo.AddCopy();
        var step = new Step { Id = "implement", Kind = StepKind.Author, WriteScope = ["src/**"] };
        var seq = 0;
        return new StepTools(
            config, step, 1, copy, repository, TimeSpan.FromMinutes(1),
            paths => WriteDecision.OutsideScope(step, Policy.ProtectedPaths(config), paths),
            e =>
            {
                var stamped = e with { Seq = ++seq };
                appended?.Invoke(stamped);
                return stamped;
            },
            new Salon.SourceControl.Simulated.SimulatedSourceControl(),
            runner,
            TimeProvider.System,
            queue,
            () => false,
            afterStarted: null,
            naming: false,
            commands: true,
            taskId: "task-1",
            callWait: callWait,
            runChecks: new StepChecks(runnable ?? ["web"], data));
    }

    private sealed class Probe(Func<StepRequest, Task> body) : IAgentProvider
    {
        private readonly List<StepRequest> _requests = [];

        public string Name => "probe";

        public ProviderCapabilities Capabilities => ProviderCapabilities.CallsTools;

        public IReadOnlyList<StepRequest> Requests => _requests;

        public async IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            _requests.Add(request);
            if (request.Kind == AgentStepKind.Author)
            {
                await body(request);
            }

            yield return new AgentFinished("done", Succeeded: true);
        }
    }
}
