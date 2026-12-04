using Salon.Core;

namespace Salon.Core.Tests;

/// <summary>
/// The output of a run ended by <c>--blame-hang</c> is written out here after what VSTest prints; it is not a capture
/// of a real run.
/// </summary>
public class HungRunTests
{
    private const string Name = "Salon.Engine.Tests.PlanSchedulerLandingTests.A_landing_waits_for_the_check_that_is_running";

    private const string Elapsed =
        "Data collector 'Blame' message: The specified inactivity time of 5 minutes has elapsed. Collecting hang dumps from testhost and its child processes.";

    private static string Hung(params string[] listed) => string.Join('\n',
    [
        "Passed!  - Failed:     0, Passed:    88, Skipped:     0, Total:     88, Duration: 3 s - Salon.Core.Tests.dll (net10.0)",
        @"Test run for C:\repo\tests\Salon.Engine.Tests\bin\Debug\net10.0\Salon.Engine.Tests.dll (.NETCoreApp,Version=v10.0)",
        "Starting test execution, please wait...",
        Elapsed,
        "The active test run was aborted. Reason: Test host process crashed",
        "The test running when the crash occurred: ",
        .. listed,
        "",
        "This test may, or may not be the source of the crash.",
        "",
        "Test Run Aborted.",
        "Passed!  - Failed:     0, Passed:    12, Skipped:     0, Total:     12, Duration: 2 s - Salon.Host.Tests.dll (net10.0)",
    ]);

    private static CommandReport Read(string output) => new DotnetTestReader().Read(output)!;

    [Fact]
    public void A_hung_run_is_broken_off_says_a_test_hung_and_names_it()
    {
        var report = Read(Hung(Name));

        Assert.Equal(ReportEnd.BrokenOff, report.End);
        Assert.Equal("a test hung: no activity for 5 minutes", report.Reason);
        Assert.Equal(Name, report.RunningTest);
        Assert.Empty(report.AlsoRunning);
        Assert.Equal(["Salon.Core.Tests.dll", "Salon.Host.Tests.dll"], report.Projects.Select(p => p.Name));
    }

    [Fact]
    public void The_line_and_the_full_report_of_a_hung_run_name_the_test()
    {
        var report = Read(Hung(Name));

        var line = ReportText.Line(report);

        Assert.StartsWith("run broken off: a test hung", line);
        Assert.Contains("A_landing_waits_for_the_check_that_is_running`", line);
        Assert.True(line.Length <= ReportText.LineLimit);
        Assert.Contains(Name, ReportText.Full(report));
    }

    [Fact]
    public void A_long_theory_in_the_line_keeps_its_method()
    {
        var theory = $"Salon.Engine.Tests.PlanSchedulerLandingTests.A_landing_waits(branch: \"{new string('b', 80)}\")";

        var report = Read(Hung(theory));

        Assert.Equal(theory, report.RunningTest);
        Assert.Contains("A_landing_waits(branch: ", ReportText.Line(report));
    }

    [Fact]
    public void Every_test_listed_as_running_is_kept()
    {
        var report = Read(Hung("A.Tests.First", "A.Tests.Second(n: 1, s: \"x. y\")"));

        Assert.Equal("A.Tests.First", report.RunningTest);
        Assert.Equal(["A.Tests.Second(n: 1, s: \"x. y\")"], report.AlsoRunning);
        Assert.Contains("(running: `A.Tests.First` and 1 more)", ReportText.Line(report));
        Assert.Contains("Also running: A.Tests.Second(n: 1", ReportText.Full(report));
    }

    [Fact]
    public void A_hung_run_that_lists_no_test_names_none()
    {
        var report = Read(Hung());

        Assert.Equal("a test hung: no activity for 5 minutes", report.Reason);
        Assert.Null(report.RunningTest);
        Assert.Equal("run broken off: a test hung: no activity for 5 minutes", ReportText.Line(report));
    }

    [Fact]
    public void A_hang_is_told_where_the_lines_of_the_abort_are_gone()
    {
        var report = Read($"{Elapsed}\n[900 characters removed]\nPassed!  - Failed:     0, Passed:    12, Skipped:     0, Total:     12, Duration: 2 s - X.dll (net10.0)");

        Assert.Equal((ReportEnd.BrokenOff, "a test hung: no activity for 5 minutes"), (report.End, report.Reason));
    }

    [Fact]
    public void A_hang_message_after_a_failed_test_does_not_enter_it()
    {
        var report = Read($"  Failed X [1 ms]\n  Error Message:\n   boom\n  Stack Trace:\n     at X.Run()\n\n{Elapsed}");

        Assert.Equal("boom", Assert.Single(report.FailedTests).Message);
        Assert.Equal(ReportEnd.BrokenOff, report.End);
    }

    [Fact]
    public void A_hung_run_stopped_at_its_limit_says_both_and_keeps_the_name()
    {
        var report = Read(CheckOutput.Stopped(
            Hung(Name),
            TimeSpan.FromMinutes(60),
            [.. Enumerable.Repeat(TimeSpan.FromMinutes(55), 5)],
            ["Salon.Core.Tests.dll"]));

        var line = ReportText.Line(report);

        Assert.StartsWith("a test hung: no activity for 5 minutes; stopped at its limit of 60 minutes", report.Reason);
        Assert.Equal(Name, report.RunningTest);
        Assert.StartsWith("run broken off: a test hung: no activity for 5 minutes; stopped at its limit of 60 minutes", line);
        Assert.Contains("A_landing_waits_for_the_check_that_is_running`", line);
    }
}
