using Salon.Core;

namespace Salon.Engine.Tests;

public class RightsTests
{
    private static readonly SalonConfig Config = SimulatedTestRepo.DefaultConfig;

    private static IReadOnlyList<string> Offered(Step step, Workflow workflow, int attempt, bool named) =>
        Rights.ToolsOf(Config, step, Rights.ChecksOffered(step, workflow), Rights.NamingOffered(step, workflow, attempt, named));

    private static Workflow Assembled() => new()
    {
        Id = "assembled",
        Assembled = true,
        Steps =
        [
            new Step { Id = "write-docs", Kind = StepKind.Author, Model = "cheap", WriteScope = ["docs/salon/concepts/**"], Territories = ["docs"] },
            new Step { Id = "review-docs", Kind = StepKind.Verify, Model = "verifier", Verifies = ["write-docs"] },
            new Step { Id = "write-code", Kind = StepKind.Author, Model = "strong", WriteScope = ["src/**"], Territories = ["code"] },
            new Step { Id = "review-all", Kind = StepKind.Verify, Model = "verifier", Verifies = ["write-docs", "write-code"] },
            new Step { Id = "review-none", Kind = StepKind.Verify, Model = "verifier" },
            new Step { Id = "gate", Kind = StepKind.HumanGate },
        ],
    };

    [Fact]
    public void An_author_that_writes_only_under_docs_gets_no_checks_and_a_verifier_of_only_such_authors_gets_none()
    {
        var workflow = Assembled();
        var docs = Offered(workflow.Steps[0], workflow, 2, true);
        Assert.Equal([DeleteFiles.Tool, CopyFiles.Copy, CopyFiles.Move, CannotDo.Tool, DescribeChange.Tool, AgentReports.Tool, ReportFriction.Tool, .. BoardTools.All, AddressRequests.Tool], docs);
        Assert.Equal([AgentReports.Tool, ReportFriction.Tool], Offered(workflow.Steps[1], workflow, 2, true));

        Assert.Equal([DeleteFiles.Tool, CopyFiles.Copy, CopyFiles.Move, ToolCommands.Build, ToolCommands.Test, ToolCommands.Report, CannotDo.Tool, DescribeChange.Tool, AgentReports.Tool, ReportFriction.Tool, .. BoardTools.All], Offered(workflow.Steps[2], workflow, 2, true));
        Assert.Equal([ToolCommands.Build, ToolCommands.Test, ToolCommands.Report, AgentReports.Tool, ReportFriction.Tool], Offered(workflow.Steps[3], workflow, 2, true));
        Assert.Equal([ToolCommands.Build, ToolCommands.Test, ToolCommands.Report, AgentReports.Tool, ReportFriction.Tool], Offered(workflow.Steps[4], workflow, 2, true));
    }

    [Fact]
    public void Saying_what_got_in_the_way_is_offered_to_authors_and_reviewers_and_to_no_other_step()
    {
        var steps = Templates.Names.Select(Templates.Load).Append(Assembled())
            .SelectMany(workflow => workflow.Steps.Select(step => (step, Offered: Offered(step, workflow, 1, false).Contains(ReportFriction.Tool))))
            .ToList();

        Assert.All(steps, s => Assert.Equal(s.step.Kind is StepKind.Author or StepKind.Verify, s.Offered));
        Assert.Contains(steps, s => s.step.Kind == StepKind.Check);
        Assert.Contains(steps, s => s.step.Kind == StepKind.HumanGate);
    }

    [Fact]
    public void Naming_is_offered_only_on_the_first_provider_step_of_the_first_attempt_of_an_unnamed_task()
    {
        var workflow = Assembled();
        Assert.Contains(TaskNames.Tool, Offered(workflow.Steps[0], workflow, 1, false));
        Assert.DoesNotContain(TaskNames.Tool, Offered(workflow.Steps[0], workflow, 2, false));
        Assert.DoesNotContain(TaskNames.Tool, Offered(workflow.Steps[0], workflow, 1, true));
        Assert.DoesNotContain(TaskNames.Tool, Offered(workflow.Steps[1], workflow, 1, false));
        Assert.DoesNotContain(TaskNames.Tool, Offered(workflow.Steps[2], workflow, 1, false));
    }

    [Fact]
    public void Cannot_do_is_offered_only_to_authors()
    {
        foreach (var name in Templates.Names)
        {
            var workflow = Templates.Load(name);
            foreach (var step in workflow.Steps)
            {
                Assert.Equal(step.Kind == StepKind.Author, Offered(step, workflow, 1, false).Contains(CannotDo.Tool));
            }
        }
    }
}
