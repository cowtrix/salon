using Salon.Core;

namespace Salon.UI;

/// <summary>Whose words a message is, by which it is drawn.</summary>
public enum MessageVoice
{
    /// <summary>The user at the page, or the conversation's own agent.</summary>
    Chat,
    Salon,
    /// <summary>Another agent, which the message's <see cref="WorldMessage.From"/> names.</summary>
    OtherAgent,
}

/// <summary>One thing said. <see cref="Mine"/> marks what the user at the page said. <see cref="Report"/> is what the agent sent with it.</summary>
public sealed record WorldMessage(string From, string Text, DateTimeOffset At, bool Mine = false, MessageReport? Report = null)
{
    public MessageVoice Voice { get; init; }

    /// <summary>
    /// The recorded quotations to be opened from the message: that of a question of the user's, or those of the
    /// questions a reply answered. Null for any other.
    /// </summary>
    public IReadOnlyList<MessageSource>? Sources { get; init; }

    /// <summary>The starts whose evidence the agent was given in the turn this reply ended. Null for any other message.</summary>
    public IReadOnlyList<MessageEvidence>? Evidence { get; init; }

    /// <summary>A few words of what prompted the message. Null where salon does not know.</summary>
    public string? Prompt { get; init; }

    /// <summary>How the warning ended that this reply was given. Null for any other message and where it is not settled.</summary>
    public MessageActOutcome? ActOutcome { get; init; }
}

/// <summary>How a warning that a reply left no way to act ended. <see cref="Line"/> is the Desk's line where it <see cref="ActOutcomeKind.Confirmed"/>.</summary>
public sealed record MessageActOutcome(ActOutcomeKind Outcome, string Line = "");

/// <summary>
/// One start a reply's turn was given the evidence of. <see cref="Message"/> and <see cref="Link"/> name the recorded
/// link, by which it is opened; <see cref="Record"/> is the number of the start in the task's log. <see cref="Step"/>
/// and <see cref="Attempt"/> are null where the record cannot be read.
/// </summary>
public sealed record MessageEvidence(long Message, int Link, string Task, string? Step, int? Attempt, long Record);

/// <summary>
/// The source of one question about a quoted passage. <see cref="Question"/> is the question's number, by which it is
/// opened, and <see cref="Words"/> what was asked. <see cref="Source"/> is what the passage is from, as the plan's
/// record names it; null where the record cannot be read.
/// </summary>
public sealed record MessageSource(long Question, string Words, string? Source, Salon.Core.Address Plan, string Gate);

/// <summary>The names of salon's conversation tools, by which a page chooses how to draw a <see cref="Widget"/>.</summary>
public static class Widgets
{
    public const string Ask = "ask";
    public const string Choose = "choose";
    public const string Propose = Desk.ProposeTask;
    public const string PassUp = Escalations.Tool;

    /// <summary>A matter a Specialist passed up to the Desk, as the Desk's conversation holds it.</summary>
    public const string Passed = "passed_to_desk";

    public const string Change = Owner.ProposeChange;

    public const string HandOver = Desk.HandOver;

    /// <summary>The options a proposal is answered with.</summary>
    public const string Approve = "approve";
    public const string Decline = "decline";

    /// <summary>The options a proposal that waits is answered with.</summary>
    public const string StartNow = "start-now";
    public const string DropWait = "drop-wait";

    /// <summary>The option a question or choices are withdrawn with.</summary>
    public const string Withdraw = "withdraw";

    /// <summary>A Desk's or a Specialist's open fork or question is dismissed with this, the reason as the text.</summary>
    public const string Dismiss = "dismiss";

    /// <summary>An answered fork that still holds work is released with this.</summary>
    public const string Release = "release";
}

/// <summary>
/// Where a pending item stands: it waits on the human, the human answered it, or it ended without their answer
/// (withdrawn, or settled elsewhere).
/// </summary>
public enum PendingState { Open, Answered, Ended }

/// <summary>
/// The record of one call an agent made to one of salon's conversation tools, drawn by the tool's name.
/// <see cref="Open"/> is true while the call waits on the human.
/// </summary>
public abstract record Widget(string Tool, string From, DateTimeOffset At)
{
    public abstract PendingState Pending { get; }

    public bool Open => Pending == PendingState.Open;

    /// <summary>It is counted among what waits on the person here. A card may be drawn open and not be, where its wait is counted elsewhere.</summary>
    public virtual bool WaitsHere => Open;

    /// <summary>What kind of thing it is, in a word or two, for a list of what waits.</summary>
    public virtual string Label => Tool;

    /// <summary>What it asks, in a line.</summary>
    public virtual string Summary => Tool;
}

public enum AskState { Open, Answered, Withdrawn }

/// <summary>What an answered fork or question still holds says of itself.</summary>
/// <param name="Still">That the agent has still to act on the answer, and why no turn is coming.</param>
/// <param name="Stuck">No turn comes without the person, so it waits on them.</param>
public sealed record ForkHolding(string Still, bool Stuck);

/// <summary>
/// A thread: one question an agent asked, with what it blocks. Its <see cref="Replies"/> are inside it and are
/// not in the main run of the conversation.
/// </summary>
public sealed record AskWidget(
    string From,
    DateTimeOffset At,
    string Question,
    string Background,
    string Blocks,
    AskState State,
    IReadOnlyList<WorldMessage> Replies) : Widget(Widgets.Ask, From, At)
{
    /// <summary>No work waits on it. It is answered as any other, and is not counted among what waits.</summary>
    public bool Advice { get; init; }

    public override bool WaitsHere => Open && !Advice || Holding is { Stuck: true };

    /// <summary>Set on an answered one while it holds work.</summary>
    public ForkHolding? Holding { get; init; }

    /// <summary>The person ended it without an answer.</summary>
    public bool Dismissed { get; init; }

    public override PendingState Pending => State switch
    {
        AskState.Open => PendingState.Open,
        AskState.Answered => PendingState.Answered,
        _ => PendingState.Ended,
    };

    /// <summary>What the agent cites for the question, as it names them; plain text.</summary>
    public IReadOnlyList<string> Sources { get; init; } = [];

    /// <summary>Who withdrew it and why, as the ended item says it; null where that is not recorded.</summary>
    public string? Withdrawal { get; init; }

    public override string Label => "Question";

    public override string Summary => Question;
}

/// <summary>One of the ways a fork may be taken: what it leads to and what it costs to undo.</summary>
public sealed record ChoiceOption(string Id, string Label, string LeadsTo, string CostToUndo)
{
    /// <summary>The id of the draft taking the option makes live; null for an option that carries none.</summary>
    public string? DraftId { get; init; }
}

/// <summary><see cref="Answered"/>: in words that took none of the options.</summary>
public enum ChooseState { Open, Chosen, Answered, Withdrawn }

/// <summary>
/// Choices: a fork with a closed list of options. <see cref="Elevated"/> and <see cref="Taken"/> are ids of options;
/// <see cref="TakenBy"/> says who took it. <see cref="Replies"/> are its thread.
/// </summary>
public sealed record ChooseWidget(
    string From,
    DateTimeOffset At,
    string Fork,
    IReadOnlyList<ChoiceOption> Options,
    string? Elevated,
    string Why,
    string Stake,
    bool ProceedsMeanwhile,
    ChooseState State,
    string? Taken,
    string? TakenBy) : Widget(Widgets.Choose, From, At)
{
    /// <summary>No work waits on it. It is answered as any other, and is not counted among what waits.</summary>
    public bool Advice { get; init; }

    /// <summary>The work that does not exist yet and waits on the answer, in words; empty where none was said.</summary>
    public string Blocks { get; init; } = "";

    public override bool WaitsHere => Open && !Advice || Holding is { Stuck: true };

    /// <summary>Set on an answered one while it holds work.</summary>
    public ForkHolding? Holding { get; init; }

    /// <summary>The person ended it without an answer.</summary>
    public bool Dismissed { get; init; }

    public override PendingState Pending => State switch
    {
        ChooseState.Open => PendingState.Open,
        ChooseState.Withdrawn => PendingState.Ended,
        _ => PendingState.Answered,
    };

    public IReadOnlyList<WorldMessage> Replies { get; init; } = [];

    /// <summary>What a choice of ticks offers, in place of options: several are picked, or none. Null for any other choice.</summary>
    public IReadOnlyList<PlanTick>? Ticks { get; init; }

    /// <summary>The letters of <see cref="Ticks"/> in the answer; null where there is none.</summary>
    public IReadOnlyList<string>? Picked { get; init; }

    /// <summary>What the agent cites for the fork, as it names them; plain text.</summary>
    public IReadOnlyList<string> Sources { get; init; } = [];

    /// <summary>Who withdrew it and why, as the ended item says it; null where that is not recorded.</summary>
    public string? Withdrawal { get; init; }

    public override string Label => "Choice";

    public override string Summary => Fork;
}

/// <summary><see cref="Waiting"/>: approved, and its task starts when the work it awaits is done. <see cref="Held"/>: that work ended unmerged, and it waits on the person. <see cref="Dropped"/>: the wait was dropped.</summary>
public enum ProposalState { Open, Approved, Declined, Withdrawn, Waiting, Held, Dropped }

/// <summary>
/// What opens an address a proposal awaits: the task with that id, or the item <see cref="Item"/> of the conversation
/// of <see cref="Agent"/>, for a proposal whose task has not started.
/// </summary>
public sealed record AwaitedOpens(string Address, string? TaskId = null, string? Agent = null, string? Item = null);

/// <summary>
/// A preview of a task an agent would have started. It starts only when the human approves it, as it is or with
/// what it asks for changed. <see cref="TaskId"/> is the task that was started. <see cref="Assembled"/> is the
/// workflow put together for this task alone, where <see cref="Workflow"/> names none of the repository's.
/// <see cref="Address"/> is the proposal's <c>SAL-PR-n</c> address; null for an older proposal that has none.
/// <see cref="Repository"/> is where its links lead; null draws them as text. <see cref="TaskAddress"/> and
/// <see cref="Plan"/> are the started task's address and the plan it writes, and <see cref="Opens"/> says what each
/// awaited address opens, with none for one salon has no record of.
/// </summary>
public sealed record ProposalWidget(
    string From,
    DateTimeOffset At,
    string Name,
    string Description,
    string Workflow,
    long Budget,
    string Where,
    string Why,
    ProposalState State,
    string? TaskId,
    string Note,
    Salon.Core.Workflow? Assembled = null,
    Salon.Core.Workflow? Named = null,
    IReadOnlyList<string>? Builds = null,
    string? Rewrites = null,
    string? Address = null,
    IReadOnlyList<string>? Waits = null,
    string? HeldWhy = null,
    string? Mends = null,
    IReadOnlyList<ForkWait>? Forks = null,
    string? Repository = null, string? TaskAddress = null, string? Plan = null,
    IReadOnlyList<AwaitedOpens>? Opens = null) : Widget(Widgets.Propose, From, At)
{
    public override PendingState Pending => State switch
    {
        ProposalState.Open or ProposalState.Held => PendingState.Open,
        ProposalState.Withdrawn or ProposalState.Dropped => PendingState.Ended,
        _ => PendingState.Answered,
    };

    public override string Label => "Proposed task";

    public override string Summary => Name;
}

public enum EscalationState { Open, Ended }

/// <summary>
/// An escalation of a plan that an agent passed up to the person: who passed it, what it is about and the act suggested.
/// It is open while it waits on the person, and ended once it no longer does, whoever answered it.
/// <see cref="TaskId"/> and <see cref="Step"/> say what it is about; both are null for the plan itself.
/// </summary>
public sealed record EscalationWidget(
    string From,
    DateTimeOffset At,
    string Title,
    string Text,
    string Passing,
    string Repository,
    Salon.Core.Address Plan,
    string Key,
    string? TaskId,
    string? Step,
    SuggestedAct? Suggestion,
    EscalationState State) : Widget(Widgets.PassUp, From, At)
{
    public override PendingState Pending => State == EscalationState.Open ? PendingState.Open : PendingState.Ended;

    public override string Label => "Escalation";

    public override string Summary => Title;
}

/// <summary>
/// The toolbar's Approve or Complete step, as a Desk offered it to the person. It is open while the matter stands, and
/// ended once <see cref="Became"/> says what became of it.
/// </summary>
public sealed record OfferWidget(
    string From,
    DateTimeOffset At,
    string Title,
    string Line,
    string Repository,
    Salon.Core.PassedOffer Offer,
    SuggestedAct? Suggestion,
    string? Became) : Widget(Widgets.PassUp, From, At)
{
    public override PendingState Pending => Became is null ? PendingState.Open : PendingState.Ended;

    /// <summary>The plan's gate or step already shows the wait, so an offer is neither counted nor marked again.</summary>
    public override bool WaitsHere => false;

    public override string Label => Offer.Commit is null ? "Complete step" : "Approve";

    public override string Summary => Title;
}

/// <summary>Where a change to a plan stands: it waits on the person, or how it ended.</summary>
public enum ChangeState { Open, Approved, Declined, TakenBack, Replaced }

/// <summary>A change to a plan that its owner asked for, at the time it was put. It is open only while it is the plan's waiting change.</summary>
public sealed record ChangeWidget(
    string From,
    DateTimeOffset At,
    string Repository,
    Salon.Core.Address Plan,
    int Number,
    ChangeState State) : Widget(Widgets.Change, From, At)
{
    /// <summary>Why the owner asks for it, and what it would change; both empty once it is no longer the waiting change.</summary>
    public string Why { get; init; } = "";

    public IReadOnlyList<string> Difference { get; init; } = [];

    /// <summary>Why it can no longer be approved.</summary>
    public IReadOnlyList<string> Refusals { get; init; } = [];

    /// <summary>The tokens it adds to the plan's budget.</summary>
    public long Budget { get; init; }

    /// <summary>The reason of its outcome: the person's for declining, the owner's for taking back.</summary>
    public string? Reason { get; init; }

    /// <summary>The number of the change that took its place.</summary>
    public int? ReplacedBy { get; init; }

    public override PendingState Pending => State switch
    {
        ChangeState.Open => PendingState.Open,
        ChangeState.Approved or ChangeState.Declined => PendingState.Answered,
        _ => PendingState.Ended,
    };

    public override string Label => $"Change {Number}";

    public override string Summary => Why;
}

/// <summary>
/// Where a matter passed to the Desk stands. <see cref="NotAnswered"/> is a turn of the Desk that failed for good;
/// <see cref="Ended"/> no longer waits, and the Desk did not answer it.
/// </summary>
public enum PassedState { Waiting, BeingAnswered, Answered, NotAnswered, Ended }

/// <summary>What a passed matter is: one the Specialist raised itself, or one of a task of no plan or of a plan's task.</summary>
public enum PassedMatter { Gap, Task, Plan }

/// <summary>
/// A matter a Specialist passed up to the Desk, at the time it was passed up. It waits on the person only where the Desk
/// did not answer a matter of the Specialist's own: one of a task or a plan then waits at that task or escalation.
/// </summary>
public sealed record PassedWidget(
    string From,
    DateTimeOffset At,
    string Title,
    string Line,
    PassedState State,
    PassedMatter Matter) : Widget(Widgets.Passed, From, At)
{
    /// <summary>Why the Desk's turn failed, where it is <see cref="PassedState.NotAnswered"/>.</summary>
    public string? Reason { get; init; }

    /// <summary>The id of the last message of the Desk's turn that answered. Null where that turn said nothing.</summary>
    public string? Reply { get; init; }

    public override PendingState Pending => State switch
    {
        PassedState.NotAnswered => PendingState.Open,
        PassedState.Answered => PendingState.Answered,
        _ => PendingState.Ended,
    };

    public override bool WaitsHere => Open && Matter == PassedMatter.Gap;

    public override string Label => "Passed up";

    public override string Summary => Title.Length > 0 ? Title : Line;
}

/// <summary>Where a hand-over stands: asked for and not yet ended, or ended with or without the session.</summary>
public enum HandoverState { Waiting, UnderWay, Done, Failed }

/// <summary>A hand-over of the agent's session, at the time it was asked for, or made where nobody asked. It is never open.</summary>
public sealed record HandoverWidget(string From, DateTimeOffset At, HandoverState State) : Widget(Widgets.HandOver, From, At)
{
    /// <summary>What the agent wrote for its next session; empty where there is none to show.</summary>
    public string Note { get; init; } = "";

    /// <summary>Why the session did not end, as recorded.</summary>
    public string Reason { get; init; } = "";

    public override PendingState Pending => PendingState.Ended;

    public override string Label => "Hand-over";
}

/// <summary>A call to a tool the page does not know, kept with its arguments as text. It is never open.</summary>
public sealed record OtherWidget(string Tool, string From, DateTimeOffset At, IReadOnlyList<KeyValuePair<string, string>> Arguments) : Widget(Tool, From, At)
{
    public override PendingState Pending => PendingState.Ended;
}

/// <summary>
/// Where a Desk's draft stands. <see cref="Open"/> may be sent; <see cref="Sending"/> is claimed by a send under way; the rest have
/// ended: <see cref="Moved"/> is a draft whose subject no longer waits, however it moved.
/// </summary>
public enum DraftState { Open, Sending, Sent, Dismissed, Replaced, Moved, Withdrawn }

/// <summary>
/// A text the Desk wrote for one act on one target, for the person to edit and send. <see cref="Text"/> is the Desk's; the person's
/// edits are the page's own. <see cref="Checkout"/> is the one that holds the repository's key, the only one that is shown it.
/// </summary>
public sealed record DraftItem(string Id, string Repository, string Checkout, string Act, string Target, string Text, DateTimeOffset At, DraftState State)
{
    /// <summary>The id of the message item the draft stands inside. Null where none.</summary>
    public string? Row { get; init; }

    /// <summary>A few words of what the draft belongs to, such as "Gate b of SAL-PL-12", for one no message prompted.</summary>
    public string? Belongs { get; init; }

    /// <summary>Set on a withdrawn draft that salon closed; else the Desk took it back.</summary>
    public bool BySalon { get; init; }

    /// <summary>Why it was withdrawn; null where it was not, or an old record says nothing.</summary>
    public string? Why { get; init; }

    public bool Sendable => State == DraftState.Open;

    /// <summary>It waits on the person, as long as a send is not under way or over.</summary>
    public bool Live => State is DraftState.Open or DraftState.Sending;

    /// <summary>What the act is called in the header.</summary>
    public string ActName => Act switch
    {
        DraftActs.SendBack => "Send back",
        DraftActs.Retry => "Retry with a note",
        DraftActs.SendBackLanding => "Send back landing",
        _ => "Message",
    };

    /// <summary>What the send button says: what the act does.</summary>
    public string SendLabel => Act switch
    {
        DraftActs.SendBack or DraftActs.SendBackLanding => "Send back",
        DraftActs.Retry => "Retry with a note",
        _ => "Send",
    };
}

/// <summary>One entry of a conversation: a message or a widget, never both. <see cref="Id"/> is unique within its conversation.</summary>
public sealed record ConversationItem(string Id, WorldMessage? Message = null, Widget? Widget = null, ItemTag? Tag = null)
{
    /// <summary>The id of the message item this item stands inside. Null where none.</summary>
    public string? Row { get; init; }

    /// <summary>A few words of what an action belongs to, such as "Gate b of SAL-PL-12", where no message prompted it.</summary>
    public string? Belongs { get; init; }
}

/// <summary>A word set beside an item, with a tip that says more.</summary>
public sealed record ItemTag(string Text, string Tip);

/// <summary>Everything said or raised between the user and one node, or between the two ends of a link, oldest first.</summary>
public sealed record Conversation(IReadOnlyList<ConversationItem> Items)
{
    /// <summary>
    /// Why `/handover` cannot act on the agent of this conversation, in one line; null where it can. Only a
    /// conversation that was judged offers the command. The move judges again, and knows more.
    /// </summary>
    public string? HandoverRefused { get; init; } = "Only a Desk, a plan's owner or a Specialist hands over.";

    /// <summary>The agent is taking its turn now.</summary>
    public bool Answering { get; init; }

    /// <summary>A turn is open that no process gives any longer, so a pause does not wait for it.</summary>
    public bool Abandoned { get; init; }

    /// <summary>Why the agent's last turn failed, while what was said to it is still unanswered.</summary>
    public string? Problem { get; init; }

    /// <summary>Something said to the agent is unanswered, and no turn is under way or has failed.</summary>
    public bool Unanswered { get; init; }

    /// <summary>How large the agent's context was at its last turn, in tokens. Null where there is no turn or its size is not known.</summary>
    public long? ContextTokens { get; init; }

    /// <summary>When the turn under way began. Null where none is under way.</summary>
    public DateTimeOffset? TurnSince { get; init; }

    /// <summary>The Desk's drafts this checkout may see, oldest first. They are drawn in the command bar and are no part of <see cref="Items"/>.</summary>
    public IReadOnlyList<DraftItem> Drafts { get; init; } = [];

    /// <summary>The messages of the main run, in order.</summary>
    public IReadOnlyList<WorldMessage> Messages => [.. Items.Where(i => i.Message is not null).Select(i => i.Message!)];

    /// <summary>The items whose widget waits on the human.</summary>
    public IEnumerable<ConversationItem> OpenWidgets => Items.Where(i => i.Widget is { WaitsHere: true });
}

public sealed record DeskDetail(string Doing);

public sealed record BoardDetail(IReadOnlyList<BoardEntry> Posts, string? Problem = null);

/// <summary>Where a post stands: listed, expired (its expiry passed, or it was withdrawn) or folded away for good.</summary>
public enum BoardStanding
{
    Active,
    Expired,
    Archived,
}

/// <summary>One post of a board. <see cref="About"/> holds the plans, tasks and paths it concerns.</summary>
public sealed record BoardEntry(
    long Id, string Author, string Text, DateTimeOffset At, DateTimeOffset Expires,
    IReadOnlyList<string> Tags, IReadOnlyList<string> About, BoardStanding Standing, string? WithdrawnBy = null)
{
    /// <summary>The agents the post tags that can have a receipt, but for its author, whether given it or not.</summary>
    public IReadOnlyList<BoardReceipt> Tagged { get; init; } = [];

    /// <summary>The other agents given the post, but for its author, the latest given first.</summary>
    public IReadOnlyList<BoardReceipt> Others { get; init; } = [];

    /// <summary>As <see cref="Salon.Core.BoardPost.Receipted"/>.</summary>
    public bool Receipted { get; init; }
}

/// <summary>How a post stands with one agent.</summary>
public sealed record BoardReceipt(Salon.Core.BoardAgent Agent, Salon.Core.BoardDelivery Delivery);

/// <summary>One note the Desk keeps, with the time it was last written.</summary>
public sealed record DeskNoteEntry(string Id, string Section, string Text, DateTimeOffset At);

/// <summary>
/// What the Desk's notes hold, read only. <see cref="Heading"/> says whose words they are. <see cref="Problem"/> is
/// set, with the entries empty, when the notes file could not be understood. All of it is plain text.
/// </summary>
public sealed record DeskNotesView(string Heading, IReadOnlyList<DeskNoteEntry> Entries, string? Problem = null);

/// <summary>
/// One commit of a repository's history. <see cref="Address"/> is the task, plan or plan's step its subject names,
/// or null where it names none.
/// </summary>
public sealed record CommitHistoryEntry(string Subject, string Author, DateTimeOffset Time, string? Address);

/// <summary>
/// The note left for a plan's owner, read only: its <see cref="Text"/>, or in its place the <see cref="Problem"/>
/// that kept it from being read. Both are plain text.
/// </summary>
public sealed record OwnerNoteView(string? Text, string? Problem = null);

/// <summary>
/// The picture of salon's state, and the detail of the things in it that are no part of a task. A task and its
/// parts are found in <see cref="ITaskFeed"/> by the repository, task and step their nodes name.
/// </summary>
public interface IWorldFeed
{
    /// <summary>A snapshot: it is replaced, never changed.</summary>
    WorldView World { get; }

    /// <summary>Set when what is shown is made up, saying so; the page shows it.</summary>
    string? Notice { get; }

    DeskDetail? Desk(string nodeId);

    BoardDetail? Board(string nodeId);

    /// <summary>The notes a Desk keeps, read only, by the Desk's node id. Null means not read or not available.</summary>
    DeskNotesView? Notes(string nodeId) => null;

    /// <summary>
    /// What the Desk and the Specialists recommend of a thing that still waits on the person, by the thing's address:
    /// a task's, a gate's, a plan's or a proposal's.
    /// </summary>
    IReadOnlyList<ShownRecommendation> Recommendations(string repository, string target) => [];

    /// <summary>The last commits of a repository's checked-out head, newest first, by its Desk's node id. Null means not read or not available.</summary>
    IReadOnlyList<CommitHistoryEntry>? CommitHistory(string nodeId) => null;

    /// <summary>The note left for a plan's owner, by the plan's node id. Null where none was left.</summary>
    OwnerNoteView? OwnerNote(string nodeId) => null;

    /// <summary>
    /// What is shown of a Specialist node: how it stands, its goal, plans, notes, reasons, spending and questions.
    /// Null for a node that is not a Specialist. Reading it writes nothing.
    /// </summary>
    SpecialistPicture? Specialist(string nodeId) => null;

    /// <summary>The model the agent of a Desk, a plan's owner or a Specialist runs on, by its node id. Null where it is not known.</summary>
    AgentModel? Model(string nodeId) => null;

    /// <summary>By the id of a node that may be talked to, or of a link between two that talk. Null when there is none.</summary>
    Conversation? Conversation(string id);

    /// <summary>
    /// Where a proposal's address leads: the agent whose conversation has the proposal, fork or draft, and the item's id
    /// there. A draft that a fork's option carries leads to the fork until the option is taken. Null where none has it.
    /// </summary>
    (string Agent, string Item)? Opens(string repository, string address) => null;

    /// <summary>
    /// The recorded passage a question of a conversation was about, read anew at each call, or why it cannot be read.
    /// The question is named by its number; which passage it was about is the conversation's own record. Null where
    /// the conversation has no such question. Reading it writes nothing.
    /// </summary>
    Salon.Core.QuoteResolution? Source(string conversationId, long question) => null;

    /// <summary>
    /// The evidence behind a link a conversation's record holds, read anew at each call, or why it cannot be shown.
    /// The link is named by the message that holds it and its place there. Null where the conversation holds no such
    /// link. Reading it writes nothing and gives no agent a turn.
    /// </summary>
    Salon.Core.StartEvidence? Evidence(string conversationId, long message, int link) => null;

    /// <summary>
    /// The attempts a quotation of a landing was taken from, with the evidence of each, read anew at each call, or why
    /// none can be told. Null where the server cannot read it. Reading it writes nothing and gives no agent a turn.
    /// </summary>
    Salon.Core.QuoteEvidence? Origins(Salon.Core.QuoteReference about) => null;

    /// <summary>Raised on any thread after the world or a conversation changed.</summary>
    event Action? Changed;
}
