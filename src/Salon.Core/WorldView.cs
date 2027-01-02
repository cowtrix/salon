namespace Salon.Core;

public enum NodeKind
{
    Repository,
    Desk,
    Task,
    Agent,
    Attempt,
    Gate,
    Check,
    Board,
    Merge,
    Plan,
    PlanStep,

    /// <summary>A persistent agent for one system, a child of its repository's Desk.</summary>
    Specialist,

    /// <summary>What holds a repository's follow-ups, a child of the repository. Every repository has one, and it waits on nothing itself.</summary>
    FollowUps,

    /// <summary>One follow-up (SAL-CN-21), a child of its repository's <see cref="FollowUps"/>.</summary>
    FollowUp,
}

public enum NodeState
{
    Waiting,
    Running,
    AwaitingHuman,
    Passed,
    Failed,
    Escalated,

    /// <summary>Held by a pause, with no work of it running.</summary>
    Paused,

    /// <summary>Held by a pause, while work of it still runs to its safe point.</summary>
    Pausing,

    /// <summary>Left out of the work: ended without having run, and waiting on nothing.</summary>
    Dropped,

    /// <summary>Under way with nothing happening, as it waits on something other than the person: <see cref="WorldNode.Cause"/>.</summary>
    Quiet,
}

public enum LinkKind
{
    HandsOverTo,
    Reviews,
    SendsBack,
    TalksTo,
    Spawned,
    ComesBefore,

    /// <summary>From a reached gate to a step it holds.</summary>
    Holds,
}

public enum LinkState
{
    Waiting,
    Live,
    Done,
    Refused,

    /// <summary>Into a step that was dropped: no wait is left to meet.</summary>
    Dropped,

    /// <summary>Into a node that is quiet.</summary>
    Quiet,

    /// <summary>Into a node that waits on the person.</summary>
    AwaitingHuman,
}

public sealed record Progress(int Done, int Total);

/// <summary>
/// One thing salon knows of, as a picture of its state may show it. Where it is drawn is no part of it.
/// </summary>
public sealed record WorldNode
{
    /// <summary>Unique on the machine and the same for the life of the thing.</summary>
    public required string Id { get; init; }

    public required NodeKind Kind { get; init; }

    /// <summary>The agreed way to refer to the thing, for the kinds that have one.</summary>
    public string? Address { get; init; }

    public string Label { get; init; } = "";

    /// <summary>On a plan whose label has a display title: the heading of its document. Null otherwise.</summary>
    public string? Heading { get; init; }

    /// <summary>For a task, a plan or a Specialist: the emoji that stands for it, chosen by its agent or given by the plan's document. Null where there is none.</summary>
    public string? Icon { get; init; }

    /// <summary>For a task: what was asked for, by which it can still be found once it has a name. Cut for an ended one.</summary>
    public string? Asked { get; init; }

    /// <summary>What an agent is there to do, or which checks a check runs: what its mark's icon says.</summary>
    public string Role { get; init; } = "";

    public NodeState State { get; init; }

    /// <summary>
    /// What holds it where a pause does, as a person is told of it. A node at a gate or escalated keeps that state.
    /// </summary>
    public string? PausedBy { get; init; }

    /// <summary>On a plan: what holds its owner, which does not hold the plan. Null where nothing does.</summary>
    public string? OwnerPausedBy { get; init; }

    public Progress? Progress { get; init; }

    /// <summary>The id of the node this one sits inside.</summary>
    public string? Parent { get; init; }

    public bool MayBeTalkedTo { get; init; }

    public bool WaitsOnHuman { get; init; }

    /// <summary>
    /// On a plan or a step of one: a task or step it holds waits on the person, by <see cref="WaitRule"/>.
    /// It is not counted beside that thing's own <see cref="WaitsOnHuman"/>.
    /// </summary>
    public bool WaitsInside { get; init; }

    /// <summary>For a task: the human ended it where it had stopped or while it ran.</summary>
    public bool GivenUp { get; init; }

    /// <summary>For a task: its log could not be read at all. It is not <see cref="Live"/>, and its state is Failed, as that of one given up.</summary>
    public bool Unread { get; init; }

    /// <summary>Under way with nothing driving it.</summary>
    public bool Stalled { get; init; }

    /// <summary>On a task: it waits behind the head of a merge queue. No sign and no count: nothing of the person is waited for.</summary>
    public bool WaitsToMerge { get; init; }

    /// <summary>On a step of a plan that can start: that it is next, or in a few words what holds it.</summary>
    public string? Next { get; init; }

    /// <summary>On a Specialist: how it stands on this machine.</summary>
    public SpecialistPhase? Phase { get; init; }

    /// <summary>On a plan: a check of its branch runs now.</summary>
    public bool Checking { get; init; }

    /// <summary>For a task: not yet finished, or stopped where only the human can move it on.</summary>
    public bool Live { get; init; }

    public DateTimeOffset? ChangedAt { get; init; }

    /// <summary>For a plan, a task, or a step of one that runs on a provider: what it has used, in weighted tokens. Null where that is not known.</summary>
    public long? Tokens { get; init; }

    /// <summary>
    /// For a check or agent step: what a call or check of its latest attempt is queued for, when one is
    /// (<see cref="WaitingForResources"/>). The step is then quiet; this is not a failure and waits on no one.
    /// </summary>
    public string? WaitingFor { get; init; }

    public const string WaitingForResources = "waiting: resources";

    /// <summary>On a node that is <see cref="NodeState.Quiet"/>: what it waits on; null where nothing says.</summary>
    public WaitCause? Cause { get; init; }

    /// <summary>On a plan: an owner stands for it, whatever its state.</summary>
    public bool Owned { get; init; }

    /// <summary>On a plan: it runs for its owner's turn alone, which ends what it waited on.</summary>
    public bool RunsForATurn { get; init; }

    /// <summary>For a Specialist: what the tasks it waits on are called. It is no wait on the person, and marks nothing.</summary>
    public IReadOnlyList<string> WaitsOnTasks { get; init; } = [];

    /// <summary>On a plan that waits on nothing the person must do: what it waits on.</summary>
    public PlanWait? Wait { get; init; }

    /// <summary>A plan whose last gate has landed and that is not finished. It is not <see cref="Live"/>: what it leaves are follow-ups.</summary>
    public bool Landed { get; init; }

    /// <summary>On a follow-up's node: the follow-up.</summary>
    public FollowUp? FollowUp { get; init; }

    /// <summary>On a task: as many of its repository's tasks are running as may, and it waits its turn.</summary>
    public const string WaitingToStart = "waiting: a place to start";

    /// <summary>What is wrong with what salon holds about the thing, such as a log that cannot be read.</summary>
    public string? Problem { get; init; }

    /// <summary>For a task and its parts: where the task feed has them.</summary>
    public string? Repository { get; init; }

    public string? TaskId { get; init; }

    public string? StepId { get; init; }

    public int? Attempt { get; init; }

    /// <summary>For a plan step: its letter, the text of its line, its marks (human, spends, gate, plan, dropped, small, large) and where it stands.</summary>
    public string? Letter { get; init; }

    public string? Text { get; init; }

    public IReadOnlyList<string> Marks { get; init; } = [];

    public PlanStepState? PlanStepState { get; init; }

    /// <summary>For a plan step: the parts it is split into, which are no nodes of their own.</summary>
    public IReadOnlyList<PlanStepView> Parts { get; init; } = [];

    /// <summary>For a plan step: <see cref="PlanStepView.OverEstimate"/>.</summary>
    public long? OverEstimate { get; init; }

    /// <summary>For a plan: its steps that are over their estimate, in document order, each with <see cref="PlanStepView.OverEstimate"/>.</summary>
    public IReadOnlyList<PlanStepView> StepsOver { get; init; } = [];

    /// <summary>For a plan, a step of one or a task: the plan's escalations shown on it.</summary>
    public IReadOnlyList<PlanEscalationView> Escalations { get; init; } = [];
}

/// <summary>An interaction between two nodes. <see cref="Limit"/> is how many times it may happen, when that is bounded.</summary>
public sealed record WorldLink(string From, string To, LinkKind Kind, LinkState State, int Count = 0, int? Limit = null, DateTimeOffset? ChangedAt = null)
{
    /// <summary>Its two ends and its kind. No node id holds a '>'.</summary>
    public string Id => $"{From}>{Kind}>{To}";
}

public sealed record WorldRepository(string Key, bool Missing = false)
{
    /// <summary>The nodes of the repository that are paused themselves.</summary>
    public IReadOnlyList<PauseNode> Paused { get; init; } = [];

    /// <summary>Why the pauses could not be read; null where they were.</summary>
    public string? PauseProblem { get; init; }
}

/// <summary>A plan and the key of the repository it belongs to, as <see cref="WorldRepository"/> keys one.</summary>
public sealed record RepositoryPlan(string Repository, PlanView Plan);

/// <summary>Everything a picture of salon's state draws: nodes, what each sits inside, and the links between them.</summary>
public sealed class WorldView
{
    private readonly Dictionary<string, WorldNode> _byId;
    private readonly ILookup<string?, WorldNode> _byParent;
    private readonly Lazy<ILookup<string, WorldNode>> _notDoneBefore;

    public WorldView(IEnumerable<WorldNode> nodes, IEnumerable<WorldLink> links)
    {
        _byId = [];
        var kept = new List<WorldNode>();
        foreach (var node in nodes)
        {
            if (_byId.TryAdd(node.Id, node))
            {
                kept.Add(node);
            }
        }

        Nodes = kept;
        Links = [.. links];

        _byParent = Nodes.ToLookup(n => n.Parent);
        _notDoneBefore = new Lazy<ILookup<string, WorldNode>>(() => Links
            .Where(l => l.Kind is LinkKind.ComesBefore or LinkKind.Holds or LinkKind.HandsOverTo)
            .Select(l => (l.To, From: Find(l.From)))
            // A task is a mend, linked only while open, though once approved it reads as passed before it merges.
            .Where(l => l.From is { } from && (from.State != NodeState.Passed || from.Kind == NodeKind.Task))
            .ToLookup(l => l.To, l => l.From!, StringComparer.Ordinal));
    }

    public static WorldView Empty { get; } = new([], []);

    public IReadOnlyList<WorldNode> Nodes { get; }

    public IReadOnlyList<WorldLink> Links { get; }

    /// <summary>The node ids of the Specialists with a task whose work still runs under a pause. Their nodes are made apart, by <see cref="SpecialistNode"/>.</summary>
    public IReadOnlySet<string> PausingSpecialists { get; init; } = new HashSet<string>();

    public WorldNode? Find(string id) => _byId.GetValueOrDefault(id);

    public WorldLink? FindLink(string id) => id.Contains('>') ? Links.FirstOrDefault(l => l.Id == id) : null;

    /// <summary>The nodes that sit directly inside the one named, in the order they were given. Null gives the repositories.</summary>
    public IEnumerable<WorldNode> Children(string? id) => _byParent[id];

    /// <summary>
    /// The nodes that a node comes after, or is handed work by, and that are not done, in the order of the links: those
    /// that have not passed, and a mend that is approved and not yet merged, though it reads as passed.
    /// </summary>
    public IReadOnlyList<WorldNode> NotDoneBefore(string id) => _notDoneBefore.Value[id].ToList();

    /// <summary>
    /// Whether a task or a plan is still at hand: with work or an answer still to come, or with something wrong.
    /// What does not stay has finished: a picture of the whole gives it no place, and puts it away with the rest
    /// that is finished. A node of any other kind stays.
    /// </summary>
    public bool Stays(WorldNode node) => node.Kind switch
    {
        NodeKind.Task => node.Live || node.WaitsOnHuman || node.Unread,
        // A plan's tasks are in its steps, but for a mend, which is in the plan itself.
        NodeKind.Plan => node.Live || node.WaitsOnHuman || node.WaitsInside || node.Problem is not null
            || Children(node.Id).SelectMany(inner => Children(inner.Id).Prepend(inner)).Any(inner => inner.Kind == NodeKind.Task && Stays(inner)),
        _ => true,
    };

    public static string TaskNodeId(string repository, string taskId) => $"{repository}/{taskId}";

    public static string StepNodeId(string repository, string taskId, string stepId) => $"{repository}/{taskId}/{stepId}";

    /// <summary>No task id may begin with '@', so a Desk or a board cannot share an id with a task.</summary>
    public static string DeskNodeId(string repository) => $"{repository}/@desk";

    public static string BoardNodeId(string repository, string name) => $"{repository}/@board/{name}";

    /// <summary>No task id begins with '@', so a Specialist cannot share an id with a task. Names differing only in case are one.</summary>
    public static string SpecialistNodeId(string repository, string name) => $"{repository}/@specialist/{name.ToLowerInvariant()}";

    /// <summary>
    /// A Specialist's node, a child of its repository's Desk. It may be talked to while it is active or paused,
    /// which is when salon would give it a turn.
    /// </summary>
    /// <param name="pausing">The <see cref="PausingSpecialists"/> of the world the node joins.</param>
    public static WorldNode SpecialistNode(string repository, SpecialistPicture picture, IReadOnlyList<PauseNode>? paused = null, IReadOnlySet<string>? pausing = null)
    {
        var node = Unheld(repository, picture);
        if (picture.Phase is not (SpecialistPhase.Active or SpecialistPhase.Paused))
        {
            return node;
        }

        var holds = PauseHolds.Of(PauseSubject.Specialist(picture.Name), n => n.Kind == PauseKind.Specialist
            ? picture.Phase == SpecialistPhase.Paused
            : paused?.Contains(n) == true);
        return holds.Held
            ? node with { PausedBy = string.Join(", ", holds.Reasons), State = picture is { Turning: true, Abandoned: false } || pausing?.Contains(node.Id) == true ? NodeState.Pausing : NodeState.Paused }
            : node;
    }

    private static WorldNode Unheld(string repository, SpecialistPicture picture) => new()
    {
        Id = SpecialistNodeId(repository, picture.Name),
        Kind = NodeKind.Specialist,
        Label = picture.Name,
        Icon = picture.Icon,
        State = picture.Turning ? NodeState.Running : NodeState.Waiting,
        Phase = picture.Phase,
        Live = picture.Phase is SpecialistPhase.Active or SpecialistPhase.Paused,
        MayBeTalkedTo = picture.Phase is SpecialistPhase.Active or SpecialistPhase.Paused,
        WaitsOnTasks = [.. picture.WaitsOn.Select(w => w.Label)],
        Parent = DeskNodeId(repository),
        Repository = repository,
    };

    /// <summary>
    /// The world as far as tasks give it: a node for each repository, its Desk and what holds its follow-ups, each task,
    /// step and attempt, and the links a workflow implies. Every repository has a Desk, which may not be talked to until something
    /// stands behind it. A task is labelled by the name its agent gave it, and by the first line of what was
    /// asked until it has one. A task's address is its id until it has a shortcode.
    /// </summary>
    /// <param name="followUps">The follow-ups of records, as they stand; those of plans' steps are read from <paramref name="plans"/>.</param>
    public static WorldView Of(IEnumerable<WorldRepository> repositories, IEnumerable<TaskView> tasks, IEnumerable<RepositoryPlan>? plans = null,
        IReadOnlyList<RepositoryFollowUp>? followUps = null)
    {
        var nodes = new List<WorldNode>();
        var links = new List<WorldLink>();
        var listed = new HashSet<string>(StringComparer.Ordinal);
        var all = repositories.ToList();
        foreach (var repository in all)
        {
            listed.Add(repository.Key);
            nodes.Add(new WorldNode
            {
                Id = repository.Key,
                Kind = NodeKind.Repository,
                Label = repository.Key,
                State = repository.Missing ? NodeState.Failed : NodeState.Waiting,
                Repository = repository.Key,
                Problem = repository.PauseProblem,
            });
            nodes.Add(new WorldNode
            {
                Id = DeskNodeId(repository.Key),
                Kind = NodeKind.Desk,
                Label = "Desk",
                State = repository.Missing ? NodeState.Failed : NodeState.Waiting,
                Problem = repository.Missing ? "The repository's folder is missing." : repository.PauseProblem,
                Parent = repository.Key,
                Repository = repository.Key,
            });
            nodes.Add(new WorldNode
            {
                Id = FollowUpsNodeId(repository.Key),
                Kind = NodeKind.FollowUps,
                Label = "Follow-ups",
                State = NodeState.Waiting,
                Parent = repository.Key,
                Repository = repository.Key,
            });
            nodes.AddRange((followUps ?? []).Where(one => one.Repository == repository.Key).Select(one => FollowUpNode(repository.Key, one.FollowUp)));
        }

        var ofListed = tasks.Where(t => listed.Contains(t.Repository)).ToList();
        var pauses = new Pauses(all, ofListed);
        // For the parts of split steps, which are no nodes: the tasks that will be marked as waiting.
        var waitingIds = ofListed.Where(pauses.Waits).Select(t => TaskNodeId(t.Repository, t.TaskId))
            .Concat((plans ?? []).SelectMany(p => p.Plan.Escalations
                .Where(e => e.WaitsOnYou && e.TaskId is not null)
                .Select(e => TaskNodeId(p.Repository, e.TaskId!))))
            .Except(ofListed.Where(t => t.GivenUp).Select(t => TaskNodeId(t.Repository, t.TaskId)))
            .ToHashSet(StringComparer.Ordinal);
        // A plan a task names holds it though it covers no step, and each step that covers it holds it.
        var covers = ofListed.Where(t => t.Plan is not null)
            .Select(t => (Held: TaskNodeId(t.Repository, t.TaskId), Holder: $"{t.Repository}/@plan/{t.Plan}"))
            .ToList();
        var stalledIds = ofListed.Where(t => t.Stalled && !Unread(t) && !pauses.Holds(t).Held).Select(t => TaskNodeId(t.Repository, t.TaskId)).ToHashSet(StringComparer.Ordinal);
        var drivenIds = ofListed.Where(t => !t.Stalled && t is { Outcome: TaskOutcome.Running, Finished: false, GivenUp: false })
            .Select(t => TaskNodeId(t.Repository, t.TaskId)).ToHashSet(StringComparer.Ordinal);

        var past = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var task in ofListed)
        {
            if (task.PastExpectedCost is { } over)
            {
                past[TaskNodeId(task.Repository, task.TaskId)] = over;
            }
        }

        // A task of a plan sits beneath the first step, in document order, that covers it.
        var beneath = new Dictionary<string, string>(StringComparer.Ordinal);
        var seenPlans = new HashSet<string>(StringComparer.Ordinal);
        // Each escalation with the node it is about and the plan's, which takes it where that node is not there, and
        // whether it marks the node it is put on.
        var escalations = new List<(string About, string Plan, PlanEscalationView Escalation, bool Marks)>();
        // A step of another plan may be listed later, so these are linked once every plan has its nodes.
        var elsewhere = new List<(string Before, string Step, LinkState State)>();
        // Of each plan with a gate still to land, the gate its open mends hold up.
        var heldUp = new Dictionary<string, (string Gate, LinkState State)>(StringComparer.Ordinal);
        foreach (var (repository, plan) in (plans ?? []).Where(p => listed.Contains(p.Repository)))
        {
            var planId = PlanNodeId(repository, plan.Address);
            if (!seenPlans.Add(planId))
            {
                continue;
            }

            var ended = plan.Finished || plan.Declined;
            // A held plan starts nothing, so no step of it is next or waits on anything else to start.
            var planHeld = !ended && pauses.HoldsPlan(repository, plan.Address);
            bool Holds(PlanStepView step) => step.TaskIds.Any(taskId => waitingIds.Contains(TaskNodeId(repository, taskId)));
            // One task still driven keeps the step under way, whatever another of its tasks does.
            bool Stalls(PlanStepView step) => step.State == PlanStepState.Running
                && step.TaskIds.Any(taskId => stalledIds.Contains(TaskNodeId(repository, taskId)))
                && !step.TaskIds.Any(taskId => drivenIds.Contains(TaskNodeId(repository, taskId)));
            var steps = plan.Steps.Select(step => step with
            {
                OverEstimate = step.TaskIds.Max(taskId => past.TryGetValue(TaskNodeId(repository, taskId), out var over) ? over : (long?)null),
            }).ToList();
            var stepsOver = steps.Where(step => step.OverEstimate is not null).ToList();
            nodes.Add(new WorldNode
            {
                Id = planId,
                Kind = NodeKind.Plan,
                Address = plan.Address.ToString(),
                Label = plan.Title.Length > 0 ? $"{plan.Address} {plan.Title}" : plan.Address.ToString(),
                Heading = plan.Heading.Length > 0 && plan.Heading != plan.Title ? plan.Heading : null,
                Icon = plan.Icon,
                State = plan.Finished ? NodeState.Passed : plan.Declined ? NodeState.Failed : plan.Runs ? NodeState.Running
                    : plan.Unapproved ? NodeState.AwaitingHuman : NodeState.Waiting,
                // A gate's choices mark the gate's own node; one asked away from a gate has none but the plan's.
                WaitsOnHuman = WaitRule.Plan(plan),
                Live = !ended && !plan.Landed,
                Owned = plan.Owned,
                Checking = plan.Doing?.Kind == PlanDoingKind.Checking,
                Wait = plan.Doing?.Wait,
                Landed = plan.LeftToYou.Count > 0,
                ChangedAt = plan.EndedAt,
                Tokens = plan.Spent?.Used,
                StepsOver = stepsOver.Count > 0 ? stepsOver : [],
                WaitingFor = LeftLine(plan),
                Parent = DeskNodeId(repository),
                Repository = repository,
            });

            foreach (var step in steps)
            {
                var stepId = PlanStepNodeId(repository, plan.Address, step.Letter);
                var parts = step.Parts.Select(part => part with
                {
                    WaitsInside = Holds(part),
                    Stalled = Stalls(part),
                    Pause = pauses.OfStep(repository, part),
                    Next = planHeld ? null : part.Next,
                }).ToList();
                nodes.Add(new WorldNode
                {
                    Id = stepId,
                    Kind = NodeKind.PlanStep,
                    Address = $"{plan.Address}{step.Letter}",
                    Label = $"{step.Letter} {step.Title}".TrimEnd(),
                    Letter = step.Letter,
                    Text = step.Text,
                    Marks = [.. PlanMarks(step)],
                    PlanStepState = step.State,
                    Next = planHeld ? null : step.Next,
                    // Nodes compare their lists by reference, so the plan's own is kept where no part is marked.
                    Parts = parts.SequenceEqual(step.Parts) ? step.Parts : parts,
                    Stalled = Stalls(step) && !YourTurn(step),
                    OverEstimate = step.OverEstimate,
                    // A landed plan's steps are not the ones that wait: its follow-ups are.
                    State = !plan.Landed && YourTurn(step) ? NodeState.AwaitingHuman
                        : step.State == PlanStepState.Failed ? NodeState.Failed
                        : pauses.OfStep(repository, step) ?? StateOf(step.State),
                    WaitsOnHuman = WaitRule.Step(plan, step),
                    // A failed step is still to be done, so it is not drawn as finished.
                    Live = step.State is PlanStepState.Running or PlanStepState.AtGate or PlanStepState.Failed || YourTurn(step),
                    Parent = planId,
                    Repository = repository,
                });

                foreach (var taskId in step.TaskIds)
                {
                    beneath.TryAdd(TaskNodeId(repository, taskId), stepId);
                    covers.Add((TaskNodeId(repository, taskId), stepId));
                }

                foreach (var before in step.After.Select(StepOf).Distinct().Where(letter => letter != step.Letter && plan.Steps.Any(s => s.Letter == letter)))
                {
                    links.Add(new WorldLink(PlanStepNodeId(repository, plan.Address, before), stepId, LinkKind.ComesBefore, WaitOf(step.State)));
                }

                if (step is { State: PlanStepState.Held, HeldBy: { } gate })
                {
                    links.Add(new WorldLink(PlanStepNodeId(repository, plan.Address, gate), stepId, LinkKind.Holds, LinkState.Waiting));
                }

                elsewhere.AddRange(step.AfterElsewhere
                    .Select(before => PlanStepNodeId(repository, before.Plan, StepOf(before.Letter)))
                    .Distinct()
                    .Select(before => (before, stepId, WaitOf(step.State))));
            }

            foreach (var followUp in FollowUps.Of(plan))
            {
                nodes.Add(FollowUpNode(repository, followUp));
            }

            // The gate whose landing is shown or under way, else the next to come.
            if ((steps.FirstOrDefault(s => s.Gate && s.State is PlanStepState.AtGate or PlanStepState.Running)
                ?? steps.FirstOrDefault(s => s.Gate && s.State is not (PlanStepState.Done or PlanStepState.Dropped))) is { } landing)
            {
                heldUp[planId] = (PlanStepNodeId(repository, plan.Address, landing.Letter), WaitOf(landing.State));
            }

            foreach (var escalation in plan.Escalations)
            {
                var about = escalation.TaskId is { } taskId ? TaskNodeId(repository, taskId)
                    : escalation.Step is { } letter ? PlanStepNodeId(repository, plan.Address, StepOf(letter))
                    : planId;
                // A landed plan's failed step is counted at its follow-up.
                escalations.Add((about, planId, escalation, !(plan.Landed && Core.Escalations.FailureKeyed(escalation.Key))));
            }
        }

        var there = nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        links.AddRange(elsewhere.Where(wait => there.Contains(wait.Before)).Select(wait => new WorldLink(wait.Before, wait.Step, LinkKind.ComesBefore, wait.State)));

        foreach (var task in ofListed)
        {
            // A mend covers no step, so it sits in the plan itself.
            var mended = task.Mends is { } plan && there.Contains($"{task.Repository}/@plan/{plan}") ? $"{task.Repository}/@plan/{plan}" : null;
            var id = TaskNodeId(task.Repository, task.TaskId);
            var covering = beneath.GetValueOrDefault(id);
            Add(task, nodes, links, covering ?? mended);
            // Open until it is merged, declined or given up, however long it is stopped on the way.
            if (covering is null && mended is not null && heldUp.TryGetValue(mended, out var held)
                && !Unread(task) && MergeState(task) is not (NodeState.Passed or NodeState.Failed))
            {
                links.Add(new WorldLink(id, held.Gate, LinkKind.ComesBefore, held.State));
            }
        }

        Place(escalations, nodes);
        var pausingSpecialists = pauses.Mark(nodes);
        var (shown, followed) = QuietStates.Apply([.. WaitRule.Inside(nodes, covers)], links, ofListed, plans ?? []);
        return new WorldView(shown, followed) { PausingSpecialists = pausingSpecialists };
    }

    /// <summary>
    /// The nodes with each repository and plan that a pause holds as Pausing while a turn of an agent under it is open:
    /// under a repository its Desk, its plans' owners and its Specialists, and under a plan its owner. An agent paused on
    /// its own holds no parent, so its turn marks none.
    /// </summary>
    /// <param name="turning">The node ids of the agents with a turn open, a plan's owner by its plan's.</param>
    public static IReadOnlyList<WorldNode> PausingOverTurns(IReadOnlyList<WorldNode> nodes, IReadOnlySet<string> turning)
    {
        var repositories = nodes
            .Where(n => n.Kind is NodeKind.Desk or NodeKind.Plan or NodeKind.Specialist && turning.Contains(n.Id))
            .Select(n => n.Repository)
            .ToHashSet(StringComparer.Ordinal);
        return
        [
            .. nodes.Select(n => n.PausedBy is not null
                && (n.Kind == NodeKind.Repository && repositories.Contains(n.Repository) || n.Kind == NodeKind.Plan && turning.Contains(n.Id))
                    ? n with { State = NodeState.Pausing }
                    // An owner's turn is work, whatever its plan waits on.
                    : n is { Kind: NodeKind.Plan, Owned: true, PausedBy: null, State: NodeState.Quiet or NodeState.AwaitingHuman } && turning.Contains(n.Id)
                        ? n with { State = NodeState.Running, Cause = null, Wait = null, RunsForATurn = true }
                        : n),
        ];
    }

    /// <summary>What the pauses of each repository make of its nodes.</summary>
    private sealed class Pauses
    {
        private readonly Dictionary<string, HashSet<PauseNode>> _paused;
        private readonly Dictionary<string, TaskView> _tasks;
        private readonly Dictionary<string, (TaskView Task, PauseHolds Holds)> _held;
        private readonly HashSet<string> _pausing;

        public Pauses(IReadOnlyList<WorldRepository> repositories, IReadOnlyList<TaskView> tasks)
        {
            _paused = repositories
                .Where(r => r.Paused.Count > 0)
                .GroupBy(r => r.Key, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.First().Paused.ToHashSet(), StringComparer.Ordinal);
            _tasks = tasks
                .GroupBy(t => TaskNodeId(t.Repository, t.TaskId), StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            _held = _tasks
                .Select(t => (t.Key, Task: t.Value, Holds: Holds(t.Value)))
                .Where(t => IsHeld(t.Task, t.Holds))
                .ToDictionary(t => t.Key, t => (t.Task, t.Holds), StringComparer.Ordinal);
            // A driver that still runs a held task stops it at its next safe point; one that only waits its turn runs nothing.
            _pausing = _held
                .Where(t => t.Value.Task is { Outcome: TaskOutcome.Running, Stalled: false, WaitsToStart: false, EndedAsking: false, Queued: null })
                .Select(t => t.Key)
                .ToHashSet(StringComparer.Ordinal);
        }

        public bool HoldsPlan(string repository, Address plan) => Of(repository, PauseSubject.Plan(plan.ToString())).Held;

        /// <summary>
        /// What pauses make of a step or part under way: null where it has no task that has not ended, or one of those
        /// is not paused.
        /// </summary>
        public NodeState? OfStep(string repository, PlanStepView step)
        {
            if (step.State != PlanStepState.Running)
            {
                return null;
            }

            var under = step.TaskIds
                .Select(taskId => TaskNodeId(repository, taskId))
                .Where(id => _tasks.TryGetValue(id, out var task) && task is { Finished: false, GivenUp: false })
                .ToList();
            return under.Count == 0 || !under.All(id => _held.ContainsKey(id) || _tasks[id].Outcome == TaskOutcome.Paused) ? null
                : under.Any(_pausing.Contains) ? NodeState.Pausing
                : NodeState.Paused;
        }

        public PauseHolds Holds(TaskView task) =>
            Of(task.Repository, PauseSubject.Task(task.TaskId, task.Plan, task.Specialist));

        /// <summary>Whether the task itself waits on the person, by what holds it.</summary>
        public bool Waits(TaskView task) => IsHeld(task, Holds(task)) ? WaitRule.HeldTask(task) : WaitRule.Task(task);

        // An ended task is held by nothing, whatever is paused above it.
        private static bool IsHeld(TaskView task, PauseHolds holds) => holds.Held && !task.Finished && !task.GivenUp && !Unread(task);

        /// <returns>The node ids of the Specialists with a task that is Pausing: see <see cref="PausingSpecialists"/>.</returns>
        public IReadOnlySet<string> Mark(List<WorldNode> nodes)
        {
            if (_paused.Count == 0)
            {
                return new HashSet<string>();
            }

            var working = _pausing.Select(id => _held[id].Task).ToList();

            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                var repository = node.Repository ?? "";
                switch (node.Kind)
                {
                    case NodeKind.Repository:
                        nodes[i] = Marked(node, Of(repository, PauseSubject.Repository), working.Any(t => t.Repository == repository));
                        break;
                    case NodeKind.Desk:
                        nodes[i] = Marked(node, Of(repository, PauseSubject.Desk), node.State == NodeState.Running);
                        break;
                    case NodeKind.Plan when node.Address is { } address:
                        var busy = node.Checking || working.Any(t => t.Repository == repository && t.Plan == address);
                        var marked = node.State is NodeState.Passed or NodeState.Failed
                            ? node
                            : Marked(node, Of(repository, PauseSubject.Plan(address)), busy);
                        var owner = Of(repository, PauseSubject.Owner(address));
                        nodes[i] = node.State is NodeState.Passed or NodeState.Failed || !owner.Held
                            ? marked
                            : marked with { OwnerPausedBy = string.Join(", ", owner.Reasons) };
                        break;
                    case NodeKind.Task when _held.TryGetValue(node.Id, out var task):
                        var waits = node.WaitsOnHuman && (WaitRule.HeldTask(task.Task) || node.Escalations.Any(e => e.WaitsOnYou));
                        nodes[i] = Marked(node with { WaitsOnHuman = waits, Stalled = false, WaitingFor = null }, task.Holds, _pausing.Contains(node.Id));
                        break;
                    case NodeKind.Gate or NodeKind.Agent or NodeKind.Check or NodeKind.Attempt
                        when node.TaskId is { } taskId && _held.TryGetValue(TaskNodeId(repository, taskId), out var of):
                        // A step is not paused on its own: it only stops being stalled, or out of budget.
                        var atLimit = of.Task.Steps.Any(s => s.Step.Id == node.StepId && s.Status == StepStatus.AtLimit);
                        nodes[i] = atLimit && node.Kind != NodeKind.Attempt
                            ? node with { State = NodeState.Paused, Stalled = false, WaitsOnHuman = false }
                            : node with { Stalled = false, State = node.Stalled ? NodeState.Paused : node.State };
                        break;
                }
            }

            return working.Where(t => t.Specialist is not null)
                .Select(t => SpecialistNodeId(t.Repository, t.Specialist!))
                .ToHashSet(StringComparer.Ordinal);
        }

        private static WorldNode Marked(WorldNode node, PauseHolds holds, bool working)
        {
            if (!holds.Held || node.State == NodeState.Failed)
            {
                return node;
            }

            var state = working ? NodeState.Pausing
                // A held plan reads as paused, though it waits on the person too.
                : node.Kind != NodeKind.Plan && node.WaitsOnHuman && node.State is NodeState.AwaitingHuman or NodeState.Escalated ? node.State
                : NodeState.Paused;
            // The pause is what a held plan waits on.
            return node with { PausedBy = string.Join(", ", holds.Reasons), State = state, Wait = null };
        }

        private PauseHolds Of(string repository, PauseSubject subject) =>
            PauseHolds.Of(subject, node => _paused.TryGetValue(repository, out var paused) && paused.Contains(node));
    }

    /// <summary>
    /// Puts each escalation on the node it is about, or on its plan's where that is not in the world. One that waits
    /// on the user marks its node as waiting on the user, unless that is a task the user has ended; no mark is taken
    /// away. A failed step's is on its plan's node too, which it does not mark: the matter is counted once, on its step,
    /// or on its follow-up where the plan has landed.
    /// </summary>
    private static void Place(List<(string About, string Plan, PlanEscalationView Escalation, bool Marks)> escalations, List<WorldNode> nodes)
    {
        if (escalations.Count == 0)
        {
            return;
        }

        var there = nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        var placed = escalations.ToLookup(e => there.Contains(e.About) ? e.About : e.Plan, e => e.Escalation, StringComparer.Ordinal);
        var alsoOnPlan = escalations.Where(e => there.Contains(e.About) && e.About != e.Plan && Core.Escalations.FailureKeyed(e.Escalation.Key))
            .ToLookup(e => e.Plan, e => e.Escalation, StringComparer.Ordinal);
        var marked = escalations.Where(e => e.Marks && e.Escalation.WaitsOnYou)
            .Select(e => there.Contains(e.About) ? e.About : e.Plan)
            .ToHashSet(StringComparer.Ordinal);
        for (var i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            var held = placed[node.Id].ToList();
            if (held.Count > 0 || alsoOnPlan.Contains(node.Id))
            {
                nodes[i] = node with
                {
                    Escalations = [.. held, .. alsoOnPlan[node.Id]],
                    WaitsOnHuman = node.WaitsOnHuman || (!node.GivenUp && marked.Contains(node.Id)),
                };
            }
        }
    }

    /// <summary>No task id begins with '@', so a plan cannot share an id with a task.</summary>
    public static string PlanNodeId(string repository, Address plan) => $"{repository}/@plan/{plan}";

    public static string PlanStepNodeId(string repository, Address plan, string letter) => $"{PlanNodeId(repository, plan)}/{letter}";

    /// <summary>No task id begins with '@', so what holds the follow-ups cannot share an id with a task.</summary>
    public static string FollowUpsNodeId(string repository) => $"{repository}/@followups";

    public static string FollowUpNodeId(string repository, string address) => $"{FollowUpsNodeId(repository)}/{address}";

    private static WorldNode FollowUpNode(string repository, FollowUp followUp) => new()
    {
        Id = FollowUpNodeId(repository, followUp.Address),
        Kind = NodeKind.FollowUp,
        Address = followUp.Address,
        Label = $"{followUp.Address} {followUp.Title}".TrimEnd(),
        Text = followUp.Text,
        State = followUp.State switch
        {
            FollowUpState.Failed => NodeState.Failed,
            FollowUpState.Ready => NodeState.AwaitingHuman,
            _ => NodeState.Waiting,
        },
        WaitsOnHuman = followUp.WaitsOnPerson,
        Live = true,
        FollowUp = followUp,
        Parent = FollowUpsNodeId(repository),
        Repository = repository,
    };

    private static bool YourTurn(PlanStepView step) => step.YourTurn || step.Parts.Any(part => part.YourTurn);

    /// <summary>What a landed plan leaves to be done, a failed step named apart; null where it leaves nothing.</summary>
    private static string? LeftLine(PlanView plan)
    {
        var failed = plan.LeftFailed;
        var yours = plan.LeftToYou.Except(failed).ToList();
        List<string> said = [];
        if (yours.Count > 0)
        {
            said.Add($"your steps: {string.Join(", ", yours)}");
        }

        if (failed.Count > 0)
        {
            said.Add($"failed steps: {string.Join(", ", failed)}");
        }

        return said.Count > 0 ? string.Join(" · ", said) : null;
    }

    /// <summary>A plan step's state as a node's.</summary>
    public static NodeState StateOf(PlanStepState state) => state switch
    {
        PlanStepState.Done => NodeState.Passed,
        PlanStepState.Running => NodeState.Running,
        PlanStepState.AtGate => NodeState.AwaitingHuman,
        PlanStepState.Dropped => NodeState.Dropped,
        PlanStepState.Failed => NodeState.Failed,
        _ => NodeState.Waiting,
    };

    /// <summary>The state of the links into a step from what it comes after.</summary>
    private static LinkState WaitOf(PlanStepState later) => later switch
    {
        PlanStepState.Done => LinkState.Done,
        PlanStepState.Running or PlanStepState.AtGate => LinkState.Live,
        PlanStepState.Dropped => LinkState.Dropped,
        _ => LinkState.Waiting,
    };

    /// <summary>The letter of the step a part is of, or the letter given where it is a step's.</summary>
    private static string StepOf(string letter) => letter.Split('.')[0];

    private static IEnumerable<string> PlanMarks(PlanStepView step)
    {
        if (step.Human)
        {
            yield return "human";
        }

        if (step.Spends)
        {
            yield return "spends";
        }

        if (step.Gate)
        {
            yield return "gate";
        }

        if (step.Planning)
        {
            yield return "plan";
        }

        if (step.Dropped)
        {
            yield return "dropped";
        }

        if (step.Small)
        {
            yield return "small";
        }

        if (step.Large)
        {
            yield return "large";
        }
    }

    // A log that could not be read at all leaves a view with no events, which is not a task under way.
    private static bool Unread(TaskView task) => task.Problem is not null && task.EventCount == 0;

    private static void Add(TaskView task, List<WorldNode> nodes, List<WorldLink> links, string? parent = null)
    {
        var id = TaskNodeId(task.Repository, task.TaskId);
        var waits = WaitRule.Task(task);

        var unread = Unread(task);
        var stalled = !unread && task.Stalled;
        nodes.Add(new WorldNode
        {
            Id = id,
            Kind = NodeKind.Task,
            Address = task.Reference,
            Label = task.Name ?? (FirstLine(task.Description) is { Length: > 0 } line ? line : task.TaskId),
            Icon = task.Icon,
            Asked = task.Description,
            State = unread || task.GivenUp ? NodeState.Failed : task.Outcome switch
            {
                TaskOutcome.Running => NodeState.Running,
                TaskOutcome.Paused => NodeState.Paused,
                TaskOutcome.AwaitingGate or TaskOutcome.ProviderLimit => NodeState.AwaitingHuman,
                TaskOutcome.Approved when task.Queued is not null => NodeState.Running,
                TaskOutcome.Approved when task.MergeWaits => NodeState.AwaitingHuman,
                TaskOutcome.Approved => NodeState.Passed,
                TaskOutcome.Rejected => NodeState.Failed,
                _ => NodeState.Escalated,
            },
            Progress = new Progress(task.Steps.Count(s => s.Status == StepStatus.Passed), task.Steps.Count),
            Tokens = task.WeightedTokens,
            WaitingFor = !unread && task.WaitsToStart && task.DrivenBy is not null ? WorldNode.WaitingToStart : null,
            Parent = parent ?? task.Repository,
            WaitsOnHuman = waits,
            GivenUp = task.GivenUp,
            Unread = unread,
            Stalled = stalled,
            Live = !unread && (waits || !task.Finished || task.Queued is not null),
            WaitsToMerge = task.Queued is not null,
            Problem = task.Problem,
            ChangedAt = task.LastEventAt,
            Repository = task.Repository,
            TaskId = task.TaskId,
        });

        foreach (var step in task.Steps)
        {
            var stepId = StepNodeId(task.Repository, task.TaskId, step.Step.Id);
            var agent = step.Step.RunsOnProvider;
            nodes.Add(new WorldNode
            {
                Id = stepId,
                Kind = step.Step.Kind switch
                {
                    StepKind.HumanGate => NodeKind.Gate,
                    StepKind.Check => NodeKind.Check,
                    _ => NodeKind.Agent,
                },
                Address = $"{task.Reference}/{step.Step.Id}",
                Label = step.Step.Id,
                Role = step.Step.Kind switch
                {
                    StepKind.Author => "author",
                    StepKind.Verify => "verify",
                    StepKind.Check => string.Join(", ", step.Step.Checks),
                    _ => "",
                },
                State = Of(step.Status),
                Stalled = stalled && step.Status == StepStatus.Running,
                Tokens = agent ? step.WeightedTokens : null,
                WaitingFor = !stalled && AwaitsResources(step) ? WorldNode.WaitingForResources : null,
                Parent = id,
                WaitsOnHuman = step.Status == StepStatus.AwaitingDecision || (step.Status == StepStatus.Escalated && !task.Finished)
                    || (step.Status is StepStatus.Asking or StepStatus.Running && step.Step.Id == task.CurrentStep && task.WaitsOnAnswers),
                ChangedAt = step.Attempts.Count > 0 ? step.Attempts[^1].FinishedAt ?? step.Attempts[^1].StartedAt : null,
                Repository = task.Repository,
                TaskId = task.TaskId,
                StepId = step.Step.Id,
            });

            if (agent)
            {
                foreach (var attempt in step.Attempts)
                {
                    nodes.Add(new WorldNode
                    {
                        Id = $"{stepId}/{attempt.Number}",
                        Kind = NodeKind.Attempt,
                        Address = $"{task.Reference}/{step.Step.Id}/{attempt.Number}",
                        Label = attempt.Number.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        Role = attempt.Model ?? "",
                        State = attempt switch
                        {
                            { Asked: true } => NodeState.AwaitingHuman,
                            { Held: true } => NodeState.Paused,
                            { Succeeded: true } => NodeState.Passed,
                            { Succeeded: false } => NodeState.Failed,
                            { Interrupted: true } => NodeState.Waiting,
                            _ => NodeState.Running,
                        },
                        Stalled = stalled && step.Status == StepStatus.Running && attempt is { Asked: false, Succeeded: null, Interrupted: false, Held: false },
                        Parent = stepId,
                        ChangedAt = attempt.FinishedAt ?? attempt.StartedAt,
                        Repository = task.Repository,
                        TaskId = task.TaskId,
                        StepId = step.Step.Id,
                        Attempt = attempt.Number,
                    });
                }
            }
        }

        for (var i = 1; i < task.Steps.Count; i++)
        {
            var from = task.Steps[i - 1];
            var to = task.Steps[i];
            var state = to.Status switch
            {
                StepStatus.Waiting => LinkState.Waiting,
                StepStatus.Paused => LinkState.Quiet,
                StepStatus.Running when stalled => LinkState.Quiet,
                StepStatus.Running or StepStatus.AwaitingDecision or StepStatus.Asking or StepStatus.AtLimit => LinkState.Live,
                _ => LinkState.Done,
            };
            links.Add(new WorldLink(Node(from), Node(to), LinkKind.HandsOverTo, state));
        }

        // A log that could not be read says nothing of a merge: such a task keeps no node for one.
        var mergeState = MergeState(task);
        if (!unread)
        {
            AddMerge(task, id, mergeState, nodes, links, task.Steps.Count > 0 ? Node(task.Steps[^1]) : null);
        }

        foreach (var step in task.Steps.Where(s => s.Step.Kind == StepKind.Verify))
        {
            var state = step.Status switch
            {
                StepStatus.Waiting => LinkState.Waiting,
                StepStatus.Paused => LinkState.Quiet,
                StepStatus.Running => stalled ? LinkState.Quiet : LinkState.Live,
                StepStatus.Failed or StepStatus.Escalated => LinkState.Refused,
                _ => LinkState.Done,
            };
            foreach (var judged in step.Step.Verifies.Select(task.FindStep).OfType<StepView>())
            {
                links.Add(new WorldLink(Node(step), Node(judged), LinkKind.Reviews, state, step.Attempts.Count));
            }
        }

        foreach (var loop in task.Loops.Where(l => l.Count > 0))
        {
            if (task.FindStep(loop.From) is { } from && task.FindStep(loop.BackTo) is { } backTo)
            {
                links.Add(new WorldLink(Node(from), Node(backTo), LinkKind.SendsBack, !stalled && backTo.Status is StepStatus.Running or StepStatus.Waiting ? LinkState.Live : LinkState.Done, loop.Count, loop.Limit));
            }
        }

        string Node(StepView step) => StepNodeId(task.Repository, task.TaskId, step.Step.Id);
    }

    private static void AddMerge(TaskView task, string id, NodeState mergeState, List<WorldNode> nodes, List<WorldLink> links, string? lastStep)
    {
        nodes.Add(new WorldNode
        {
            Id = MergeNodeId(task.Repository, task.TaskId),
            Kind = NodeKind.Merge,
            Address = $"{task.Reference}/merge",
            Label = "merge",
            Role = task.Merge?.Into is { Length: > 0 } into ? $"into {into}" : "",
            State = mergeState,
            Parent = id,
            WaitsOnHuman = task.MergeWaits && task.Queued is null,
            Problem = task.MergeWaits && task.Queued is null ? task.Merge?.Problem : null,
            Repository = task.Repository,
            TaskId = task.TaskId,
        });

        if (lastStep is not null)
        {
            var linkState = mergeState switch
            {
                NodeState.Waiting => LinkState.Waiting,
                NodeState.AwaitingHuman or NodeState.Running => LinkState.Live,
                NodeState.Passed => LinkState.Done,
                _ => LinkState.Refused,
            };
            links.Add(new WorldLink(lastStep, MergeNodeId(task.Repository, task.TaskId), LinkKind.HandsOverTo, linkState));
        }
    }

    /// <summary>
    /// Where a task's merge stands. A task begun before merges were recorded has no <see cref="TaskView.Merge"/>:
    /// its merge is read from its outcome, and is never left waiting once the task has ended.
    /// </summary>
    private static NodeState MergeState(TaskView task)
    {
        if (task.Outcome == TaskOutcome.Approved)
        {
            if (task.GivenUp)
            {
                return NodeState.Failed;
            }

            if (task.Merge is { Done: true })
            {
                return NodeState.Passed;
            }

            if (task.Tag is not null)
            {
                return NodeState.Failed;
            }

            if (task.Queued is not null)
            {
                return NodeState.Waiting;
            }

            if (task.MergeWaits)
            {
                return NodeState.AwaitingHuman;
            }

            return task.Finished ? NodeState.Passed : NodeState.Waiting;
        }

        if (task.Outcome == TaskOutcome.Rejected || task.GivenUp || task.Finished)
        {
            return NodeState.Failed;
        }

        return NodeState.Waiting;
    }

    public static string MergeNodeId(string repository, string taskId) => $"{repository}/{taskId}/@merge";

    /// <summary>Whether the step is under way only in name: its last attempt waits in the queue for resources.</summary>
    public static bool AwaitsResources(StepView step) =>
        step.Status == StepStatus.Running && step.Attempts.Count > 0 && IsQueued(step.Attempts[^1]);

    internal static bool IsQueued(AttemptView attempt) =>
        attempt.FinishedAt is null && (attempt.QueuedCheck is not null || attempt.HasQueuedCall);

    private static NodeState Of(StepStatus status) => status switch
    {
        StepStatus.Running => NodeState.Running,
        StepStatus.AwaitingDecision or StepStatus.Asking or StepStatus.AtLimit => NodeState.AwaitingHuman,
        StepStatus.Passed => NodeState.Passed,
        StepStatus.Failed => NodeState.Failed,
        StepStatus.Escalated => NodeState.Escalated,
        StepStatus.Paused => NodeState.Paused,
        _ => NodeState.Waiting,
    };

    private static string FirstLine(string text)
    {
        var trimmed = text.AsSpan().Trim();
        var end = trimmed.IndexOfAny('\r', '\n');
        return (end < 0 ? trimmed : trimmed[..end]).Trim().ToString();
    }
}
