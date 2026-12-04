using Salon.Core;

namespace Salon.Engine.Tests;

public class RightsTests
{
    private static readonly SalonConfig Config = SimulatedTestRepo.DefaultConfig;

    /// <summary>The rules as they were written in the StepTools constructor and Driver.RunOnProviderAsync, before the registry.</summary>
    private static IReadOnlyList<string> Before(Step step, Workflow workflow, int attempt, bool named)
    {
        var naming = attempt == 1 && !named && workflow.Steps.FirstOrDefault(s => s.RunsOnProvider)?.Id == step.Id;
        var commands = ToolCommands.OfferedTo(step, workflow);
        return
        [
            .. commands ? ToolCommands.Available(Config) : [],
            .. naming ? [TaskNames.Tool] : Array.Empty<string>(),
            .. step.Kind == StepKind.Author ? [CannotDo.Tool, DescribeChange.Tool] : Array.Empty<string>(),
            .. step.Kind == StepKind.Author && step.WriteScope.Contains("docs/salon/plans/**") ? [PlanNotes.Tool] : Array.Empty<string>(),
        ];
    }

    private static IReadOnlyList<string> After(Step step, Workflow workflow, int attempt, bool named) =>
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

    public static IEnumerable<object[]> Workflows() =>
        [.. Templates.Names.Select(name => new object[] { name }), new object[] { "assembled" }];

    [Theory]
    [MemberData(nameof(Workflows))]
    public void The_tools_offered_are_what_they_were_for_every_step_attempt_and_naming_state(string name)
    {
        var workflow = name == "assembled" ? Assembled() : Templates.Load(name);
        foreach (var step in workflow.Steps)
        {
            foreach (var attempt in new[] { 1, 2 })
            {
                foreach (var named in new[] { false, true })
                {
                    Assert.Equal(Before(step, workflow, attempt, named), After(step, workflow, attempt, named));
                }
            }
        }
    }

    [Fact]
    public void An_author_that_writes_only_under_docs_gets_no_checks_and_a_verifier_of_only_such_authors_gets_none()
    {
        var workflow = Assembled();
        var docs = After(workflow.Steps[0], workflow, 2, true);
        Assert.Equal([CannotDo.Tool, DescribeChange.Tool], docs);
        Assert.Empty(After(workflow.Steps[1], workflow, 2, true));

        Assert.Equal([ToolCommands.Build, ToolCommands.Test, ToolCommands.Report, CannotDo.Tool, DescribeChange.Tool], After(workflow.Steps[2], workflow, 2, true));
        Assert.Equal([ToolCommands.Build, ToolCommands.Test, ToolCommands.Report], After(workflow.Steps[3], workflow, 2, true));
        Assert.Equal([ToolCommands.Build, ToolCommands.Test, ToolCommands.Report], After(workflow.Steps[4], workflow, 2, true));
    }

    [Fact]
    public void Naming_is_offered_only_on_the_first_provider_step_of_the_first_attempt_of_an_unnamed_task()
    {
        var workflow = Assembled();
        Assert.Contains(TaskNames.Tool, After(workflow.Steps[0], workflow, 1, false));
        Assert.DoesNotContain(TaskNames.Tool, After(workflow.Steps[0], workflow, 2, false));
        Assert.DoesNotContain(TaskNames.Tool, After(workflow.Steps[0], workflow, 1, true));
        Assert.DoesNotContain(TaskNames.Tool, After(workflow.Steps[1], workflow, 1, false));
        Assert.DoesNotContain(TaskNames.Tool, After(workflow.Steps[2], workflow, 1, false));
    }

    [Fact]
    public void Cannot_do_is_offered_only_to_authors()
    {
        foreach (var name in Templates.Names)
        {
            var workflow = Templates.Load(name);
            foreach (var step in workflow.Steps)
            {
                Assert.Equal(step.Kind == StepKind.Author, After(step, workflow, 1, false).Contains(CannotDo.Tool));
            }
        }
    }

    [Fact]
    public void The_registry_holds_the_eight_rights_each_with_a_name_and_what_it_lets()
    {
        Assert.Equal(["write", "checks", "name", "give-up", "describe", "plan-note", "plan-step", "question"], Rights.All.Select(r => r.Name));
        Assert.All(Rights.All, r => Assert.False(string.IsNullOrWhiteSpace(r.Lets)));
    }
}
