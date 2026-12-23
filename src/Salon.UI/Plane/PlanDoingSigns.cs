using Salon.Core;
using Salon.UI.Plane;

namespace Salon.UI;

/// <summary>The plane's signs as path data for a plan's line of what it is doing, so each shape is written once.</summary>
internal static class PlanDoingSigns
{
    /// <summary>The checking lens, or the plane's sign for a stop the owner mends or for one the person is to act on.</summary>
    public static string Checking => PlaneIcons.Checking;

    public static string Stopped(bool ownerMends) => ownerMends ? PlaneIcons.Stalled : PlaneIcons.Sign(NodeState.AwaitingHuman).Path;
}
