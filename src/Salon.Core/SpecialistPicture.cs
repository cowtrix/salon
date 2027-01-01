namespace Salon.Core;

/// <summary>How a Specialist stands on this machine, as a person tells the states apart.</summary>
public enum SpecialistPhase
{
    /// <summary>Committed, and not activated here.</summary>
    Inactive,

    Active,

    /// <summary>Active, and takes no new turn or dispatch. Its tasks stop at their next safe point.</summary>
    Paused,

    Archived,

    /// <summary>Its definition keeps anything from running on it (<see cref="SpecialistStanding.CannotRun"/>).</summary>
    NotHolding,
}

/// <summary>One of a Specialist's local notes.</summary>
public sealed record SpecialistNote(string Section, string Text, DateTimeOffset At);

/// <summary>A task a Specialist delegated: its id in the repository, and what it is called.</summary>
public sealed record SpecialistTaskLink(string TaskId, string Label)
{
    /// <summary>The task's address, where the page draws it apart from <see cref="Name"/>.</summary>
    public string? Address { get; init; }

    /// <summary>The task's name without its address, where it has one.</summary>
    public string? Name { get; init; }
}

/// <summary>A matter a Specialist passed up. It goes to the Desk, which is where the first release has it go.</summary>
public sealed record SpecialistQuestion(string Key, string Title, string Line, DateTimeOffset At);

/// <param name="Spent">What the Specialist and its tasks spent in the period, in weighted tokens.</param>
/// <param name="Cap">The Specialist's cap.</param>
/// <param name="RepositorySpent">What the repository spent in the period; null where it sets no limit.</param>
/// <param name="RepositoryLimit">The repository's limit with what was allowed beyond it; null where it sets none.</param>
public sealed record SpecialistSpend(long Spent, long Cap, long? RepositorySpent, long? RepositoryLimit);

/// <summary>What is shown of the samples of a Specialist that asks for them.</summary>
/// <param name="Last">The last draw; null before the first.</param>
public sealed record SpecialistSampling(SpecialistSample? Last);

/// <summary>A drawn sample of landed work.</summary>
/// <param name="At">When it was drawn.</param>
/// <param name="Cost">What the turns given on it used, in weighted tokens; null where that is not known.</param>
public sealed record SpecialistSample(DateTimeOffset At, string Address, string Title, long? Cost);

/// <summary>
/// What one machine knows of one Specialist to show: read only, and only of this machine. Nothing in it is
/// another Specialist's.
/// </summary>
public sealed record SpecialistPicture(string Name, SpecialistPhase Phase)
{
    /// <summary>Why it is not active, or cannot run; empty for one that is active.</summary>
    public string Why { get; init; } = "";

    public string Goal { get; init; } = "";

    /// <summary>The emoji it set to stand for it on this machine; null until it sets one.</summary>
    public string? Icon { get; init; }

    /// <summary>How its progress is judged, as its definition says.</summary>
    public string Progress { get; init; } = "";

    /// <summary>The plans that hold its work: those with a <c>Specialist: &lt;name&gt;</c> line.</summary>
    public IReadOnlyList<string> Plans { get; init; } = [];

    public IReadOnlyList<SpecialistNote> Notes { get; init; } = [];

    public string? NotesProblem { get; init; }

    /// <summary>What waits for its next turn, one line for each reason.</summary>
    public IReadOnlyList<string> Reasons { get; init; } = [];

    /// <summary>
    /// The tasks it recorded a wait on that have not ended. Each id is the repository's task id as read, and the
    /// task's node id once shown; none of them waits on the person.
    /// </summary>
    public IReadOnlyList<SpecialistTaskLink> WaitsOn { get; init; } = [];

    /// <summary>When it was last given a turn; null where it has had none.</summary>
    public DateTimeOffset? LastTurn { get; init; }

    /// <summary>Why its last turn failed, in the one line of <see cref="SpecialistTurnLine.Reason"/>; or what else is wrong with reading it.</summary>
    public string? Problem { get; init; }

    /// <summary>Its last turn failed or was refused, so that the person may have it given again.</summary>
    public bool TurnFailed { get; init; }

    /// <summary>Which failure it is: it differs after each failed turn, so that a failure that comes again for the same reason is seen to.</summary>
    public long ProblemAt { get; init; }

    /// <summary>Where its last turn was ended by the provider's usage limit and no turn is given yet, when it will be: the reason it is not to be retried. Null otherwise.</summary>
    public string? Held { get; init; }

    /// <summary>A turn is under way.</summary>
    public bool Turning { get; init; }

    /// <summary>The turn under way is one that no process gives any longer, so a pause does not wait for it.</summary>
    public bool Abandoned { get; init; }

    public SpecialistSpend? Spend { get; init; }

    /// <summary>Null where the definition in effect asks for no samples.</summary>
    public SpecialistSampling? Sampling { get; init; }

    public IReadOnlyList<SpecialistQuestion> Questions { get; init; } = [];

    /// <summary>
    /// How many of its own questions and forks wait on the person. They are asked and answered in the chat bar's
    /// conversation with it, so the picture only counts them.
    /// </summary>
    public int Waiting { get; init; }

    public IReadOnlyList<SpecialistTaskLink> Tasks { get; init; } = [];
}
