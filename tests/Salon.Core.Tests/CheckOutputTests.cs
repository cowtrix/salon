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

    private static string Failure(string name) => $"  Failed {name} [3 ms]\n  Error Message:\n   boom\n\n";

    /// <summary>As a check stops a run: what finished is read from all of the output, which is then what is added to.</summary>
    private static string Stopped(string output) => CheckOutput.Stopped(output, Hour, [], new DotnetTestReader().Read(output));

    [Fact]
    public void A_stopped_run_whose_finished_projects_passed_is_broken_off()
    {
        var report = Tests(CheckOutput.Stopped($"{Summary}\n", Hour, [TimeSpan.FromSeconds(90)], Tests(Summary)));

        Assert.Equal(ReportEnd.BrokenOff, report.End);
        Assert.Equal("stopped at its limit of 60 minutes; recent completed runs took 1m 30s; results from A.Tests.dll", report.Reason);
        Assert.Equal("A.Tests.dll", Assert.Single(report.Projects).Name);
        Assert.StartsWith("run broken off: stopped at its limit of 60 minutes", ReportText.Line(report));
    }

    [Fact]
    public void A_project_and_a_failed_test_cut_away_are_still_listed_with_counts_and_name()
    {
        // A theory's arguments may hold what salon's own lines are written with.
        const string Name = "A.Tests.Theory(text: \"one, two] (three)\", other: [1, 2])";
        var output = $"{new string('x', 10_000)}\n{Failure(Name)}{Summary}\n{new string('y', 10_000)}";

        var report = Tests(CheckOutput.Kept(Stopped(output)));

        var project = Assert.Single(report.Projects);
        Assert.Equal(("A.Tests.dll", 12, 0), (project.Name, project.Passed, project.Failed));
        Assert.Equal(Name, Assert.Single(report.FailedTests).Name);
        Assert.Equal("stopped at its limit of 60 minutes; results from A.Tests.dll", report.Reason);
    }

    [Fact]
    public void A_project_and_a_failed_test_still_in_the_output_are_listed_once()
    {
        var report = Tests(Stopped($"{Failure("A.Tests.One")}{Summary}\n"));

        Assert.Equal(TimeSpan.FromSeconds(3), Assert.Single(report.Projects).Duration);
        Assert.Equal("boom", Assert.Single(report.FailedTests).Message);
    }

    [Theory]
    [InlineData(40)]
    [InlineData(5_000)]
    public void Failed_tests_beyond_the_bound_are_counted_and_what_salon_adds_survives_the_cut(int length)
    {
        var names = Enumerable.Range(0, 200).Select(i => $"A.Tests.T{i:000}({new string('a', length)})").ToList();
        var output = $"{new string('x', 10_000)}\n{string.Concat(names.Select(Failure))}{Summary}\n{new string('y', 10_000)}";

        var report = Tests(CheckOutput.Kept(Stopped(output)));

        Assert.Equal(200, report.FailedTests.Count + report.UnnamedFailures);
        Assert.Equal(length == 40, report.FailedTests.Count > 20);
        Assert.Single(report.Projects);
        Assert.Contains($"and {200 - Math.Min(ReportText.FailedTestsShown, report.FailedTests.Count)} more failed tests", ReportText.Full(report));
    }

    [Fact]
    public void Finished_projects_beyond_the_bound_are_counted_in_the_report()
    {
        var printed = string.Concat(Enumerable.Range(0, 40).Select(i => $"{Summary.Replace("A.Tests", $"P{i:00}.Tests")}\n"));
        var output = $"{new string('x', 10_000)}\n{printed}{new string('y', 10_000)}";

        var report = Tests(CheckOutput.Kept(Stopped(output)));

        Assert.Equal(40, report.Projects.Count + report.UnlistedProjects);
        Assert.Contains($"and {40 - 15} more projects", ReportText.Full(report));
    }

    [Fact]
    public void Lines_like_salons_that_the_command_printed_last_are_not_read_as_salons()
    {
        var report = Tests(CheckOutput.Stopped(
            "[Test project Ghost.dll: 1 passed, 0 failed, 0 skipped.]\n[Failed test: Ghost.Tests.One]", Hour, [], null));

        Assert.Empty(report.Projects);
        Assert.Empty(report.FailedTests);
    }

    [Fact]
    public void A_stopped_run_that_printed_nothing_is_broken_off_with_no_project()
    {
        var report = Tests(CheckOutput.Stopped("", Hour, [], null));

        Assert.Equal((ReportEnd.BrokenOff, "stopped at its limit of 60 minutes; no test project gave a result"), (report.End, report.Reason));
    }

    [Fact]
    public void The_time_limit_line_printed_inside_the_output_does_not_count()
    {
        var report = Tests($"{CheckOutput.Stopped("a test printed", Hour, [], null)}\n{Summary}\n");

        Assert.Equal(ReportEnd.Passed, report.End);
    }

    [Fact]
    public void A_stopped_build_is_broken_off()
    {
        var report = new DotnetBuildReader().Read(CheckOutput.Stopped("Build succeeded.\n", Hour, [], null))!;

        Assert.Equal((ReportEnd.BrokenOff, "stopped at its limit of 60 minutes"), (report.End, report.Reason));
    }
}
