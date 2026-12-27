using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class CommandReportUiTests : BunitContext
{
    private static readonly SalonConfig Config = new()
    {
        Checks = new Dictionary<string, string> { ["build"] = "dotnet build", ["test"] = "dotnet test" },
        CheckReaders = new Dictionary<string, string?> { ["build"] = "dotnet-build", ["test"] = "dotnet-test" },
    };

    private const string OneFailed = """
        Starting test execution, please wait...
          Failed Billing.Tests.ChargeTests.Keeps_its_first_id [12 ms]
          Error Message:
           Assert.Equal() Failure: Values differ
        Expected: 1
        Actual:   2
          Stack Trace:
             at Billing.Tests.ChargeTests.Keeps_its_first_id() in /repo/tests/Billing.Tests/ChargeTests.cs:line 41

        Failed!  - Failed:     1, Passed:  3,959, Skipped:     0, Total:  3,960, Duration: 7 m - Billing.Tests.dll (net10.0)
        """;

    public CommandReportUiTests() => Services.AddSingleton<ITaskFeed>(new FakeFeed());

    private static TaskView CheckTask(string name, string output, SalonConfig? config) =>
        TaskView.Build(
            "r",
            Samples.Reviewed,
            [
                new TaskStarted { TaskId = "r", WorkflowId = "reviewed", BaseCommit = "c0", TaskBranch = "salon/r", Seq = 1 },
                new StepStarted { StepId = "check", Attempt = 1, BaseCommit = "c0", Seq = 2 },
                new CheckResult { StepId = "check", Attempt = 1, Name = name, ExitCode = 1, Output = output, Seq = 3 },
                new StepFinished { StepId = "check", Attempt = 1, Succeeded = false, Result = $"check failed: {name}", Seq = 4 },
            ],
            config);

    private static TaskView CallTask(string tool, string output, SalonConfig? config) =>
        TaskView.Build(
            "r",
            Samples.Reviewed,
            [
                new TaskStarted { TaskId = "r", WorkflowId = "reviewed", BaseCommit = "c0", TaskBranch = "salon/r", Seq = 1 },
                new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "m", Seq = 2 },
                new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = tool, Seq = 3 },
                new ToolCallFinished { StepId = "implement", Attempt = 1, Call = 3, ExitCode = 1, Output = output, DurationMs = 5_000, Seq = 4 },
            ],
            config);

    private IRenderedComponent<StepDetail> Open(TaskView task, string stepId)
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        return Render<StepDetail>(parameters => parameters.Add(p => p.Step, task.FindStep(stepId)!));
    }

    [Fact]
    public void A_failed_test_check_is_one_line_with_its_failure_its_message_in_a_details_and_the_log_behind_Log()
    {
        var detail = Open(CheckTask("test", OneFailed, Config), "check");

        var check = detail.Find("details.check");
        Assert.Contains("failed", check.ClassList);
        Assert.True(check.HasAttribute("open"));
        var line = check.QuerySelector("summary")!.TextContent;
        Assert.Contains("test:", line);
        Assert.Contains("failed", line);
        Assert.Contains("1 failed of 3,960 · 7m", line);
        Assert.Contains("✗", line);

        var failure = Assert.Single(check.QuerySelectorAll("details.failure"));
        Assert.Contains("Billing.Tests.ChargeTests.Keeps_its_first_id", failure.QuerySelector("summary")!.TextContent);
        Assert.Contains("Assert.Equal() Failure: Values differ", failure.QuerySelector("pre.message")!.TextContent);
        Assert.Contains("ChargeTests.cs:41", failure.QuerySelector(".frame")!.TextContent);

        var log = check.QuerySelector("details.log")!;
        // The summary carries the log's line count.
        Assert.Equal("10", log.QuerySelector("summary .count")!.TextContent);
        Assert.False(log.HasAttribute("open"));
        Assert.Contains("Starting test execution", log.QuerySelector("pre")!.TextContent);
        Assert.Single(check.QuerySelectorAll("pre.output"));
    }

    [Fact]
    public void A_test_check_with_a_project_that_did_not_build_says_so_and_names_it()
    {
        const string output = """
            /repo/tests/Ledger.Tests/LedgerTests.cs(7,3): error CS1002: ; expected [/repo/tests/Ledger.Tests/Ledger.Tests.csproj]
            Passed!  - Failed:     0, Passed:    88, Skipped:     0, Total:     88, Duration: 950 ms - Billing.Tests.dll (net10.0)
            """;

        var check = Open(CheckTask("test", output, Config), "check").Find("details.check");

        Assert.Contains("failed", check.ClassList);
        Assert.Contains("1 project did not build, 88 passed", check.QuerySelector("summary")!.TextContent);
        Assert.Contains("Ledger.Tests.csproj", check.QuerySelector(".unbuilt")!.TextContent);
        Assert.Contains("CS1002", Assert.Single(check.QuerySelectorAll("details.failure")).TextContent);
    }

    [Fact]
    public void A_test_check_that_could_not_be_built_is_failed_says_no_tests_ran_and_names_the_project_and_error()
    {
        const string output = "/repo/src/Ledger/Ledger.cs(7,3): error CS1002: ; expected [/repo/src/Ledger/Ledger.csproj]";

        var check = Open(CheckTask("test", output, Config), "check").Find("details.check");

        Assert.Contains("failed", check.ClassList);
        Assert.DoesNotContain("broken-off", check.ClassList);
        var line = check.QuerySelector("summary")!.TextContent;
        Assert.Contains("Ledger.csproj did not build, so no tests ran", line);
        Assert.DoesNotContain("0 passed", line);
        Assert.Contains("Ledger.csproj", check.QuerySelector(".unbuilt")!.TextContent);
        Assert.Contains("CS1002", Assert.Single(check.QuerySelectorAll("details.failure")).TextContent);
    }

    [Fact]
    public void A_test_run_broken_off_reads_as_broken_off_and_not_failed()
    {
        var detail = Open(CheckTask("test", MockOutput.TestBrokenOff, Config), "check");

        var check = detail.Find("details.check");
        Assert.Contains("broken-off", check.ClassList);
        Assert.DoesNotContain("failed", check.ClassList);
        var line = check.QuerySelector("summary")!.TextContent;
        Assert.Contains("broken off", line);
        Assert.Contains("⚠", line);
        Assert.Contains("Test host process crashed", line);
        Assert.DoesNotContain("✗", line);
        Assert.Contains("Broken off, not failed", check.QuerySelector(".broken")!.TextContent);
        Assert.Contains("Billing.Tests.LedgerTests.Totals_a_deep_ledger", check.QuerySelector(".broken")!.TextContent);
    }

    [Fact]
    public void A_check_with_no_report_shows_its_output_whole()
    {
        var withoutConfig = Open(CheckTask("test", OneFailed, null), "check").Find("details.check");
        var unknown = Open(CheckTask("test", "something else entirely", Config), "check").Find("details.check");

        Assert.Equal(OneFailed, withoutConfig.QuerySelector("pre")!.TextContent);
        Assert.Empty(withoutConfig.QuerySelectorAll("details"));
        Assert.Contains("test exit 1", withoutConfig.QuerySelector("summary")!.TextContent);
        Assert.Equal("something else entirely", unknown.QuerySelector("pre")!.TextContent);
        Assert.Empty(unknown.QuerySelectorAll("details"));
        Assert.Empty(unknown.QuerySelectorAll(".report"));
    }

    [Fact]
    public void A_call_with_a_build_report_shows_its_errors_and_the_log_behind_Log()
    {
        var detail = Open(CallTask("build", MockOutput.BuildFailed, Config), "implement");

        var call = detail.Find(".transcript li.salon-tool");
        Assert.Contains("2 errors, 2 warnings", call.QuerySelector(".call-body .report-line")!.TextContent);
        Assert.Contains("failed", call.QuerySelector("summary .report-line")!.TextContent);
        var errors = call.QuerySelectorAll("details.failure");
        Assert.Equal(2, errors.Length);
        Assert.Contains("CS0103", errors[0].QuerySelector("summary")!.TextContent);
        Assert.Contains("Charge.cs:54", errors[0].QuerySelector("summary")!.TextContent);
        Assert.Contains("does not exist in the current context", errors[0].QuerySelector("pre.message")!.TextContent);
        Assert.StartsWith("Log", call.QuerySelector("details.log > summary")!.TextContent);
        Assert.DoesNotContain(call.QuerySelectorAll("details"), d => d.QuerySelector("summary")!.TextContent == "Output");
    }

    [Fact]
    public void An_error_without_a_code_is_shown_with_no_empty_code()
    {
        var detail = Open(CallTask("build", "/repo/src/A.csproj(12,5): error : The command \"x\" exited with code 1.", Config), "implement");

        var error = Assert.Single(detail.FindAll(".transcript li.salon-tool details.failure"));
        Assert.Contains("A.csproj:12", error.QuerySelector("summary")!.TextContent);
        Assert.Empty(error.QuerySelectorAll("summary code"));
        Assert.Contains("exited with code 1", error.QuerySelector("pre.message")!.TextContent);
    }

    [Fact]
    public void A_call_with_no_report_opens_to_its_output()
    {
        var detail = Open(CallTask("build", "<b>whatever</b>", Config), "implement");

        var call = detail.Find(".transcript li.salon-tool");
        Assert.Equal("<b>whatever</b>", call.QuerySelector("details .call-body > pre")!.TextContent);
        Assert.Empty(call.QuerySelectorAll(".report"));
    }

    [Fact]
    public void A_long_list_of_failures_is_cut_to_a_dozen_with_the_rest_behind_and_N_more()
    {
        var text = string.Join('\n', Enumerable.Range(1, 15).Select(n => $"  Failed Billing.Tests.T{n} [1 ms]\n  Error Message:\n   boom {n}\n"))
            + "\nFailed!  - Failed:    15, Passed:     5, Skipped:     0, Total:    20, Duration: 2 s - Billing.Tests.dll (net10.0)";
        var detail = Open(CheckTask("test", text, Config), "check");

        var check = detail.Find("details.check");
        var inline = check.QuerySelectorAll(".report > ul.failures > li");
        Assert.Equal(ReportWords.Listed, inline.Length);
        var more = check.QuerySelector("details.more")!;
        Assert.Equal("and 3 more", more.QuerySelector("summary")!.TextContent);
        Assert.False(more.HasAttribute("open"));
        Assert.Equal(3, more.QuerySelectorAll("details.failure").Length);
        Assert.Contains("15 failed of 20", check.QuerySelector("summary")!.TextContent);
    }

    [Theory]
    [InlineData(40)]
    [InlineData(5_000)]
    public void A_stopped_check_counts_the_failed_tests_it_cannot_name(int length)
    {
        var printed = string.Concat(Enumerable.Range(0, 200).Select(n => $"  Failed Billing.Tests.T{n:000}({new string('a', length)}) [1 ms]\n  Error Message:\n   boom\n\n"));
        var whole = $"{new string('x', 10_000)}\n{printed}{new string('y', 10_000)}";
        var output = CheckOutput.Kept(CheckOutput.Stopped(whole, TimeSpan.FromMinutes(60), [], new DotnetTestReader().Read(whole)));

        var check = Open(CheckTask("test", output, Config), "check").Find("details.check");

        var listed = check.QuerySelectorAll("details.failure").Length;
        Assert.Contains($"{200 - listed} failed tests not named", check.QuerySelector(".unnamed")!.TextContent);
        if (listed > ReportWords.Listed)
        {
            Assert.Equal($"and {200 - ReportWords.Listed} more", check.QuerySelector("details.more > summary")!.TextContent);
        }
    }

    [Fact]
    public void A_very_long_message_is_cut_inline()
    {
        var text = "  Failed Billing.Tests.T1 [1 ms]\n  Error Message:\n   " + new string('x', 50_000) + "\n\nFailed!  - Failed:     1, Passed:     0, Skipped:     0, Total:     1, Duration: 1 s - B.dll (net10.0)";
        var detail = Open(CheckTask("test", text, Config), "check");

        Assert.True(detail.Find("details.failure pre.message").TextContent.Length <= ReportWords.MessageLimit);
    }

    [Fact]
    public void A_passed_check_with_a_report_says_passed_with_a_sign_and_stays_closed()
    {
        const string passing = "Passed!  - Failed:     0, Passed:    88, Skipped:     0, Total:     88, Duration: 950 ms - Salon.UI.Tests.dll (net10.0)";
        var task = TaskView.Build(
            "r",
            Samples.Reviewed,
            [
                new TaskStarted { TaskId = "r", WorkflowId = "reviewed", BaseCommit = "c0", TaskBranch = "salon/r", Seq = 1 },
                new StepStarted { StepId = "check", Attempt = 1, BaseCommit = "c0", Seq = 2 },
                new CheckResult { StepId = "check", Attempt = 1, Name = "test", ExitCode = 0, Output = passing, Seq = 3 },
                new StepFinished { StepId = "check", Attempt = 1, Succeeded = true, Result = "checks passed", Seq = 4 },
            ],
            Config);
        var check = Open(task, "check").Find("details.check");

        Assert.Contains("passed", check.ClassList);
        Assert.False(check.HasAttribute("open"));
        var line = check.QuerySelector("summary")!.TextContent;
        Assert.Contains("✓", line);
        Assert.Contains("passed", line);
        Assert.Contains("88 passed · 950ms", line);
    }
}
