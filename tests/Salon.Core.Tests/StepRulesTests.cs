using Salon.Core;

namespace Salon.Core.Tests;

public class StepRulesTests
{
    private static readonly Step Implement = new() { Id = "implement", Kind = StepKind.Author, Role = "Implement the task.", WriteScope = ["src/**", "tests/**"] };

    private static readonly Step Review = new() { Id = "review", Kind = StepKind.Verify, Role = "Review the change.", Verifies = ["implement"] };

    private static readonly SalonConfig Config = new() { StepTimeoutMinutes = 45, ToolTimeoutMinutes = 7, ProtectedPaths = ["secrets/**"] };

    private static readonly TaskState Alone = new() { TaskId = "t", Description = "Do it." };

    private static readonly TaskState OfPlan = Alone with { Plan = "TST-PL-2", PlanSteps = ["TST-PL-2c"], Territory = ["src/Salon.Core/**"] };

    private const string Document = "`docs/salon/plans/TST-PL-2-*.md`";

    /// <summary>What stands under a heading of the prompt, up to the next one; empty where the prompt has no such heading.</summary>
    private static string Section(string prompt, string heading)
    {
        var start = prompt.IndexOf($"\n## {heading}\n", StringComparison.Ordinal);
        if (start < 0)
        {
            return "";
        }

        start += heading.Length + 5;
        var end = prompt.IndexOf("\n## ", start, StringComparison.Ordinal);
        return end < 0 ? prompt[start..] : prompt[start..end];
    }

    [Fact]
    public void An_author_is_told_what_it_may_not_change_besides_its_scope()
    {
        var told = Section(PromptBuilder.Build(Implement, 1, Alone, [], config: Config), "Where you may write");

        Assert.Contains("`src/**`, `tests/**`", told, StringComparison.Ordinal);
        // Protected paths: salon refuses a change to them, so an author has to be given each.
        Assert.Contains("`docs/salon/tasks/**`", told, StringComparison.Ordinal);
        Assert.Contains("`secrets/**`", told, StringComparison.Ordinal);
        Assert.DoesNotContain("docs/salon/plans/", told, StringComparison.Ordinal);
        Assert.DoesNotContain("`docs/salon/tasks/**`", PromptBuilder.Build(Implement, 1, Alone, []), StringComparison.Ordinal);
    }

    [Fact]
    public void An_author_of_a_plans_task_is_told_its_territory_and_the_plans_document()
    {
        var told = Section(PromptBuilder.Build(Implement, 1, OfPlan, [], config: Config), "Where you may write");

        Assert.Contains("`src/Salon.Core/**`", told, StringComparison.Ordinal);
        Assert.DoesNotContain("`tests/**`", told, StringComparison.Ordinal);
        Assert.Contains(Document, told, StringComparison.Ordinal);
    }

    [Fact]
    public void An_author_that_may_write_nothing_is_given_no_path()
    {
        var told = Section(PromptBuilder.Build(Implement with { WriteScope = [] }, 1, OfPlan, [], config: Config), "Where you may write");

        Assert.NotEqual("", told);
        Assert.DoesNotContain("`", told, StringComparison.Ordinal);
    }

    [Fact]
    public void A_verifier_of_a_task_with_a_territory_is_told_where_its_author_could_write()
    {
        var flow = new Workflow { Id = "w", Steps = [Implement, Review] };

        var told = Section(PromptBuilder.Build(Review, 1, OfPlan with { Address = "TST-TK-3" }, [], "S/change.diff", config: Config, workflow: flow), "Where the author could write");

        Assert.Contains("`implement`", told, StringComparison.Ordinal);
        Assert.Contains("`src/Salon.Core/**`", told, StringComparison.Ordinal);
        Assert.Contains(Document, told, StringComparison.Ordinal);
        // The tool an author of a plan's step ticks with.
        Assert.Contains("`plan_step`", told, StringComparison.Ordinal);
        Assert.Contains("`secrets/**`", told, StringComparison.Ordinal);
    }

    [Fact]
    public void A_verifier_of_a_plans_task_that_builds_no_step_is_told_of_no_way_to_change_the_plans_document()
    {
        var flow = new Workflow { Id = "w", Steps = [Implement, Review] };

        var told = Section(PromptBuilder.Build(Review, 1, OfPlan with { Address = "TST-TK-3", PlanSteps = [] }, [], "S/change.diff", workflow: flow), "Where the author could write");

        Assert.Contains(Document, told, StringComparison.Ordinal);
        Assert.DoesNotContain("`plan_step`", told, StringComparison.Ordinal);
    }

    [Fact]
    public void A_task_of_no_plan_is_told_of_no_territory()
    {
        var flow = new Workflow { Id = "w", Steps = [Implement, Review] };

        var prompt = PromptBuilder.Build(Review, 1, Alone, [], "S/change.diff", config: Config, workflow: flow);

        Assert.Equal("", Section(prompt, "Where the author could write"));
    }

    [Fact]
    public void A_verifier_is_given_no_path_it_may_write()
    {
        var told = Section(PromptBuilder.Build(Review, 1, Alone, [], "S/change.diff", config: Config), "Where you may write");

        Assert.NotEqual("", told);
        Assert.DoesNotContain("`", told, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_step_is_told_its_time_and_one_with_tools_the_time_of_a_call()
    {
        var writing = Section(PromptBuilder.Build(Implement, 1, Alone, [], tools: ["build"], config: Config), "Time");
        var toolless = Section(PromptBuilder.Build(Review, 1, Alone, [], "S/change.diff", tools: [], config: Config), "Time");

        Assert.Contains("45 minutes", writing, StringComparison.Ordinal);
        Assert.Contains("7 minutes", writing, StringComparison.Ordinal);
        Assert.Contains("45 minutes", toolless, StringComparison.Ordinal);
        Assert.DoesNotContain("7 minutes", toolless, StringComparison.Ordinal);
        // Only a step that writes is run again from what it wrote, and is told so.
        Assert.NotEqual(toolless, Section(PromptBuilder.Build(Implement, 1, Alone, [], tools: [], config: Config), "Time"));
        Assert.Equal(toolless, Section(PromptBuilder.Build(Implement with { WriteScope = [] }, 1, Alone, [], tools: [], config: Config), "Time"));
        Assert.Equal("", Section(PromptBuilder.Build(Implement, 1, Alone, [], tools: ["build"]), "Time"));
    }

    [Fact]
    public void An_author_run_again_after_it_was_stopped_at_its_time_is_told_of_its_last_attempt()
    {
        var stopped = Alone with { FinishedAttempts = Alone.FinishedAttempts.SetItem("implement", 1), TimeOuts = Alone.TimeOuts.SetItem("implement", 1) };

<<<<<<< c0b7520c09f9242fa6829f139fe50e18d43b2d7a
        Assert.NotEqual("", Section(PromptBuilder.Build(Implement, 2, stopped, [], config: Config), "Your last attempt"));
        Assert.Equal("", Section(PromptBuilder.Build(Implement, 2, Alone, [], config: Config), "Your last attempt"));
=======
        Assert.Contains("\n## Your last attempt\n\nYour last attempt was stopped at its time. What it wrote is in your working copy: go on from it.\n",
            PromptBuilder.Build(Implement, 2, stopped, [], config: Config), StringComparison.Ordinal);
        Assert.DoesNotContain("## Your last attempt", PromptBuilder.Build(Implement, 2, Alone, [], config: Config), StringComparison.Ordinal);
>>>>>>> da11826de4bef06257d4efbd3ec230dfbe02f37e
    }
}
