using Salon.Core;

namespace Salon.Core.Tests;

public class ReportFrictionTests
{
    [Theory]
    [InlineData(StepKind.Author)]
    [InlineData(StepKind.Verify)]
    public void A_step_offered_the_tool_is_given_the_paragraph_and_the_tool_is_not_listed_with_those_that_run_things(StepKind kind)
    {
        var step = new Step { Id = "one", Kind = kind, Model = "strong" };

        var prompt = PromptBuilder.Build(step, 1, TaskState.Initial, [], tools: [ReportFriction.Tool]);

        Assert.Contains($"\n## What got in your way\n\n{Texts.Template("report-friction")}\n", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("- `report_friction`", prompt, StringComparison.Ordinal);
        Assert.Contains("You have no shell and no way to build or run tests.", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("report_friction", PromptBuilder.Build(step, 1, TaskState.Initial, [], tools: []), StringComparison.Ordinal);
    }
}
