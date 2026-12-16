using Salon.Core;

namespace Salon.UI;

/// <summary>What the parent plan says of the steps a task builds, each under the address it is written at.</summary>
public static class PlanInstructions
{
    public static IReadOnlyList<(string Source, string Text)> Of(WorldView world, TaskView task) =>
        [.. task.PlanSteps
            .Select(address => world.Nodes.FirstOrDefault(n => n.Kind == NodeKind.PlanStep && n.Repository == task.Repository && n.Address == address))
            .Where(node => node?.Text is { Length: > 0 })
            .Select(node => (node!.Address!, node.Text!))];
}
