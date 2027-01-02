using System.Globalization;
using Salon.Core;

namespace Salon.UI.Plane;

/// <summary>The shapes the plane's marks carry, as path data drawn about (0, 0) in a box of 24.</summary>
internal static class PlaneIcons
{
    /// <summary>What a node is, or for an agent what it is there to do. Empty for a task, which shows its parts.</summary>
    public static string Kind(WorldNode node) => node.Kind switch
    {
        NodeKind.Repository => "M-8 -6 H-2 L0 -3 H8 V7 H-8 Z",
        NodeKind.Agent when node.Role == "verify" => "M-2 -8 a6 6 0 1 0 0.01 0 Z M2.5 2.5 L8 8",
        NodeKind.Agent => "M-7 7 L-5 1 L4 -8 L8 -4 L-1 5 Z M2 -6 L6 -2",
        NodeKind.Attempt => "M0 -4 a4 4 0 1 0 0.01 0 Z",
        NodeKind.Gate => "M0 -9 L9 0 L0 9 L-9 0 Z",
        NodeKind.Check => "M-8 -8 H8 V8 H-8 Z M-4 0 L-1 3 L5 -4",
        NodeKind.Board => "M-8 -7 H8 V4 H-1 L-5 8 V4 H-8 Z",
        NodeKind.Plan => "M-7 -9 H7 V9 H-7 Z M-4 -4 H4 M-4 0 H4 M-4 4 H1",
        NodeKind.PlanStep when node.Marks.Contains("gate") => "M0 -9 L9 0 L0 9 L-9 0 Z",
        NodeKind.Merge => "M-6 -8 V8 M-6 2 Q-6 -1 -2 -1 H8 M4 -5 L8 -1 L4 3",
        _ => "",
    };

    /// <summary>The name and shape of the sign for a state, so that state is never told by colour alone.</summary>
    public static (string Name, string Path) Sign(NodeState state) => state switch
    {
        NodeState.Running => ("running", "M-2 -4 L4 0 L-2 4 Z"),
        NodeState.AwaitingHuman => ("awaiting", "M0 -4 a2 2 0 1 0 0.01 0 Z M-4 5 a4 4 0 0 1 8 0"),
        NodeState.Passed => ("passed", "M-4 0 L-1 3 L4 -3"),
        NodeState.Failed => ("failed", "M-3 -3 L3 3 M3 -3 L-3 3"),
        NodeState.Escalated => ("escalated", "M0 -4 L4 4 H-4 Z"),
        NodeState.Paused => ("paused", "M-2.5 -2.5 H2.5 V2.5 H-2.5 Z"),
        NodeState.Pausing => ("pausing", "M-2.5 -3 H2.5 L-2.5 3 H2.5 Z"),
        NodeState.Dropped => ("dropped", "M-3 3 L3 -3"),
        NodeState.Quiet => ("quiet", "M-3.5 -3.5 H3.5 V3.5 H-3.5 Z"),
        _ => ("waiting", "M-3 0 H3"),
    };

    public const string Stalled = "M-2 -3 V3 M2 -3 V3";

    /// <summary>A plan whose checks run: a lens.</summary>
    public const string Checking = "M1 -1 A2.5 2.5 0 1 0 -4 -1 A2.5 2.5 0 1 0 1 -1 M0.5 1 L3.5 4";

    /// <summary>A number as a stylesheet or an SVG attribute takes it, whatever the machine's own way of writing one.</summary>
    public static string N(double value) => Math.Round(value, 2).ToString(CultureInfo.InvariantCulture);
}
