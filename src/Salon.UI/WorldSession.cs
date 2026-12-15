using Salon.Core;

namespace Salon.UI;

public enum FocusMove
{
    Next,
    Previous,
    In,
    Out,
}

/// <summary>
/// What one person is doing with the world, whatever draws it: what is selected, what has focus, what is opened
/// out and which repository they are at. Movement goes by what sits inside what, never by where a thing is drawn.
/// </summary>
public sealed class WorldSession
{
    private readonly HashSet<string> _opened = new(StringComparer.Ordinal);
    private readonly HashSet<string> _plansSeen = new(StringComparer.Ordinal);

    public WorldView World { get; private set; } = WorldView.Empty;

    /// <summary>The id of the selected node or link.</summary>
    public string? Selected { get; private set; }

    /// <summary>The id of the node the keyboard is on.</summary>
    public string? Focus { get; private set; }

    /// <summary>The key of the repository the user is at: the first, until they select or look elsewhere.</summary>
    public string? Repository { get; private set; }

    public event Action? Changed;

    public WorldNode? SelectedNode => Selected is { } id ? World.Find(id) : null;

    public WorldLink? SelectedLink => Selected is { } id ? World.FindLink(id) : null;

    /// <summary>
    /// What a detail view shows: the selected node; with nothing selected, the Desk of the current repository,
    /// or the repository where there is no Desk. Null while a link is selected or there is no repository.
    /// </summary>
    public WorldNode? Subject => Selected is not null
        ? SelectedNode
        : Repository is { } key ? World.Find(WorldView.DeskNodeId(key)) ?? World.Find(key) : null;

    /// <summary>
    /// Who a message goes to when the user does not say: the nearest thing to the selection that may be
    /// talked to. That is the subject itself; for a task its own agent; then the same of each thing the subject
    /// sits inside, and for a repository its Desk. So a plan's owner is who is talked to from its plan and from
    /// whatever sits beneath the plan with no agent of its own. A selected link counts as the node it starts from.
    /// </summary>
    public WorldNode? Listener
    {
        get
        {
            for (var at = SelectedLink is { } link ? World.Find(link.From) : Subject; at is not null; at = Parent(at.Id))
            {
                var near = at switch
                {
                    { MayBeTalkedTo: true } => at,
                    { Kind: NodeKind.Task } => Children(at.Id).FirstOrDefault(n => n.MayBeTalkedTo),
                    { Kind: NodeKind.Repository } => World.Find(WorldView.DeskNodeId(at.Id)) is { MayBeTalkedTo: true } desk ? desk : null,
                    _ => null,
                };
                if (near is not null)
                {
                    return near;
                }
            }

            return null;
        }
    }

    /// <summary>What the one talked to at a node is called: a plan's node stands for its owner, any other for itself.</summary>
    public static string SpeakerName(WorldNode node) => node.Kind == NodeKind.Plan ? $"Owner of {node.Address}" : node.Label;

    /// <summary>The task of a plan's step that holds exactly one. Such a step is no scene, and choosing it chooses the task.</summary>
    public WorldNode? OnlyTask(string id) => OnlyTask(World, id);

    internal static WorldNode? OnlyTask(WorldView world, string id) =>
        world.Find(id) is { Kind: NodeKind.PlanStep } && world.Children(id).Where(n => n.Kind == NodeKind.Task).Take(2).ToList() is [var only] ? only : null;

    /// <summary>The step a task is the only task of.</summary>
    public WorldNode? StepOfOnly(string id) => Parent(id) is { } step && OnlyTask(step.Id)?.Id == id ? step : null;

    /// <summary>
    /// The thing whose inside the selection is in: the nearest plan, plan step or task that holds something, at or
    /// above what is selected, passing over a step that holds exactly one task. An agent is none: its attempts hold
    /// nothing. A selected link counts as what its start sits inside, but for a wait on another plan's step, which
    /// counts as what the step that waits sits inside. Null at the top.
    /// </summary>
    public string? Scope => ScopeAt(SelectedLink is { } link ? Parent(AcrossPlans(link) ? link.To : link.From) : SelectedNode);

    private bool AcrossPlans(WorldLink link) => link.Kind == LinkKind.ComesBefore && Parent(link.From)?.Id != Parent(link.To)?.Id;

    /// <summary>Whether a thing has an inside to be shown: selecting it makes it the scope.</summary>
    public bool HoldsScene(string id) => World.Find(id) is { } node && ScopeAt(node) == id;

    private string? ScopeAt(WorldNode? node)
    {
        for (var steps = 0; node is not null && steps <= World.Nodes.Count; steps++, node = Parent(node.Id))
        {
            if (node.Kind is NodeKind.Plan or NodeKind.PlanStep or NodeKind.Task && World.Children(node.Id).Any() && OnlyTask(node.Id) is null)
            {
                return node.Id;
            }
        }

        return null;
    }

    /// <summary>
    /// Goes up one: selects what holds the scope, as far as that has a scope of its own, and otherwise nothing.
    /// Focus is left on what was come out of, and for a step's only task on the step, which stands for it outside.
    /// </summary>
    public void Leave()
    {
        if (Scope is not { } scope)
        {
            Clear();
            return;
        }

        // A step's only task with nothing inside is in the scene around its step, so that scene is where leaving it goes.
        var (from, above) = SelectedNode is { } at && at.Id != scope && StepOfOnly(at.Id) is not null
            ? (at.Id, scope)
            : (scope, ScopeAt(Parent(scope)));
        var focus = StepOfOnly(from)?.Id ?? from;
        if (above is not null)
        {
            Selected = above;
            Focus = focus;
            Changed?.Invoke();
        }
        else
        {
            ClearTo(focus);
        }
    }

    /// <summary>The way down to a node: its repository first and the node itself last. Empty for an id of nothing.</summary>
    public IReadOnlyList<WorldNode> PathTo(string id)
    {
        var path = new List<WorldNode>();
        for (var at = World.Find(id); at is not null; at = Parent(at.Id))
        {
            path.Insert(0, at);
        }

        return path;
    }

    /// <summary>
    /// Takes a newer world. A selection or a focus on a thing that has gone falls to the nearest thing it sat
    /// inside that is still there; a link that has gone leaves the node it started from selected.
    /// </summary>
    public void Show(WorldView world)
    {
        var before = World;
        World = world;
        if (Selected is { } selected && world.Find(selected) is null && world.FindLink(selected) is null)
        {
            Selected = Surviving(before.FindLink(selected)?.From ?? selected);
            Conversing = false;
        }

        Focus = Focus is { } focus ? Surviving(focus) : null;

        // A task that has become its step's only one is no longer drawn beside others: unless its scene is shown,
        // the focus goes to the step that stands for it.
        if (Focus is { } on && StepOfOnly(on) is { } over && OnlyTask(before, over.Id) is null && Scope != on)
        {
            Focus = over.Id;
        }

        // No walk outward is longer than the world it is in, whatever the world says sits inside what.
        string? Surviving(string? id)
        {
            for (var steps = 0; id is not null && world.Find(id) is null; steps++)
            {
                id = steps < before.Nodes.Count ? before.Find(id)?.Parent : null;
            }

            return id;
        }

        _opened.RemoveWhere(id => world.Find(id) is null);

        // What holds a plan that runs is opened once, when the plan is first seen, and may be closed after.
        foreach (var plan in world.Nodes.Where(n => n is { Kind: NodeKind.Plan, Live: true, Parent: not null }))
        {
            if (_plansSeen.Add(plan.Id))
            {
                _opened.Add(plan.Parent!);
            }
        }

        if (Repository is null || world.Find(Repository) is null)
        {
            Repository = Children(null).FirstOrDefault()?.Id;
        }

        Changed?.Invoke();
    }

    /// <summary>
    /// Selects a node or a link by id and puts focus on a selected node. A step that holds exactly one task selects the
    /// task; where that task has no inside to show, the focus is on the step. An id of nothing in the world selects nothing.
    /// </summary>
    public void Select(string? id) => Select(id, false);

    /// <summary>
    /// Whether the column shows the selected node's own conversation in place of its detail: set by pressing an
    /// agent's mark that may be talked to, cleared by any other selection.
    /// </summary>
    public bool Conversing { get; private set; }

    /// <summary>
    /// Selects a node that stands for an agent, a plan's owner or a Desk, and opens its conversation to write in
    /// where it may be talked to. Where it may not, this selects as <see cref="Select(string?)"/> does.
    /// </summary>
    public void Converse(string id) => Select(id, true);

    private void Select(string? id, bool conversing)
    {
        var node = id is null ? null : OnlyTask(id) ?? World.Find(id);
        Selected = node?.Id ?? (id is not null && World.FindLink(id) is not null ? id : null);
        Conversing = conversing && node is { MayBeTalkedTo: true } && node.Kind is NodeKind.Plan or NodeKind.Desk;
        if (node is not null)
        {
            Focus = HoldsScene(node.Id) ? node.Id : StepOfOnly(node.Id)?.Id ?? node.Id;
            Repository = RepositoryOf(node) ?? Repository;
        }

        Changed?.Invoke();
    }

    public void Clear() => Select(null);

    /// <summary>Selects nothing and puts focus on a node, so that nothing stays opened for the focus being in it.</summary>
    public void ClearTo(string? focus)
    {
        if (focus is not null && World.Find(focus) is not null)
        {
            Focus = focus;
        }

        Select(null);
    }

    /// <summary>Raised when the user asks to write to the listener: the bar takes the focus.</summary>
    public event Action? TalkAsked;

    public void Talk() => TalkAsked?.Invoke();

    /// <summary>Raised with a node's id when the user asks to be taken to it: a skin brings it into view.</summary>
    public event Action<string>? Wanted;

    /// <summary>Asks to be taken to a node, from outside any skin. Its repository becomes the current one.</summary>
    public void GoTo(string id)
    {
        if (World.Find(id) is { } node)
        {
            Repository = RepositoryOf(node) ?? Repository;
            Changed?.Invoke();
            Wanted?.Invoke(id);
        }
    }

    /// <summary>The skin says which repository the user is looking at.</summary>
    public void LookAt(string repository)
    {
        if (repository != Repository && World.Find(repository) is { Kind: NodeKind.Repository })
        {
            Repository = repository;
            Changed?.Invoke();
        }
    }

    public void Open(string id, bool open = true)
    {
        if (World.Find(id) is not null && (open ? _opened.Add(id) : _opened.Remove(id)))
        {
            Changed?.Invoke();
        }
    }

    /// <summary>
    /// Whether a node's children are to be shown: it was opened, it is selected, or the selection or the focus
    /// is somewhere inside it. A selected link counts as inside the node it starts from.
    /// </summary>
    public bool IsOpened(string id) =>
        _opened.Contains(id) || Selected == id || Inside(SelectedNode, id) || Inside(Focus is { } focus ? World.Find(focus) : null, id)
        || (SelectedLink is { } link && (link.From == id || Inside(World.Find(link.From), id)));

    /// <summary>
    /// Moves focus one step. With no focus yet it lands on the selected node, or else on the first repository.
    /// False when there is nowhere to go that way.
    /// </summary>
    public bool Move(FocusMove move)
    {
        var from = Focus is { } id ? World.Find(id) : null;
        WorldNode? to;
        if (from is null)
        {
            to = SelectedNode ?? Children(null).FirstOrDefault();
        }
        else
        {
            var siblings = Siblings(from.Id);
            var at = IndexOf(siblings, from.Id);
            to = move switch
            {
                FocusMove.Next => at + 1 < siblings.Count ? siblings[at + 1] : null,
                FocusMove.Previous => at > 0 ? siblings[at - 1] : null,
                FocusMove.In => Children(from.Id).FirstOrDefault(),
                _ => Parent(from.Id),
            };
        }

        if (to is null)
        {
            return false;
        }

        Focus = to.Id;
        Repository = RepositoryOf(to) ?? Repository;
        Changed?.Invoke();
        return true;
    }

    /// <summary>
    /// What a key does in any skin: arrows move between neighbours, Enter goes in or, where there is nothing
    /// inside, selects; Space selects; Escape clears a selection and otherwise comes out. False for any other key.
    /// </summary>
    public bool Press(string key)
    {
        switch (key)
        {
            case "ArrowRight" or "ArrowDown":
                Move(FocusMove.Next);
                return true;
            case "ArrowLeft" or "ArrowUp":
                Move(FocusMove.Previous);
                return true;
            case "Enter" when Focus is { } at && (Children(at).Count == 0 || OnlyTask(at) is not null):
                Select(at);
                return true;
            case "Enter":
                Move(FocusMove.In);
                return true;
            case " " when Focus is { } at:
                Select(at);
                return true;
            case "Escape" when Selected is not null:
                Clear();
                return true;
            case "Escape":
                Move(FocusMove.Out);
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// What sits directly inside a node; null gives the repositories. A repository's Desk comes first, then its
    /// boards, then tasks that wait on the human, other live tasks and finished ones. A task's parts keep the
    /// workflow's order, with its boards after them. Within each of those the world's own order is kept.
    /// </summary>
    public IReadOnlyList<WorldNode> Children(string? id) => [.. World.Children(id).OrderBy(Rank)];

    /// <summary>A node and the others inside the same thing, in the order of <see cref="Children"/>.</summary>
    public IReadOnlyList<WorldNode> Siblings(string id) => World.Find(id) is { } node ? Children(node.Parent) : [];

    public WorldNode? Parent(string id) => World.Find(id)?.Parent is { } parent ? World.Find(parent) : null;

    /// <summary>A node's kind, label and state as they are to be read aloud.</summary>
    public static string SpokenName(WorldNode node) => SpokenName(node, null);

    /// <summary>
    /// As <see cref="SpokenName(WorldNode)"/>, but a Desk is read as "Desk of" the repository's label in the world,
    /// or its key when the world does not know the repository.
    /// </summary>
    public static string SpokenName(WorldNode node, WorldView? world)
    {
        var name = SpokenTitle(node, world);
        if (node.Kind == NodeKind.Repository)
        {
            return node.State == NodeState.Failed ? $"{name}, folder missing" : name;
        }

        name = $"{name}, {StateName(node)}";
        if (node.WaitingFor is { Length: > 0 } waitingFor)
        {
            name += $", {waitingFor}";
        }

        if (node.WaitsOnHuman && node.State != NodeState.AwaitingHuman)
        {
            name += ", waiting on you";
        }

        // An idle or declined node's state says nothing of this.
        if (node.Stalled && StateName(node) != "stalled")
        {
            name += ", stalled";
        }

        if (node.WaitsInside)
        {
            name += $", {WaitingInside}";
        }

        return node.Problem is null ? name : $"{name}, has a problem";
    }

    /// <summary>A node's kind and label alone, for a heading whose state is said beside it.</summary>
    public static string SpokenTitle(WorldNode node, WorldView? world) => node.Kind == NodeKind.Desk
        ? $"{KindName(node.Kind)} of {DeskRepositoryName(node, world)}".TrimEnd()
        : node.Kind == NodeKind.Merge ? $"Merge {node.Role}".TrimEnd()
        : $"{KindName(node.Kind)} {node.Label}".TrimEnd();

    private static string DeskRepositoryName(WorldNode desk, WorldView? world)
    {
        var key = desk.Repository ?? "";
        return world?.Find(key) is { Kind: NodeKind.Repository } found && found.Label.Length > 0 ? found.Label : key;
    }

    /// <summary>A node as it is to be read aloud, in this session's world.</summary>
    public string SpokenNameOf(WorldNode node) => SpokenName(node, World);

    /// <summary>A link as it is to be read aloud: its two ends by label, what joins them and its state.</summary>
    public string SpokenName(WorldLink link)
    {
        var verb = link.Kind switch
        {
            LinkKind.HandsOverTo => "hands over to",
            LinkKind.Reviews => "reviews",
            LinkKind.SendsBack => "sends work back to",
            LinkKind.TalksTo => "talks to",
            LinkKind.ComesBefore => "comes before",
            LinkKind.Holds => "holds",
            _ => "spawned",
        };
        var count = link is { Kind: LinkKind.SendsBack, Limit: { } limit } ? $", {link.Count} of {limit}" : "";
        return $"{End(link.From)} {verb} {End(link.To)}{count}, {StateName(link.State)}";

        string End(string id) => World.Find(id)?.Label ?? id;
    }

    /// <summary>What is said beside the state of a plan or a step where <see cref="WorldNode.WaitsInside"/> is set.</summary>
    public const string WaitingInside = "waiting inside";

    public static string KindName(NodeKind kind) => kind == NodeKind.PlanStep ? "Step" : kind.ToString();

    public static string KindName(LinkKind kind) => kind switch
    {
        LinkKind.HandsOverTo => "Hands over",
        LinkKind.Reviews => "Reviews",
        LinkKind.SendsBack => "Sends back",
        LinkKind.TalksTo => "Talks to",
        LinkKind.ComesBefore => "Comes before",
        LinkKind.Holds => "Holds",
        _ => "Spawned",
    };

    public static string StateName(WorldNode node) => node.GivenUp ? "declined"
        : Idle(node) ? "idle"
        : node.Stalled ? "stalled"
        : node is { Kind: NodeKind.PlanStep, WaitsOnHuman: true, PlanStepState: not PlanStepState.AtGate } ? "waiting on you"
        : node is { Kind: NodeKind.PlanStep, Next: { } next } ? Lower(next)
        : node is { Kind: NodeKind.PlanStep, PlanStepState: { } step } ? StepStateName(step)
        : node is { Kind: NodeKind.Plan, Checking: true } ? "checking"
        : node is { Kind: NodeKind.Plan, Landed: true } ? "landed"
        : node.Kind == NodeKind.Plan ? PlanStateName(node.State)
        : StateName(node.State);

    private static string Lower(string said) => char.ToLowerInvariant(said[0]) + said[1..];

    /// <summary>Where a step of a plan stands, as text.</summary>
    public static string StepStateName(PlanStepState state) => state switch
    {
        PlanStepState.AtGate => "at a gate",
        PlanStepState.Held => "held by a gate",
        _ => state.ToString().ToLowerInvariant(),
    };

    private static string PlanStateName(NodeState state) => state switch
    {
        NodeState.Passed => "finished",
        NodeState.Failed => "declined",
        NodeState.Running => "running",
        NodeState.AwaitingHuman => "not approved",
        _ => "approved",
    };

    /// <summary>A Desk with nothing to do: it has no state worth a badge.</summary>
    public static bool Idle(WorldNode node) => node is { Kind: NodeKind.Desk, State: NodeState.Waiting };

    public static string StateName(LinkState state) => state switch
    {
        LinkState.Live => "running",
        LinkState.Waiting => "not started",
        _ => state.ToString().ToLowerInvariant(),
    };

    public static string StateName(NodeState state) => state switch
    {
        NodeState.AwaitingHuman => "waiting on you",
        NodeState.Waiting => "not started",
        _ => state.ToString().ToLowerInvariant(),
    };

    private bool Inside(WorldNode? node, string id)
    {
        for (var parent = node?.Parent; parent is not null; parent = World.Find(parent)?.Parent)
        {
            if (parent == id)
            {
                return true;
            }
        }

        return false;
    }

    private static string? RepositoryOf(WorldNode node) => node.Kind == NodeKind.Repository ? node.Id : node.Repository;

    private static int IndexOf(IReadOnlyList<WorldNode> nodes, string id)
    {
        for (var i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    private static int Rank(WorldNode node) => node.Kind switch
    {
        NodeKind.Desk => 0,
        NodeKind.Board when node.Parent == node.Repository => 1,
        NodeKind.Task => node.WaitsOnHuman ? 2 : node.Stalled ? 3 : node.Live ? 4 : 5,
        NodeKind.Board => 6,
        _ => 0,
    };
}
