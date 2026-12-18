namespace Salon.Core;

/// <summary>The kinds of node that can be paused (SAL-CN-15).</summary>
public enum PauseKind
{
    Repository,
    Desk,
    Owner,
    Specialist,
    Plan,
    Task,
}

/// <summary>A node of one repository that can be paused. Names differ only by more than their case.</summary>
/// <param name="Name">
/// The task's id, the plan's address (for an owner, its plan's) or the Specialist's name; empty for the repository
/// and the Desk.
/// </param>
public sealed record PauseNode(PauseKind Kind, string Name)
{
    public static PauseNode Repository { get; } = new(PauseKind.Repository, "");

    public static PauseNode Desk { get; } = new(PauseKind.Desk, "");

    public static PauseNode Owner(string plan) => new(PauseKind.Owner, plan);

    public static PauseNode Specialist(string name) => new(PauseKind.Specialist, name);

    public static PauseNode Plan(string address) => new(PauseKind.Plan, address);

    public static PauseNode Task(string id) => new(PauseKind.Task, id);

    public bool Equals(PauseNode? other) =>
        other is not null && Kind == other.Kind && string.Equals(Name, other.Name, StringComparison.OrdinalIgnoreCase);

    public override int GetHashCode() => HashCode.Combine(Kind, StringComparer.OrdinalIgnoreCase.GetHashCode(Name));

    /// <summary>How a person is told of the node.</summary>
    public string Describe() => Kind switch
    {
        PauseKind.Repository => "the repository",
        PauseKind.Desk => "the Desk",
        PauseKind.Owner => $"the owner of plan {Name}",
        PauseKind.Specialist => $"the Specialist {Name}",
        PauseKind.Plan => $"plan {Name}",
        _ => $"task {Name}",
    };
}

/// <summary>A node with the parents whose pause holds it too.</summary>
public sealed record PauseSubject
{
    private PauseSubject(PauseNode node, params PauseNode?[] parents)
    {
        Node = node;
        Parents = [.. parents.OfType<PauseNode>()];
    }

    public PauseNode Node { get; }

    /// <summary>The nearest first. The repository is the last of them.</summary>
    public IReadOnlyList<PauseNode> Parents { get; }

    public static PauseSubject Repository { get; } = new(PauseNode.Repository);

    public static PauseSubject Desk { get; } = new(PauseNode.Desk, PauseNode.Repository);

    public static PauseSubject Owner(string plan) => new(PauseNode.Owner(plan), PauseNode.Plan(plan), PauseNode.Repository);

    public static PauseSubject Specialist(string name) => new(PauseNode.Specialist(name), PauseNode.Repository);

    public static PauseSubject Plan(string address) => new(PauseNode.Plan(address), PauseNode.Repository);

    /// <summary>Neither the Desk nor a plan's owner is above a task, so their pauses hold none.</summary>
    /// <param name="plan">The address of the plan the task is of, or null.</param>
    /// <param name="specialist">The name of the Specialist that delegated the task, or null.</param>
    public static PauseSubject Task(string id, string? plan, string? specialist) => new(
        PauseNode.Task(id),
        plan is null ? null : PauseNode.Plan(plan),
        specialist is null ? null : PauseNode.Specialist(specialist),
        PauseNode.Repository);
}

/// <summary>What holds one node: its own pause, and each paused parent's.</summary>
/// <param name="Own">The node is paused itself.</param>
/// <param name="Parents">The parents that are paused, the nearest first.</param>
public sealed record PauseHolds(PauseNode Node, bool Own, IReadOnlyList<PauseNode> Parents)
{
    public static PauseHolds Of(PauseSubject subject, Func<PauseNode, bool> paused) =>
        new(subject.Node, paused(subject.Node), [.. subject.Parents.Where(paused)]);

    public bool Held => Own || Parents.Count > 0;

    /// <summary>Each pause that holds the node, as a person is told of it.</summary>
    public IReadOnlyList<string> Reasons =>
        [.. (Own ? new[] { "its own pause" } : []), .. Parents.Select(p => $"held by {p.Describe()}")];

    /// <summary>
    /// Why the node cannot be resumed while a parent holds it, naming each such parent; null where none does. A resume
    /// lifts the node's own pause alone, so lifting a parent's leaves a child's in place.
    /// </summary>
    public string? ResumeRefusal => Parents.Count == 0
        ? null
        : $"{Capitalised(Node.Describe())} is held by {string.Join(" and ", Parents.Select(p => p.Describe()))}. Resume {(Parents.Count == 1 ? "that" : "those")} instead.";

    private static string Capitalised(string text) => char.ToUpperInvariant(text[0]) + text[1..];
}
