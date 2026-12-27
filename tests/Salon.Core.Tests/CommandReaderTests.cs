using Salon.Core;

namespace Salon.Core.Tests;

/// <summary>
/// The outputs are written by hand, one for each shape a reader must take; <see cref="RecordedOutputTests"/>
/// reads recorded ones.
/// </summary>
public class CommandReaderTests
{
    private static readonly DotnetTestReader Tests = new();
    private static readonly DotnetBuildReader Build = new();

    private const string Passing = """
          Determining projects to restore...
          All projects are up-to-date for restore.
          Salon.Core -> C:\repo\src\Salon.Core\bin\Debug\net10.0\Salon.Core.dll
        Test run for C:\repo\tests\Salon.Core.Tests\bin\Debug\net10.0\Salon.Core.Tests.dll (.NETCoreApp,Version=v10.0)
        VSTest version 17.14.1 (x64)

        Starting test execution, please wait...
        A total of 1 test files matched the specified pattern.

        Passed!  - Failed:     0, Passed:  1,204, Skipped:     2, Total:  1,206, Duration: 7 m 3 s - Salon.Core.Tests.dll (net10.0)
        Passed!  - Failed:     0, Passed:    88, Skipped:     0, Total:     88, Duration: 950 ms - Salon.UI.Tests.dll (net10.0)
        """;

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
             at Salon.Host.MachineFeed.Count() in /_/src/Salon.Host/Ignored.cs:line 3
             at Salon.Host.Tests.MachineFeedTests.A_folder_with_no_salon_json_is_listed(String name) in C:\repo\tests\Salon.Host.Tests\MachineFeedTests.cs:line 57
             at System.RuntimeMethodHandle.InvokeMethod(Object target, Void** arguments, Signature sig, Boolean isConstructor)
          Standard Output Messages:
         some output
          Failed Salon.Host.Tests.OtherTests.No_trace [1 ms]
          Error Message:
           boom

        Failed!  - Failed:     2, Passed:    40, Skipped:     1, Total:    43, Duration: 12 s - Salon.Host.Tests.dll (net10.0)
        """;

    private const string Crashed = """
        Test run for C:\repo\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll (.NETCoreApp,Version=v10.0)
        Starting test execution, please wait...
        [xUnit.net 00:00:09.12]     Salon.UI.Tests.TooltipTests.Opens_on_hover [FAIL]
        The active test run was aborted. Reason: Test host process crashed : Stack overflow.
        Repeat 261 times:
        --------------------------------
           at Salon.UI.Tooltip.Measure()
        --------------------------------
        The test running when the crash occurred:
        Salon.UI.Tests.TooltipTests.Opens_on_hover

        Test Run Aborted.
        Passed!  - Failed:     0, Passed:    88, Skipped:     0, Total:    88, Duration: 3 s - Salon.Core.Tests.dll (net10.0)
        """;

    [Fact]
    public void A_passing_run_gives_each_project_its_counts_and_duration()
    {
        var report = Tests.Read(Passing)!;

        Assert.Equal(ReportEnd.Passed, report.End);
        Assert.Equal(2, report.Projects.Count);
        var core = report.Projects[0];
        Assert.Equal("Salon.Core.Tests.dll", core.Name);
        Assert.Equal("net10.0", core.Framework);
        Assert.Equal((1204, 0, 2), (core.Passed, core.Failed, core.Skipped));
        Assert.Equal(TimeSpan.FromSeconds(423), core.Duration);
        Assert.Equal(TimeSpan.FromMilliseconds(950), report.Projects[1].Duration);
        Assert.Empty(report.FailedTests);
        Assert.Null(report.Reason);
    }

    [Fact]
    public void A_failed_run_gives_each_failed_test_with_message_and_first_repository_frame()
    {
        var report = Tests.Read(FailedWithTrace)!;

        Assert.Equal(ReportEnd.Failed, report.End);
        Assert.Equal(2, report.FailedTests.Count);
        var first = report.FailedTests[0];
        Assert.Equal("Salon.Host.Tests.MachineFeedTests.A_folder_with_no_salon_json_is_listed(name: \"x y\")", first.Name);
        Assert.Equal("Assert.Equal() Failure: Values differ\nExpected: 1\nActual:   2", first.Message);
        Assert.NotNull(first.Frame);
        Assert.Equal(@"C:\repo\tests\Salon.Host.Tests\MachineFeedTests.cs", first.Frame.File);
        Assert.Equal(57, first.Frame.Line);
        Assert.Contains("A_folder_with_no_salon_json_is_listed", first.Frame.Method);
        Assert.Equal("boom", report.FailedTests[1].Message);
        Assert.Null(report.FailedTests[1].Frame);
        Assert.Equal((38 + 2, 2, 1), (report.Projects[0].Passed, report.Projects[0].Failed, report.Projects[0].Skipped));
    }

    [Fact]
    public void A_test_run_failed_on_counts_alone_is_failed()
    {
        var report = Tests.Read("Failed!  - Failed:     1, Passed:     3, Skipped:     0, Total:     4, Duration: 1 s - X.dll (net10.0)")!;

        Assert.Equal(ReportEnd.Failed, report.End);
        Assert.Empty(report.FailedTests);
    }

    [Fact]
    public void A_crashed_test_host_is_broken_off_not_failed_and_names_the_running_test()
    {
        var report = Tests.Read(Crashed)!;

        Assert.Equal(ReportEnd.BrokenOff, report.End);
        Assert.Equal("Test host process crashed : Stack overflow", report.Reason);
        Assert.Equal("Salon.UI.Tests.TooltipTests.Opens_on_hover", report.RunningTest);
        Assert.Single(report.Projects);
        Assert.Empty(report.FailedTests);
    }

    [Fact]
    public void A_crash_right_after_a_failed_test_is_still_broken_off()
    {
        var text = string.Join('\n',
            "  Failed X [1 ms]",
            "  Error Message:",
            "   boom",
            "  Stack Trace:",
            "     at X.Run() in C:/repo/tests/XTests.cs:line 12",
            "",
            "The active test run was aborted. Reason: Test host process crashed",
            "",
            "Test Run Aborted.");
        var report = Tests.Read(text)!;

        Assert.Equal(ReportEnd.BrokenOff, report.End);
        Assert.Equal("Test host process crashed", report.Reason);
        var failed = Assert.Single(report.FailedTests);
        Assert.Equal("boom", failed.Message);
        Assert.NotNull(failed.Frame);
    }

    [Fact]
    public void A_crash_after_a_failed_test_with_only_a_message_does_not_enter_the_message()
    {
        var text = "  Failed X [1 ms]\n  Error Message:\n   boom\nThe active test run was aborted. Reason: Test host process crashed\nTest Run Aborted.";
        var report = Tests.Read(text)!;

        Assert.Equal(ReportEnd.BrokenOff, report.End);
        Assert.Equal("boom", Assert.Single(report.FailedTests).Message);
    }

    [Fact]
    public void A_broken_off_run_with_no_named_test_has_none()
    {
        var report = Tests.Read("The active test run was aborted. Reason: Test host process crashed\nTest Run Aborted.")!;

        Assert.Equal(ReportEnd.BrokenOff, report.End);
        Assert.Null(report.RunningTest);
    }

    [Theory]
    // The second error names no project, as MSBuild marks none of its own.
    [InlineData(@"C:\repo\src\A.cs(3,5): error CS1002: ; expected [C:\repo\src\A.csproj]", 1)]
    [InlineData(@"C:\repo\src\A.cs(3,5): error CS1002: ; expected", 0)]
    public void A_build_that_says_it_failed_before_the_tests_is_a_failed_run(string error, int errors)
    {
        var report = Tests.Read($"{error}\nBuild FAILED.")!;

        Assert.Equal(ReportEnd.Failed, report.End);
        Assert.Contains("no tests ran", report.Reason);
        Assert.Equal(errors, report.Errors.Count);
    }

    [Fact]
    public void An_error_quoted_on_a_line_of_xUnits_log_is_no_build_error()
    {
        const string logged = @"[xUnit.net 00:00:01.20]       C:\salon\src\A.cs(3,5): error CS1002: ; expected [C:\salon\src\A.csproj]";

        var report = Tests.Read($"{logged}\n{Passing}")!;

        Assert.Equal(ReportEnd.Passed, report.End);
        Assert.Empty(report.Errors);
        Assert.Empty(report.UnbuiltProjects);
    }

    // The shape of a real run: no "Build FAILED" line, and the errors among the lines of the projects that run.
    private const string OneProjectUnbuilt = """
          Salon.Core.Tests -> C:\salon\tests\Salon.Core.Tests\bin\Debug\net10.0\Salon.Core.Tests.dll
        Test run for C:\salon\tests\Salon.Core.Tests\bin\Debug\net10.0\Salon.Core.Tests.dll (.NETCoreApp,Version=v10.0)
        C:\salon\tests\Salon.Eval.Tests\Broken.cs(5,28): error CS0103: The name 'nothing' does not exist in the current context [C:\salon\tests\Salon.Eval.Tests\Salon.Eval.Tests.csproj]
        A total of 1 test files matched the specified pattern.

        Passed!  - Failed:     0, Passed:    10, Skipped:     0, Total:    10, Duration: 138 ms - Salon.Core.Tests.dll (net10.0)
        """;

    private static readonly BuildDiagnostic Unnamed = new(
        @"C:\salon\tests\Salon.Eval.Tests\Broken.cs", 5, "CS0103", "The name 'nothing' does not exist in the current context");

    [Fact]
    public void A_run_where_one_project_did_not_build_is_failed_and_names_it_and_its_errors()
    {
        var report = Tests.Read(OneProjectUnbuilt)!;

        Assert.Equal(ReportEnd.Failed, report.End);
        Assert.Equal(["Salon.Eval.Tests.csproj"], report.UnbuiltProjects);
        Assert.Equal(Unnamed, Assert.Single(report.Errors));
        Assert.Equal("Salon.Core.Tests.dll", Assert.Single(report.Projects).Name);
    }

    [Theory]
    // Between two failed tests, and after the last one's trace.
    [InlineData("  Failed A.One [1 ms]\n  Error Message:\n   boom\n  Stack Trace:\n     at A.One()\n\n{0}\n  Failed A.Two [1 ms]\n  Error Message:\n   boom\n\n")]
    [InlineData("  Failed A.One [1 ms]\n  Error Message:\n   boom\n  Stack Trace:\n     at A.One()\n\n{0}\n")]
    public void An_error_printed_while_tests_fail_is_still_the_builds(string around)
    {
        const string error = @"C:\salon\src\A.cs(3,5): error CS1002: ; expected [C:\salon\src\A.csproj::TargetFramework=net10.0]";
        var report = Tests.Read(
            string.Format(around, error) + "Failed!  - Failed:     1, Passed:     3, Skipped:     0, Total:     4, Duration: 1 s - X.dll (net10.0)")!;

        Assert.Equal(["A.csproj"], report.UnbuiltProjects);
        Assert.Equal("CS1002", Assert.Single(report.Errors).Code);
        Assert.All(report.FailedTests, test => Assert.Equal("boom", test.Message));
    }

    [Theory]
    // A restore's error names the project as its file; the second names it nowhere.
    [InlineData(@"C:\salon\src\A.csproj : error NU1101: Unable to find package Nope. [C:\salon\salon.slnx]", "A.csproj")]
    [InlineData("MSBUILD : error MSB4166: Child node \"2\" exited prematurely.", null)]
    public void An_error_of_a_build_without_a_project_of_its_own_still_fails_the_run(string error, string? project)
    {
        var report = Tests.Read($"{error}\n{Passing}")!;

        Assert.Equal(ReportEnd.Failed, report.End);
        Assert.Single(report.Errors);
        Assert.Equal(project is null ? [] : [project], report.UnbuiltProjects);
    }

    [Fact]
    public void A_compile_error_that_a_failed_test_quotes_is_no_build_error()
    {
        const string quoted = @"C:\salon\src\A.cs(3,5): error CS1002: ; expected [C:\salon\src\A.csproj]";
        const string traced = @"C:\salon\src\B.cs(1,1): error CS1002: ; expected [C:\salon\src\B.csproj]";
        const string written = @"C:\salon\src\C.cs(1,1): error CS1002: ; expected [C:\salon\src\C.csproj]";
        const string built = @"C:\salon\src\D.cs(1,1): error CS1002: ; expected [C:\salon\src\D.csproj]";
        var report = Tests.Read(string.Join('\n',
            "  Failed A.FooTests.One [1 ms]",
            "  Error Message:",
            "   Assert.Contains() Failure",
            quoted,
            built,
            "  Stack Trace:",
            traced,
            "     at A.FooTests.One()",
            "",
            built,
            "  Standard Output Messages:",
            " the build printed:",
            "",
            quoted,
            "  Standard Error Messages:",
            written,
            "",
            "Failed!  - Failed:     1, Passed:     3, Skipped:     0, Total:     4, Duration: 1 s - X.dll (net10.0)"))!;

        // Only the error printed after the trace is the build's. The three others that were only quoted are counted
        // once each.
        Assert.Equal(@"C:\salon\src\D.cs", Assert.Single(report.Errors).File);
        Assert.Equal(["D.csproj"], report.UnbuiltProjects);
        Assert.Equal(3, report.PossibleErrorsLeftOut);
    }

    private const string BuildFailed = """
        MSBuild version 17.14.0 for .NET
          Determining projects to restore...
        C:\repo\src\Salon.Core\Thing.cs(12,34): warning CS8618: Non-nullable property 'X' must contain a non-null value [C:\repo\src\Salon.Core\Salon.Core.csproj::TargetFramework=net10.0]
        C:\repo\src\Salon.Core\Thing.cs(12,34): warning CS8618: Non-nullable property 'X' must contain a non-null value [C:\repo\src\Salon.Core\Salon.Core.csproj::TargetFramework=net9.0]
        C:\repo\src\Salon.Core\Thing.cs(20,9): error CS0103: The name 'y' does not exist in the current context [C:\repo\src\Salon.Core\Salon.Core.csproj::TargetFramework=net10.0]
        C:\repo\src\Salon.Core\Thing.cs(20,9): error CS0103: The name 'y' does not exist in the current context [C:\repo\src\Salon.Core\Salon.Core.csproj::TargetFramework=net9.0]
        C:\repo\src\Salon.Core\Salon.Core.csproj : error NU1101: Unable to find package Nope. No packages exist with this id in source(s): nuget.org

        Build FAILED.

        C:\repo\src\Salon.Core\Thing.cs(12,34): warning CS8618: Non-nullable property 'X' must contain a non-null value [C:\repo\src\Salon.Core\Salon.Core.csproj::TargetFramework=net10.0]
        C:\repo\src\Salon.Core\Thing.cs(20,9): error CS0103: The name 'y' does not exist in the current context [C:\repo\src\Salon.Core\Salon.Core.csproj::TargetFramework=net10.0]
            1 Warning(s)
            3 Error(s)

        Time Elapsed 00:00:04.21
        """;

    [Fact]
    public void A_build_with_errors_gives_each_error_and_warning_once()
    {
        var report = Build.Read(BuildFailed)!;

        Assert.Equal(ReportEnd.Failed, report.End);
        Assert.Equal(2, report.Errors.Count);
        Assert.Equal(new BuildDiagnostic(@"C:\repo\src\Salon.Core\Thing.cs", 20, "CS0103", "The name 'y' does not exist in the current context"), report.Errors[0]);
        Assert.Equal("NU1101", report.Errors[1].Code);
        Assert.Null(report.Errors[1].Line);
        Assert.Equal(@"C:\repo\src\Salon.Core\Salon.Core.csproj", report.Errors[1].File);
        var warning = Assert.Single(report.Warnings);
        Assert.Equal(("CS8618", 12), (warning.Code, warning.Line));
    }

    [Fact]
    public void A_build_that_succeeded_passes_and_keeps_its_warnings()
    {
        var report = Build.Read("""
            /repo/src/A.cs(4,1): warning CS0168: The variable 'e' is declared but never used [/repo/src/A.csproj]

            Build succeeded.
                1 Warning(s)
                0 Error(s)
            """)!;

        Assert.Equal(ReportEnd.Passed, report.End);
        Assert.Empty(report.Errors);
        Assert.Single(report.Warnings);
    }

    [Fact]
    public void A_build_with_no_diagnostics_that_succeeded_passes()
    {
        var report = Build.Read("  Salon.Core -> bin/Salon.Core.dll\n\nBuild succeeded.\n    0 Warning(s)\n    0 Error(s)\n")!;

        Assert.Equal(ReportEnd.Passed, report.End);
    }

    [Fact]
    public void A_build_that_could_not_start_is_broken_off()
    {
        var report = Build.Read("MSBUILD : error MSB1009: Project file does not exist.\nSwitch: nope.csproj")!;

        Assert.Equal(ReportEnd.BrokenOff, report.End);
        Assert.Contains("MSB1009", report.Reason);
    }

    private const string CompilerCrash = """
          Determining projects to restore...
        C:\sdk\Roslyn\Microsoft.CSharp.Core.targets(97,5): error : Process terminated. [C:\repo\tests\A.Tests\A.Tests.csproj]
        C:\sdk\Roslyn\Microsoft.CSharp.Core.targets(97,5): error : System.IndexOutOfRangeException: Index was outside the bounds of the array. [C:\repo\tests\A.Tests\A.Tests.csproj]
        C:\sdk\Roslyn\Microsoft.CSharp.Core.targets(97,5): error :    at System.Collections.Immutable.ImmutableArray`1.Enumerator.get_Current() [C:\repo\tests\A.Tests\A.Tests.csproj]
        C:\sdk\Roslyn\Microsoft.CSharp.Core.targets(97,5): error :    at Microsoft.CodeAnalysis.CSharp.Binder.BindStatement(StatementSyntax node) [C:\repo\tests\A.Tests\A.Tests.csproj]

        Build FAILED.

        C:\sdk\Roslyn\Microsoft.CSharp.Core.targets(97,5): error : Process terminated. [C:\repo\tests\A.Tests\A.Tests.csproj]
        C:\sdk\Roslyn\Microsoft.CSharp.Core.targets(97,5): error : System.IndexOutOfRangeException: Index was outside the bounds of the array. [C:\repo\tests\A.Tests\A.Tests.csproj]
        C:\sdk\Roslyn\Microsoft.CSharp.Core.targets(97,5): error :    at System.Collections.Immutable.ImmutableArray`1.Enumerator.get_Current() [C:\repo\tests\A.Tests\A.Tests.csproj]
            0 Warning(s)
            4 Error(s)
        """;

    [Fact]
    public void A_crash_alone_breaks_the_build_off_with_its_cause_and_lists_no_frame()
    {
        var report = Build.Read(CompilerCrash)!;

        Assert.Equal(ReportEnd.BrokenOff, report.End);
        Assert.Equal("the build broke off: Microsoft.CSharp.Core.targets crashed: System.IndexOutOfRangeException: Index was outside the bounds of the array.", report.Reason);
        Assert.Equal(
            ["Process terminated.", "System.IndexOutOfRangeException: Index was outside the bounds of the array."],
            report.Errors.Select(e => e.Message));
        Assert.All(report.Errors, e => Assert.Equal(("", 97), (e.Code, e.Line)));
    }

    [Theory]
    [InlineData("/sdk/Roslyn/X.targets(97,5): error : Process terminated. [/repo/A.csproj]")]
    [InlineData("/sdk/Roslyn/X.targets(97,5): error :    at A.B() [/repo/A.csproj]")]
    [InlineData("/sdk/Roslyn/X.targets(97,5): error : Process terminated. [/repo/A.csproj]\n/sdk/Roslyn/X.targets(97,5): error :    at A.B() [/repo/A.csproj]")]
    public void A_crash_that_gives_no_cause_names_only_what_crashed(string text)
    {
        var report = Build.Read(text)!;

        Assert.Equal(ReportEnd.BrokenOff, report.End);
        Assert.Equal("the build broke off: X.targets crashed", report.Reason);
    }

    [Fact]
    public void A_crash_beside_coded_errors_is_a_failed_build_with_the_coded_errors_first()
    {
        var report = Build.Read(CompilerCrash.Replace(
            "Build FAILED.",
            """
            C:\repo\tests\A.Tests\RoomTests.cs(239,32): error CS1061: 'TestRepo' does not contain a definition for 'Status' [C:\repo\tests\A.Tests\A.Tests.csproj]
            Build FAILED.
            """))!;

        Assert.Equal(ReportEnd.Failed, report.End);
        Assert.Null(report.Reason);
        Assert.Equal(["CS1061", "", ""], report.Errors.Select(e => e.Code));
        Assert.DoesNotContain(report.Errors, e => e.Message.StartsWith("at ", StringComparison.Ordinal));
    }

    [Fact]
    public void An_uncoded_error_that_is_no_crash_fails_the_build_and_is_listed()
    {
        var report = Build.Read("""
            C:\repo\src\A.csproj(12,5): error : The command "x" exited with code 1. [C:\repo\src\A.csproj]
            """)!;

        Assert.Equal(ReportEnd.Failed, report.End);
        Assert.Null(report.Reason);
        Assert.Equal(new BuildDiagnostic(@"C:\repo\src\A.csproj", 12, "", "The command \"x\" exited with code 1."), Assert.Single(report.Errors));
        var full = ReportText.Full(report);
        Assert.Contains("- C:\\repo\\src\\A.csproj(12): The command \"x\" exited with code 1.", full);
    }

    [Fact]
    public void A_warning_without_a_code_is_not_read()
    {
        var report = Build.Read("/repo/A.csproj : warning : something odd [/repo/A.csproj]\nBuild succeeded.")!;

        Assert.Equal(ReportEnd.Passed, report.End);
        Assert.Empty(report.Warnings);
        Assert.Empty(report.Errors);
    }

    [Theory]
    [InlineData("   \n  ")]
    [InlineData("pytest: 3 failed, 10 passed in 1.2s")]
    [InlineData("Failed! something else entirely")]
    [InlineData("error: could not compile `x`")]
    public void Text_neither_reader_knows_gives_no_report(string text)
    {
        Assert.Null(Tests.Read(text));
        Assert.Null(Build.Read(text));
    }

    [Fact]
    public void Null_text_gives_no_report()
    {
        Assert.Null(Tests.Read(null));
        Assert.Null(Build.Read(null));
    }

    [Fact]
    public void Build_text_is_not_a_test_report_and_test_text_is_not_a_build_report()
    {
        Assert.Null(Build.Read(Passing));
        Assert.Null(Tests.Read("Build succeeded.\n    0 Warning(s)\n"));
    }

    [Fact]
    public void Odd_text_never_throws()
    {
        var odd = new[]
        {
            "Passed!  - Failed:     99999999999999, Passed: 1, Skipped: 0, Total: 1, Duration: 1 s - X.dll (net10.0)",
            "  Failed ",
            "  Failed X [1 ms]\n  Error Message:\n",
            "x.cs(99999999999,1): error CS1: m",
            new string('\n', 10_000),
            "\0\u0001\uFFFF",
        };

        foreach (var text in odd)
        {
            _ = Tests.Read(text);
            _ = Build.Read(text);
        }
    }
}
