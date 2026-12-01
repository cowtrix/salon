using Salon.Core;

namespace Salon.Core.Tests;

public class StepRulesTests
{
    private static readonly Step Implement = new() { Id = "implement", Kind = StepKind.Author, Role = "Implement the task.", WriteScope = ["src/**", "tests/**"] };

    private static readonly Step Review = new() { Id = "review", Kind = StepKind.Verify, Role = "Review the change.", Verifies = ["implement"] };

    private static readonly SalonConfig Config = new() { StepTimeoutMinutes = 45, ToolTimeoutMinutes = 7, ProtectedPaths = ["secrets/**"] };

    private static readonly TaskState Alone = new() { TaskId = "t", Description = "Do it." };

    private static readonly TaskState OfPlan = Alone with { Plan = "TST-PL-2", PlanSteps = ["TST-PL-2c"], Territory = ["src/Salon.Core/**"] };

    [Fact]
    public void An_author_is_told_what_it_may_not_change_besides_its_scope()
    {
        var prompt = PromptBuilder.Build(Implement, 1, Alone, [], config: Config);

        Assert.Contains("""
            ## Where you may write

            You may create or change files only where these patterns match: `src/**`, `tests/**`.
            These may never be changed: `docs/salon/salon.json`, `docs/salon/catalogue.json`, `docs/salon/workflows/**`, `docs/salon/roles/**`, `docs/salon/tasks/**`, `docs/salon/plan-runs/**`, `.claude/**`, `secrets/**`.
            If anything else is created or changed, the whole attempt is discarded.
            """, prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("territory", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("plan's own document", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("may never be changed", PromptBuilder.Build(Implement, 1, Alone, []), StringComparison.Ordinal);
    }

    [Fact]
    public void An_author_of_a_plans_task_is_told_its_territory_and_that_the_plans_document_is_not_its_to_change()
    {
        var prompt = PromptBuilder.Build(Implement, 1, OfPlan, [], config: Config);

        Assert.Contains("""
            You may create or change files only where these patterns match: `src/**`, `tests/**`.
            Of those, only paths within the plan's territory may be changed: `src/Salon.Core/**`.
            You may not change the plan's own document, `docs/salon/plans/TST-PL-2-*.md`.
            These may never be changed:
            """, prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void An_author_that_may_write_nothing_is_told_only_that()
    {
        var prompt = PromptBuilder.Build(Implement with { WriteScope = [] }, 1, OfPlan, [], config: Config);

        Assert.Contains("This step may not create or change any file.\nIf anything else is created or changed, the whole attempt is discarded.\n", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("territory", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("may never be changed", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void A_verifier_is_told_it_changes_no_file()
    {
        var prompt = PromptBuilder.Build(Review, 1, Alone, [], "S/change.diff", config: Config);

        Assert.Contains("## Where you may write\n\nYou may create or change no file of the project. If any is created or changed, the whole attempt is discarded.\n", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("may never be changed", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_step_is_told_its_time_and_one_with_tools_the_time_of_a_call()
    {
        Assert.Contains("## Time\n\nThis step has 45 minutes. Salon stops it then, keeps what it has written, and runs it once more to go on from there. One call of a tool may take 7 minutes.\n",
            PromptBuilder.Build(Implement, 1, Alone, [], tools: ["build"], config: Config), StringComparison.Ordinal);

        var toolless = PromptBuilder.Build(Review, 1, Alone, [], "S/change.diff", tools: [], config: Config);
        Assert.Contains("## Time\n\nThis step has 45 minutes. Salon stops it then.\n", toolless, StringComparison.Ordinal);
        Assert.DoesNotContain("One call of a tool", toolless, StringComparison.Ordinal);
        Assert.Contains("This step has 45 minutes. Salon stops it then.\n", PromptBuilder.Build(Implement with { WriteScope = [] }, 1, Alone, [], config: Config), StringComparison.Ordinal);

        Assert.DoesNotContain("## Time", PromptBuilder.Build(Implement, 1, Alone, [], tools: ["build"]), StringComparison.Ordinal);
    }

    [Fact]
    public void An_author_run_again_after_it_was_stopped_at_its_time_is_told_to_go_on_from_what_it_wrote()
    {
        var stopped = Alone with { FinishedAttempts = Alone.FinishedAttempts.SetItem("implement", 1), TimeOuts = Alone.TimeOuts.SetItem("implement", 1) };

        Assert.Contains("\n## Your last attempt\n\nYour last attempt was stopped at its time. What it wrote is in your working copy: go on from it.\n",
            PromptBuilder.Build(Implement, 2, stopped, [], config: Config), StringComparison.Ordinal);
        Assert.DoesNotContain("## Your last attempt", PromptBuilder.Build(Implement, 2, Alone, [], config: Config), StringComparison.Ordinal);
    }

    [Fact]
    public void The_desk_is_told_not_to_repeat_the_steps_rules_in_a_description()
    {
        var standing = System.Text.RegularExpressions.Regex.Replace(Desk.Standing("atlas", "f", ["direct"]), @"\s+", " ");

        Assert.Contains("Salon's prompt tells each step where it may write and how long it and one call of a tool may take: do not say these again in a description.", standing, StringComparison.Ordinal);
    }
}
