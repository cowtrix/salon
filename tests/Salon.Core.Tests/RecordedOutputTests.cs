using Salon.Core;

namespace Salon.Core.Tests;

/// <summary>
/// The readers on what this repository's own <c>dotnet build -m:6</c> and <c>dotnet test -m:6</c> printed, whole,
/// with the checks' filter and a fault put in for the recording. The repository's folder is written as <c>C:\salon</c>.
/// </summary>
public class RecordedOutputTests
{
    private static string Recorded(string name)
    {
        using var stream = typeof(RecordedOutputTests).Assembly.GetManifestResourceStream($"Salon.Core.Tests.Recorded.{name}.txt")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static int Passed(CommandReport report, string project) =>
        Assert.Single(report.Projects, p => p.Name == project).Passed;

    [Fact]
    public void A_recorded_passing_run_passes_with_every_project_that_ran_tests()
    {
        var report = new DotnetTestReader().Read(Recorded("test-passing"))!;

        Assert.Equal(ReportEnd.Passed, report.End);
        Assert.Equal(6, report.Projects.Count);
        Assert.Equal(1945, Passed(report, "Salon.Core.Tests.dll"));
        Assert.Equal(TimeSpan.FromSeconds(58), Assert.Single(report.Projects, p => p.Name == "Salon.UI.Tests.dll").Duration);
        Assert.Empty(report.FailedTests);
    }

    [Fact]
    public void A_recorded_failed_run_names_the_failed_test_its_message_and_its_place()
    {
        var output = Recorded("test-failed");
        var reader = new DotnetTestReader();

        var report = reader.Read(output)!;

        Assert.Equal(ReportEnd.Failed, report.End);
        var failed = Assert.Single(report.FailedTests);
        Assert.Equal("Salon.Core.Tests.RecordedFault.A_total_that_is_wrong", failed.Name);
        Assert.Equal("Assert.Equal() Failure: Values differ\nExpected: 4\nActual:   5", failed.Message);
        Assert.Equal((@"C:\salon\tests\Salon.Core.Tests\Fault.cs", 6), (failed.Frame!.File, failed.Frame.Line));
        var detail = reader.ReadFailure(output, failed.Name)!;
        Assert.EndsWith("InvokeWithNoArgs(Object obj, BindingFlags invokeAttr)", detail.Trace);
    }

    [Fact]
    public void A_recorded_crash_of_a_test_host_is_broken_off_though_its_project_printed_a_pass()
    {
        var report = new DotnetTestReader().Read(Recorded("test-crashed"))!;

        Assert.Equal(ReportEnd.BrokenOff, report.End);
        Assert.Equal("Test host process crashed : Process terminated", report.Reason);
        // Without --blame the output names no running test.
        Assert.Null(report.RunningTest);
        Assert.Empty(report.FailedTests);
        Assert.Equal(32, Passed(report, "Salon.Core.Tests.dll"));
    }

    [Fact]
    public void A_recorded_test_run_that_could_not_be_built_is_failed_and_gives_its_project_and_error()
    {
        var report = new DotnetTestReader().Read(Recorded("test-unbuilt"))!;

        Assert.Equal(ReportEnd.Failed, report.End);
        Assert.Equal("the build failed, so no tests ran", report.Reason);
        Assert.Equal(["Salon.Core.csproj"], report.UnbuiltProjects);
        Assert.Equal(
            new BuildDiagnostic(@"C:\salon\src\Salon.Core\RecordedError.cs", 5, "CS0103", "The name 'missing' does not exist in the current context"),
            Assert.Single(report.Errors));
    }

    [Fact]
    public void A_recorded_failed_build_gives_its_error_and_its_warning()
    {
        var report = new DotnetBuildReader().Read(Recorded("build-error-and-warning"))!;

        Assert.Equal(ReportEnd.Failed, report.End);
        Assert.Null(report.Reason);
        Assert.Equal(
            new BuildDiagnostic(@"C:\salon\src\Salon.Engine\RecordedError.cs", 5, "CS0103", "The name 'missing' does not exist in the current context"),
            Assert.Single(report.Errors));
        Assert.Equal(
            new BuildDiagnostic(@"C:\salon\src\Salon.Core\RecordedWarning.cs", 7, "CS0168", "The variable 'unused' is declared but never used"),
            Assert.Single(report.Warnings));
    }
}
