namespace Salon.UI;

/// <summary>What became of a command: whether it was taken up, what to tell the user, and the task it concerns.</summary>
public sealed record CommandOutcome(bool Done, string Message, string? TaskId = null)
{
    /// <summary>What <see cref="Message"/> says, in parts a page lays out; null where only the message is known.</summary>
    public PlanResult? Plan { get; init; }
}

/// <summary>Where a plan's move got to. Pending is taken up and not yet finished.</summary>
public enum PlanStanding
{
    Done,
    Pending,
    Failed,
}

/// <summary>A plan's move as answered: a few words for where it got to, and what goes with them.</summary>
public sealed record PlanResult(string Verdict, PlanStanding Standing)
{
    public IReadOnlyList<PlanFact> Facts { get; init; } = [];

    /// <summary>What the person has to read: warnings and what to do next. Never folded.</summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];

    /// <summary>What is read only on asking.</summary>
    public IReadOnlyList<PlanDetail> Details { get; init; } = [];
}

/// <summary>A named value of a plan's result, with what a hint says of it.</summary>
public sealed record PlanFact(string Name, string Value, string? Tip = null);

public sealed record PlanDetail(string Title, IReadOnlyList<string> Lines);

/// <summary>What the human may do to a task that waits on them, or has stalled.</summary>
public enum Intervention
{
    /// <summary>Go on with a task that nothing is driving.</summary>
    Resume,

    /// <summary>Run an escalated task's failed work again, with a note for the agent.</summary>
    Retry,

    /// <summary>Send the work at a gate back to be changed, with a note saying how.</summary>
    SendBack,

    /// <summary>Add tokens to the budget of a task that stopped for it.</summary>
    RaiseBudget,

    /// <summary>End a task that escalated or stopped for budget.</summary>
    GiveUp,

    /// <summary>Merge an approved task's branch that an earlier try left unmerged.</summary>
    Merge,
}

/// <summary>
/// The things a page may ask to have done. The pages do none of it themselves, and a host that offers no
/// commands leaves them showing what to type in a terminal. A repository is named by its key.
/// </summary>
public interface ITaskCommands
{
    /// <summary>The workflows a task in the repository may be started with. A page offers these and sends back one of them.</summary>
    IReadOnlyList<string> Workflows(string repository);

    /// <summary>Raised on any thread once <see cref="Workflows"/> gives something else. A host that holds none back never raises it.</summary>
    event Action? WorkflowsChanged
    {
        add { }
        remove { }
    }

    /// <summary>Done once the task exists and is being driven, with its id.</summary>
    Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget);

    /// <summary>Done once the decision is in the task's log.</summary>
    /// <param name="gate">
    /// The <see cref="Salon.Core.TaskView.GateRecord"/> of the gate the decision was made on: it is refused where another
    /// gate waits, or none. Null names no gate.
    /// </param>
    Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null);

    /// <summary>
    /// Makes one of the human's moves on a task. Done once the move is in the task's log and the task is being
    /// driven on. Refused for a task that is not in the state the move belongs to.
    /// </summary>
    /// <param name="gate">As for <see cref="DecideAsync"/>, for a send back; no other move takes it.</param>
    Task<CommandOutcome> InterveneAsync(string repository, string taskId, Intervention what, string note = "", long tokens = 0, long? gate = null) =>
        Task.FromResult(new CommandOutcome(false, "This server cannot do that."));

    /// <summary>
    /// Has an escalated task wait for the task at the address <paramref name="after"/> to be merged before it is
    /// retried, with a note for the agent. Done once the wait is in the task's log; nothing is run.
    /// </summary>
    Task<CommandOutcome> RetryAfterAsync(string repository, string taskId, string after, string note = "") =>
        Task.FromResult(new CommandOutcome(false, "This server cannot do that."));

    /// <summary>Lists the repository that holds the folder at <paramref name="path"/>.</summary>
    Task<CommandOutcome> AddRepositoryAsync(string path);

    /// <summary>Takes a repository off the list. Nothing in the repository is touched.</summary>
    Task<CommandOutcome> RemoveRepositoryAsync(string repository);

    /// <summary>
    /// Has a repository's Desk take a turn on what salon has told it, as when a task it dispatched escalates.
    /// Not the person speaking: the Desk answers what is pending, and a host that cannot do this refuses.
    /// </summary>
    Task<CommandOutcome> GiveDeskTurnAsync(string repository) =>
        Task.FromResult(new CommandOutcome(false, "This server cannot do that."));

    /// <summary>Says something to the node named. Refused for a node that may not be talked to.</summary>
    Task<CommandOutcome> SendAsync(string nodeId, string text);

    /// <summary>
    /// Asks the Desk, plan's owner or Specialist named to hand over to a new session, with the person's words about
    /// what to keep, and starts its turn. Nothing is said to it. Done once the request is in its log and the turn is
    /// asked for. Not done, with why, where it is refused, which records nothing, or where the turn cannot be started,
    /// which closes the request.
    /// </summary>
    Task<CommandOutcome> HandOverAsync(string nodeId, string keep) =>
        Task.FromResult(new CommandOutcome(false, "This server cannot do that."));

    /// <summary>
    /// Asks the Desk of the reference's repository a question about the passage the reference names. The passage is
    /// read from the plan's record, and the question is taken as text whatever it looks like. Not done, with why,
    /// where nothing was sent. Done with a message where it is kept and the Desk has not taken its turn.
    /// </summary>
    Task<CommandOutcome> AskDeskAsync(Salon.Core.QuoteReference about, string question) =>
        Task.FromResult(new CommandOutcome(false, "This server cannot do that."));

    /// <summary>
    /// Sends a draft of the Desk named by <paramref name="nodeId"/> with <paramref name="text"/> as it stands, by the path the toolbar
    /// or the bar uses for that act. Done once the target's log holds it. Refused where the draft is replaced, ended, claimed or
    /// another checkout's, where what it was written for no longer waits, and as that path refuses; a refused send leaves the draft open.
    /// </summary>
    Task<CommandOutcome> SendDraftAsync(string nodeId, string draftId, string text) =>
        Task.FromResult(new CommandOutcome(false, "This server cannot do that."));

    /// <summary>Puts a draft aside. Refused for a draft that has ended.</summary>
    Task<CommandOutcome> DismissDraftAsync(string nodeId, string draftId) =>
        Task.FromResult(new CommandOutcome(false, "This server cannot do that."));

    /// <summary>
    /// Says the changed text to the Desk as the person's message naming the draft. Refused where the text is the draft's or the
    /// draft has ended. The draft stays open.
    /// </summary>
    Task<CommandOutcome> ReturnDraftAsync(string nodeId, string draftId, string text) =>
        Task.FromResult(new CommandOutcome(false, "This server cannot do that."));

    /// <summary>Withdraws a post of the board named, by the person. What is said to a board with <see cref="SendAsync"/> is a post.</summary>
    Task<CommandOutcome> WithdrawPostAsync(string nodeId, long post) =>
        Task.FromResult(new CommandOutcome(false, "This server cannot do that."));

    /// <summary>
    /// Answers an open widget in the node's conversation with one of its options or with text. Refused for a node
    /// that may not be talked to, an item that is not an open widget, an option it does not have, or neither an option nor text.
    /// </summary>
    Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text);

    /// <summary>
    /// Replies to question <paramref name="question"/> of a task, in words, with an option of a choice, or both; or
    /// withdraws it. Done once that is in the task's log. Refused as the task's own rules refuse it.
    /// </summary>
    Task<CommandOutcome> AnswerQuestionAsync(string repository, string taskId, long question, string text, string? option = null, bool withdraw = false) =>
        Task.FromResult(new CommandOutcome(false, "This server cannot do that."));

    /// <summary>
    /// Archives a task, or brings it back. Done once that is recorded; the task feed may show it a moment later.
    /// Refused for a task that is running, and by a host that keeps no archive.
    /// </summary>
    Task<CommandOutcome> ArchiveAsync(string repository, string taskId, bool archive) =>
        Task.FromResult(new CommandOutcome(false, "This server keeps no archive."));

    /// <summary>A task may be archived unless it is running with something driving it.</summary>
    /// <remarks>A paused task is declined first.</remarks>
    static string ArchiveRefusal(Salon.Core.TaskView task) => task.Outcome == Salon.Core.TaskOutcome.Paused
        ? "This task is paused. Decline it first, then archive it."
        : "A task that is running cannot be archived.";

    static bool MayArchive(Salon.Core.TaskView task) => task.Finished || task.Outcome is not (Salon.Core.TaskOutcome.Running or Salon.Core.TaskOutcome.Paused) || task.Outcome == Salon.Core.TaskOutcome.Running && task.DrivenBy is null;
}
