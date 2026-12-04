using Salon.Core;

namespace Salon.Core.Tests;

public class CheckOutputTests
{
    private const string Summary = "Passed!  - Failed:     0, Passed:    12, Skipped:     0, Total:    12, Duration: 3 s - A.Tests.dll (net10.0)";

    private static readonly TimeSpan Hour = TimeSpan.FromMinutes(60);

    private static CommandReport Tests(string output) => new DotnetTestReader().Read(output)!;

    [Fact]
    public void Short_output_is_kept_whole()
    {
        var output = new string('x', CheckOutput.HeadKept + CheckOutput.TailKept);

        Assert.Same(output, CheckOutput.Kept(output));
    }

    [Fact]
    public void Long_output_keeps_its_start_and_end_and_says_how_much_was_removed()
    {
        var head = new string('a', CheckOutput.HeadKept);
        var tail = new string('c', CheckOutput.TailKept);

        Assert.Equal($"{head}\n[123 characters removed]\n{tail}", CheckOutput.Kept($"{head}{new string('b', 123)}{tail}"));
    }

    [Fact]
    public void A_stopped_run_whose_finished_projects_passed_is_broken_off()
    {
        var report = Tests(CheckOutput.Stopped($"{Summary}\n", Hour, [TimeSpan.FromSeconds(90)], ["A.Tests.dll"]));

        Assert.Equal(ReportEnd.BrokenOff, report.End);
        Assert.Equal("stopped at its limit of 60 minutes; recent completed runs took 1m 30s; results from A.Tests.dll", report.Reason);
        Assert.Equal("A.Tests.dll", Assert.Single(report.Projects).Name);
        Assert.StartsWith("run broken off: stopped at its limit of 60 minutes", ReportText.Line(report));
    }

    [Fact]
    public void A_project_whose_summary_was_cut_away_is_still_named()
    {
        var output = $"{new string('x', 10_000)}\n{Summary}\n{new string('y', 10_000)}";
        var report = Tests(CheckOutput.Kept(CheckOutput.Stopped(output, Hour, [], ["A.Tests.dll"])));

        Assert.Empty(report.Projects);
        Assert.Equal("stopped at its limit of 60 minutes; results from A.Tests.dll", report.Reason);
    }

    [Fact]
    public void A_stopped_run_that_printed_nothing_is_broken_off_with_no_project()
    {
        var report = Tests(CheckOutput.Stopped("", Hour, [], []));

        Assert.Equal((ReportEnd.BrokenOff, "stopped at its limit of 60 minutes; no test project gave a result"), (report.End, report.Reason));
    }

    [Fact]
    public void The_time_limit_line_printed_inside_the_output_does_not_count()
    {
        var report = Tests($"{CheckOutput.Stopped("a test printed", Hour, [], [])}\n{Summary}\n");

        Assert.Equal(ReportEnd.Passed, report.End);
    }

    [Fact]
    public void A_stopped_build_is_broken_off()
    {
        var report = new DotnetBuildReader().Read(CheckOutput.Stopped("Build succeeded.\n", Hour, [], []))!;

        Assert.Equal((ReportEnd.BrokenOff, "stopped at its limit of 60 minutes"), (report.End, report.Reason));
    }
}
