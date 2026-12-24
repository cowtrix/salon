using Salon.Core;
using Salon.UI.Plane;

namespace Salon.UI;

/// <summary>The plane's signs as path data for a plan's line of what it is doing, so each shape is written once.</summary>
internal static class PlanDoingSigns
{
    /// <summary>The checking lens.</summary>
    public static string Checking => PlaneIcons.Checking;

    /// <summary>The plane's two bars for a stop the owner mends, else its "Waiting on you" sign.</summary>
    public static string Stopped(bool ownerMends) => ownerMends ? PlaneIcons.Stalled : PlaneIcons.Sign(NodeState.AwaitingHuman).Path;
}
