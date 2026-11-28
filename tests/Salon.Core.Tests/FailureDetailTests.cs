namespace Salon.Core.Tests;

public class FailureDetailTests
{
    private const string Output = """
          Failed Some.Tests.A_test [12 ms]
          Error Message:
           Assert.Equal() Failure
           Expected: 1
           Actual:   2
          Stack Trace:
             at Some.Tests.A_test() in C:\repo\tests\SomeTests.cs:line 12
             at Some.Tests.Helper() in C:\repo\tests\SomeTests.cs:line 40
          Standard Output Messages:
           hello from the test

          Failed Other.Tests.B_test [3 ms]
          Error Message:
           boom

        Failed!  - Failed:     2, Passed:     1, Skipped:     0, Total:     3, Duration: 1 s - Some.Tests.dll (net10.0)
        """;

    [Fact]
    public void One_failed_tests_whole_message_trace_and_output_are_read_from_the_text()
    {
        var detail = new DotnetTestReader().ReadFailure(Output, "Some.Tests.A_test");

        Assert.NotNull(detail);
        Assert.Equal("Assert.Equal() Failure\nExpected: 1\nActual:   2", detail.Message);
        Assert.Contains("SomeTests.cs:line 12", detail.Trace);
        Assert.Contains("SomeTests.cs:line 40", detail.Trace);
        Assert.Equal("hello from the test", detail.Output);
    }

    [Fact]
    public void A_test_with_no_trace_or_output_has_them_empty_and_an_unknown_name_gives_null()
    {
        var reader = new DotnetTestReader();

        var detail = reader.ReadFailure(Output, "Other.Tests.B_test");

        Assert.Equal(("boom", "", ""), (detail!.Message, detail.Trace, detail.Output));
        Assert.Null(reader.ReadFailure(Output, "Nope"));
        Assert.Null(reader.ReadFailure(null, "Nope"));
        Assert.Null(reader.ReadFailure("", "Nope"));
    }

    [Fact]
    public void The_report_the_reader_makes_is_unchanged_by_the_detail()
    {
        var report = new DotnetTestReader().Read(Output)!;

        Assert.Equal(["Some.Tests.A_test", "Other.Tests.B_test"], report.FailedTests.Select(t => t.Name));
        Assert.Equal("Assert.Equal() Failure\nExpected: 1\nActual:   2", report.FailedTests[0].Message);
    }

    [Fact]
    public void The_detail_text_names_each_part_and_is_bounded()
    {
        var long_ = new string('x', ReportText.DetailPartLimit * 3);

        var text = ReportText.Detail(new FailedTestDetail("T", "msg", long_, ""));

        Assert.Contains("Failed test: T", text);
        Assert.Contains("Message:\nmsg", text);
        Assert.Contains("more characters left out", text);
        Assert.Contains("Output:\n(none)", text);
        Assert.InRange(text.Length, 1, ReportText.DetailPartLimit + 500);
    }

    [Fact]
    public void The_prompt_says_build_and_test_return_a_report_and_what_report_gives_and_only_with_those_tools()
    {
        var step = new Step { Id = "implement", Kind = StepKind.Author, Role = "Do it.", WriteScope = ["src/**"] };
        var state = TaskState.Fold([new TaskStarted { TaskId = "r", WorkflowId = "w", BaseCommit = "c", TaskBranch = "b", Seq = 1 }]);

        var with = PromptBuilder.Build(step, 1, state, [], tools: ["build", "test", "report"]);
        var without = PromptBuilder.Build(step, 1, state, [], tools: []);

        Assert.Contains("- `build` builds the project. It returns a report", with);
        Assert.Contains("- `report` gives one failed test's whole message, trace and output", with);
        Assert.DoesNotContain("`report`", without);
        Assert.Contains("You have no shell and no way to build or run tests.", without);
    }
}
