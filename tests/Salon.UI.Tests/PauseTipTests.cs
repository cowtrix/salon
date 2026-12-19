using Salon.Core;

namespace Salon.UI.Tests;

public class PauseTipTests
{
    [Fact]
    public void The_tip_of_a_node_held_by_a_parent_names_that_parent()
    {
        var picture = new SpecialistPicture("exports", SpecialistPhase.Active);
        var node = WorldView.SpecialistNode("demo", picture, [PauseNode.Repository]);

        var tip = NodeTips.Of(node);

        Assert.Contains(tip!.Rows, r => r.Name == "State" && r.Value.Contains("repository"));
    }
}
