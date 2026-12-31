namespace Salon.Core;

/// <summary>An approved plan, its document as it stands on the plan's branch.</summary>
public sealed record PlanOnBranch(PlanDocument Document, PlanState State);

/// <summary>When an approved plan is over.</summary>
public static class PlanSideBySide
{
    /// <summary>The plan was declined, or its last gate has landed.</summary>
    public static bool Ended(PlanState state) =>
        state.Declined is not null
        || (state.Steps.LastOrDefault(s => s.Gate && !s.Dropped) is { } last && state.Landed.Any(landed => landed.Gate == last.Letter));
}
