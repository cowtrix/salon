using Salon.Core;

namespace Salon.Core.Tests;

public class PlanSideBySideTests
{
    private static bool Ended(params PlanEvent[] then)
    {
        var plan = Plans.Read(new("TST", "PL", 1), "- [ ] [[a]] A.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] {after b} C.\n- [ ] [[d]] {after c; gate} Land.\n");
        return PlanSideBySide.Ended(PlanState.Fold([new PlanApproved
        {
            Seq = 1,
            At = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero),
            Plan = plan.Address.ToString(),
            Branch = plan.Address.Branch,
            Document = $"docs/salon/plans/{plan.Address}.md",
            Base = "c0",
            Into = "main",
            Steps = [.. plan.Steps.Select(ApprovedStep.Of)],
            Budget = 1000,
            Territory = ["src/**"],
        }, .. then]));
    }

    [Fact]
    public void A_plan_has_ended_once_it_is_declined_or_its_last_gate_has_landed()
    {
        Assert.False(Ended());
        Assert.False(Ended(new LandingMerged { Seq = 2, Gate = "b", Commit = "c1", From = "c0" }));
        Assert.True(Ended(new LandingMerged { Seq = 2, Gate = "d", Commit = "c1", From = "c0" }));
        Assert.True(Ended(new PlanDeclined { Seq = 2, Commit = "c1", Tag = "t" }));
    }
}
