using Salon.Core;

namespace Salon.Core.Tests;

public class ReportFrictionTests
{
    [Theory]
    [InlineData(StepKind.Author)]
    [InlineData(StepKind.Verify)]
    public void A_step_offered_the_tool_is_given_its_section_and_the_tool_is_not_listed_with_those_that_run_things(StepKind kind)
    {
        var step = new Step { Id = "one", Kind = kind, Model = "strong" };

        var prompt = PromptBuilder.Build(step, 1, TaskState.Initial, [], tools: [ReportFriction.Tool]);

<<<<<<< c0b7520c09f9242fa6829f139fe50e18d43b2d7a
        Assert.Contains("\n## What got in your way\n", prompt, StringComparison.Ordinal);
        // The tool an agent calls by this name.
        Assert.Contains("`report_friction`", prompt, StringComparison.Ordinal);
=======
        Assert.Contains($"\n## What got in your way\n\n{Texts.Template("report-friction")}\n", prompt, StringComparison.Ordinal);
>>>>>>> da11826de4bef06257d4efbd3ec230dfbe02f37e
        Assert.DoesNotContain("- `report_friction`", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("report_friction", PromptBuilder.Build(step, 1, TaskState.Initial, [], tools: []), StringComparison.Ordinal);
    }
}
