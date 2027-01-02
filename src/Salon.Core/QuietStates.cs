namespace Salon.Core;

/// <summary>
/// A plan, a step of one, a task and an agent read as running only where work happens. The world's nodes are made
/// running for as long as they are under way, and this takes that back where nothing happens. It runs once the nodes
/// are marked, as what waits on the person, and inside what, is known only then.
/// </summary>
internal sealed class QuietStates
{
    private readonly Dictionary<string, WorldNode> _nodes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, TaskView> _tasks;
    private readonly Dictionary<(string Repository, string Plan), PlanView> _plans;

    private QuietStates(IEnumerable<WorldNode> nodes, IReadOnlyList<TaskView> tasks, IEnumerable<RepositoryPlan> plans)
    {
        foreach (var node in nodes)
        {
            _nodes.TryAdd(node.Id, node);
        }

        _tasks = tasks
            .GroupBy(t => WorldView.TaskNodeId(t.Repository, t.TaskId), StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        _plans = plans
            .GroupBy(p => (p.Repository, p.Plan.Address.ToString()))
            .ToDictionary(g => g.Key, g => g.First().Plan);
    }

    public static (List<WorldNode> Nodes, List<WorldLink> Links) Apply(
        IReadOnlyList<WorldNode> nodes, IReadOnlyList<WorldLink> links, IReadOnlyList<TaskView> tasks, IEnumerable<RepositoryPlan> plans)
    {
        var states = new QuietStates(nodes, tasks, plans);
        // A step reads its tasks' nodes, and a plan reads those of its steps and tasks.
        foreach (var node in nodes.Where(n => n.Kind is not (NodeKind.Plan or NodeKind.PlanStep)))
        {
            states._nodes[node.Id] = states.OfTask(states._nodes[node.Id]);
        }

        foreach (var node in nodes.Where(n => n.Kind == NodeKind.PlanStep))
        {
            states._nodes[node.Id] = states.OfStep(states._nodes[node.Id]);
        }

        foreach (var node in nodes.Where(n => n.Kind == NodeKind.Plan))
        {
            states._nodes[node.Id] = states.OfPlan(states._nodes[node.Id], nodes);
        }

        return ([.. nodes.Select(n => states._nodes[n.Id])], [.. links.Select(states.Followed)]);
    }

    private static bool Unread(TaskView task) => task.Problem is not null && task.EventCount == 0;

    /// <summary>
    /// An approved task whose driver still runs, with no merge recorded yet, refused or held: the driver records
    /// <c>Merged</c> or <c>MergeHeld</c> once it has tried.
    /// </summary>
    private static bool Merging(TaskView task) =>
        task is { Outcome: TaskOutcome.Approved, GivenUp: false, Merge: null, Tag: null, Queued: null, DrivenBy: not null };

    private static bool Working(TaskView task) => !Unread(task) && (Merging(task)
        || task is { Outcome: TaskOutcome.Running, Finished: false, GivenUp: false, Stalled: false, WaitsToStart: false, WaitsOnAnswers: false, Queued: null }
            && !task.Steps.Any(WorldView.AwaitsResources));

    private static bool UnderWay(TaskView task) => !Unread(task) && !task.GivenUp && (!task.Finished || task.MergeWaits || task.Queued is not null);

    /// <summary>The wait on who holds a matter; null where that is the person.</summary>
    private static WaitCause? HeldBy(string with) => with switch
    {
        Escalations.User => null,
        Escalations.Desk => WaitCause.Desk,
        Escalations.Specialist => WaitCause.Specialist,
        _ => WaitCause.Owner,
    };

    private static (NodeState, WaitCause?) Matter(string with) =>
        HeldBy(with) is { } holder ? (NodeState.Quiet, holder) : (NodeState.AwaitingHuman, null);

    /// <summary>The agent that holds what a stopped task asks for; null where it is the person's, or the task asks for nothing.</summary>
    private static WaitCause? Holder(TaskView task, PlanView? plan)
    {
        if (plan is null || !plan.Owned || task is not { Finished: false, GivenUp: false, Outcome: TaskOutcome.Escalated or TaskOutcome.BudgetExceeded })
        {
            return null;
        }

        var matter = plan.Escalations.FirstOrDefault(e => e.Open && e.TaskId == task.TaskId)
            ?? (task.BudgetStop?.Plan is null ? null : plan.Escalations.FirstOrDefault(e => e.Open && e.About == Escalations.Budget));
        if (matter is not null)
        {
            return HeldBy(matter.With);
        }

        // One that no escalation has yet put to anyone is the owner's first.
        return Core.Owner.Escalated(task) || task.BudgetStop?.Plan is not null ? WaitCause.Owner : null;
    }

    private PlanView? PlanOf(string? repository, string? address) =>
        repository is not null && address is not null ? _plans.GetValueOrDefault((repository, address)) : null;

    private static WorldNode In(WorldNode node, NodeState state, WaitCause? cause = null) => node with { State = state, Cause = cause };

    private WorldNode OfTask(WorldNode node)
    {
        if (node.TaskId is not { } taskId || !_tasks.TryGetValue(WorldView.TaskNodeId(node.Repository ?? "", taskId), out var task))
        {
            return node;
        }

        if (node.Kind == NodeKind.Merge)
        {
            return Merging(task) ? In(node, NodeState.Running)
                : node.State == NodeState.Waiting && task.Queued is not null ? In(node, NodeState.Quiet, WaitCause.MergeTurn)
                : node;
        }

        if (node.State != NodeState.Running || node.Stalled)
        {
            return node;
        }

        var step = task.Steps.FirstOrDefault(s => s.Step.Id == node.StepId);
        switch (node.Kind)
        {
            case NodeKind.Task:
                return task.WaitsOnAnswers ? In(node, NodeState.AwaitingHuman)
                    : task.Queued is not null ? In(node, NodeState.Quiet, WaitCause.MergeTurn)
                    : task.WaitsToStart ? In(node, NodeState.Quiet, WaitCause.PlaceToStart)
                    : task.Steps.Any(WorldView.AwaitsResources) ? In(node, NodeState.Quiet, WaitCause.Resources)
                    : node;
            case NodeKind.Agent or NodeKind.Check or NodeKind.Gate or NodeKind.Attempt when step is not null:
                // An earlier attempt is not what the step waits with.
                if (node.Kind == NodeKind.Attempt && node.Attempt != step.Attempts[^1].Number)
                {
                    return node;
                }

                return task.WaitsOnAnswers && step.Step.Id == task.CurrentStep ? In(node, NodeState.AwaitingHuman)
                    : task.WaitsToStart ? In(node, NodeState.Quiet, WaitCause.PlaceToStart)
                    : WorldView.AwaitsResources(step) ? In(node, NodeState.Quiet, WaitCause.Resources)
                    : node;
            default:
                return node;
        }
    }

    private bool WaitsOnPerson(TaskView task, PlanView plan) =>
        _nodes.TryGetValue(WorldView.TaskNodeId(task.Repository, task.TaskId), out var node) && node.WaitsOnHuman && Holder(task, plan) is null;

    /// <summary>What tasks of which none works and none waits on the person wait on, by the first that holds for any of them.</summary>
    private WaitCause? StoppedOn(IReadOnlyList<TaskView> under, PlanView plan)
    {
        WorldNode? NodeOf(TaskView t) => _nodes.GetValueOrDefault(WorldView.TaskNodeId(t.Repository, t.TaskId));
        // A fork's hold shows as a pause, and a resumed task still carries PausedForForks.
        bool Forked(TaskView t) => t is { Outcome: TaskOutcome.Paused, PausedForForks: true };
        return under.Select(t => Holder(t, plan)).FirstOrDefault(holder => holder is not null)
            ?? (under.Any(t => NodeOf(t)?.Stalled == true) ? WaitCause.StalledTask
                : under.Any(t => !Forked(t) && NodeOf(t)?.State == NodeState.Paused) ? WaitCause.PausedTask
                : under.Any(Forked) ? WaitCause.Fork
                : under.Any(t => t.Queued is not null) ? WaitCause.MergeTurn
                : under.Any(t => t.Steps.Any(WorldView.AwaitsResources)) ? WaitCause.Resources
                : under.Any(t => t.WaitsToStart) ? WaitCause.PlaceToStart
                : null);
    }

    private List<TaskView> TasksOf(string repository, IEnumerable<string> taskIds) => taskIds
        .Distinct()
        .Select(id => _tasks.GetValueOrDefault(WorldView.TaskNodeId(repository, id)))
        .OfType<TaskView>()
        .ToList();

    /// <summary>A part under way follows its own tasks as its step does.</summary>
    private PlanStepView OfPart(PlanStepView part, string repository, PlanView plan)
    {
        if (part.State != PlanStepState.Running || part.Pause is not null || part.Stalled)
        {
            return part;
        }

        var tasks = TasksOf(repository, part.TaskIds);
        if (tasks.Any(Working))
        {
            return part;
        }

        return tasks.Any(t => WaitsOnPerson(t, plan))
            ? part with { QuietAs = NodeState.AwaitingHuman }
            : part with { QuietAs = NodeState.Quiet, Cause = StoppedOn([.. tasks.Where(UnderWay)], plan) };
    }

    private WorldNode OfStep(WorldNode node)
    {
        if (node.Parent is null || !_nodes.TryGetValue(node.Parent, out var parent)
            || PlanOf(parent.Repository, parent.Address) is not { Runs: true } plan
            || plan.Steps.FirstOrDefault(s => s.Letter == node.Letter) is not { } step)
        {
            return node;
        }

        var parts = node.Parts.Select(part => OfPart(part, node.Repository ?? "", plan)).ToList();
        // Nodes compare their lists by reference, so the list is kept where no part changes.
        if (!parts.SequenceEqual(node.Parts))
        {
            node = node with { Parts = parts };
        }

        // A step keeps that it has failed, is stalled or is paused.
        if (node.State is not (NodeState.Waiting or NodeState.Running or NodeState.AwaitingHuman) || node.Stalled)
        {
            return node;
        }

        var tasks = TasksOf(node.Repository ?? "", step.Parts.Prepend(step).SelectMany(s => s.TaskIds));
        if (tasks.Any(Working))
        {
            return In(node, NodeState.Running);
        }

        // One at its gate is shown to the person, whatever was approved before.
        if (step.Gate && step.State == PlanStepState.Running && OfGate(node, step.Letter, plan) is { } gate)
        {
            return gate;
        }

        if (node.WaitsOnHuman || tasks.Any(t => WaitsOnPerson(t, plan)))
        {
            return In(node, NodeState.AwaitingHuman);
        }

        var under = tasks.Where(UnderWay).ToList();
        if (under.Count > 0)
        {
            return In(node, NodeState.Quiet, StoppedOn(under, plan));
        }

        if (node.State != NodeState.Waiting)
        {
            return node.State == NodeState.Running ? In(node, NodeState.Quiet) : node;
        }

        // A step not begun says so, unless something holds it.
        if (plan.Escalations.FirstOrDefault(e => e.Open && e.Step?.Split('.')[0] == step.Letter) is { } matter)
        {
            var (state, cause) = Matter(matter.With);
            return In(node, state, cause);
        }

        switch (node.Next)
        {
            case PlanActivity.BudgetUsedUp:
                var (spentState, spentCause) = Matter(plan.Escalations.FirstOrDefault(e => e.Open && e.About == Escalations.Budget)?.With ?? Escalations.Owner);
                return In(node, spentState, spentCause);
            case PlanActivity.BriefHolds:
                return In(node, NodeState.Quiet, WaitCause.OwnerBrief);
            case PlanActivity.FullHolds:
                return In(node, NodeState.Quiet, WaitCause.FreePlace);
            case PlanActivity.CheckedOutHolds or PlanActivity.UnsharedHolds:
                return In(node, NodeState.AwaitingHuman);
            // A gate reached and not yet shown is held back by the plan's owner, which the plan alone says.
            case var _ when step is { Gate: true, State: PlanStepState.Ready } && plan.Doing?.Cause is WaitCause.Owner or WaitCause.UsageLimit:
                return In(node, NodeState.Quiet, plan.Doing.Cause);
            default:
                return node;
        }
    }

    /// <summary>A gate's step has no tasks: it follows its landing. Null where no landing of it is checked, shown or approved.</summary>
    private static WorldNode? OfGate(WorldNode node, string letter, PlanView plan)
    {
        var doing = plan.Doing;
        if (doing is { ChecksLanding: true } && doing.Gate == letter)
        {
            return doing.AwaitsTurn ? In(node, NodeState.Quiet, WaitCause.ChecksTurn) : In(node, NodeState.Running);
        }

        if (plan.Landing is not { } landing || landing.Gate != letter)
        {
            return null;
        }

        return !landing.Approved ? null
            : doing?.Cause == WaitCause.MergeTurn ? In(node, NodeState.Quiet, WaitCause.MergeTurn)
            : landing.Refused is not null || doing?.Cause == WaitCause.Person ? In(node, NodeState.AwaitingHuman)
            : In(node, NodeState.Running);
    }

    private WorldNode OfPlan(WorldNode node, IReadOnlyList<WorldNode> all)
    {
        if (node.PausedBy is not null || PlanOf(node.Repository, node.Address) is not { Runs: true } plan)
        {
            return node;
        }

        // A task is the plan's by what the task says, or by a step that lists it.
        var listed = plan.Steps.SelectMany(s => s.Parts.Prepend(s)).SelectMany(s => s.TaskIds).ToHashSet(StringComparer.Ordinal);
        var tasks = _tasks.Values.Where(t => t.Repository == node.Repository && (t.Plan == node.Address || listed.Contains(t.TaskId))).ToList();
        var doing = plan.Doing;
        if (doing?.Kind == PlanDoingKind.Checking || doing?.Cause == WaitCause.Merging || tasks.Any(Working))
        {
            return In(node, NodeState.Running);
        }

        var marked = node.WaitsOnHuman
            || tasks.Any(t => WaitsOnPerson(t, plan))
            || all.Any(n => n.Kind == NodeKind.PlanStep && n.Parent == node.Id && _nodes[n.Id].WaitsOnHuman)
            || plan.Escalations.Any(e => e.WaitsOnYou);
        if (marked)
        {
            return In(node, NodeState.AwaitingHuman);
        }

        if (doing?.Cause == WaitCause.Person)
        {
            // Nothing of the plan is marked, as of a checkout to clear, so the plan is, to be counted and listed.
            return In(node, NodeState.AwaitingHuman) with { WaitsOnHuman = true };
        }

        // A step that can no longer be met is waited on by who holds that matter, not by the plan or task it names.
        if (doing?.Cause is WaitCause.Plan or WaitCause.Task
            && plan.Escalations.FirstOrDefault(e => e.Open && e.Key.StartsWith("stranded:", StringComparison.Ordinal)) is { } stranded)
        {
            var (state, cause) = Matter(stranded.With);
            return In(node, state, cause);
        }

        if (doing?.Cause is { } said)
        {
            return In(node, NodeState.Quiet, said);
        }

        var open = plan.Escalations.Where(e => e.Open).OrderBy(e => e.TaskId is null ? 0 : 1).FirstOrDefault();
        // What the plan stopped on for its owner goes up, and is read by who holds it.
        if (doing?.Kind == PlanDoingKind.Stopped)
        {
            var (state, cause) = Matter(open?.With ?? Escalations.Owner);
            return In(node, state, cause);
        }

        var under = tasks.Where(UnderWay).ToList();
        if (under.Count > 0)
        {
            return In(node, NodeState.Quiet, StoppedOn(under, plan));
        }

        if (open is not null)
        {
            var (state, cause) = Matter(open.With);
            return In(node, state, cause);
        }

        return In(node, NodeState.Quiet);
    }

    /// <summary>
    /// A link does not read as running into a node that is quiet. A review's link follows the reviewer instead, as the
    /// step it judges has finished.
    /// </summary>
    private WorldLink Followed(WorldLink link)
    {
        if (!_nodes.TryGetValue(link.Kind == LinkKind.Reviews ? link.From : link.To, out var node))
        {
            return link;
        }

        if (node.Kind == NodeKind.Merge && node.State == NodeState.Running)
        {
            return link with { State = LinkState.Live };
        }

        var live = link.State == LinkState.Live;
        if (!live && (link.State != LinkState.Waiting || link.Kind == LinkKind.Reviews))
        {
            return link;
        }

        return node.State switch
        {
            NodeState.Quiet => link with { State = LinkState.Quiet },
            NodeState.AwaitingHuman => link with { State = LinkState.AwaitingHuman },
            NodeState.Paused when live => link with { State = LinkState.Quiet },
            NodeState.Running when live && node.Stalled => link with { State = LinkState.Quiet },
            // A step sent back to has yet to start again, which a task that does not work will not do by itself.
            NodeState.Waiting when live && link.Kind == LinkKind.SendsBack && node.TaskId is { } taskId
                && _tasks.TryGetValue(WorldView.TaskNodeId(node.Repository ?? "", taskId), out var task) && !Working(task) => link with { State = LinkState.Quiet },
            _ => link,
        };
    }
}
