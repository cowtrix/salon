using Salon.Core;

namespace Salon.Core.Tests;

public sealed class ProfileComparisonTests
{
    /// <summary>Parts of a step that its description does not hold.</summary>
    [Theory]
    [InlineData("role")]
    [InlineData("library step")]
    [InlineData("territories")]
    public void A_difference_outside_what_is_described_is_not_missed(string what)
    {
        var workflow = new Workflow { Id = "w", Steps = [new Step { Id = "check", Kind = StepKind.Check }] };
        var step = workflow.Steps[0];
        var other = workflow with
        {
            Steps = [what switch
            {
                "role" => step with { Role = "changed" },
                "library step" => step with { Library = "check" },
                _ => step with { Territories = ["code"] },
            }],
        };
        var config = new SalonConfig();
        var resolution = new ProfileResolution(new([]), new([]), new([]), new([]));

        var comparison = ProfileComparison.Of(
            resolution,
            workflow,
            SelectionDescription.Of("w", workflow, config, null),
            other,
            SelectionDescription.Of("w", other, config, null));

        Assert.False(comparison.Agrees);
        Assert.Equal(("check", DifferenceKind.Definition), (comparison.Differences[0].Step, comparison.Differences[0].Kind));
    }
}
