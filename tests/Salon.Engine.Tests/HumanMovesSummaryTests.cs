using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class HumanMovesSummaryTests
{
    private const string Heading = "## What the human did";

    private static IReadOnlyList<TaskEvent> Log(params TaskEvent[] events)
    {
        var at = new DateTimeOffset(2026, 11, 24, 9, 0, 0, TimeSpan.Zero);
        TaskEvent[] all = [new TaskStarted { TaskId = "r", WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = "salon/r", Budget = 1000 }, .. events];
        return [.. all.Select((e, i) => e with { Seq = i + 1, At = at.AddSeconds(i) })];
    }

    private static string Summary(params TaskEvent[] events) => SummaryWriter.Write(Log(events), Templates.Load("reviewed"), new SalonConfig());

    private static string Section(string summary)
    {
        var start = summary.IndexOf(Heading, StringComparison.Ordinal);
        Assert.True(start >= 0, "no section");
        var rest = summary[(start + Heading.Length)..];
        var end = rest.IndexOf("\n## ", StringComparison.Ordinal);
        return (end < 0 ? rest : rest[..end]).Trim();
    }

    [Fact]
    public void An_attempts_row_shows_its_effort_beside_the_model_and_weighs_its_tokens_by_the_model_alone()
    {
        var weights = new SalonConfig { Weights = new Dictionary<string, double> { ["model-b"] = 3 } };
        TaskEvent[] events =
        [
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "abc", Model = "model-b", Effort = "high" },
            new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 10, OutputTokens = 10 },
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Result = "r" },
            new StepStarted { StepId = "implement", Attempt = 2, BaseCommit = "abc", Model = "model-b" },
            new UsageReported { StepId = "implement", Attempt = 2, InputTokens = 10, OutputTokens = 10 },
            new StepFinished { StepId = "implement", Attempt = 2, Succeeded = true, Result = "r" },
        ];

        var rows = SummaryWriter.Write(Log(events), Templates.Load("reviewed"), weights).Split('\n')
            .Where(l => l.StartsWith("| implement")).Select(l => l.Split('|', StringSplitOptions.TrimEntries)).ToList();

        Assert.Equal(["model-b (high)", "model-b"], rows.Select(r => r[3]));
        Assert.NotEqual("0", rows[0][5]);
        Assert.Equal(rows[0][5], rows[1][5]);
    }

    [Fact]
    public void A_task_the_human_made_no_move_on_has_no_such_section()
    {
        var summary = Summary(
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Result = "r" },
            new GateOpened { StepId = "approve" },
            new GateDecided { StepId = "approve", Approved = true, By = "sean" });

        Assert.DoesNotContain(Heading, summary);
    }

    [Fact]
    public void Each_send_back_retry_budget_raise_and_give_up_is_listed_in_order_with_its_note_on_one_line()
    {
        var summary = Summary(
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Result = "r" },
            new GateOpened { StepId = "approve" },
            new GateSentBack { StepId = "approve", BackTo = "implement", Note = "make it\nsmaller\r\nplease  ", By = "sean" },
            new Escalated { StepId = "check", Reason = "limit" },
            new Retried { StepId = "implement", From = "check", Note = "try\nthe other way", By = "sean" },
            new Escalated { StepId = "check", Reason = "limit" },
            new Retried { StepId = "check", From = "check", By = "sean" },
            new BudgetExceeded { Used = 120, Budget = 100 },
            new BudgetRaised { Tokens = 500, By = "sean" },
            new BudgetExceeded { Used = 700, Budget = 600 },
            new GivenUp { By = "sean", Reason = "not worth\nit" },
            new TaskFinished { Outcome = TaskOutcome.BudgetExceeded });

        Assert.Equal(
            """
            - at gate approve, sent the work back to implement: make it smaller please
            - after check escalated, had implement run again: try the other way
            - after check escalated, had check run again
            - raised the budget by 500 weighted tokens
            - declined the task: not worth it
            """.ReplaceLineEndings("\n"),
            Section(summary).ReplaceLineEndings("\n"));
    }

    [Fact]
    public void A_give_up_with_no_reason_is_listed_without_one()
    {
        var summary = Summary(new Escalated { StepId = "check", Reason = "limit" }, new GivenUp { By = "sean" }, new TaskFinished { Outcome = TaskOutcome.Escalated });

        Assert.Equal("- declined the task", Section(summary));
    }

    [Fact]
    public void The_section_sits_after_the_gate_decisions_and_before_the_files()
    {
        var summary = Summary(
            new FileChanged { StepId = "implement", Attempt = 1, Path = "a.txt" },
            new Escalated { StepId = "check", Reason = "limit" },
            new GivenUp { By = "sean", Reason = "no" },
            new TaskFinished { Outcome = TaskOutcome.Escalated });

        Assert.True(summary.IndexOf("## Escalations", StringComparison.Ordinal) < summary.IndexOf(Heading, StringComparison.Ordinal));
        Assert.True(summary.IndexOf(Heading, StringComparison.Ordinal) < summary.IndexOf("## Files reported changed", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_summary_written_when_a_task_is_given_up_after_a_retry_lists_both_moves()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Failing)));
        var waiting = await driver.StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "r" });
        Assert.False(File.Exists(Path.Combine(waiting.TaskDirectory, "summary.md")));

        await driver.RetryAsync("r", "use\nanother way");
        await driver.GiveUpAsync("r", "enough\nalready");

        var written = File.ReadAllText(Path.Combine(waiting.TaskDirectory, "summary.md"));
        Assert.Equal(
            "- after check escalated, had implement run again: use another way\n- declined the task: enough already",
            Section(written).ReplaceLineEndings("\n"));
    }

    [Fact]
    public async Task The_summary_written_at_a_gate_after_a_send_back_lists_it()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "r" });
        var record = Salon.Engine.Driver.RecordPath("r", "summary.md");
        Assert.DoesNotContain(Heading, repo.Show(repo.Branch("r"), record));

        await driver.SendBackAsync("r", "smaller please");

        var written = repo.Show(repo.Branch("r"), record);
        Assert.Equal("- at gate approve, sent the work back to implement: smaller please", Section(written));
    }
}
