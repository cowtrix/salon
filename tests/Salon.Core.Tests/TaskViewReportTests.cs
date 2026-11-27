using Salon.Core;

namespace Salon.Core.Tests;

public class TaskViewReportTests
{
    private const string Passing = "Passed!  - Failed:     0, Passed:    88, Skipped:     0, Total:     88, Duration: 950 ms - Salon.UI.Tests.dll (net10.0)";
    private const string Failing = "Failed!  - Failed:     1, Passed:     3, Skipped:     0, Total:     4, Duration: 1 s - X.dll (net10.0)";
    private const string Crashed = """
        Test run for C:\repo\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll (.NETCoreApp,Version=v10.0)
        Starting test execution, please wait...
        The active test run was aborted. Reason: Test host process crashed : Stack overflow.
        The test running when the crash occurred:
        Salon.UI.Tests.TooltipTests.Opens_on_hover

        Test Run Aborted.
        """;

    private static readonly SalonConfig Config = SalonJson.ParseConfig("""
        { "checks": { "build": { "run": "dotnet build", "reads": "dotnet-build" }, "test": { "run": "dotnet test", "reads": "dotnet-test" }, "lint": "lint" } }
        """);

    private static readonly TaskStarted Started = new()
    {
        TaskId = "r",
        WorkflowId = "test",
        BaseCommit = "c0",
        TaskBranch = "salon/r",
        Description = "do it",
        Budget = 1000,
        Models = new Dictionary<string, string> { ["strong"] = "model-s", ["verifier"] = "model-v" },
    };

    private static TaskView Build(IEnumerable<TaskEvent> middle, SalonConfig? config) =>
        TaskView.Build("r", Workflows.WithLoops(), [Started, new StepStarted { StepId = "check", Attempt = 1, BaseCommit = "c0" }, .. middle], config);

    private static TaskEvent Check(string name, string output) =>
        new CheckResult { StepId = "check", Attempt = 1, Name = name, ExitCode = 1, Output = output };

    private static TaskEvent[] Call(string tool, string output, string end = ToolCallFinished.Completed) =>
    [
        new ToolCallStarted { StepId = "check", Attempt = 1, Tool = tool, Seq = 10 },
        new ToolCallFinished { StepId = "check", Attempt = 1, Call = 10, ExitCode = 1, Output = output, End = end, Seq = 11 },
    ];

    private static ToolCallView TheCall(TaskView view) => view.Steps.Single(s => s.Step.Id == "check").Attempts[0].Transcript.Single().Call!;

    [Fact]
    public void A_check_gets_the_report_of_the_reader_the_configuration_names()
    {
        var view = Build([Check("test", Failing)], Config);

        var attempt = view.Steps.Single(s => s.Step.Id == "check").Attempts[0];
        Assert.Single(attempt.Checks);
        var check = Assert.Single(attempt.CheckReports);
        Assert.Same(attempt.Checks[0], check.Result);
        Assert.Equal("dotnet-test", check.Report?.Reader);
        Assert.Equal(ReportEnd.Failed, check.Report?.End);
    }

    [Fact]
    public void A_check_with_no_reader_named_has_no_report()
    {
        var view = Build([Check("lint", Failing), Check("unlisted", Failing)], Config);

        var reports = view.Steps.Single(s => s.Step.Id == "check").Attempts[0].CheckReports;
        Assert.Equal(2, reports.Count);
        Assert.All(reports, r => Assert.Null(r.Report));
    }

    [Fact]
    public void Text_the_reader_does_not_know_gives_no_report()
    {
        var view = Build([Check("test", "nothing a test run says")], Config);

        Assert.Null(view.Steps.Single(s => s.Step.Id == "check").Attempts[0].CheckReports.Single().Report);
    }

    [Fact]
    public void A_completed_build_or_test_call_carries_the_report()
    {
        var view = Build(Call("test", Passing), Config);

        var call = TheCall(view);
        Assert.Equal(ReportEnd.Passed, call.Report?.End);
        Assert.Equal("dotnet-test", call.Report?.Reader);
        Assert.Equal(Passing, call.Output);
    }

    [Fact]
    public void A_call_whose_text_is_not_known_has_no_report()
    {
        Assert.Null(TheCall(Build(Call("test", "who knows"), Config)).Report);
        Assert.Null(TheCall(Build(Call("test", Passing), SalonJson.ParseConfig("""{ "checks": { "test": "dotnet test" } }"""))).Report);
    }

    [Fact]
    public void A_call_that_did_not_run_to_its_end_has_a_report_only_when_the_reader_says_it_broke_off()
    {
        Assert.Null(TheCall(Build(Call("test", Passing, ToolCallFinished.TimedOut), Config)).Report);
        Assert.Null(TheCall(Build(Call("test", Passing, ToolCallFinished.Stopped), Config)).Report);
        Assert.Null(TheCall(Build(Call("test", "could not start", ToolCallFinished.Failed), Config)).Report);

        var broken = TheCall(Build(Call("test", Crashed, ToolCallFinished.TimedOut), Config)).Report;
        Assert.Equal(ReportEnd.BrokenOff, broken?.End);
    }

    [Fact]
    public void Build_with_no_configuration_makes_no_report_and_is_as_before()
    {
        TaskEvent[] events = [Check("test", Failing), .. Call("test", Passing)];

        var without = Build(events, null);

        Assert.Empty(without.Steps.Single(s => s.Step.Id == "check").Attempts[0].CheckReports);
        Assert.Null(TheCall(without).Report);
        var with = TheCall(Build(events, Config));
        var call = TheCall(without);
        Assert.Equal((with.Tool, with.State, with.ExitCode, with.Output, with.DurationMs), (call.Tool, call.State, call.ExitCode, call.Output, call.DurationMs));
        Assert.Equal(
            TaskView.Build("r", Workflows.WithLoops(), events.Prepend(Started).ToList()).EventCount,
            TaskView.Build("r", Workflows.WithLoops(), events.Prepend(Started).ToList(), null).EventCount);
    }

    [Fact]
    public void The_same_events_give_the_same_report_each_time()
    {
        TaskEvent[] events = [Check("test", Failing), .. Call("build", "Build succeeded.\n    0 Warning(s)\n    0 Error(s)\n"), .. Call("test", Passing)];

        var first = Build(events, Config);
        var second = Build(events, Config);

        static string Reports(TaskView view) => System.Text.Json.JsonSerializer.Serialize(
            view.Steps.Single(s => s.Step.Id == "check").Attempts[0].CheckReports.Select(r => r.Report));

        Assert.Equal(Reports(first), Reports(second));
        Assert.Contains("dotnet-test", Reports(first));
    }
}
