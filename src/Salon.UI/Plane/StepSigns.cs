using Salon.Core;
using Salon.UI.Plane;

namespace Salon.UI;

/// <summary>The plane's signs as path data for a row of a plan's steps, so each shape is written once.</summary>
internal static class StepSigns
{
    /// <summary>The plane's two bars for a step that is stalled, else the sign of its state.</summary>
    public static string Of(WorldNode node) => node.Stalled ? PlaneIcons.Stalled : PlaneIcons.Sign(node.State).Path;
}
