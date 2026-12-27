using Salon.Core;

namespace Salon.Core.Tests;

public class BaseFailuresTests
{
    private static readonly SalonConfig Config = new()
    {
        Checks = new Dictionary<string, string> { ["build"] = "b", ["test"] = "t" },
        CheckReaders = new Dictionary<string, string?> { ["build"] = DotnetBuildReader.ReaderName, ["test"] = DotnetTestReader.ReaderName },
    };

    private static string Error(string folder, int line, string code = "CS0103") =>
        $"{folder}\\src\\Foo.cs({line},5): error {code}: The name 'x' does not exist [{folder}\\src\\A.csproj]";

    private static RunFailures Of(string check, string output, string folder) => BaseFailures.Of(Config, check, output, folder)!;

    private static SharedFailures? Compare(string check, string task, string bases) =>
        BaseFailures.Shared(Of(check, task, @"C:\w\task"), Of(check, bases, @"C:\w\base").Named);

    [Fact]
    public void A_build_error_is_the_bases_from_another_folder_and_at_another_line()
    {
        var shared = Compare("build", Error(@"C:\w\task", 12), Error(@"C:\w\base", 3))!;

        Assert.True(shared.All);
    }

    [Fact]
    public void A_second_error_like_the_bases_one_is_the_tasks_own()
    {
        var shared = Compare("build", $"{Error(@"C:\w\task", 3)}\n{Error(@"C:\w\task", 40)}", Error(@"C:\w\base", 3))!;

        Assert.False(shared.All);
        Assert.Single(shared.Named);
    }

    private const string Failed = "  Failed A.FooTests.One [3 ms]\n  Error Message:\n   no\n\n";

    private static string Summary(int failed) => $"Failed!  - Failed: {failed}, Passed: 3, Skipped: 0, Total: {failed + 3}, Duration: 1 s - A.Tests.dll (net10.0)";

    [Fact]
    public void A_failure_counted_and_not_named_keeps_the_rest_from_being_all()
    {
        var shared = Compare("test", Failed + Summary(2), Failed + Summary(1))!;

        Assert.False(shared.All);
    }

    [Fact]
    public void A_build_error_beside_the_bases_failed_test_is_the_tasks_own()
    {
        var shared = Compare("test", $"{Error(@"C:\w\task", 3)}\n{Failed}{Summary(1)}", Failed + Summary(1))!;

        Assert.False(shared.All);
    }

    [Fact]
    public void A_build_error_of_a_run_where_other_projects_ran_is_compared_once()
    {
        var shared = Compare("test", $"{Error(@"C:\w\task", 3)}\n{Summary(0)}", $"{Error(@"C:\w\base", 3)}\n{Summary(0)}")!;

        Assert.True(shared.All);
        Assert.Single(shared.Named);
    }

    [Fact]
    public void A_task_and_a_base_that_could_not_be_built_with_one_error_share_all_their_failures()
    {
        var shared = Compare("test", Error(@"C:\w\task", 3), Error(@"C:\w\base", 3))!;

        Assert.True(shared.All);
        Assert.Single(shared.Named);
    }

    [Fact]
    public void A_run_broken_off_names_nothing_to_compare()
    {
        Assert.Null(BaseFailures.Of(Config, "test", $"{Failed}The active test run was aborted. Reason: Test host process crashed\n{Summary(1)}", @"C:\w\task"));
    }
}
