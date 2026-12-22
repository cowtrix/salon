namespace Salon.Core.Tests;

/// <summary>What the author and the reviewer are told of a task that keeps its plan in step with its code.</summary>
public class PlanStepTextsTests
{
    private static readonly Step Implement = new() { Id = "implement", Kind = StepKind.Author, Role = "Implement the task.", WriteScope = ["src/**"] };

    private static readonly Step Review = new() { Id = "review", Kind = StepKind.Verify, Role = "Review the change.", Verifies = ["implement"] };

    private static readonly SalonConfig Config = new() { Registered = TestProviders.Registered };

    private static readonly TaskState Alone = new() { TaskId = "t", Description = "Do it." };

    private static readonly TaskState OfPlan = Alone with { Plan = "TST-PL-2", PlanSteps = ["TST-PL-2c"], Territory = ["src/**"] };

    private static readonly TaskState Builds = Alone with { PlanSteps = ["TST-PL-3c", "TST-PL-3d.2"] };

    [Fact]
    public void An_author_given_the_tool_changes_the_plans_document_only_through_it_and_is_told_to_keep_the_plan_in_step()
    {
        var prompt = PromptBuilder.Build(Implement, 1, OfPlan, [], tools: [PlanStepTool.Tool], config: Config);

        Assert.Contains("`docs/salon/plans/TST-PL-2-*.md`, only through `plan_step`.\n", prompt, StringComparison.Ordinal);
        Assert.Contains("## The plan's steps\n", prompt, StringComparison.Ordinal);

        var without = PromptBuilder.Build(Implement, 1, OfPlan with { PlanSteps = [], Mend = "branch" }, [], tools: ["build"], config: Config);
        Assert.Contains("`docs/salon/plans/TST-PL-2-*.md`.\n", without, StringComparison.Ordinal);
        Assert.DoesNotContain("plan_step", without, StringComparison.Ordinal);
        Assert.DoesNotContain("## The plan's steps", without, StringComparison.Ordinal);
    }

    [Fact]
    public void A_reviewer_of_a_task_that_builds_steps_holds_the_plans_change_to_the_code()
    {
        var approved = PromptBuilder.Build(Review, 1, OfPlan, [], "S/change.diff", config: Config);
        var notApproved = PromptBuilder.Build(Review, 1, Builds, [], "S/change.diff", config: Config);

        Assert.Contains("## The plan\n", approved, StringComparison.Ordinal);
        Assert.Contains("step `TST-PL-2c` of plan `TST-PL-2`.", approved, StringComparison.Ordinal);
        Assert.Contains("steps `TST-PL-3c` and `TST-PL-3d.2` of plan `TST-PL-3`.", notApproved, StringComparison.Ordinal);
    }

    [Fact]
    public void A_reviewer_of_a_task_that_builds_no_step_is_told_nothing_of_a_plan()
    {
        Assert.DoesNotContain("## The plan\n", PromptBuilder.Build(Review, 1, Alone, [], "S/change.diff", config: Config), StringComparison.Ordinal);
        Assert.DoesNotContain("## The plan\n", PromptBuilder.Build(Review, 1, OfPlan with { PlanSteps = [], Mend = "branch" }, [], "S/change.diff", config: Config), StringComparison.Ordinal);
    }
}
