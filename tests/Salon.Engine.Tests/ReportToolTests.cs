using System.Runtime.CompilerServices;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

/// <summary>What an agent's own call to build or test returns, and the report tool that asks for more.</summary>
[Trait("Tier", "process")]
public class ReportToolTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    private static readonly string Slow = OperatingSystem.IsWindows() ? "ping -n 61 127.0.0.1 > nul" : "sleep 60";

    private const string Failed = """
          Failed Some.Tests.A_test [12 ms]
          Error Message:
           Assert.Equal() Failure
           Expected: 1
           Actual:   2
          Stack Trace:
             at Some.Tests.A_test() in C:\repo\tests\SomeTests.cs:line 12
             at Some.Tests.Helper() in C:\repo\tests\SomeTests.cs:line 40
          Standard Output Messages:
           hello from the test

          Failed Other.Tests.B_test [3 ms]
          Error Message:
           boom

        Failed!  - Failed:     2, Passed:     1, Skipped:     0, Total:     3, Duration: 1 s - Some.Tests.dll (net10.0)
        """;

    private const string Aborted = """
        Test Run Aborted.
        The active test run was aborted. Reason: Test host process crashed
        """;

    private static SalonConfig Config(string testCommand, string? reader = "dotnet-test") =>
        DefaultConfig with
        {
            Tools = new ToolsConfig { Test = new ToolCommand { Command = testCommand } },
            CheckReaders = reader is null ? new Dictionary<string, string?>() : new Dictionary<string, string?> { ["test"] = reader },
        };

    private static string Show(string file) => OperatingSystem.IsWindows() ? $"type {file}" : $"cat {file}";

    private static TestRepo RepoWith(string command, string? reader = "dotnet-test")
    {
        var repo = new TestRepo(Config(command, reader));
        repo.Write("vstest.txt", Failed);
        repo.Write("aborted.txt", Aborted);
        repo.Write("plain.txt", "some output no reader knows");
        repo.Commit("outputs");
        return repo;
    }

    /// <summary>Runs one author step whose agent makes the given calls in turn, and returns what each gave back.</summary>
    private static async Task<(List<ToolCallResult> Results, IReadOnlyList<TaskEvent> Events, StepRequest Request)> Run(
        TestRepo repo, TimeSpan? timeout, params (string Tool, string[] Select)[] calls)
    {
        var results = new List<ToolCallResult>();
        var provider = new Probe(async request =>
        {
            File.WriteAllText(Path.Combine(request.WorkingDirectory, "src", "ok.txt"), "pass");
            foreach (var (tool, select) in calls)
            {
                results.Add(await request.Tools!.CallAsync(tool, select, CancellationToken.None));
            }
        });
        var driver = new Driver(repo.Root, provider);
        if (timeout is { } t)
        {
            driver.ToolTimeout = t;
        }

        var result = await driver.StartAsync(Direct, new TaskOptions());
        return (results, repo.Events(result.TaskId), provider.Requests[0]);
    }

    [Fact]
    public async Task A_test_call_with_a_failed_test_returns_the_report_and_not_the_log()
    {
        using var repo = RepoWith(Show("vstest.txt"));

        var (results, events, _) = await Run(repo, null, ("test", []));

        var text = Assert.Single(results).Text;
        Assert.StartsWith("test exited with code 0 after ", text);
        Assert.Contains("The run failed (dotnet-test).", text);
        Assert.Contains("- Some.Tests.A_test", text);
        Assert.Contains("Assert.Equal() Failure", text);
        Assert.Contains("This is call 1.", text);
        Assert.DoesNotContain("Standard Output Messages", text);
        Assert.DoesNotContain("The end of the log", text);
        Assert.DoesNotContain("Helper", text);
        // What is recorded is the whole log, as before.
        var finished = Assert.Single(events.OfType<ToolCallFinished>());
        Assert.Contains("Standard Output Messages", finished.Output);
        Assert.Contains("Helper", finished.Output);
    }

    [Fact]
    public async Task A_call_whose_check_has_no_reader_returns_the_whole_output()
    {
        using var repo = RepoWith(Show("vstest.txt"), reader: null);

        var (results, _, _) = await Run(repo, null, ("test", []));

        var text = Assert.Single(results).Text;
        Assert.Contains("Standard Output Messages", text);
        Assert.Contains("Helper", text);
        Assert.DoesNotContain("This is call", text);
    }

    [Fact]
    public async Task Output_the_reader_does_not_know_is_returned_whole()
    {
        using var repo = RepoWith(Show("plain.txt"));

        var (results, _, _) = await Run(repo, null, ("test", []));

        var text = Assert.Single(results).Text;
        Assert.EndsWith("some output no reader knows", text.TrimEnd());
        Assert.DoesNotContain("The run", text);
    }

    [Fact]
    public async Task A_call_stopped_at_the_time_limit_returns_the_report_and_the_end_of_the_log()
    {
        var command = OperatingSystem.IsWindows() ? $"type aborted.txt & {Slow}" : $"cat aborted.txt; {Slow}";
        using var repo = RepoWith(command);

        var (results, _, _) = await Run(repo, TimeSpan.FromSeconds(3), ("test", []));

        var text = Assert.Single(results).Text;
        Assert.Contains("the longest a tool call may run", text);
        Assert.Contains("The run was broken off before it finished (dotnet-test).", text);
        Assert.Contains("Reason: Test host process crashed", text);
        Assert.Contains("The end of the log:", text);
    }

    [Fact]
    public async Task Report_with_a_name_returns_the_whole_message_trace_and_output_and_is_recorded()
    {
        using var repo = RepoWith(Show("vstest.txt"));

        var (results, events, _) = await Run(repo, null, ("test", []), ("report", ["Some.Tests.A_test"]));

        var report = results[1];
        Assert.False(report.Refused);
        Assert.Contains("Failed test: Some.Tests.A_test", report.Text);
        Assert.Contains("Expected: 1", report.Text);
        Assert.Contains("SomeTests.cs:line 40", report.Text);
        Assert.Contains("hello from the test", report.Text);
        var started = events.OfType<ToolCallStarted>().Single(s => s.Tool == "report");
        Assert.Equal("Some.Tests.A_test", started.Select[0]);
        var finished = events.OfType<ToolCallFinished>().Single(f => f.Call == started.Seq);
        Assert.Equal(report.Text, finished.Output);
        Assert.Empty(finished.ChangedPaths);
        Assert.Empty(events.OfType<ScopeViolation>());
    }

    [Fact]
    public async Task Report_takes_a_unique_part_of_a_name_and_a_call_number()
    {
        using var repo = RepoWith(Show("vstest.txt"));

        var (results, _, _) = await Run(repo, null, ("test", []), ("test", []), ("report", ["B_test", "1"]));

        Assert.Contains("Failed test: Other.Tests.B_test", results[2].Text);
        Assert.Contains("From call 1", results[2].Text);
    }

    [Fact]
    public async Task Report_with_a_name_that_is_not_in_the_report_refuses_and_lists_names()
    {
        using var repo = RepoWith(Show("vstest.txt"));

        var (results, events, _) = await Run(repo, null, ("test", []), ("report", ["No.Such.Test"]));

        Assert.True(results[1].Refused);
        Assert.Contains("'No.Such.Test' is not a failed test", results[1].Text);
        Assert.Contains("Some.Tests.A_test", results[1].Text);
        Assert.Contains("Other.Tests.B_test", results[1].Text);
        Assert.Single(events.OfType<ToolCallRefused>(), r => r.Tool == "report");
    }

    [Fact]
    public async Task Report_with_log_returns_the_tail_of_the_log_even_where_there_is_no_report()
    {
        using var repo = RepoWith(Show("plain.txt"));

        var (results, _, _) = await Run(repo, null, ("test", []), ("report", ["", "", "true"]));

        Assert.False(results[1].Refused);
        Assert.Contains("The tail of the log of call 1 (test)", results[1].Text);
        Assert.Contains("some output no reader knows", results[1].Text);
    }

    [Fact]
    public async Task Report_before_any_call_is_refused_and_runs_nothing()
    {
        using var repo = RepoWith(Show("vstest.txt"));

        var (results, events, _) = await Run(repo, null, ("report", ["Some.Tests.A_test"]));

        Assert.True(results[0].Refused);
        Assert.Contains("No build or test call has been made in this attempt that has a report", results[0].Text);
        Assert.Empty(events.OfType<ToolCallStarted>());
    }

    [Fact]
    public async Task Report_is_offered_when_build_or_test_is_and_not_otherwise()
    {
        using var repo = RepoWith(Show("vstest.txt"));
        using var none = new TestRepo(DefaultConfig with { Checks = new Dictionary<string, string> { ["lint"] = "git --version" } });
        var workflow = Direct with { Steps = [.. Direct.Steps.Select(s => s.Kind == StepKind.Check ? s with { Checks = ["lint"] } : s)] };

        var (_, _, request) = await Run(repo, null);
        var provider = new Probe(_ => Task.CompletedTask);
        await new Driver(none.Root, provider).StartAsync(workflow, new TaskOptions());

        Assert.Contains("report", request.Tools!.Names);
        Assert.Contains("- `report` gives one failed test's whole message", request.Prompt);
        Assert.DoesNotContain("report", provider.Requests[0].Tools!.Names);
        Assert.DoesNotContain("`report`", provider.Requests[0].Prompt);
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
