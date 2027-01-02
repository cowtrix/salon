namespace Salon.Core;

/// <summary>
/// The one rule for what waits on the person. What waits says so itself (<see cref="WorldNode.WaitsOnHuman"/>): a task,
/// a plan, a step of a plan, a follow-up, and a Desk or a Specialist with something open. Each plan and step of one that
/// holds such a thing says that something inside it waits (<see cref="WorldNode.WaitsInside"/>), whatever the cause.
/// Only what waits is counted, never what holds it. An escalation that has come to the person marks what it is about,
/// and its plan's node or step's where that is all it is about. A failed step of a landed plan is counted at its
/// follow-up instead, which no plan holds.
/// </summary>
public static class WaitRule
{
    /// <summary>Whether a node is one of the things the counts of what waits count. A task's parts are not.</summary>
    public static bool Counted(WorldNode node) => node is
    {
        WaitsOnHuman: true,
        Kind: NodeKind.Task or NodeKind.Desk or NodeKind.Specialist or NodeKind.Plan or NodeKind.PlanStep or NodeKind.FollowUp,
    };

    // A task that escalated or stopped for budget or at the provider's limit waits on the human, who may always move it,
    // though the server resumes one stopped at the limit by itself. One that was ended there does not wait.
    // A stalled task does not wait either, unless the server leaves it: see TaskView.LeftStalled.
    public static bool Task(TaskView task) =>
        task.Outcome == TaskOutcome.AwaitingGate || (task.MergeWaits && task.Queued is null) || task.WaitsOnAnswers || task.LeftStalled
        || (task.Outcome is TaskOutcome.Escalated or TaskOutcome.BudgetExceeded or TaskOutcome.ProviderLimit && !task.Finished && !task.GivenUp);

    /// <summary>
    /// What still waits of a task a pause holds: a pause stops the work, not what is asked of the person. An
    /// escalation of its plan about it waits whatever holds it.
    /// </summary>
    public static bool HeldTask(TaskView task) =>
        Task(task) && (task.Outcome is TaskOutcome.AwaitingGate or TaskOutcome.Escalated || task.WaitsOnAnswers || (task.MergeWaits && task.Queued is null));

    /// <summary>A plan's own waits: to be approved, a change to it, or a choice asked away from a gate.</summary>
    public static bool Plan(PlanView plan) => plan.Unapproved || plan.Change is not null || plan.AskedOfYou.Count > 0;

    /// <summary>
    /// A step's own waits: a gate shown, a human step whose turn has come, or an approved landing the checkout refused.
    /// A step of a landed plan has none: what such a plan leaves to the person are its follow-ups.
    /// </summary>
    public static bool Step(PlanView plan, PlanStepView step) =>
        !plan.Landed
        && (step.State == PlanStepState.AtGate || step.YourTurn || step.Parts.Any(part => part.YourTurn)
            || plan.Landing is { Refused: not null } landing && landing.Gate == step.Letter);

    /// <summary>How many questions, choices and proposals of a conversation wait on the person.</summary>
    /// <param name="stuck">
    /// The answered forks of this conversation that hold work and that no turn will reach without the person. Whether
    /// one is stuck is not all in the conversation's log, so the caller says which are.
    /// </param>
    public static int OpenItems(ConversationState conversation, IReadOnlyCollection<string> stuck) =>
        conversation.Forks.Count(fork => fork.Open && !fork.Put.Advice || stuck.Contains(fork.Put.Id))
        + conversation.Proposals.Count(proposal => proposal.Open || proposal is { Waiting: true, Held: true });

    /// <summary>
    /// The node of an agent that has an open item for the person; a plan's node stands for its owner. A Desk has no
    /// other state to keep, so it is shown as awaiting.
    /// </summary>
    public static WorldNode Asking(WorldNode node) => node with
    {
        WaitsOnHuman = true,
        // A quiet plan reads as waiting on the person once it does; one at work reads as running.
        State = node.Kind == NodeKind.Desk && node.State != NodeState.Failed || node is { Kind: NodeKind.Plan, State: NodeState.Quiet } ? NodeState.AwaitingHuman : node.State,
    };

    /// <summary>The nodes, with every plan and step that holds a waiting task or step marked as waiting inside.</summary>
    /// <param name="covers">What holds a task it does not sit above: the steps that cover it and the plan it names.</param>
    public static IReadOnlyList<WorldNode> Inside(IReadOnlyList<WorldNode> nodes, IEnumerable<(string Held, string Holder)> covers)
    {
        var byId = new Dictionary<string, WorldNode>(StringComparer.Ordinal);
        foreach (var node in nodes)
        {
            byId.TryAdd(node.Id, node);
        }

        bool Held(WorldNode node) => Counted(node) && node.Kind is NodeKind.Task or NodeKind.PlanStep;
        var holders = nodes.Where(Held).Select(node => node.Parent)
            .Concat(covers.Where(c => byId.TryGetValue(c.Held, out var node) && Held(node)).Select(c => c.Holder));
        var inside = new HashSet<string>(StringComparer.Ordinal);
        foreach (var holder in holders)
        {
            for (var at = holder; at is not null && byId.TryGetValue(at, out var node) && inside.Add(at); at = node.Parent)
            {
            }
        }

        return [.. nodes.Select(node => node.Kind is NodeKind.Plan or NodeKind.PlanStep && inside.Contains(node.Id) ? node with { WaitsInside = true } : node)];
    }
}
