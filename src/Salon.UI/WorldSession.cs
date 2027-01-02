using Salon.Core;

namespace Salon.UI;

public enum FocusMove
{
    Next,
    Previous,
    In,
    Out,
}

/// <summary>The groups the list shows sibling plans in, in the order shown.</summary>
public enum PlanGroup
{
    Attention,
    Active,
    History,
}

/// <summary>
/// What one person is doing with the world, whatever draws it: what is selected, what has focus, what is opened
/// out and which repository they are at. Movement goes by what sits inside what, never by where a thing is drawn.
/// </summary>
public sealed class WorldSession
{
    private readonly HashSet<string> _opened = new(StringComparer.Ordinal);
    private readonly HashSet<string> _plansSeen = new(StringComparer.Ordinal);
    private readonly HashSet<string> _history = new(StringComparer.Ordinal);
    // What the reader closed in the list, which a selection or focus inside must not reopen. The plane reads neither.
    private readonly HashSet<string> _folded = new(StringComparer.Ordinal);
    private readonly HashSet<string> _historyFolded = new(StringComparer.Ordinal);
    private string? _focus;

    public WorldSession() => Questions = new(this);

    public QuestionDrafts Questions { get; }

    /// <summary>
    /// What the person has changed in the Desk's drafts, by the key the browser's storage holds it under. It carries an edit over
    /// a change of selection, as the storage carries it over a reload.
    /// </summary>
    public Dictionary<string, string> DraftEdits { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// The words of drafts that were edited and then sent or dismissed, by the same key. None is a kept edit: it is only
    /// what the ended item shows until the page is left, however often it is drawn anew.
    /// </summary>
    public Dictionary<string, string> EndedDraftTexts { get; } = new(StringComparer.Ordinal);

    /// <summary>The id of a draft whose text is to have the focus once it is drawn; set when the option that made it live is taken.</summary>
    public string? DraftToFocus { get; set; }

    public WorldView World { get; private set; } = WorldView.Empty;

    public ViewMemory Views { get; } = new();

    /// <summary>The id of the selected node or link.</summary>
    public string? Selected { get; private set; }

    /// <summary>
    /// Whether the column is open over the selection. Only a window too narrow to show the column beside the skin
    /// goes by it, and with nothing selected it means nothing.
    /// </summary>
    public bool ColumnOpen { get; private set; }

    /// <summary>The id of the node the keyboard is on.</summary>
    public string? Focus
    {
        get => _focus;
        private set => (_focus, OnHistory) = (value, null);
    }

    // The node whose heading of finished plans the list's keyboard is on. Focus is then that node, so that any other
    // skin has a node to stand on.
    private string? OnHistory { get; set; }

    /// <summary>
    /// The list's row the keyboard is on: a node's, or the heading of the finished plans inside it. Where the reader
    /// had folded those over the focus it is the heading, and <see cref="Focus"/> stays where it was for any other skin.
    /// </summary>
    public (string Id, bool Heading)? ListRow
    {
        get
        {
            if (Focus is not { } focus)
            {
                return null;
            }

            (string Id, bool Heading) row = (focus, OnHistory is not null);
            var at = World.Find(focus);

            // A list has no row for follow-ups where there are none: it stands on the Desk beside them, or on the
            // repository where the Desk is all it shows there, so that the arrows still lead somewhere.
            if (at is { Kind: NodeKind.FollowUps, Parent: { } repository } && !World.Children(focus).Any())
            {
                var desk = !_folded.Contains(repository) && Listed(repository) is [{ Kind: NodeKind.Desk } first, _, ..] ? first.Id : null;
                row = (desk ?? repository, false);
            }

            for (var steps = 0; at is not null && steps <= World.Nodes.Count; steps++, at = Parent(at.Id))
            {
                if (GroupOf(at) == PlanGroup.History && at.Parent is { } holder && _historyFolded.Contains(holder))
                {
                    row = (holder, true);
                }
            }

            return row;
        }
    }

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
    public WorldNode? Listener => Pointed ?? Unpointed;

    /// <summary>As <see cref="Listener"/> with no pointing: who <see cref="Talk"/> opens the chat of, so who a button that calls it names.</summary>
    public WorldNode? Unpointed => Held ?? Own;

    /// <summary>Whether the window is narrow, where opening an agent's chat selects nothing. False until the page has said.</summary>
    public bool Narrow { get; private set; }

    public void SetNarrow(bool narrow)
    {
        if (narrow != Narrow)
        {
            Narrow = narrow;
            Changed?.Invoke();
        }
    }

    private (string Node, string? Selected, string? Repository)? _pointed;

    /// <summary>
    /// The agent the bar is pointed at apart from the selection. It ends where the selection or the repository changes,
    /// by <see cref="TurnBack"/>, <see cref="Unpoint"/>, <see cref="Talk"/> or a new hold. It never stands with a hold.
    /// </summary>
    public WorldNode? Pointed => _pointed is { } pointed && World.Find(pointed.Node) is { MayBeTalkedTo: true } node ? node : null;

    /// <summary>Points the bar at an agent, ends a hold and asks the bar to open. The selection and the column stay.</summary>
    public void Point(string id)
    {
        if (World.Find(id) is not { MayBeTalkedTo: true })
        {
            return;
        }

        _held = null;
        _pointed = (id, Selected, Repository);
        Changed?.Invoke();
        TalkAsked?.Invoke();
    }

    /// <summary>The item of an agent's conversation the user asked to see, until the bar has shown it.</summary>
    public (string Agent, string Item)? ItemAsked { get; private set; }

    /// <summary>Points the bar at an agent and asks it to show an item. An agent that may not be talked to is selected instead.</summary>
    public void ShowItem(string agent, string item)
    {
        if (World.Find(agent) is not { MayBeTalkedTo: true })
        {
            Select(agent);
            return;
        }

        ItemAsked = (agent, item);
        Point(agent);
    }

    public void ItemShown() => ItemAsked = null;

    public void Unpoint()
    {
        if (_pointed is not null)
        {
            _pointed = null;
            Changed?.Invoke();
        }
    }

    /// <summary>Turns the bar back to the selection's own listener, from a hold or a pointing.</summary>
    public void TurnBack()
    {
        ReleaseHold();
        Unpoint();
    }

    /// <summary>Who is talked to as <see cref="Listener"/> says, with no hold on the Desk and no pointing.</summary>
    public WorldNode? Own
    {
        get
        {
            for (var at = SelectedLink is { } link ? World.Find(link.From) : Subject; at is not null; at = Parent(at.Id))
            {
                var near = at switch
                {
                    { MayBeTalkedTo: true } => at,
                    // A board is spoken to only where it is chosen: a message to a task is for its agent.
                    { Kind: NodeKind.Task } => Children(at.Id).FirstOrDefault(n => n.MayBeTalkedTo && n.Kind != NodeKind.Board),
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

    private (string Desk, string? Selected, string? Repository)? _held;

    /// <summary>
    /// The Desk the bar is held on after a question was sent, whatever is selected. It ends where the selection or the
    /// repository changes, by <see cref="ReleaseHold"/>, or where a new question is asked for.
    /// </summary>
    public WorldNode? Held => _held is { } held && World.Find(held.Desk) is { MayBeTalkedTo: true } desk ? desk : null;

    private readonly Dictionary<string, string> _heldText = [];

    /// <summary>
    /// What was typed to the Desk the bar is held on and not sent; empty where none is held. Each Desk keeps its own: it
    /// stays for the next hold on that Desk, and is never in the ordinary draft or another Desk's.
    /// </summary>
    public string HeldText
    {
        get => _held is { } held ? _heldText.GetValueOrDefault(held.Desk, "") : "";
        set
        {
            if (_held is { } held)
            {
                Keep(held.Desk, value);
            }
        }
    }

    /// <summary>Keeps words for a Desk's next hold, as when a line sent while held comes back after the hold ended.</summary>
    public void Keep(string desk, string text)
    {
        if (text.Length == 0)
        {
            _heldText.Remove(desk);
        }
        else
        {
            _heldText[desk] = text;
        }
    }

    /// <summary>The words kept, by the Desk they were typed to.</summary>
    public IReadOnlyDictionary<string, string> HeldWords => _heldText;

    /// <summary>The words kept for a Desk's next hold.</summary>
    public string KeptFor(string desk) => _heldText.GetValueOrDefault(desk, "");

    /// <summary>Holds the bar on a repository's Desk, with the selection as it is. Nothing is held where the Desk may not be talked to.</summary>
    public void HoldOnDesk(string repository)
    {
        var desk = WorldView.DeskNodeId(repository);
        if (World.Find(desk) is not { MayBeTalkedTo: true })
        {
            return;
        }

        _held = (desk, Selected, Repository);
        _pointed = null;
        Changed?.Invoke();
    }

    /// <summary>Turns the bar back to the selection's own listener.</summary>
    public void ReleaseHold()
    {
        if (_held is not null)
        {
            _held = null;
            Changed?.Invoke();
        }
    }

    // Any change of selection or of repository ends the hold and the pointing.
    private void EndHoldIfMoved()
    {
        if (_held is { } held && (held.Selected != Selected || held.Repository != Repository))
        {
            _held = null;
        }

        if (_pointed is { } pointed && (pointed.Selected != Selected || pointed.Repository != Repository))
        {
            _pointed = null;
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
            Tell();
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
        var heading = OnHistory;
        World = world;
        if (Selected is { } selected && world.Find(selected) is null && world.FindLink(selected) is null)
        {
            Selected = Surviving(before.FindLink(selected)?.From ?? selected);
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

        OnHistory = heading is not null && Focus == heading && Children(heading).Any(n => GroupOf(n) == PlanGroup.History) ? heading : null;

        _opened.RemoveWhere(id => world.Find(id) is null);
        _history.RemoveWhere(id => world.Find(id) is null);
        _folded.RemoveWhere(id => world.Find(id) is null);
        _historyFolded.RemoveWhere(id => world.Find(id) is null);

        // What holds a plan is opened once, when the plan is first seen, and may be closed after.
        foreach (var plan in world.Nodes.Where(n => n is { Kind: NodeKind.Plan or NodeKind.FollowUp, Parent: not null }))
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

        Tell();
    }

    /// <summary>
    /// Selects a node or a link by id, opens the column over it, also where it was selected already, and puts focus on
    /// a selected node. A step that holds exactly one task selects the task; where that task has no inside to show, the
    /// focus is on the step. An id of nothing in the world selects nothing.
    /// </summary>
    public void Select(string? id) => Select(id, open: true);

    /// <summary>As <see cref="Select(string?)"/>, with the column open or closed as the caller has it, as an address says.</summary>
    public void Select(string? id, bool open)
    {
        Choose(id);
        ColumnOpen = open;
        Tell();
    }

    /// <summary>
    /// As <see cref="Select(string?)"/>, but leaves the column closed, so that the skin stays in view. It is opened only
    /// over what waits on the person and has no inside for the skin to show.
    /// </summary>
    public void SelectInPlace(string id)
    {
        Choose(id);
        ColumnOpen = SelectedNode is { WaitsOnHuman: true } node && !HoldsScene(node.Id);
        Tell();
    }

    /// <summary>Closes the column and keeps the selection.</summary>
    public void CloseColumn()
    {
        if (ColumnOpen)
        {
            ColumnOpen = false;
            Changed?.Invoke();
        }
    }

    // Selects, and leaves the column as it was.
    private void Choose(string? id)
    {
        var node = id is null ? null : OnlyTask(id) ?? World.Find(id);
        Selected = node?.Id ?? (id is not null && World.FindLink(id) is not null ? id : null);
        if (node is not null)
        {
            Focus = HoldsScene(node.Id) ? node.Id : StepOfOnly(node.Id)?.Id ?? node.Id;
            Repository = RepositoryOf(node) ?? Repository;
        }

        Reveal();
    }

    // A selection made anew opens the way to its row in the list, through whatever had been folded.
    private void Reveal()
    {
        // A link's row is inside the node it starts from, so that node is opened too.
        var at = SelectedLink is { } link ? World.Find(link.From) : SelectedNode;
        if (at is not null && SelectedLink is not null)
        {
            _folded.Remove(at.Id);
        }

        for (var steps = 0; at is not null && steps <= World.Nodes.Count; steps++, at = Parent(at.Id))
        {
            if (at.Parent is not { } holder)
            {
                continue;
            }

            _folded.Remove(holder);
            if (GroupOf(at) == PlanGroup.History)
            {
                _historyFolded.Remove(holder);
                _history.Add(holder);
            }
        }
    }

    /// <summary>Selects nothing, and leaves <see cref="ColumnOpen"/> as it was.</summary>
    public void Clear()
    {
        Choose(null);
        Tell();
    }

    /// <summary>As <see cref="Clear"/>, and puts focus on a node, so that nothing stays opened for the focus being in it.</summary>
    public void ClearTo(string? focus)
    {
        if (focus is not null && World.Find(focus) is not null)
        {
            Focus = focus;
        }

        Clear();
    }

    /// <summary>Raised when the user asks to write to the listener: the bar takes the focus.</summary>
    public event Action? TalkAsked;

    public void Talk()
    {
        Unpoint();
        TalkAsked?.Invoke();
    }

    /// <summary>
    /// Selects the node of an agent, a plan's owner or a Desk, and where it may be talked to, opens its column, points
    /// the bar at it and asks the bar to open. On a narrow window it does as <see cref="Point"/> instead. Where it may
    /// not be talked to, this only selects, as <see cref="SelectInPlace"/> does.
    /// </summary>
    public void SelectToTalk(string id)
    {
        if (World.Find(id) is not { MayBeTalkedTo: true, Kind: NodeKind.Plan or NodeKind.Desk or NodeKind.Specialist or NodeKind.Board })
        {
            SelectInPlace(id);
        }
        else if (Narrow)
        {
            Point(id);
        }
        else
        {
            Select(id);
            Talk();
        }
    }

    /// <summary>Raised with a node's id when the user asks to be taken to it: a skin brings it into view.</summary>
    public event Action<string>? Wanted;

    /// <summary>Asks to be taken to a node, from outside any skin. Its repository becomes the current one.</summary>
    public void GoTo(string id)
    {
        if (World.Find(id) is { } node)
        {
            Repository = RepositoryOf(node) ?? Repository;
            EndHoldIfMoved();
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
            EndHoldIfMoved();
            Changed?.Invoke();
        }
    }

    /// <summary>The reader opens or closes a row of the list. Closing holds although the selection is inside.</summary>
    public void Open(string id, bool open = true)
    {
        if (World.Find(id) is null)
        {
            return;
        }

        var changed = open
            ? _opened.Add(id) | _folded.Remove(id)
            : _opened.Remove(id) | _folded.Add(id);
        // The keyboard does not stay on a row that is folded away.
        if (!open && Focus is { } focus && (OnHistory == id || Inside(World.Find(focus), id)))
        {
            Focus = id;
        }

        if (changed)
        {
            Changed?.Invoke();
        }
    }

    /// <summary>Whether the list shows a node's children: as <see cref="IsOpened"/>, unless the reader closed it.</summary>
    public bool IsListOpen(string id) => !_folded.Contains(id) && IsOpened(id);

    /// <summary>
    /// Whether a node's children are to be shown: it was opened, it is selected, or the selection or the focus
    /// is somewhere inside it. A selected link counts as inside the node it starts from.
    /// </summary>
    public bool IsOpened(string id) =>
        _opened.Contains(id) || Selected == id || OnHistory == id || Inside(SelectedNode, id) || Inside(Focus is { } focus ? World.Find(focus) : null, id)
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
        Tell();
        return true;
    }

    /// <summary>Puts the focus on a node, the selection left as it is: for a skin that steps off a control of its own.</summary>
    public void FocusOn(string id)
    {
        if (World.Find(id) is not { } to)
        {
            return;
        }

        Focus = id;
        Repository = RepositoryOf(to) ?? Repository;
        Tell();
    }

    /// <summary>The group a plan is listed in: null for what is no plan. A plan that asks for something is never history.</summary>
    public PlanGroup? GroupOf(WorldNode node) => node.Kind != NodeKind.Plan ? null
        : NeedsAttention(node) ? PlanGroup.Attention
        : UnderWay(node) ? PlanGroup.Active
        : PlanGroup.History;

    /// <summary>Whether a plan is under way: one the plane keeps, ended or not, by <see cref="WorldView.Stays"/>.</summary>
    public bool UnderWay(WorldNode plan) => World.Stays(plan);

    /// <summary>Whether a task or a step anywhere inside a node has stalled.</summary>
    public bool StalledInside(WorldNode node) => World.Children(node.Id).Any(n => n.Stalled || StalledInside(n));

    private bool NeedsAttention(WorldNode node) =>
        node.WaitsOnHuman || node.WaitsInside || node.Stalled || World.Children(node.Id).Any(NeedsAttention);

    /// <summary>As <see cref="Children"/>, in the order the list shows them: sibling plans by their group.</summary>
    public IReadOnlyList<WorldNode> Listed(string? id) =>
        // A list has no row for follow-ups where there are none.
        [.. Children(id).Where(n => n.Kind != NodeKind.FollowUps || World.Children(n.Id).Any()).OrderBy(n => GroupOf(n))];

    public bool HistoryShown(string id) => _history.Contains(id);

    /// <summary>Folds or unfolds the finished plans inside a node, and puts the list's keyboard on their heading.</summary>
    public void ToggleHistory(string id)
    {
        if (World.Find(id) is not { } node)
        {
            return;
        }

        if (_history.Remove(id))
        {
            _historyFolded.Add(id);
        }
        else
        {
            _historyFolded.Remove(id);
            _history.Add(id);
        }

        Focus = id;
        OnHistory = id;
        Repository = RepositoryOf(node) ?? Repository;
        Tell();
    }

    /// <summary>
    /// What a key does in the list: as <see cref="Press"/>, but movement goes by the rows as shown, the heading of
    /// the finished plans among them, and Enter or Space on that heading folds or unfolds them.
    /// </summary>
    public bool PressListed(string key)
    {
        // The list's keys go from the row it shows the keyboard on.
        if (ListRow is { } shown && (shown.Heading || shown.Id != Focus))
        {
            (Focus, OnHistory) = (shown.Id, shown.Heading ? shown.Id : null);
        }

        switch (key)
        {
            case "ArrowRight" or "ArrowDown":
                MoveListed(FocusMove.Next);
                return true;
            case "ArrowLeft" or "ArrowUp":
                MoveListed(FocusMove.Previous);
                return true;
            case "Enter" or " " when OnHistory is { } heading:
                ToggleHistory(heading);
                return true;
            case "Enter" when Focus is { } at && (Children(at).Count == 0 || OnlyTask(at) is not null):
                Select(at);
                return true;
            case "Enter":
                if (Focus is { } into)
                {
                    _folded.Remove(into);
                }

                MoveListed(FocusMove.In);
                return true;
            case "Escape" when Selected is null:
                MoveListed(FocusMove.Out);
                return true;
            default:
                return Press(key);
        }
    }

    private void MoveListed(FocusMove move)
    {
        if (Focus is not { } focus || World.Find(focus) is not { } from)
        {
            Move(move);
            return;
        }

        (string Id, bool Heading) here = (focus, OnHistory is not null);
        var siblings = Rows(here.Heading ? focus : from.Parent);
        var at = siblings.IndexOf(here);
        (string Id, bool Heading)? to = move switch
        {
            FocusMove.Next => at >= 0 && at + 1 < siblings.Count ? siblings[at + 1] : null,
            FocusMove.Previous => at > 0 ? siblings[at - 1] : null,
            FocusMove.In => !here.Heading && Rows(focus) is [var first, ..] ? first : null,
            _ => here.Heading ? (focus, false) : from.Parent is { } parent ? (parent, false) : null,
        };
        if (to is not { } row || World.Find(row.Id) is not { } node)
        {
            return;
        }

        Focus = row.Id;
        OnHistory = row.Heading ? row.Id : null;
        Repository = RepositoryOf(node) ?? Repository;
        Tell();
    }

    /// <summary>The rows shown directly inside a node, from the top. The heading of its finished plans goes by the node's own id.</summary>
    private List<(string Id, bool Heading)> Rows(string? id)
    {
        var rows = new List<(string Id, bool Heading)>();
        var headed = false;
        foreach (var node in Listed(id))
        {
            if (GroupOf(node) == PlanGroup.History && id is not null)
            {
                if (!headed)
                {
                    rows.Add((id, true));
                    headed = true;
                }

                if (!HistoryShown(id))
                {
                    continue;
                }
            }

            rows.Add((node.Id, false));
        }

        return rows;
    }

    // A row that has the keyboard is not folded away beneath it, as when its plan finishes, unless the reader had
    // folded the finished plans.
    private void Tell()
    {
        EndHoldIfMoved();
        var at = Focus is { } focus ? World.Find(focus) : null;
        for (var steps = 0; at is not null && steps <= World.Nodes.Count; steps++, at = Parent(at.Id))
        {
            if (GroupOf(at) == PlanGroup.History && at.Parent is { } holder && !_historyFolded.Contains(holder))
            {
                _history.Add(holder);
            }
        }

        Changed?.Invoke();
    }

    /// <summary>
    /// What a key does in any skin: arrows move between neighbours, Enter goes in or, where there is nothing
    /// inside, selects; Space selects; Escape clears a selection and otherwise comes out. False for any other key.
    /// </summary>
    public bool Press(string key) => Press(key, Select);

    /// <summary><see cref="Press(string)"/> for the plane, whose keys select as <see cref="SelectInPlace"/> does.</summary>
    public bool PressInPlace(string key) => Press(key, SelectInPlace);

    private bool Press(string key, Action<string> select)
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
                select(at);
                return true;
            case "Enter":
                Move(FocusMove.In);
                return true;
            case " " when Focus is { } at:
                select(at);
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
    /// boards, its follow-ups, tasks that wait on the human, the other live ones (stalled, running, waiting,
    /// paused) and finished ones. Follow-ups are
    /// ready, then not yet due, then failed. A task's parts keep the workflow's order, with its boards after
    /// them. Within each of those the world's own order is kept.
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
        if (node.Kind == NodeKind.FollowUps)
        {
            return name;
        }

        if (node.Kind == NodeKind.Repository)
        {
            return node.State == NodeState.Failed ? $"{name}, folder missing"
                : node.State is NodeState.Paused or NodeState.Pausing ? $"{name}, {StateName(node.State)}"
                : name;
        }

        var state = StateWithCause(node);
        name = $"{name}, {state}";
        // At a gate or escalated it keeps that state, and is paused beside it.
        if (node.PausedBy is not null && node.State is not (NodeState.Paused or NodeState.Pausing))
        {
            name += ", paused";
        }

        if (BesideState(node) is { } waitingFor)
        {
            name += $", {waitingFor}";
        }

        var onPerson = StateName(NodeState.AwaitingHuman);
        if (node.WaitsOnHuman && node.State != NodeState.AwaitingHuman && state != onPerson)
        {
            name += $", {onPerson}";
        }

        // An idle or declined node's state says nothing of this.
        if (node.Stalled && StateName(node) != "stalled")
        {
            name += ", stalled";
        }

        if (SaysWaitingInside(node))
        {
            name += $", {WaitingInside}";
        }

        if (node.WaitsOnTasks.Count > 0)
        {
            name += $", waits on {string.Join(", ", node.WaitsOnTasks)}";
        }

        return node.Problem is null ? name : $"{name}, has a problem";
    }

    /// <summary>A node's kind and label alone, for a heading whose state is said beside it.</summary>
    public static string SpokenTitle(WorldNode node, WorldView? world) => node.Kind == NodeKind.Desk
        ? $"{KindName(node.Kind)} of {DeskRepositoryName(node, world)}".TrimEnd()
        : node.Kind == NodeKind.Merge ? $"Merge {node.Role}".TrimEnd()
        : node.Kind == NodeKind.FollowUps ? KindName(node.Kind)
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

    /// <summary>Whether <see cref="WaitingInside"/> is said: not beside "waiting on you", which says the person is waited for.</summary>
    public static bool SaysWaitingInside(WorldNode node) => node.WaitsInside && StateName(node) != StateName(NodeState.AwaitingHuman);

    public static string KindName(NodeKind kind) => kind switch
    {
        NodeKind.PlanStep => "Step",
        NodeKind.FollowUp => "Follow-up",
        NodeKind.FollowUps => "Follow-ups",
        _ => kind.ToString(),
    };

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
        : node.FollowUp is { State: FollowUpState.NotYetDue } ? "not yet due"
        : node.FollowUp is { } left ? left.State == FollowUpState.Failed ? "failed" : left.Said is { } said ? Lower(said) : "ready"
        : node.State is NodeState.Paused or NodeState.Pausing ? StateName(node.State)
        : node.Kind == NodeKind.Specialist ? SpecialistStateName(node)
        : Idle(node) ? "idle"
        : node.Stalled ? "stalled"
        : node.WaitsToMerge ? StateName(NodeState.Quiet)
        // A failed step says so also once its escalation waits on the person, which a badge says beside it.
        : node is { Kind: NodeKind.PlanStep, PlanStepState: PlanStepState.Failed } ? StepStateName(PlanStepState.Failed)
        : node is { Kind: NodeKind.PlanStep, WaitsOnHuman: true, PlanStepState: not PlanStepState.AtGate } ? "waiting on you"
        // A step that is quiet or waits on the person says so, and what is under way says "at a gate" or "running".
        : node is { Kind: NodeKind.PlanStep, State: NodeState.Quiet } ? StateName(node.State)
        : node is { Kind: NodeKind.PlanStep, State: NodeState.AwaitingHuman, PlanStepState: not PlanStepState.AtGate } ? StateName(node.State)
        : node is { Kind: NodeKind.PlanStep, Next: { } next } ? Lower(next)
        : node is { Kind: NodeKind.PlanStep, PlanStepState: { } step } ? StepStateName(step)
        : node is { Kind: NodeKind.Plan, Checking: true, State: NodeState.Running } ? "checking"
        : node is { Kind: NodeKind.Plan, Landed: true } ? "landed"
        : node.Kind == NodeKind.Plan ? PlanStateName(node)
        : StateName(node.State);

    /// <summary><see cref="StateName(WorldNode)"/>, and what a quiet one waits on.</summary>
    public static string StateWithCause(WorldNode node) => StateName(node) is var state && state == StateName(NodeState.Quiet)
        // A node that is not quiet may keep the cause it had, as a plan turned to "waiting on you" does.
        ? Quiet(node.WaitsToMerge ? WaitCause.MergeTurn : node.State == NodeState.Quiet ? node.Cause : null)
        : state;

    /// <summary>
    /// <see cref="StateWithCause"/> as a badge above a step's panel says it: without resources as the cause where a line of
    /// the panel says that the step waits for them.
    /// </summary>
    public static string HeadStateWithCause(WorldNode node, bool causeShown) =>
        StateWithCause(node) is var said && causeShown && said == Quiet(WaitCause.Resources) ? StateName(NodeState.Quiet) : said;

    /// <summary>The quiet state's word with what is waited on, or the word alone where nothing says.</summary>
    public static string Quiet(WaitCause? cause) => cause switch
    {
        WaitCause.ChecksTurn => "a check's turn",
        WaitCause.ChecksDue => "checks due",
        WaitCause.Owner => "the owner",
        WaitCause.Specialist => "a Specialist",
        WaitCause.Desk => "the Desk",
        WaitCause.OwnerBrief => "the owner's brief",
        WaitCause.FreePlace => "a free place",
        WaitCause.UsageLimit => "usage limit",
        WaitCause.Fork => "a fork",
        WaitCause.Plan => "another plan",
        WaitCause.Task => "a task",
        WaitCause.MergeTurn => "a turn to merge",
        WaitCause.StalledTask => "a stalled task",
        WaitCause.PausedTask => "a paused task",
        WaitCause.Resources => "resources",
        WaitCause.PlaceToStart => "a place to start",
        _ => null,
    } is { } on ? $"{StateName(NodeState.Quiet)}: {on}" : StateName(NodeState.Quiet);

    /// <summary>The hint on the state of a quiet plan: what it waits on by name, and when a limit resets.</summary>
    public static string? WaitHint(WorldNode node) => node.State == NodeState.Quiet && node.Wait is { } wait ? Format.Cause(wait) : null;

    /// <summary>What <see cref="WorldNode.WaitingFor"/> adds to the state; null where the state says it already.</summary>
    public static string? BesideState(WorldNode node) =>
        node.WaitingFor is { Length: > 0 } said && said != StateWithCause(node) ? said : null;

    /// <summary>Where a Specialist stands, in a word: inactive, paused, archived and one that cannot run are told apart from active.</summary>
    private static string SpecialistStateName(WorldNode node) => node.Phase switch
    {
        SpecialistPhase.Inactive => "inactive",
        SpecialistPhase.Paused => "paused",
        SpecialistPhase.Archived => "archived",
        SpecialistPhase.NotHolding => "cannot run",
        _ => node.State == NodeState.Running ? "taking a turn" : "active",
    };

    private static string Lower(string said) => char.ToLowerInvariant(said[0]) + said[1..];

    /// <summary>Where a step of a plan stands, as text.</summary>
    public static string StepStateName(PlanStepState state) => state switch
    {
        PlanStepState.AtGate => "at a gate",
        PlanStepState.Held => "held by a gate",
        PlanStepState.Waiting => "not started",
        _ => state.ToString().ToLowerInvariant(),
    };

    private static string PlanStateName(WorldNode plan) => plan.State switch
    {
        NodeState.Passed => "finished",
        NodeState.Failed => "declined",
        NodeState.Running => "running",
        NodeState.AwaitingHuman => plan.Owned ? StateName(plan.State) : "not approved",
        NodeState.Quiet => StateName(plan.State),
        _ => "approved",
    };

    /// <summary>A Desk with nothing to do, or a board: it has no state worth a badge.</summary>
    public static bool Idle(WorldNode node) => node is { Kind: NodeKind.Desk or NodeKind.Board or NodeKind.FollowUps, State: NodeState.Waiting };

    public static string StateName(LinkState state) => state switch
    {
        LinkState.Live => "running",
        LinkState.Waiting => "not started",
        LinkState.Quiet => StateName(NodeState.Quiet),
        LinkState.AwaitingHuman => StateName(NodeState.AwaitingHuman),
        _ => state.ToString().ToLowerInvariant(),
    };

    public static string StateName(NodeState state) => state switch
    {
        NodeState.AwaitingHuman => "waiting on you",
        NodeState.Waiting => "not started",
        NodeState.Paused => "paused",
        NodeState.Pausing => "pausing",
        NodeState.Quiet => "waiting",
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
        NodeKind.FollowUps => 2,
        // As the groups they are listed under.
        NodeKind.FollowUp => (int?)node.FollowUp?.State ?? 0,
        NodeKind.Task => node.WaitsOnHuman ? 3 : node.Stalled ? 4 : node.State == NodeState.Paused ? 7
            : !node.Live ? 8 : StateName(node) == StateName(NodeState.Quiet) ? 6 : 5,
        NodeKind.Board => 9,
        _ => 0,
    };
}
