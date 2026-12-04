using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

public class FrictionSummaryTests
{
    private static IReadOnlyList<TaskEvent> Log(params TaskEvent[] events)
    {
        var at = new DateTimeOffset(2026, 12, 4, 9, 0, 0, TimeSpan.Zero);
        TaskEvent[] all = [new TaskStarted { TaskId = "r", WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = "salon/r" }, .. events];
        return [.. all.Select((e, i) => e with { Seq = i + 1, At = at.AddMinutes(i) })];
    }

    private static string Summary(SalonConfig? config, params TaskEvent[] events) =>
        SummaryWriter.Write(Log(events), Templates.Load("reviewed"), new SalonConfig(), config);

    [Fact]
    public void A_task_with_no_friction_says_the_log_has_none()
    {
        Assert.Contains("\n## Friction\n\nNone the log has.\n", Summary(null));
    }

    [Fact]
    public void Each_item_is_one_line_with_its_free_text_quoted()
    {
        var summary = Summary(null,
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c" },
            new ToolCallRefused { StepId = "implement", Attempt = 1, Tool = "test", Reason = "not\n## here" },
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Commit = "a", Result = "done", Files = ["x"] },
            new StepStarted { StepId = "implement", Attempt = 2, BaseCommit = "a" },
            new UsageReported { StepId = "implement", Attempt = 2, InputTokens = 40 },
            new StepFinished { StepId = "implement", Attempt = 2, Succeeded = true, Result = "done", Files = [] },
            new StepFinished { StepId = "review", Attempt = 1, Succeeded = true, Result = "- one\n- two" });

        Assert.Contains(
            "## Friction\n\n"
            + "- refused: implement attempt 1: `test` refused once: \"not ## here\"\n"
            + "- nothing new: implement attempt 2: changed no file; 40 weighted tokens\n"
            + "- review finding: review attempt 1: passed with findings: \"- one - two\"\n",
            summary);
    }

    [Fact]
    public void What_agents_said_is_quoted_whole_apart_from_what_salon_counted()
    {
        var summary = Summary(null,
            new FrictionReported { StepId = "implement", Attempt = 1, Text = "Slow.\n\n## Not a section" },
            new ToolCallRefused { StepId = "implement", Attempt = 1, Tool = "test", Reason = "no" },
            new FrictionReported { StepId = "review", Attempt = 2, Text = new string('a', 600) });

        Assert.Contains(
            "## Friction\n\n"
            + "- refused: implement attempt 1: `test` refused once: \"no\"\n"
            + "\nSaid by agents, in their own words:\n\n"
            + "- implement attempt 1:\n  > Slow.\n  >\n  > ## Not a section\n"
            + $"- review attempt 2:\n  > {new string('a', 600)}\n",
            summary);
    }

    [Fact]
    public void Where_agents_alone_reported_the_section_does_not_say_there_is_none()
    {
        var summary = Summary(null, new FrictionReported { StepId = "implement", Attempt = 1, Text = "Slow." });

        Assert.Contains("## Friction\n\nSaid by agents, in their own words:\n\n- implement attempt 1:\n  > Slow.\n", summary);
        Assert.DoesNotContain("None the log has.", summary);
    }

    [Fact]
    public void A_report_is_read_from_a_log_and_listed_on_one_line_as_a_quotation()
    {
        var written = SalonJson.SerializeEvent(new FrictionReported { StepId = "review", Attempt = 1, Text = "One\ntwo" });
        var read = SalonJson.ParseEvent(written);

        var item = Assert.Single(Friction.Of(Log(read), Templates.Load("reviewed")));

        Assert.Contains("\"frictionReported\"", written);
        Assert.Equal((FrictionKind.Said, "review", 1, "One\ntwo"), (item.Kind, item.StepId, item.Attempt!.Value, item.Quote));
        Assert.Equal("said: review attempt 1: its agent reported: \"One two\"", FrictionText.Line(item, null, null));
    }

    [Theory]
    [InlineData(true, "; failed tests: `Space.Tests.Breaks`")]
    [InlineData(false, "")]
    public void A_check_that_passed_unchanged_names_its_failed_tests_where_the_configuration_reads_them(bool reads, string named)
    {
        const string output = "  Failed Space.Tests.Breaks [1 s]\nFailed!  - Failed:     1, Passed:     3, Skipped:     0, Total:     4, Duration: 1 s - X.dll";
        var config = reads ? new SalonConfig { CheckReaders = new Dictionary<string, string?> { ["test"] = "dotnet-test" } } : new SalonConfig();

        var summary = Summary(config,
            new CheckResult { StepId = "check", Attempt = 1, Name = "test", ExitCode = 1, Output = output },
            new CheckResult { StepId = "check", Attempt = 2, Name = "test", ExitCode = 0 });

        Assert.Contains($"- passed unchanged: check attempt 1: `test` failed, and passed in check attempt 2 with the work unchanged{named}\n", summary);
    }
}
