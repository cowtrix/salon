using System.Runtime.CompilerServices;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>What an agent's own call to build or test returns, and the report tool that asks for more.</summary>
public class ReportToolTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    private const string Command = "table-test";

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

    private const string Plain = "some output no reader knows";

    // An error with no project in brackets at its end, which the test reader does not take for one of the build.
    private const string UntakenByTests = """
        CSC : error CS2012: Cannot open 'App.dll' for writing

        Build FAILED.
        """;

    // An error with no file before it, which the build reader does not take.
    private const string UntakenByBuild = """
        error MSB4018: The "GenerateDepsFile" task failed unexpectedly.

        Build FAILED.
        """;

    private const string PassedBesideUntaken = """
        CSC : error CS2012: Cannot open 'App.dll' for writing
        Passed!  - Failed:     0, Passed:     3, Skipped:     0, Total:     3, Duration: 1 s - Some.Tests.dll (net10.0)

        Build FAILED.
        """;

    private const string Taken = """
        C:\repo\src\App\App.cs(3,5): error CS0103: The name 'x' does not exist [C:\repo\src\App\App.csproj]

        Build FAILED.
        """;

    private static SimulatedTestRepo Repo(string? reader = "dotnet-test") => new(DefaultConfig with
    {
        Tools = new ToolsConfig { Build = new ToolCommand { Command = Command }, Test = new ToolCommand { Command = Command } },
        CheckReaders = reader is null ? new Dictionary<string, string?>() : new Dictionary<string, string?> { ["build"] = "dotnet-build", ["test"] = reader },
    });

    private static TableCommandRunner Printing(string output, int exitCode = 0) => new TableCommandRunner().Answers(Command, exitCode, output);

    /// <summary>Runs one author step whose agent makes the given calls in turn, and returns what each gave back.</summary>
    private static async Task<(List<ToolCallResult> Results, IReadOnlyList<TaskEvent> Events, StepRequest Request)> Run(
        SimulatedTestRepo repo, TableCommandRunner table, params (string Tool, string[] Select)[] calls)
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
        var driver = repo.Driver(provider);
        driver.Commands = new SimulatedChecks(table);

        var result = await driver.StartAsync(Direct, new TaskOptions());
        return (results, repo.Events(result.TaskId), provider.Requests[0]);
    }

    [Fact]
    public async Task A_test_call_with_a_failed_test_returns_the_report_and_not_the_log()
    {
        using var repo = Repo();

        var (results, events, _) = await Run(repo, Printing(Failed), ("test", []));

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

    [Theory]
    [InlineData("test", UntakenByTests, "Cannot open 'App.dll' for writing")]
    [InlineData("build", UntakenByBuild, "task failed unexpectedly")]
    public async Task A_failed_call_whose_report_shows_no_cause_returns_the_report_and_the_end_of_the_log(string tool, string output, string error)
    {
        using var repo = Repo();

        var (results, _, _) = await Run(repo, Printing(output, 1), (tool, []));

        var text = Assert.Single(results).Text;
        Assert.Contains("The run failed (dotnet-", text);
        Assert.Contains("The end of the log:", text);
        Assert.Contains(error, text);
    }

    [Fact]
    public async Task A_failed_call_whose_report_reads_as_passed_returns_the_output()
    {
        using var repo = Repo();

        var (results, _, _) = await Run(repo, Printing(PassedBesideUntaken, 1), ("test", []));

        var text = Assert.Single(results).Text;
        Assert.Contains("Cannot open 'App.dll' for writing", text);
        Assert.DoesNotContain("The run passed", text);
    }

    [Theory]
    [InlineData("test")]
    [InlineData("build")]
    public async Task A_failed_call_with_a_recognised_error_returns_the_report_and_not_the_log(string tool)
    {
        using var repo = Repo();

        var (results, _, _) = await Run(repo, Printing(Taken, 1), (tool, []));

        var text = Assert.Single(results).Text;
        Assert.Contains("The name 'x' does not exist", text);
        Assert.DoesNotContain("The end of the log", text);
    }

    [Fact]
    public async Task A_call_whose_check_has_no_reader_returns_the_whole_output()
    {
        using var repo = Repo(reader: null);

        var (results, _, _) = await Run(repo, Printing(Failed), ("test", []));

        var text = Assert.Single(results).Text;
        Assert.Contains("Standard Output Messages", text);
        Assert.Contains("Helper", text);
        Assert.DoesNotContain("This is call", text);
    }

    [Fact]
    public async Task Output_the_reader_does_not_know_is_returned_whole()
    {
        using var repo = Repo();

        var (results, _, _) = await Run(repo, Printing(Plain), ("test", []));

        var text = Assert.Single(results).Text;
        Assert.EndsWith(Plain, text.TrimEnd());
        Assert.DoesNotContain("The run", text);
    }

    [Fact]
    public async Task A_call_stopped_at_the_time_limit_returns_the_report_and_the_end_of_the_log()
    {
        using var repo = Repo();

        var (results, _, _) = await Run(repo, new TableCommandRunner().TimesOut(Command, Aborted), ("test", []));

        var text = Assert.Single(results).Text;
        Assert.Contains("the longest a tool call may run", text);
        Assert.Contains("The run was broken off before it finished (dotnet-test).", text);
        Assert.Contains("Reason: Test host process crashed", text);
        Assert.Contains("The end of the log:", text);
    }

    [Fact]
    public async Task A_stopped_call_names_what_had_finished_though_much_output_followed_it()
    {
        using var repo = Repo();
        var printed = $"{new string('x', 5_000)}\n{Failed}\n{new string('y', 50_000)}\n";

        var table = new TableCommandRunner().TimesOut(Command, printed);
        var (results, events, _) = await Run(repo, table, ("test", []));

        // The table cuts nothing, so what keeps the middle from the real runner's cut is the limit asked for.
        Assert.Equal(int.MaxValue, Assert.Single(table.Requests, r => r.CommandLine == Command).OutputLimit);
        var text = Assert.Single(results).Text;
        Assert.Contains("- Some.Tests.dll (net10.0): 1 passed, 2 failed, 0 skipped", text);
        Assert.Contains("- Some.Tests.A_test", text);
        Assert.Contains("- Other.Tests.B_test", text);
        Assert.Contains("[The call was stopped after ", text);
        // What is recorded is cut, and ends with what salon read from the whole of it.
        var recorded = Assert.Single(events.OfType<ToolCallFinished>()).Output;
        Assert.InRange(recorded.Length, 1, 25_000);
        Assert.Contains("[Failed test: Other.Tests.B_test]", recorded);
    }

    [Fact]
    public async Task A_call_that_finished_in_time_has_the_middle_of_a_long_output_cut_and_nothing_added()
    {
        using var repo = Repo(reader: null);
        var head = new string('a', 2_000);
        var tail = new string('c', 18_000);

        var (results, events, _) = await Run(repo, Printing($"{head}{new string('b', 123)}{tail}"), ("test", []));

        var cut = $"{head}\n[123 characters removed]\n{tail}";
        Assert.Equal(cut, Assert.Single(events.OfType<ToolCallFinished>()).Output);
        Assert.EndsWith($"\n\n{cut}", Assert.Single(results).Text);
    }

    [Fact]
    public async Task Report_with_a_name_returns_the_whole_message_trace_and_output_and_is_recorded()
    {
        using var repo = Repo();

        var (results, events, _) = await Run(repo, Printing(Failed), ("test", []), ("report", ["Some.Tests.A_test"]));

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
        using var repo = Repo();

        var (results, _, _) = await Run(repo, Printing(Failed), ("test", []), ("test", []), ("report", ["B_test", "1"]));

        Assert.Contains("Failed test: Other.Tests.B_test", results[2].Text);
        Assert.Contains("From call 1", results[2].Text);
    }

    [Fact]
    public async Task Report_with_a_name_answers_from_the_latest_call_that_has_a_report()
    {
        using var repo = Repo();
        var table = new TableCommandRunner().AnswersOnce(Command, 0, Failed).Answers(Command, 0, Plain);

        var (results, _, _) = await Run(repo, table, ("test", []), ("test", []), ("report", ["Some.Tests.A_test"]));

        Assert.False(results[2].Refused);
        Assert.Contains("From call 1", results[2].Text);
        Assert.Contains("Expected: 1", results[2].Text);
    }

    [Fact]
    public async Task Report_with_a_name_that_is_not_in_the_report_refuses_and_lists_names()
    {
        using var repo = Repo();

        var (results, events, _) = await Run(repo, Printing(Failed), ("test", []), ("report", ["No.Such.Test"]));

        Assert.True(results[1].Refused);
        Assert.Contains("'No.Such.Test' is not a failed test", results[1].Text);
        Assert.Contains("Some.Tests.A_test", results[1].Text);
        Assert.Contains("Other.Tests.B_test", results[1].Text);
        Assert.Single(events.OfType<ToolCallRefused>(), r => r.Tool == "report");
    }

    [Fact]
    public async Task Report_with_log_returns_the_tail_of_the_log_even_where_there_is_no_report()
    {
        using var repo = Repo();

        var (results, _, _) = await Run(repo, Printing(Plain), ("test", []), ("report", ["", "", "true"]));

        Assert.False(results[1].Refused);
        Assert.Contains("The tail of the log of call 1 (test)", results[1].Text);
        Assert.Contains(Plain, results[1].Text);
    }

    [Fact]
    public async Task Report_before_any_call_is_refused_and_runs_nothing()
    {
        using var repo = Repo();

        var (results, events, _) = await Run(repo, Printing(Failed), ("report", ["Some.Tests.A_test"]));

        Assert.True(results[0].Refused);
        Assert.Contains("No build or test call has been made in this attempt that has a report", results[0].Text);
        Assert.Empty(events.OfType<ToolCallStarted>());
    }

    [Fact]
    public async Task Report_is_offered_when_a_tool_that_runs_a_check_is_and_not_otherwise()
    {
        using var repo = Repo();
        using var none = new SimulatedTestRepo(DefaultConfig with { Checks = new Dictionary<string, string> { ["lint"] = "echo ok" } });
        // The workflow names only salon's own check of the plans, so there is nothing for run_check to run either.
        var workflow = Direct with { Steps = [.. Direct.Steps.Select(s => s.Kind == StepKind.Check ? s with { Checks = [Plans.CheckName] } : s)] };

        var (_, _, request) = await Run(repo, Printing(Failed));
        var provider = new Probe(_ => Task.CompletedTask);
        var driver = none.Driver(provider);
        driver.Commands = new SimulatedChecks();
        await driver.StartAsync(workflow, new TaskOptions());

        Assert.Contains("report", request.Tools!.Names);
        Assert.Contains("- `report`", request.Prompt);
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
