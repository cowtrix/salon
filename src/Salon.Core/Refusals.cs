namespace Salon.Core;

/// <summary>Words salon refuses with that the page knows a refusal by.</summary>
public static class Refusals
{
    /// <summary>Refuses a decision on a gate or a landing where what waits is no longer what the decision was made on.</summary>
    public const string WorkChanged = "The work has changed since it was shown, so nothing is decided. Look at it again.";
}
