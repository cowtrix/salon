using Salon.Core;

namespace Salon.Core.Tests;

public class CheckFaultsTests
{
    private static readonly SalonConfig Config = new()
    {
        Checks = new Dictionary<string, string> { ["build"] = "b", ["test"] = "t", ["other"] = "o" },
        CheckReaders = new Dictionary<string, string?> { ["build"] = DotnetBuildReader.ReaderName, ["test"] = DotnetTestReader.ReaderName },
    };

    private const string Coded = "C:\\r\\src\\A.cs(1,2): error CS0103: The name 'x' does not exist [C:\\r\\src\\A.csproj]";

    private static string Summary(int failed, int passed = 3) =>
        $"{(failed > 0 ? "Failed!" : "Passed!")}  - Failed: {failed}, Passed: {passed}, Skipped: 0, Total: {failed + passed}, Duration: 1 s - A.Tests.dll (net10.0)";

    private static string Run(int counted, params string[] names) =>
        string.Concat(names.Select(name => $"  Failed {name} [3 ms]\n  Error Message:\n   no\n\n")) + Summary(counted);

    [Theory]
    [InlineData("build", Coded + "\nUnhandled exception. System.InvalidOperationException: x\nBuild FAILED.")]
    [InlineData("build", Coded + "\nProcess terminated.\nBuild FAILED.")]
    [InlineData("build", Coded + "\nCSC : error : Process terminated. [C:\\r\\A.csproj]\nBuild FAILED.")]
    [InlineData("build", Coded + "\n  Out of memory.\nBuild FAILED.")]
    [InlineData("build", Coded + "\nMSBUILD : error MSB4166: Child node \"2\" exited prematurely.\nBuild FAILED.")]
    [InlineData("build", "MSBUILD : error MSB1009: Project file does not exist.")]
    [InlineData("build", "Unhandled exception. System.InvalidOperationException: x")]
    [InlineData("test", Coded + "\nUnhandled exception. System.InvalidOperationException: x\nBuild FAILED.")]
    [InlineData("test", Coded + "\nUnhandled exception. System.InvalidOperationException: x")]
    [InlineData("test", Summary0 + "\nThe active test run was aborted. Reason: Test host process crashed\nTest Run Aborted.")]
    public void A_run_that_broke_off_or_a_build_that_crashed_is_a_fault(string check, string output) =>
        Assert.NotNull(CheckFaults.Of(Config, check, output));

    private const string Summary0 = "Passed!  - Failed: 0, Passed: 3, Skipped: 0, Total: 3, Duration: 1 s - A.Tests.dll (net10.0)";

    [Theory]
    [InlineData("build", Coded + "\nBuild FAILED.")]
    [InlineData("build", "A.cs(1,2): error CS0029: Cannot convert \"Process terminated.\" to int\nBuild FAILED.")]
    [InlineData("build", "A.cs(1,2): error CS0029: Unhandled exception. is not a number\nBuild FAILED.")]
    [InlineData("test", Coded + "\nBuild FAILED.")]
    [InlineData("test", Coded)]
    [InlineData("test", "  Failed A.FooTests.One [3 ms]\n  Error Message:\n   Unhandled exception. quoted\n\n" + Summary0)]
    [InlineData("other", "Unhandled exception. nobody reads this")]
    public void A_failure_of_the_code_or_text_that_only_quotes_a_crash_is_no_fault(string check, string output) =>
        Assert.Null(CheckFaults.Of(Config, check, output));

    [Fact]
    public void A_stopped_run_is_a_fault_whatever_reads_it() =>
        Assert.StartsWith("stopped at its limit", CheckFaults.Of(Config, "other", CheckOutput.Stopped("x", TimeSpan.FromMinutes(2), [], null)));

    [Fact]
    public void A_few_failed_tests_are_named_to_run_again_a_theory_without_its_arguments()
    {
        var output = Run(3, "A.FooTests.One(x: 1)", "A.FooTests.One(x: 2)", "A.FooTests.Two");

        Assert.Equal(["A.FooTests.One", "A.FooTests.Two"], CheckFaults.TestsToRunAgain(Config, "test", output, ["src/Bar.cs"]));
    }

    [Fact]
    public void A_project_that_did_not_build_beside_others_that_ran_is_no_fault_and_no_test_is_run_again()
    {
        var output = Coded + "\n" + Run(1, "A.FooTests.One");

        Assert.Null(CheckFaults.Of(Config, "test", output));
        Assert.Null(CheckFaults.TestsToRunAgain(Config, "test", output, []));
    }

    [Theory]
    [InlineData("src/Foo.cs")]
    [InlineData("src/Foo.Part.cs")]
    [InlineData("tests/FooTests.cs")]
    public void No_test_is_run_again_where_its_class_is_named_after_a_changed_file(string changed) =>
        Assert.Null(CheckFaults.TestsToRunAgain(Config, "test", Run(1, "A.FooTests.One"), [changed]));

    [Fact]
    public void No_test_is_run_again_outside_the_limits()
    {
        var six = Enumerable.Range(1, 6).Select(n => $"A.FooTests.T{n}").ToArray();
        Assert.NotNull(CheckFaults.TestsToRunAgain(Config, "test", Run(5, six[..5]), []));
        Assert.Null(CheckFaults.TestsToRunAgain(Config, "test", Run(6, six), []));
        Assert.Null(CheckFaults.TestsToRunAgain(Config, "test", Run(2, "A.FooTests.One"), []));
        Assert.Null(CheckFaults.TestsToRunAgain(Config, "test", Run(1, "A.FooTests.One") + "\nTest Run Aborted.", []));
        Assert.Null(CheckFaults.TestsToRunAgain(Config, "test", Run(1, "Unqualified"), []));
        Assert.Null(CheckFaults.TestsToRunAgain(Config, "build", Run(1, "A.FooTests.One"), []));
    }

    [Fact]
    public void A_run_of_selected_tests_passes_only_where_the_output_shows_they_ran()
    {
        Assert.True(CheckFaults.SelectedPassed(Config, "test", 0, Summary(0, 2), 2));
        Assert.False(CheckFaults.SelectedPassed(Config, "test", 0, Summary(0, 1), 2));
        Assert.False(CheckFaults.SelectedPassed(Config, "test", 0, "No test matches the given testcase filter.", 1));
        Assert.False(CheckFaults.SelectedPassed(Config, "test", 1, Summary(0, 2), 2));
        Assert.False(CheckFaults.SelectedPassed(Config, "test", 0, Summary(1, 2), 2));
    }

    [Fact]
    public void A_log_written_before_checks_were_run_again_still_reads()
    {
        var read = System.Text.Json.JsonSerializer.Deserialize<BranchEscalation>("""{"Commit":"c","TaskId":"","Check":"test","Output":"o"}""")!;

        Assert.Null(read.Rerun);
    }
}
