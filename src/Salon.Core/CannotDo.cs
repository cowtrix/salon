namespace Salon.Core;

/// <summary>How an agent says its step cannot be done as asked, so that the task stops and is not run again as it is.</summary>
public static class CannotDo
{
    public const string Tool = "cannot_do";

    public const int LongestReason = 2000;

    /// <summary>Why a reason is not taken, or null when it is.</summary>
    public static string? Refusal(string reason) =>
        reason.Length == 0 ? "Give the reason: what stands in the way, and what would have to change."
        : reason.Length > LongestReason ? $"Give the reason in at most {LongestReason} characters."
        : null;
}
