namespace Salon.Core;

/// <summary>A recommendation as the page draws it, of a thing that still waits on the person.</summary>
/// <param name="Specialist">The giver's name; null for the Desk.</param>
/// <param name="OfPlan">The giver is the Specialist of the plan the thing belongs to.</param>
/// <param name="Current">What it was given for still waits unchanged; where false the work has changed since.</param>
public sealed record ShownRecommendation(string? Specialist, bool OfPlan, string Reason, bool Current);

/// <summary>What of the agents' recommendations the page draws at a thing, asked by what the page holds.</summary>
public static class ShownRecommendations
{
    /// <param name="target">The address of the task, gate, plan or proposal.</param>
    /// <param name="checkout">The checkout the page shows; null where it is not known, and then none is drawn.</param>
    /// <param name="logs">The Desk's log, which has no name, and each Specialist's.</param>
    /// <param name="tasks">The tasks of the repository.</param>
    /// <param name="plans">The plans of the repository.</param>
    /// <param name="stands">Whether a task's branch is known to stand at the commit salon holds for it.</param>
    public static IReadOnlyList<ShownRecommendation> Of(
        string target, string? checkout, IEnumerable<(string? Specialist, ConversationState Log)> logs,
        IEnumerable<TaskView> tasks, IEnumerable<PlanView> plans, Func<TaskView, bool> stands)
    {
        if (checkout is null)
        {
            return [];
        }

        var read = logs.ToList();
        var made = read
            .SelectMany(log => log.Log.Recommendations.Where(r => r.Target == target && r.Checkout == checkout).Select(r => (log.Specialist, Made: r)))
            .ToList();
        if (made.Count == 0)
        {
            return [];
        }

        string? now = null;
        string? ofPlan = null;
        PlanView? Plan(Address? address) => address is { } of ? plans.FirstOrDefault(p => p.Address == of) : null;
        if (Addresses.ParseStep(target) is { } gate)
        {
            var plan = Plan(gate.Plan);
            if (plan?.Landing is { } landing && landing.Gate == gate.Letter)
            {
                var ready = landing.Waits ? new PlanLanding(landing.Gate, landing.Commit) : null;
                now = Recommendable.Landing(ready, landing.Approving ?? (landing.Approved ? ready : null));
                ofPlan = plan.Specialist;
            }
        }
        else if (Addresses.Parse(target) is { } address)
        {
            if (address.Kind == Addresses.Task && tasks.FirstOrDefault(t => t.Reference == target) is { } task)
            {
                now = stands(task) ? Of(task) : null;
                ofPlan = task.Plan is { } of ? Plan(Addresses.Parse(of))?.Specialist : null;
            }
            else if (address.Kind == Addresses.Plan && Plan(address) is { } plan)
            {
                now = plan.Unapproved ? plan.ApprovalHolds : Recommendable.Change(true, plan.Declined, plan.Finished, plan.Change?.Number);
                ofPlan = plan.Specialist;
            }
            else if (address.Kind == Addresses.Proposal)
            {
                var proposal = read
                    .SelectMany(log => log.Log.Proposals)
                    .FirstOrDefault(p => p.Asked.Id == target && (p.Checkout is null || p.Checkout == checkout) && Recommendable.Proposal(p) is not null);
                if (proposal is not null)
                {
                    now = Recommendable.Proposal(proposal);
                    ofPlan = Plan(PlanOf(proposal.Asked))?.Specialist;
                }
            }
        }

        return
        [
            .. from one in made
               let standing = Recommendable.Standing(one.Made.HoldsFor, now)
               where standing != RecommendationStanding.Over
               select new ShownRecommendation(
                   one.Specialist,
                   one.Specialist is { } name && string.Equals(name, ofPlan, StringComparison.OrdinalIgnoreCase),
                   one.Made.Reason,
                   standing == RecommendationStanding.Current),
        ];
    }

    /// <summary>What a recommendation of a task would hold for, by what its view says of its gate.</summary>
    public static string? Of(TaskView task)
    {
        var gate = task.Outcome == TaskOutcome.AwaitingGate ? task.CurrentStep : null;
        return Recommendable.Task(
            task.Outcome, gate, task.Steps.FirstOrDefault(s => s.Step.Id == gate)?.Step.GoesToDesk == true,
            task.GateRecord > 0 ? task.GateRecord : null, task.Head,
            task.Steps.Count > 0 && task.Steps[^1].Step.Id == gate, task.SummaryRecorded);
    }

    /// <summary>The plan a proposed task works on; null where it names none.</summary>
    private static Address? PlanOf(TaskProposed asked) =>
        asked.Builds is [var step, ..] ? Addresses.ParseStep(step)?.Plan
        : asked.Rewrites is { } plans ? Addresses.Parse(plans.Split(',')[0].Trim())
        : asked.Reshapes is [var reshaped, ..] ? Addresses.Parse(reshaped)
        : null;
}
