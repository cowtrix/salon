using Salon.Core;

namespace Salon.Core.Tests;

public class ReportTextTests
{
    private const string FailedWithTrace = """
        Test run for C:\repo\tests\Salon.Host.Tests\bin\Debug\net10.0\Salon.Host.Tests.dll (.NETCoreApp,Version=v10.0)
        Starting test execution, please wait...
          Failed Salon.Host.Tests.MachineFeedTests.A_folder_with_no_salon_json_is_listed(name: "x y") [41 ms]
          Error Message:
           Assert.Equal() Failure: Values differ
        Expected: 1
        Actual:   2
          Stack Trace:
             at Xunit.Assert.Equal[T](T expected, T actual)
             at Salon.Host.Tests.MachineFeedTests.A_folder_with_no_salon_json_is_listed(String name) in C:\repo\tests\Salon.Host.Tests\MachineFeedTests.cs:line 57
          Failed Salon.Host.Tests.OtherTests.No_trace [1 ms]
          Error Message:
           boom

        Failed!  - Failed:     2, Passed:    40, Skipped:     1, Total:    43, Duration: 12 s - Salon.Host.Tests.dll (net10.0)
        """;

    private const string Crashed = """
        Test run for C:\repo\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll (.NETCoreApp,Version=v10.0)
        Starting test execution, please wait...
        The active test run was aborted. Reason: Test host process crashed : Stack overflow.
        The test running when the crash occurred:
        Salon.UI.Tests.TooltipTests.Opens_on_hover

        Test Run Aborted.
        Passed!  - Failed:     0, Passed:    88, Skipped:     0, Total:    88, Duration: 3 s - Salon.Core.Tests.dll (net10.0)
        """;

    private static CommandReport Tests(string text) => new DotnetTestReader().Read(text)!;

    [Fact]
    public void A_failed_test_in_full_has_its_counts_message_and_repository_frame()
    {
        var text = ReportText.Full(Tests(FailedWithTrace));

        Assert.Contains("failed", text.Split('\n')[0]);
        Assert.Contains("Salon.Host.Tests.dll (net10.0): 40 passed, 2 failed, 1 skipped, 12s", text);
        Assert.Contains("A_folder_with_no_salon_json_is_listed(name: \"x y\")", text);
        Assert.Contains("Assert.Equal() Failure: Values differ", text);
        Assert.Contains(@"in C:\repo\tests\Salon.Host.Tests\MachineFeedTests.cs:57", text);
        Assert.Contains("boom", text);
    }

    [Fact]
    public void A_failed_test_in_one_line_says_how_many_and_which()
    {
        var one = new CommandReport
        {
            Reader = "dotnet-test",
            End = ReportEnd.Failed,
            FailedTests = [new FailedTest("MachineFeedTests.A_folder", "m", null)],
            Projects = [new TestProjectReport("X.dll", null, 3, 1, 0, null)],
        };

        Assert.Equal("1 test failed: `MachineFeedTests.A_folder`", ReportText.Line(one));
        Assert.StartsWith("2 tests failed: `Salon.Host.Tests.MachineFeedTests.A_folder_with",ReportText.Line(Tests(FailedWithTrace)));
        Assert.EndsWith("and 1 more", ReportText.Line(Tests(FailedWithTrace)));
    }

    [Fact]
    public void A_long_test_name_is_cut_in_the_line()
    {
        var report = new CommandReport
        {
            Reader = "dotnet-test",
            End = ReportEnd.Failed,
            FailedTests = [new FailedTest(new string('n', 500), "m", null)],
        };

        var line = ReportText.Line(report);

        Assert.True(line.Length <= ReportText.LineLimit);
        Assert.Contains("…", line);
    }

    private static CommandReport Unbuilt(params string[] failed) => new()
    {
        Reader = "dotnet-test",
        End = ReportEnd.Failed,
        UnbuiltProjects = ["A.Tests.csproj"],
        Errors = [new BuildDiagnostic("src/A.cs", 3, "CS1002", "; expected")],
        Projects = [new TestProjectReport("X.dll", null, 3, failed.Length, 0, null)],
        FailedTests = [.. failed.Select(name => new FailedTest(name, "boom", null))],
    };

    [Fact]
    public void A_run_with_a_project_that_did_not_build_says_so_in_one_line_beside_the_failed_tests()
    {
        Assert.Equal("A.Tests.csproj did not build", ReportText.Line(Unbuilt()));
        Assert.Equal("A.Tests.csproj did not build; 2 tests failed: `T.One` and 1 more", ReportText.Line(Unbuilt("T.One", "T.Two")));
        Assert.Equal("1 project did not build", ReportText.Tally(Unbuilt()));
        Assert.Equal("1 project did not build; 1 test failed", ReportText.Tally(Unbuilt("T.One")));
    }

    private static CommandReport NothingRan(params string[] projects) => new()
    {
        Reader = "dotnet-test",
        End = ReportEnd.Failed,
        Reason = "the build failed, so no tests ran",
        UnbuiltProjects = projects,
        Errors = [new BuildDiagnostic("src/A.cs", 3, "CS1002", "; expected")],
    };

    [Fact]
    public void A_run_that_could_not_be_built_says_in_full_that_no_tests_ran_and_gives_the_projects_and_errors()
    {
        var text = ReportText.Full(NothingRan("A.csproj", "B.csproj"));

        Assert.Contains("the build failed, so no tests ran", text);
        Assert.Contains("A.csproj", text);
        Assert.Contains("B.csproj", text);
        Assert.Contains("src/A.cs(3): CS1002: ; expected", text);
    }

    [Fact]
    public void A_run_that_could_not_be_built_says_in_one_line_that_no_tests_ran()
    {
        Assert.Equal("A.csproj did not build, so no tests ran", ReportText.Line(NothingRan("A.csproj")));
        Assert.Equal("1 project did not build, so no tests ran", ReportText.Tally(NothingRan("A.csproj")));
        // An error that names no project, and a build that failed with no error salon could take.
        Assert.Equal("build failed: 1 error, so no tests ran", ReportText.Line(NothingRan()));
        Assert.Equal("build failed, so no tests ran", ReportText.Line(NothingRan() with { Errors = [] }));
    }

    [Theory]
    [InlineData(1, "1 possible build error", "the log has it")]
    [InlineData(3, "3 possible build errors", "the log has them")]
    public void Build_errors_left_out_are_counted_in_the_full_text_even_beside_long_errors(int count, string counted, string where)
    {
        var report = Unbuilt() with
        {
            Errors = [.. Enumerable.Range(0, 30).Select(i => new BuildDiagnostic("src/A.cs", i, "CS1002", new string('m', 700)))],
            PossibleErrorsLeftOut = count,
        };

        var text = ReportText.Full(report);

        Assert.Contains(counted, text);
        Assert.Contains(where, text);
        Assert.DoesNotContain("possible build error", ReportText.Full(Unbuilt()));
    }

    [Fact]
    public void A_project_that_did_not_build_and_its_errors_are_not_cut_away_by_many_failed_tests()
    {
        var report = Unbuilt() with
        {
            FailedTests = [.. Enumerable.Range(0, 50).Select(i => new FailedTest($"T.N{i}", new string('m', 700), null))],
        };

        var text = ReportText.Full(report);

        Assert.Contains("A.Tests.csproj", text);
        Assert.Contains("src/A.cs(3): CS1002: ; expected", text);
        Assert.Contains("T.N0", text);
    }

    [Fact]
    public void A_broken_off_run_gives_its_reason_and_the_running_test()
    {
        var report = Tests(Crashed);

        var full = ReportText.Full(report);
        var line = ReportText.Line(report);

        Assert.Contains("broken off", full);
        Assert.Contains("Test host process crashed : Stack overflow", full);
        Assert.Contains("Salon.UI.Tests.TooltipTests.Opens_on_hover", full);
        Assert.StartsWith("run broken off: Test host process crashed : Stack overflow", line);
        Assert.Contains("TooltipTests.Opens_on_hover", line);
    }

    [Fact]
    public void A_passing_run_is_a_line_of_its_count()
    {
        var report = Tests("Passed!  - Failed:     0, Passed:  1,204, Skipped:     2, Total:  1,206, Duration: 7 m 3 s - Salon.Core.Tests.dll (net10.0)");

        Assert.Equal("1,204 tests passed", ReportText.Line(report));
    }

    private static CommandReport Build(int errors, int warnings) => new()
    {
        Reader = "dotnet-build",
        End = errors > 0 ? ReportEnd.Failed : ReportEnd.Passed,
        Errors = [.. Enumerable.Range(1, errors).Select(i => new BuildDiagnostic($"src/F{i}.cs", i, "CS0103", $"The name 'x{i}' does not exist"))],
        Warnings = [.. Enumerable.Range(1, warnings).Select(i => new BuildDiagnostic($"src/W{i}.cs", null, "CS8618", $"warning {i}"))],
    };

    [Fact]
    public void A_build_in_full_has_file_line_code_and_message_of_each_error_and_warning()
    {
        var text = ReportText.Full(Build(2, 1));

        Assert.Contains("src/F1.cs(1): CS0103: The name 'x1' does not exist", text);
        Assert.Contains("src/F2.cs(2): CS0103", text);
        Assert.Contains("src/W1.cs: CS8618: warning 1", text);
    }

    [Fact]
    public void A_build_in_one_line_counts_its_errors()
    {
        Assert.Equal("build failed: 3 errors", ReportText.Line(Build(3, 0)));
        Assert.Equal("build failed: 1 error", ReportText.Line(Build(1, 4)));
        Assert.Equal("build passed: 2 warnings", ReportText.Line(Build(0, 2)));
    }

    [Fact]
    public void A_long_list_is_clipped_with_how_many_more()
    {
        var text = ReportText.Full(Build(100, 100));

        Assert.Contains($"and {100 - ReportText.ErrorsShown} more errors", text);
        Assert.Contains($"and {100 - ReportText.WarningsShown} more warnings", text);
        Assert.DoesNotContain("src/F21.cs", text);
    }

    [Fact]
    public void A_long_message_is_clipped_with_how_much_went()
    {
        var report = new CommandReport
        {
            Reader = "dotnet-test",
            End = ReportEnd.Failed,
            FailedTests = [new FailedTest("T", new string('m', 5_000), null)],
        };

        var text = ReportText.Full(report);

        Assert.Contains($"and {5_000 - ReportText.MessageLimit} more characters", text);
        Assert.True(text.Length < 1_000);
    }

    [Fact]
    public void No_report_is_longer_than_the_limit()
    {
        var report = new CommandReport
        {
            Reader = "dotnet-test",
            End = ReportEnd.Failed,
            Projects = [.. Enumerable.Range(0, 200).Select(i => new TestProjectReport(new string('p', 700), "net10.0", 1, 1, 1, TimeSpan.FromSeconds(1)))],
            FailedTests = [.. Enumerable.Range(0, 200).Select(i => new FailedTest(new string('t', 700), new string('m', 700), new SourceFrame(new string('f', 700), "a.cs", 1)))],
            Errors = [.. Enumerable.Range(0, 200).Select(i => new BuildDiagnostic("a.cs", 1, "CS1", new string('e', 700)))],
            Warnings = [.. Enumerable.Range(0, 200).Select(i => new BuildDiagnostic("a.cs", 1, "CS1", new string('w', 700)))],
            Reason = new string('r', 5_000),
        };

        Assert.True(ReportText.Full(report).Length <= ReportText.FullLimit);
        Assert.True(ReportText.Line(report).Length <= ReportText.LineLimit);
        Assert.DoesNotContain('\n', ReportText.Line(report));
    }
}
