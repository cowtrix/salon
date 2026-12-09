using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class StepMarksTests
{
    private static readonly Workflow Writing = new()
    {
        Id = "writing",
        Steps =
        [
            new Step { Id = "implement", Kind = StepKind.Author, Role = "Implement the task.", Model = "strong", WriteScope = ["docs/notes/**"] },
            new Step { Id = "review", Kind = StepKind.Verify, Role = "Review it.", Model = "verifier", Verifies = ["implement"] },
            new Step { Id = "approve", Kind = StepKind.HumanGate },
        ],
    };

    private static FakeProvider Provider() => new(new FakeScript
    {
        Steps = { ["implement"] = [new FakeAttempt { Files = { ["docs/notes/a.txt"] = "a" } }], ["review"] = [new FakeAttempt()] },
    });

    [Theory]
    [InlineData("3d7acd64843e")]
    [InlineData("")]
    public async Task Each_started_step_records_its_role_s_mark_the_templates_mark_and_the_build(string build)
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.Driver(Provider());
        driver.BuildVersion = build;

        await driver.StartAsync(Writing, new TaskOptions { TaskId = "t" });

        Assert.Equal(
            [
                ("implement", TextMarks.OfRole("Implement the task."), TextMarks.OfBuiltInTemplates, build),
                ("review", TextMarks.OfRole("Review it."), TextMarks.OfBuiltInTemplates, build),
            ],
            repo.Events("t").OfType<StepStarted>().Select(s => (s.StepId, s.RoleMark, s.TextsMark, s.BuildVersion)));
    }

    private static StepStarted Started(string step, int attempt, string role = "", string texts = "") =>
        new() { StepId = step, Attempt = attempt, BaseCommit = "1111111111", RoleMark = role, TextsMark = texts };

    private static string Summary(params TaskEvent[] events)
    {
        TaskEvent[] log = [new TaskStarted { TaskId = "r", WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = "salon/r" }, .. events];
        return SummaryWriter.Write([.. log.Select((e, i) => e with { Seq = i + 1 })], Templates.Load("reviewed"), new SalonConfig());
    }

    [Fact]
    public void The_summary_names_the_marks_of_a_reviewing_step_s_last_attempt_alone()
    {
        var summary = Summary(
            Started("implement", 1, "AUTHOR", "TEXTS1"),
            Started("review", 1, "ROLE1", "TEXTS1"),
            new StepFinished { StepId = "review", Attempt = 1, Succeeded = false, Result = "no" },
            Started("review", 2, "ROLE2", "TEXTS2"),
            new StepFinished { StepId = "review", Attempt = 2, Succeeded = true, Result = "yes" });

        Assert.Contains("\n## Texts that judged\n\n- review attempt 2: role `ROLE2`, templates `TEXTS2`\n", summary);
        Assert.DoesNotContain("ROLE1", summary);
        Assert.DoesNotContain("TEXTS1", summary);
        Assert.DoesNotContain("AUTHOR", summary);
    }

    [Fact]
    public void The_summary_of_a_log_without_marks_names_none() =>
        Assert.DoesNotContain("Texts that judged", Summary(
            Started("review", 1),
            new StepFinished { StepId = "review", Attempt = 1, Succeeded = true, Result = "yes" }));
}
