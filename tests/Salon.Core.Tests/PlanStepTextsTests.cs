namespace Salon.Core.Tests;

/// <summary>What the author, the reviewer, the Desk and the owner are told of a task that keeps its plan in step with its code.</summary>
public class PlanStepTextsTests
{
    private static readonly Step Implement = new() { Id = "implement", Kind = StepKind.Author, Role = "Implement the task.", WriteScope = ["src/**"] };

    private static readonly Step Review = new() { Id = "review", Kind = StepKind.Verify, Role = "Review the change.", Verifies = ["implement"] };

    private static readonly SalonConfig Config = new();

    private static readonly TaskState Alone = new() { TaskId = "t", Description = "Do it." };

    private static readonly TaskState OfPlan = Alone with { Plan = "TST-PL-2", PlanSteps = ["TST-PL-2c"], Territory = ["src/**"] };

    private static readonly TaskState Builds = Alone with { PlanSteps = ["TST-PL-3c", "TST-PL-3d.2"] };

    [Fact]
    public void An_author_given_the_tool_changes_the_plans_document_only_through_it_and_is_told_to_keep_the_plan_in_step()
    {
        var prompt = PromptBuilder.Build(Implement, 1, OfPlan, [], tools: [PlanStepTool.Tool], config: Config);

        Assert.Contains("You change the plan's own document, `docs/salon/plans/TST-PL-2-*.md`, only through `plan_step`.\n", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("You may not change the plan's own document", prompt, StringComparison.Ordinal);
        Assert.Contains("""
            ## The plan's steps

            The plan and the code change together: what this task builds, it says in the plan. Before you finish, call `plan_step` with `tick` for each step or part of this task's that you built whole. Where you built only some of one, call it with `split`: give parts that together say what it said and nothing more, mark those you built, and give a part left for later what it waits on, where you know. A split adds no work and rewords nothing. Salon writes the plan's document; do not edit it yourself. The reviewer holds what you tick to the code.
            """, prompt, StringComparison.Ordinal);

        var without = PromptBuilder.Build(Implement, 1, OfPlan with { PlanSteps = [], Mend = "branch" }, [], tools: ["build"], config: Config);
        Assert.Contains("You may not change the plan's own document, `docs/salon/plans/TST-PL-2-*.md`.\n", without, StringComparison.Ordinal);
        Assert.DoesNotContain("## The plan's steps", without, StringComparison.Ordinal);
    }

    [Fact]
    public void A_reviewer_of_a_task_that_builds_steps_holds_the_plans_change_to_the_code()
    {
        var approved = PromptBuilder.Build(Review, 1, OfPlan, [], "S/change.diff", config: Config);
        var notApproved = PromptBuilder.Build(Review, 1, Builds, [], "S/change.diff", config: Config);

        Assert.Contains("""
            ## The plan

            This task builds step `TST-PL-2c` of plan `TST-PL-2`. Its author ticks in the plan's document what it built, and splits a step it built only some of into parts; that change is in the diff. Hold it to the code as you hold the rest: a step or part ticked is built whole, and a split's parts together say what the step said and nothing more. A step built only in part and neither split nor left unticked is a finding.
            """, approved, StringComparison.Ordinal);
        Assert.Contains("This task builds steps `TST-PL-3c` and `TST-PL-3d.2` of plan `TST-PL-3`.", notApproved, StringComparison.Ordinal);
    }

    [Fact]
    public void A_reviewer_of_a_task_that_builds_no_step_is_told_nothing_of_a_plan()
    {
        Assert.DoesNotContain("## The plan\n", PromptBuilder.Build(Review, 1, Alone, [], "S/change.diff", config: Config), StringComparison.Ordinal);
        Assert.DoesNotContain("## The plan\n", PromptBuilder.Build(Review, 1, OfPlan with { PlanSteps = [], Mend = "branch" }, [], "S/change.diff", config: Config), StringComparison.Ordinal);
    }

    [Fact]
    public void The_desk_names_the_steps_a_task_builds_and_does_not_tell_it_to_leave_the_plan_alone()
    {
        var standing = System.Text.RegularExpressions.Regex.Replace(Desk.Standing("atlas", "f", ["direct"]), @"\s+", " ");

        Assert.Contains(
            "Where a task builds steps of a plan that has an address and is not approved, name them in `builds`. Its author then keeps the plan in step with the code: "
            + "it ticks what it builds, and splits a step it builds only some of. Do not tell it to leave the plan alone. A step of an approved plan is started by salon, not proposed.",
            standing,
            StringComparison.Ordinal);
    }

    [Fact]
    public void The_owner_is_told_who_ticks_its_plan_and_what_a_split_is()
    {
        var standing = System.Text.RegularExpressions.Regex.Replace(
            Owner.Standing(new("TST", "PL", 1), "atlas", "f", "tst/pl-1", "docs/salon/plans/TST-PL-1-a.md", Owner.Tools), @"\s+", " ");

        Assert.Contains(
            "The task ticks in the document what it built; where it built only some of a step, it splits the step into parts and ticks those it built. "
            + "At the merge salon ticks the task's steps it neither ticked nor split. A split adds nothing: its parts together say what the step said, "
            + "the step is done when every part is, and salon starts a part left as it starts a step. You are told of each split; it needs no answer.",
            standing,
            StringComparison.Ordinal);
        Assert.DoesNotContain("the step is then ticked", standing, StringComparison.Ordinal);
    }
}
