using System.Collections.Immutable;
using System.Text;
using System.Text.Json.Serialization;

namespace Salon.Core;

/// <summary>
/// Something was said in a conversation that outlives the processes that run its turns. <see cref="From"/> is
/// <see cref="ConversationState.Human"/>, <see cref="ConversationState.Agent"/> or
/// <see cref="ConversationState.Salon"/>, which is salon telling the agent something itself.
/// </summary>
public sealed record Said : TaskEvent
{
    public required string From { get; init; }
    public required string Text { get; init; }

    /// <summary>The quoted passage the person asked about, in a Desk's conversation. Null for any other message, and in older logs.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public QuoteReference? About { get; init; }

    /// <summary>The id of the proposal or fork this line tells of, whose checkout it takes. Null for any other message, and in older logs.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Tells { get; init; }

    /// <summary>The id of the draft these words were sent from, so that one draft is sent once. Null for any other message, and in older logs.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Draft { get; init; }

    /// <summary>Where sent from a draft, whether the words differ from the draft's text (<see cref="DraftActs.Differs"/>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Edited { get; init; }

    /// <summary>
    /// Who worded the line, where <see cref="From"/> does not say: <see cref="ConversationState.Salon"/> for salon's words
    /// recorded as the person's, which give a turn as theirs do, or the name of the Specialist whose request salon passes
    /// on. Only how the line is shown goes by it. Null for any other message, and in older logs.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? WordedBy { get; init; }
}

/// <summary>
/// The agent was given a turn. <see cref="Fresh"/> says a session was begun for it; <see cref="UpTo"/> is the
/// number of the last thing said that the turn was told of.
/// </summary>
public sealed record TurnStarted : TaskEvent
{
    public required int Turn { get; init; }
    public required string SessionId { get; init; }
    public bool Fresh { get; init; }
    public long UpTo { get; init; }

    /// <summary>A mark of the standing text in force at the turn, by which a change to it is noticed. Empty in older logs.</summary>
    public string Standing { get; init; } = "";

    /// <summary>The provider and the model the turn was given on. Empty in older logs.</summary>
    public string Provider { get; init; } = "";

    public string Model { get; init; } = "";

    /// <summary>The effort salon asked the provider for; null where it asked for none, and in older logs.</summary>
    public string? Effort { get; init; }

    /// <summary>
    /// The checkout whose quoted passages this turn was told of: in a pending question, or, for a session it began,
    /// in what was said before or handed over. Null where it was told of none.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Quoting { get; init; }

    /// <summary>
    /// The numbers, up to <see cref="UpTo"/>, of pending questions kept from this turn because another checkout
    /// holds the repository's key. Null where there were none.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<long>? Withheld { get; init; }

    /// <summary>Why salon gave this turn on its own word, one of <see cref="ActCauses"/>. Null for a turn on the person's words, and in older logs.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Cause { get; init; }

    /// <summary>The address of the task or plan this turn was about, where salon knew it. It sets no cause. Null for a turn on the person's words, and in older logs.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Subject { get; init; }

    /// <summary>The number in the log of the request for a hand-over that this turn takes. Null where it takes none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? Handover { get; init; }
}

/// <summary>The words of <see cref="TurnStarted.Cause"/>.</summary>
public static class ActCauses
{
    public const string Escalation = "escalation";
    public const string Gate = "gate";
    public const string Specialist = "specialist";

    /// <summary>The turn that follows a turn which ended with no way for the person to act.</summary>
    public const string Nudge = "nudge";
}

/// <summary>A turn that salon gave on its own word ended well and left the person no way to act: warned it once, in the turn <see cref="FollowUp"/>.</summary>
public sealed record ActNudged : TaskEvent
{
    /// <summary>The turn warned.</summary>
    public required int Turn { get; init; }

    /// <summary>The number of the turn given to answer the warning.</summary>
    public required int FollowUp { get; init; }
}

/// <summary>The agent said in the turn <see cref="Turn"/> that nothing is left for the person to do, and why in <see cref="Line"/>.</summary>
public sealed record NoActionNeeded : TaskEvent
{
    public required int Turn { get; init; }
    public string Line { get; init; } = "";
}

/// <summary>What an agent of a conversation reported with a message: how it went, and its findings.</summary>
public sealed record MessageReport(ReportVerdict Verdict, IReadOnlyList<Finding> Findings);

/// <summary>
/// The agent sent its report in the turn <see cref="Turn"/>. It belongs to the last message the agent says in that
/// turn, whether said before the report or after it. A report in a turn that says nothing belongs to none.
/// </summary>
public sealed record MessageReported : TaskEvent
{
    public required int Turn { get; init; }
    public required ReportVerdict Verdict { get; init; }
    public required IReadOnlyList<Finding> Findings { get; init; }

    /// <summary>The act the agent suggests; null where it suggests none, and in logs from before there were any.</summary>
    public SuggestedAct? Suggestion { get; init; }
}

public sealed record TurnFinished : TaskEvent
{
    public required int Turn { get; init; }
    public required bool Succeeded { get; init; }

    /// <summary>Why a turn failed. Empty for one that succeeded: what the agent said is in what was said.</summary>
    public string Problem { get; init; } = "";

    /// <summary>An abort cut the turn. It did not fail, and what it was told of is as if it had not been given.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Aborted { get; init; }

    /// <summary>The provider's usage limit ended the turn. What it was told of is as if it had not been given.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AtLimit { get; init; }

    /// <summary>When the provider said it may be used again; null where it did not say, or the turn did not end so.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? Until { get; init; }

    /// <summary>
    /// The turn failed having lost its session, and is given again at once to a new one, so it is no try of its own
    /// at answering.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool GivenAgain { get; init; }
}

/// <summary>A turn was asked for and not given, as when the repository had reached its limit. What was said stays unanswered.</summary>
public sealed record TurnRefused : TaskEvent
{
    public required string Problem { get; init; }
}

/// <summary>The models the provider reported running a turn. Not recorded where it reports none.</summary>
public sealed record TurnModelsReported : TaskEvent
{
    public required int Turn { get; init; }
    public IReadOnlyList<string> Models { get; init; } = [];
}

public sealed record TurnUsage : TaskEvent
{
    public required int Turn { get; init; }
    public long InputTokens { get; init; }
    public long OutputTokens { get; init; }
    public long CachedInputTokens { get; init; }

    /// <summary>The tokens the session held at the turn's last model call. Zero where the provider did not say.</summary>
    public long SessionTokens { get; init; }

    /// <summary>How long the provider keeps what the turn wrote. Null where it did not say.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TimeSpan? KeptFor { get; init; }

    /// <summary>The fresh tokens of the turn's first model call. Null where the provider did not say.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? FirstCallFresh { get; init; }
}

/// <summary>The agent asked that its session end with the turn, and wrote what the sessions after it are to be told.</summary>
public sealed record HandedOver : TaskEvent
{
    public required int Turn { get; init; }
    public required string Note { get; init; }
}

/// <summary>The person asked the agent to hand over. It is no line of the talk: the turn that takes it is told of it.</summary>
public sealed record HandoverAsked : TaskEvent
{
    /// <summary>The person's words about what to keep. Empty where they gave none.</summary>
    public string Keep { get; init; } = "";
}

/// <summary>The open request for a hand-over ends, with no turn's end to end it.</summary>
public sealed record HandoverUnmade : TaskEvent
{
    public required string Why { get; init; }
}

/// <summary>A request for a hand-over that nothing has yet ended.</summary>
/// <param name="Seq">The number of the request in the log.</param>
/// <param name="At">When it was asked.</param>
/// <param name="Keep">The person's words about what to keep.</param>
public sealed record HandoverRequest(long Seq, DateTimeOffset At, string Keep)
{
    /// <summary>The last turn that took it; null while none has.</summary>
    public int? Turn { get; init; }

    /// <summary>Whether <see cref="Turn"/> is the follow-up, given because the turn before it wrote no note.</summary>
    public bool Again { get; init; }
}

/// <summary>One hand-over, asked for or not, as it ended.</summary>
/// <param name="Seq">The number in the log of the request, or, where nobody asked, of the note.</param>
/// <param name="At">When it was asked, or made where nobody asked.</param>
/// <param name="Asked">Whether the person asked for it.</param>
/// <param name="Ended">Whether the session ended.</param>
/// <param name="Note">What the agent wrote; empty where it wrote none, or it is withheld from this checkout.</param>
/// <param name="Reason">Why the session did not end; empty where it did.</param>
public sealed record HandoverRecord(long Seq, DateTimeOffset At, bool Asked, bool Ended, string Note, string Reason)
{
    /// <summary>The checkout whose quoted passages or evidence may have reached the note.</summary>
    public string? Checkout { get; init; }
}

/// <summary>
/// A turn's agent was given the evidence of these starts: the <c>shown</c> link of a reference, each to a
/// <see cref="StepStarted"/> of a task of the checkout that the reference names, whose checkout the session takes.
/// </summary>
public sealed record EvidenceShown : TaskEvent
{
    public required int Turn { get; init; }
    public required IReadOnlyList<RecordReference> Records { get; init; }
}

/// <summary>The agent used a tool in a turn: one of its harness's own, or one of salon's, recorded as salon serves it.</summary>
public sealed record TurnToolCall : TaskEvent
{
    public required int Turn { get; init; }
    public required string Name { get; init; }
    public string Input { get; init; } = "";
}

/// <summary>The session was compressed during a turn: earlier turns were replaced by a summary of them.</summary>
public sealed record TurnCompressed : TaskEvent
{
    public required int Turn { get; init; }
    public long TokensBefore { get; init; }

    /// <summary>Salon asked for it, where otherwise the session had grown to its limit.</summary>
    public bool Requested { get; init; }
}

/// <summary>The session is held no longer, so the next turn begins a new one.</summary>
public sealed record SessionLost : TaskEvent
{
    public required string SessionId { get; init; }

    /// <summary>The provider the conversation moved to, where the session was left because its role's provider changed. Empty otherwise.</summary>
    public string MovedTo { get; init; } = "";

    /// <summary>
    /// Salon gave the session up, large and unused for longer than the provider keeps what it wrote. Where this and
    /// <see cref="MovedTo"/> say nothing, the provider lost it.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ForAge { get; init; }
}

/// <summary>The owner of a plan has been told of something that happened to the plan, so that it is told once.</summary>
public sealed record OwnerTold : TaskEvent
{
    /// <summary>What it was told of.</summary>
    public required string Key { get; init; }

    /// <summary>The number of the thing said that told it. Zero where nothing was said: it had happened before the owner began.</summary>
    public long Line { get; init; }
}

/// <summary>The owner of a plan has given a step its brief. The server starts the step's task with it.</summary>
public sealed record OwnerBriefed : TaskEvent
{
    /// <summary>The step's address, as <c>SAL-PL-1b</c>.</summary>
    public required string Step { get; init; }

    public required string Text { get; init; }
}

/// <summary>The owner of a plan has asked for something to be done to a task of the plan. The server does it.</summary>
public sealed record OwnerAsked : TaskEvent
{
    /// <summary>What is asked: the name of the tool that asked it.</summary>
    public required string Kind { get; init; }

    /// <summary>The task's id.</summary>
    public required string Task { get; init; }

    public string Note { get; init; } = "";

    /// <summary>The id of the task whose merge it waits for. Empty where it waits for none.</summary>
    public string After { get; init; } = "";

    /// <summary>The tokens to add to the task's budget, where that is what is asked.</summary>
    public long Tokens { get; init; }

    /// <summary>The key of the escalation this acts on. Empty where it acts on none.</summary>
    public string About { get; init; } = "";

    /// <summary>The line for the person, where what is asked is put to them.</summary>
    public string Why { get; init; } = "";

    /// <summary>The territory a change to the plan proposes, its paths separated by commas. Empty where it proposes none.</summary>
    public string Territory { get; init; } = "";

    /// <summary>The numbers of the Specialists' requests that a proposed change answers.</summary>
    public IReadOnlyList<int> Requests { get; init; } = [];
}

/// <summary>An agent passed an escalation it was told of to the one above it. The server records it in the plan's log.</summary>
public sealed record PassedUp : TaskEvent
{
    /// <summary>The key the agent was told of it under.</summary>
    public required string Key { get; init; }

    public string Line { get; init; } = "";

    /// <summary>What the agent named it. Empty where it gave none, as in every log written before titles.</summary>
    public string Title { get; init; } = "";

    public SuggestedAct? Suggestion { get; init; }
}

/// <summary>What the owner of a plan asked for was done, or could not be.</summary>
public sealed record OwnerAskSettled : TaskEvent
{
    /// <summary>The number of the asking in the log.</summary>
    public long Ask { get; init; }

    public bool Done { get; init; }

    public string Message { get; init; } = "";
}

/// <summary>Someone other than the owner of a plan moved a task of it on, so what the owner has done to it counts no longer.</summary>
public sealed record OwnerActsReset : TaskEvent
{
    /// <summary>The task's id.</summary>
    public required string Task { get; init; }
}

/// <summary>Something the owner of a plan asked for that is not yet done or refused.</summary>
/// <param name="Seq">The number of the asking in the log.</param>
public sealed record OwnerAsk(long Seq, string Kind, string Task, string Note, string After, long Tokens = 0, string About = "")
{
    public string Why { get; init; } = "";

    public string Territory { get; init; } = "";

    public IReadOnlyList<int> Requests { get; init; } = [];
}

/// <summary>A turn the provider's usage limit ended.</summary>
/// <param name="Seq">The number of its ending in the log.</param>
/// <param name="Until">When the provider said it may be used again; null where it did not say.</param>
public sealed record LimitedTurn(long Seq, DateTimeOffset At, DateTimeOffset? Until);

/// <summary>A try at answering that failed: a turn that ended unsuccessfully, or one refused.</summary>
/// <param name="Seq">The number of its ending or refusal in the log.</param>
/// <param name="UpTo">What the turn was told of; null for a refusal, which was told of nothing.</param>
public sealed record FailedTry(long Seq, long? UpTo, string Problem)
{
    /// <summary>Whether it was a try at answering what was said at that line.</summary>
    public bool Reaches(long line) => UpTo is { } told ? line <= told : line < Seq;
}

/// <summary>A turn that ended well, and the number of the last thing said that it was told of.</summary>
public sealed record EndedTurn(int Turn, long UpTo);

/// <summary>One thing said, as a conversation's log holds it.</summary>
public sealed record Line(long Seq, DateTimeOffset At, string From, string Text)
{
    /// <summary>What the agent reported with this message. Null for a message sent with none, and in older logs.</summary>
    public MessageReport? Report { get; init; }

    /// <summary>The turn that was open when this was said. Null where none was, and in logs where no turn was started before it.</summary>
    public int? Turn { get; init; }

    /// <summary>The quoted passage the person asked about. Null for any other message.</summary>
    public QuoteReference? About { get; init; }

    /// <inheritdoc cref="Said.WordedBy"/>
    public string? WordedBy { get; init; }

    /// <summary>
    /// The checkout whose quoted passage or evidence <see cref="Report"/> may repeat, where it was sent after the line
    /// was said and so may repeat more than the line. Null where it can repeat none.
    /// </summary>
    public string? ReportCheckout { get; init; }

    /// <summary>
    /// On the last thing the agent said in a turn that has ended, well or not, the starts whose evidence the turn
    /// was given. Null on any other line. Each has its own checkout: the line may have been said before the
    /// evidence was given, and then has none.
    /// </summary>
    public IReadOnlyList<RecordReference>? Evidence { get; init; }

    /// <summary>
    /// The checkout whose quoted passage or evidence the line may repeat: that of <see cref="About"/>, for what the
    /// agent said, that of the session which said it, or that of the proposal or fork the line tells of. Null where
    /// it can repeat none.
    /// </summary>
    public string? Checkout { get; init; }

    /// <summary>
    /// On the last thing the agent said in a turn that succeeded, the numbers of the questions about a quoted
    /// passage that the turn answered. Null on any other line.
    /// </summary>
    public IReadOnlyList<long>? Answers { get; init; }
}

/// <summary>Where an escalation was passed up: the number of the pass-up in the log, its time, and the turn it was made in (null where none was open).</summary>
public sealed record PassedAtEntry(long Seq, DateTimeOffset At, int? Turn);

/// <summary>What a turn that salon gave on its own word left for the person to do, and the one place that says which events are a way to act.</summary>
public static class WaysToAct
{
    public static bool Offers(TaskEvent e) => e is TaskProposed or ForkPut or DraftMade or PassedUp { Suggestion: not null };
}

/// <summary>A turn ended well with no way to act, by its cause.</summary>
public sealed record ActGapped(int Turn, string Cause);

/// <summary>How the follow-up to a warned turn ended.</summary>
public enum ActOutcomeKind
{
    Offered,
    Confirmed,
    Unanswered,
}

/// <summary>A warned turn and its follow-up. <see cref="Outcome"/> is null until the follow-up finishes; <see cref="Line"/> is the line of a confirmation.</summary>
public sealed record ActOutcome(int Turn, int FollowUp, ActOutcomeKind? Outcome, string Line = "")
{
    /// <summary>The number in the log of the warned turn's last agent message; 0 where it said none.</summary>
    public long Reply { get; init; }
}

/// <summary>The state of a conversation, rebuilt by folding its log in order. The log is salon's record; a provider's kept session is a copy of it.</summary>
public sealed record ConversationState
{
    public const string Human = "human";
    public const string Agent = "agent";
    public const string Salon = "salon";

    /// <summary>How much of what was said before is given to a session that has to begin again, in characters.</summary>
    public const int RecapLimit = 12_000;

    /// <summary>The most of what the person said and decided that a session which begins is given, in characters.</summary>
    public const int SaidAndDecidedLimit = 16_000;

    /// <summary>
    /// The most of a line of salon's in it, and of any other entry. The answer to a line of salon's is beside that
    /// line's limit, with <see cref="EntryLimit"/> of its own; the person's words and their answer share one.
    /// </summary>
    private const int SalonEntryLimit = 2_000;
    private const int EntryLimit = 1_000;

    public static ConversationState Initial { get; } = new();

    public ImmutableList<Line> Lines { get; init; } = [];

    /// <summary>The session the provider is thought to hold. Null before the first turn and after the session was lost.</summary>
    public string? SessionId { get; init; }

    /// <summary>The provider that holds <see cref="SessionId"/>, by the last turn of the session that named one. Empty where no turn of it did, as in older logs.</summary>
    public string SessionProvider { get; init; } = "";

    public int Turns { get; init; }

    /// <summary>The turn that was started and has not finished: under way, or cut off.</summary>
    public int? OpenTurn { get; init; }

    /// <summary>The turn that ended well with no way to act, until it is warned of. Null otherwise.</summary>
    public ActGapped? ActGap { get; init; }

    /// <summary>One entry for each warned turn, settled when its follow-up finishes.</summary>
    public ImmutableList<ActOutcome> ActOutcomes { get; init; } = [];

    private ImmutableHashSet<int> Nudged { get; init; } = [];

    private string? OpenCause { get; init; }

    private int OpenActs { get; init; }

    private string? OpenNoAction { get; init; }

    /// <summary>When the turn in <see cref="OpenTurn"/> was started. Null when none is open.</summary>
    public DateTimeOffset? OpenSince { get; init; }

    /// <summary>
    /// The tokens the agent's session held at the last model call of its last turn. While a turn is under way and
    /// has not said, it is the turn before's. Zero where the last turn did not say. Unlike
    /// <see cref="SessionTokens"/> it is of a turn, and stands when the session is shortened, ended or lost after.
    /// </summary>
    public long ContextTokens { get; init; }

    /// <summary>The turn <see cref="ContextTokens"/> was said by.</summary>
    private int ContextTurn { get; init; }

    /// <summary>The number of the last thing said that a turn which succeeded was told of.</summary>
    public long AnsweredUpTo { get; init; }

    /// <summary>What the turn under way was told of.</summary>
    public long OpenUpTo { get; init; }

    /// <summary>The number of the last thing said that the session now held was told of, by a turn that finished or not.</summary>
    public long ToldUpTo { get; init; }

    /// <summary>By the number of a line, that of the first thing the agent said in a turn that was told of it.</summary>
    private ImmutableDictionary<long, long> FirstReplies { get; init; } = ImmutableDictionary<long, long>.Empty;

    /// <summary>The number in the log of the start of the turn under way.</summary>
    private long OpenFrom { get; init; }

    /// <summary>The questions kept from the turn under way.</summary>
    private IReadOnlyList<long>? OpenWithheld { get; init; }

    /// <summary>The report the turn under way sent. It belongs to the last message the turn says, so it moves to a message said after it.</summary>
    private MessageReport? Unplaced { get; init; }

    public int Compressions { get; init; }

    /// <summary>The mark of the standing text the session now held was last given. Null or empty when none is known.</summary>
    public string? StandingMark { get; init; }

    /// <summary>The session was compressed since a turn last began, so the standing text it holds may be a summary of it.</summary>
    public bool Shortened { get; init; }

    /// <summary>What the agent last wrote for its later sessions, when it ended one itself. Told to every session begun after.</summary>
    public string? Handover { get; init; }

    /// <summary>The starts whose evidence the turn under way has been given.</summary>
    private ImmutableList<RecordReference> Given { get; init; } = [];

    /// <summary>Whether the turn under way has already been given each of these.</summary>
    public bool HasGiven(IReadOnlyList<RecordReference> records) => records.All(Given.Contains);

    /// <summary>The checkout whose quoted passages or evidence the session now held was told of. Null where it was told of none.</summary>
    private string? SessionCheckout { get; init; }

    private string? HandoverCheckout { get; init; }

    /// <summary>
    /// The conversation as it may be told to a Desk of that checkout: without the questions, answers, reports,
    /// proposals, forks, hand-over and links to evidence that another checkout's quoted passages or evidence reached,
    /// and with a new session where the one held was told of them.
    /// </summary>
    /// <param name="checkout">The checkout that holds the repository's key now; null where that cannot be told, so that no quotation is told.</param>
    public ConversationState ToldTo(string? checkout)
    {
        bool Foreign(string? of) => of is not null && of != checkout;
        bool Linked(Line l) => l.Evidence?.Any(r => Foreign(r.Checkout)) == true;
        bool Late(Line l) => l.Report is not null && Foreign(l.ReportCheckout);
        var told = this with
        {
            Lines = Lines.Any(l => Foreign(l.Checkout) || Linked(l) || Late(l))
                ? Lines.Where(l => !Foreign(l.Checkout))
                    .Select(l => Linked(l) ? l with { Evidence = null } : l)
                    .Select(l => Late(l) ? l with { Report = null } : l)
                    .ToImmutableList()
                : Lines,
            Handover = Foreign(HandoverCheckout) ? null : Handover,
            Handovers = Handovers.Any(h => Foreign(h.Checkout))
                ? Handovers.Select(h => Foreign(h.Checkout) ? h with { Note = "" } : h).ToImmutableList()
                : Handovers,
            Proposals = Proposals.RemoveAll(p => Foreign(p.Checkout)),
            Forks = Forks.RemoveAll(f => Foreign(f.Checkout)),
            Drafts = Drafts.RemoveAll(d => Foreign(d.Made.Checkout)),
        };
        return Foreign(SessionCheckout) ? told with { SessionId = null, ToldUpTo = 0, StandingMark = null, Shortened = false } : told;
    }

    /// <summary>
    /// Whether what <see cref="Message"/> tells may repeat a quoted passage: a pending line, or, for a session that
    /// begins, a line said before, what was handed over, or, where it is told what was said and decided, a proposal
    /// or fork. Asked of what <see cref="ToldTo"/> gives, so that the passage is that checkout's.
    /// </summary>
    public bool TellsQuotation(bool first, bool saidAndDecided = false, bool stillWaiting = false) => first
        ? Lines.Any(l => l.Checkout is not null) || (Handover is not null && HandoverCheckout is not null)
            || (saidAndDecided && (Proposals.Any(p => p.Checkout is not null) || Forks.Any(f => f.Checkout is not null)))
            || (stillWaiting && (Proposals.Any(p => p.Checkout is not null && (p.Open || p.Waiting)) || Forks.Any(f => f.Checkout is not null && f.Open)))
        : Pending.Any(l => l.Checkout is not null);

    /// <summary>
    /// A hand-over the agent made in the turn under way, which takes effect if that turn ends well. Recorded once its
    /// request was closed ahead of the turn's end, which then adds no record of its own.
    /// </summary>
    private (int Turn, string Note, long Seq, DateTimeOffset At, bool Recorded)? HandingOver { get; init; }

    /// <summary>The person's request for a hand-over that nothing has yet ended; null when none is open.</summary>
    public HandoverRequest? HandoverRequest { get; init; }

    /// <summary>Every hand-over that has ended, asked for or not, oldest first.</summary>
    public ImmutableList<HandoverRecord> Handovers { get; init; } = [];

    /// <summary>The tokens the session now held was last said to hold. Zero where that is not known.</summary>
    public long SessionTokens { get; init; }

    /// <summary>
    /// How long the provider keeps what the session now held last wrote; null where no turn of it has said. A turn that
    /// says none leaves the earlier time, as what that turn wrote is still what the session holds.
    /// </summary>
    public TimeSpan? KeptFor { get; init; }

    /// <summary>
    /// When the last thing a turn itself recorded was written. The end of a turn does not count, as a turn that was cut
    /// off is ended only when salon next looks at the conversation.
    /// </summary>
    public DateTimeOffset? UsedAt { get; init; }

    /// <summary>What the agent has put to the human to approve, oldest first.</summary>
    public ImmutableList<Proposal> Proposals { get; init; } = [];

    /// <summary>The forks the agent has put to the human, oldest first, each with its answer.</summary>
    public ImmutableList<Fork> Forks { get; init; } = [];

    /// <summary>The lines that <see cref="AnsweredUpTo"/> has passed though no turn was given them, another checkout holding the repository's key.</summary>
    public ImmutableHashSet<long> Untold { get; init; } = [];

    /// <summary>The drafts the Desk has made, oldest first, those a later draft replaced among them.</summary>
    public ImmutableList<Draft> Drafts { get; init; } = [];

    /// <summary>
    /// What the agent recommends approving: the latest it made of each target in each checkout, less those it took
    /// back. Whether one still holds is for <see cref="Recommendable"/> to say.
    /// </summary>
    public ImmutableList<RecommendationMade> Recommendations { get; init; } = [];

    /// <summary>The tasks the agent has been told of, each with how it then stood and how many attempts it had made.</summary>
    public ImmutableHashSet<(string TaskId, string Standing, int Attempts)> Reported { get; init; } = [];

    /// <summary>What the owner of a plan has been told of, each with the number of the thing said that told it.</summary>
    public ImmutableDictionary<string, long> Told { get; init; } = ImmutableDictionary<string, long>.Empty;

    /// <summary>The briefs the owner of a plan has given, by the step's address. The last given for a step stands.</summary>
    public ImmutableDictionary<string, string> Briefs { get; init; } = ImmutableDictionary<string, string>.Empty;

    /// <summary>What the owner of a plan has asked for that is neither done nor refused, the oldest first.</summary>
    public ImmutableList<OwnerAsk> Asks { get; init; } = ImmutableList<OwnerAsk>.Empty;

    /// <summary>The escalations the agent has passed up, by the key it was told of each under, with its line.</summary>
    public ImmutableDictionary<string, string> Passed { get; init; } = ImmutableDictionary<string, string>.Empty;

    /// <summary>Where each of <see cref="Passed"/> was passed up, by the same key: its number in the log, its time and its turn.</summary>
    public ImmutableDictionary<string, PassedAtEntry> PassedAt { get; init; } = ImmutableDictionary<string, PassedAtEntry>.Empty;

    private ImmutableDictionary<long, int> TurnsOf { get; init; } = ImmutableDictionary<long, int>.Empty;

    /// <summary>
    /// The turn that was open when the event of that number in the log was appended, for a message, proposal, fork,
    /// draft, pass-up or owner's ask. Null where no turn was open, or the event is none of these.
    /// </summary>
    public int? TurnOf(long seq) => TurnsOf.TryGetValue(seq, out var turn) ? turn : null;

    private ImmutableDictionary<int, (string? Cause, string? Subject)> Started { get; init; } = ImmutableDictionary<int, (string? Cause, string? Subject)>.Empty;

    /// <summary>The <see cref="TurnStarted.Cause"/> and <see cref="TurnStarted.Subject"/> the turn began with. Both null for a turn not started in the log.</summary>
    public (string? Cause, string? Subject) StartOf(int turn) => Started.GetValueOrDefault(turn);

    /// <summary>The line to which the acts of a turn belong: the last thing the agent said in it. Null where it said none.</summary>
    public Line? RowOf(int turn) => Lines.FindLast(l => l.From == Agent && l.Turn == turn);

    /// <summary>The title and suggested act the agent gave with each of <see cref="Passed"/>, by the same key.</summary>
    public ImmutableDictionary<string, PassedNote> PassedWith { get; init; } = ImmutableDictionary<string, PassedNote>.Empty;

    /// <summary>
    /// The escalations the owner of a plan has asked something for that is still to be done, or that was done
    /// and may settle it. Bringing a task up to date settles nothing, and holds one only until it is done.
    /// </summary>
    public ImmutableHashSet<string> ActedOn { get; init; } = [];

    /// <summary>
    /// How many times the owner of a plan has acted on each task, by the task's id, since someone else last moved
    /// it on: what it asked for that counts and was done or is still to be.
    /// </summary>
    public ImmutableDictionary<string, int> Acts { get; init; } = ImmutableDictionary<string, int>.Empty;

    public string? LastProblem { get; init; }

    /// <summary>The number of the last turn's failing or refusal in the log. Zero when none has failed or been refused.</summary>
    public long ProblemAt { get; init; }

    /// <summary>
    /// The number of the last thing said that a turn which failed was told of, or that was said before a turn
    /// was refused. What was said after it has had no turn at all.
    /// </summary>
    public long FailedUpTo { get; init; }

    /// <summary>The tries at answering that failed, in the order of the log.</summary>
    public ImmutableList<FailedTry> FailedTries { get; init; } = [];

    /// <summary>The turns that ended well, in the order of the log.</summary>
    public ImmutableList<EndedTurn> EndedWell { get; init; } = [];

    /// <summary>Whether an abort cut the last turn.</summary>
    public bool Cut { get; init; }

    /// <summary>The number in the log of the last cut; 0 where no turn was cut.</summary>
    public long CutAt { get; init; }

    /// <summary>Whether the turn under way, or the last one, began its session.</summary>
    public bool OpenedSession { get; init; }

    /// <summary>
    /// What changes when a turn ends that neither answered nor failed, so that the same words are asked about again.
    /// </summary>
    public long Unspent => Math.Max(Limited?.Seq ?? 0, CutAt);

    /// <summary>How long no turn is given after one the provider's limit ended without saying when it resets.</summary>
    public static readonly TimeSpan UnknownLimitPause = TimeSpan.FromMinutes(15);

    /// <summary>The turn the provider's limit ended, while no turn has been started since. Null otherwise.</summary>
    public LimitedTurn? Limited { get; init; }

    /// <summary>
    /// Whether no turn is to be given yet because of the provider's limit: until the reset it named, or where it
    /// named none for <see cref="UnknownLimitPause"/>, which the person saying something ends.
    /// </summary>
    public bool HeldAtLimit(DateTimeOffset now) => Limited switch
    {
        null => false,
        { Until: { } until } => now < until,
        { Seq: var seq, At: var at } => now < at + UnknownLimitPause && !Lines.Any(l => l.From == Human && l.Seq > seq),
    };

    public long TokensUsed { get; init; }

    /// <summary>Every report of tokens, in the order of the log.</summary>
    public ImmutableList<Spent> Spending { get; init; } = [];

    /// <summary>The last turn started, with the provider and model it was given on.</summary>
    private (int Turn, string Provider, string Model) Began { get; init; } = (0, "", "");
    public long LastSeq { get; init; }

    /// <summary>What was said to the agent that no turn has yet answered, oldest first.</summary>
    public IEnumerable<Line> Pending => Lines.Where(l => l.From != Agent && l.Seq > AnsweredUpTo);

    /// <summary>Whether the person has said something no turn has answered. What salon alone has said waits for that.</summary>
    public bool Asked => Pending.Any(l => l.From == Human);

    public static ConversationState Fold(IEnumerable<TaskEvent> events) => events.Aggregate(Initial, (s, e) => s.Apply(e));

    public ConversationState Apply(TaskEvent e)
    {
        var next = e switch
        {
            Said { From: Agent } x when Unplaced is not null => this with
            {
                Lines = Lines
                    .Select(l => l.Report is not null && l.Seq > OpenFrom ? l with { Report = null } : l)
                    .Append(new Line(x.Seq, x.At, x.From, x.Text) { Report = Unplaced, Checkout = SessionCheckout })
                    .ToImmutableList(),
            },
            Said x => this with { Lines = Lines.Add(new Line(x.Seq, x.At, x.From, x.Text) { About = x.About, WordedBy = x.WordedBy, Checkout = x.From == Agent ? SessionCheckout : x.About?.Checkout ?? CheckoutOf(x.Tells) }) },
            MessageReported x when x.Turn == OpenTurn =>
                Lines.FindLastIndex(l => l.From == Agent && l.Seq > OpenFrom) is >= 0 and var at
                    ? this with
                    {
                        Unplaced = new MessageReport(x.Verdict, x.Findings),
                        Lines = Lines.SetItem(at, Lines[at] with { Report = new MessageReport(x.Verdict, x.Findings), ReportCheckout = SessionCheckout }),
                    }
                    : this with { Unplaced = new MessageReport(x.Verdict, x.Findings) },
            TurnStarted x => this with
            {
                OpenFrom = x.Seq,
                Unplaced = null,
                Turns = Math.Max(Turns, x.Turn),
                OpenTurn = x.Turn,
                OpenSince = x.At,
                OpenUpTo = x.UpTo,
                OpenWithheld = x.Withheld,
                OpenCause = x.Cause,
                Started = Started.SetItem(x.Turn, (x.Cause, x.Subject)),
                OpenActs = 0,
                OpenNoAction = null,
                OpenedSession = x.Fresh,
                StandingMark = x.Standing,
                Shortened = false,
                Began = (x.Turn, x.Provider, x.Model),
                SessionId = x.SessionId,
                SessionProvider = x.Provider.Length > 0 ? x.Provider : x.Fresh ? "" : SessionProvider,
                SessionCheckout = x.Fresh ? x.Quoting : x.Quoting ?? SessionCheckout,
                ToldUpTo = x.Fresh ? x.UpTo : Math.Max(ToldUpTo, x.UpTo),
                SessionTokens = x.Fresh ? 0 : SessionTokens,
                KeptFor = x.Fresh ? null : KeptFor,
                HandingOver = null,
                Limited = null,
                Cut = false,
                Given = [],
            },
            // Neither answered nor failed. A session the cut turn began may never have been kept, so another is begun.
            TurnFinished x when x.Turn == OpenTurn && x.Aborted => this with
            {
                OpenTurn = null,
                OpenSince = null,
                ContextTokens = ContextTurn == x.Turn ? ContextTokens : 0,
                HandingOver = null,
                Cut = true,
                CutAt = x.Seq,
                SessionId = OpenedSession ? null : SessionId,
                ToldUpTo = OpenedSession ? 0 : ToldUpTo,
                StandingMark = OpenedSession ? null : StandingMark,
            },
            // Neither answered nor failed: what it was told of stays pending and still the agent's.
            TurnFinished x when x.Turn == OpenTurn && x.AtLimit => this with
            {
                OpenTurn = null,
                OpenSince = null,
                ContextTokens = ContextTurn == x.Turn ? ContextTokens : 0,
                LastProblem = x.Problem,
                ProblemAt = x.Seq,
                Limited = new LimitedTurn(x.Seq, x.At, x.Until),
                HandingOver = null,
            },
            TurnFinished x when x.Turn == OpenTurn && x.Succeeded && HandingOver is { } over && over.Turn == x.Turn => this with
            {
                OpenTurn = null,
                OpenSince = null,
                ContextTokens = ContextTurn == x.Turn ? ContextTokens : 0,
                AnsweredUpTo = Math.Max(AnsweredUpTo, OpenUpTo),
                EndedWell = EndedWell.Add(new EndedTurn(x.Turn, OpenUpTo)),
                LastProblem = null,
                HandingOver = null,
                Handover = over.Note,
                HandoverCheckout = SessionCheckout,
                SessionId = null,
                ToldUpTo = 0,
                StandingMark = null,
                Shortened = false,
                SessionTokens = 0,
            },
            TurnFinished x when x.Turn == OpenTurn => this with
            {
                OpenTurn = null,
                OpenSince = null,
                ContextTokens = ContextTurn == x.Turn ? ContextTokens : 0,
                AnsweredUpTo = x.Succeeded ? Math.Max(AnsweredUpTo, OpenUpTo) : AnsweredUpTo,
                LastProblem = x.Succeeded ? null : x.Problem,
                ProblemAt = x.Succeeded ? ProblemAt : x.Seq,
                FailedUpTo = x.Succeeded ? FailedUpTo : Math.Max(FailedUpTo, OpenUpTo),
                EndedWell = x.Succeeded ? EndedWell.Add(new EndedTurn(x.Turn, OpenUpTo)) : EndedWell,
                FailedTries = x.Succeeded || x.GivenAgain ? FailedTries : FailedTries.Add(new FailedTry(x.Seq, OpenUpTo, x.Problem)),
                HandingOver = null,
            },
            HandedOver x when x.Turn == OpenTurn => this with { HandingOver = (x.Turn, x.Note, x.Seq, x.At, false) },
            // The session holds the evidence from here on, whatever becomes of the turn.
            EvidenceShown { Records.Count: > 0 } x => this with
            {
                SessionCheckout = x.Records[0].Checkout,
                Given = x.Turn == OpenTurn ? Given.AddRange(x.Records.Where(r => !Given.Contains(r))) : Given,
            },
            TurnRefused x => this with { LastProblem = x.Problem, ProblemAt = x.Seq, FailedUpTo = Math.Max(FailedUpTo, x.Seq), FailedTries = FailedTries.Add(new FailedTry(x.Seq, null, x.Problem)) },
            OwnerTold x => this with { Told = Told.SetItem(x.Key, x.Line) },
            OwnerBriefed x => this with { Briefs = Briefs.SetItem(x.Step, x.Text) },
            OwnerAsked x => this with
            {
                Asks = Asks.Add(new OwnerAsk(x.Seq, x.Kind, x.Task, x.Note, x.After, x.Tokens, x.About) { Why = x.Why, Territory = x.Territory, Requests = x.Requests }),
                ActedOn = x.About.Length > 0 ? ActedOn.Add(x.About) : ActedOn,
                Acts = Owner.Counts(x.Kind) ? Acts.SetItem(x.Task, Acts.GetValueOrDefault(x.Task) + 1) : Acts,
            },
            OwnerAskSettled x => this with
            {
                Asks = Asks.RemoveAll(ask => ask.Seq == x.Ask),
                ActedOn = Asks.Find(ask => ask.Seq == x.Ask) is { About.Length: > 0 } asked && (!x.Done || asked.Kind == Owner.UpdateTask) ? ActedOn.Remove(asked.About) : ActedOn,
                Acts = !x.Done && Asks.Find(ask => ask.Seq == x.Ask) is { } undone && Owner.Counts(undone.Kind) && Acts.GetValueOrDefault(undone.Task) > 0
                    ? Acts.SetItem(undone.Task, Acts[undone.Task] - 1)
                    : Acts,
            },
            OwnerActsReset x => this with { Acts = Acts.Remove(x.Task) },
            PassedUp x => this with { Passed = Passed.SetItem(x.Key, x.Line), PassedAt = PassedAt.SetItem(x.Key, new PassedAtEntry(x.Seq, x.At, OpenTurn)), PassedWith = PassedWith.SetItem(x.Key, new PassedNote(x.Title, x.Suggestion)) },
            TurnUsage x => this with
            {
                SessionTokens = x.SessionTokens > 0 ? x.SessionTokens : SessionTokens,
                KeptFor = x.KeptFor ?? KeptFor,
                ContextTokens = x.SessionTokens > 0 ? x.SessionTokens : ContextTokens,
                ContextTurn = x.SessionTokens > 0 ? x.Turn : ContextTurn,
                TokensUsed = TokensUsed + global::Salon.Core.Spending.Uncached(x.InputTokens, x.CachedInputTokens) + x.OutputTokens,
                Spending = Spending.Add(x.Turn == Began.Turn
                    ? new Spent(x.At, Began.Provider, Began.Model, x.InputTokens, x.OutputTokens, x.CachedInputTokens)
                    : new Spent(x.At, "", "", x.InputTokens, x.OutputTokens, x.CachedInputTokens)),
            },
            TurnCompressed => this with { Compressions = Compressions + 1, Shortened = true, SessionTokens = 0 },
            TaskProposed x => this with { Proposals = Proposals.Add(new Proposal(x, null) { Checkout = SessionCheckout }) },
            ForkPut x => this with { Forks = Forks.Add(new Fork(x, null) { Checkout = SessionCheckout }) },
            DraftMade x => this with { Drafts = Drafted(x) },
            RecommendationMade x => this with { Recommendations = Unrecommended(x.Target, x.Checkout).Add(x) },
            RecommendationWithdrawn x => this with { Recommendations = Unrecommended(x.Target, x.Checkout) },
            DraftClaimed x when Drafts.FindIndex(d => d.Made.Id == x.Id && d.Sendable) is >= 0 and var at =>
                this with { Drafts = Drafts.SetItem(at, Drafts[at] with { Claim = x }) },
            DraftClaimed x when Drafts.FindIndex(d => d.Made.Id == x.Id && !d.Ended && d.Claim is { } c && (c.Process == x.Process && c.ProcessStarted == x.ProcessStarted || x.Process == 0 && x.ChildProcess is not null && c.ChildProcess == x.ChildProcess && c.ChildStarted == x.ChildStarted)) is >= 0 and var at =>
                this with { Drafts = Drafts.SetItem(at, Drafts[at] with { Claim = x }) },
            DraftReleased x when Drafts.FindIndex(d => d.Made.Id == x.Id && d.Claim is not null) is >= 0 and var at =>
                this with { Drafts = Drafts.SetItem(at, Drafts[at] with { Claim = null }) },
            DraftSent x when Drafts.FindIndex(d => d.Made.Id == x.Id && !d.Ended) is >= 0 and var at =>
                this with { Drafts = Drafts.SetItem(at, Drafts[at] with { Sent = x, Claim = null }) },
            DraftDismissed x when Drafts.FindIndex(d => d.Made.Id == x.Id && !d.Ended) is >= 0 and var at =>
                this with { Drafts = Drafts.SetItem(at, Drafts[at] with { Dismissed = true }) },
            DraftWithdrawn x when Drafts.FindIndex(d => d.Made.Id == x.Id && d.Sendable) is >= 0 and var at =>
                // What salon closes is not taken back by the open turn, so that closing a draft gives the Desk no turn.
                this with { Drafts = Drafts.SetItem(at, Drafts[at] with { Withdrawal = x }), OpenActs = OpenActs - (x.By == DraftWithdrawn.Salon ? 0 : ActsTakenBack(Drafts[at])) },
            // The option's draft goes live with the answer, with the subject and checkout it took when the fork was put.
            ForkAnswered x when Forks.FindIndex(f => f.Put.Id == x.Id && f.Open) is >= 0 and var at =>
                this with
                {
                    Forks = Forks.SetItem(at, Forks[at] with { Answer = x }),
                    Drafts = Forks[at].Put.Options.FirstOrDefault(o => o.Id == x.Option)?.Draft is { } offered
                        ? Drafted(new DraftMade { Seq = x.Seq, At = x.At, Id = offered.Id, Act = offered.Act, Target = offered.Target, Subject = offered.Subject, Text = offered.Text, Checkout = offered.Checkout })
                        : Drafts,
                },
            ForkWithdrawn x when Forks.FindIndex(f => f.Put.Id == x.Id && f.Open) is >= 0 and var at =>
                // Nor is what the person dismisses or salon closes taken back, so that neither gives an agent a turn.
                this with { Forks = Forks.SetItem(at, Forks[at] with { Withdrawal = x }), OpenActs = OpenActs - (x.By is ForkWithdrawn.Person or ForkWithdrawn.Salon ? 0 : ActsTakenBack(Forks[at].Put.Seq)) },
            ForkReleased x when Forks.FindIndex(f => f.Put.Id == x.Id && f is { Answer: not null, Release: null }) is >= 0 and var at =>
                this with { Forks = Forks.SetItem(at, Forks[at] with { Release = x }) },
            ProposalDecided x when Proposals.FindIndex(p => p.Asked.Id == x.Id && p.Open) is >= 0 and var at =>
                this with { Proposals = Proposals.SetItem(at, Proposals[at] with { Decided = x, Claim = null }) },
            ProposalClaimed x when Proposals.FindIndex(p => p.Asked.Id == x.Id && (p.Open || p.Waiting)) is >= 0 and var at =>
                this with { Proposals = Proposals.SetItem(at, Proposals[at] with { Claim = x.Released ? null : x }) },
            WaitingProposalStarted x when Proposals.FindIndex(p => p.Asked.Id == x.Id && p.Waiting) is >= 0 and var at =>
                this with { Proposals = Proposals.SetItem(at, Proposals[at] with { Decided = Proposals[at].Decided! with { TaskId = x.TaskId }, Claim = null }) },
            ProposalHeld x when Proposals.FindIndex(p => p.Asked.Id == x.Id && p.Waiting) is >= 0 and var at =>
                this with { Proposals = Proposals.SetItem(at, Proposals[at] with { Held = true, HeldFor = x }) },
            ProposalDropped x when Proposals.FindIndex(p => p.Asked.Id == x.Id && p.Waiting) is >= 0 and var at =>
                this with { Proposals = Proposals.SetItem(at, Proposals[at] with { Dropped = true, Claim = null }) },
            ProposalWithdrawn x when Proposals.FindIndex(p => p.Asked.Id == x.Id && p.Withdrawable) is >= 0 and var at =>
                this with { Proposals = Proposals.SetItem(at, Proposals[at] with { Withdrawn = true }), OpenActs = OpenActs - ActsTakenBack(Proposals[at].Asked.Seq) },
            // Older logs hold the word that standing had, and the task is not to be told of again.
            TaskReported x => this with { Reported = Reported.Add((x.TaskId, x.Standing == "rejected" ? "declined" : x.Standing, x.Attempts)) },
            SessionLost x when x.SessionId == SessionId => this with { SessionId = null, ToldUpTo = 0, StandingMark = null, Shortened = false, SessionTokens = 0, KeptFor = null },
            _ => this,
        };

        if (e is TurnStarted || (OpenTurn is not null && e is TurnToolCall or TurnUsage or TurnCompressed or Said { From: Agent }))
        {
            next = next with { UsedAt = e.At };
        }

        if (OpenTurn is not null && e is Said { From: Agent })
        {
            // What it was told of is what was pending when it began, less what it was kept from.
            for (var i = Lines.Count - 1; i >= 0 && Lines[i].Seq > AnsweredUpTo; i--)
            {
                var line = Lines[i];
                if (line.From != Agent && line.Seq <= OpenUpTo && OpenWithheld?.Contains(line.Seq) != true && !FirstReplies.ContainsKey(line.Seq))
                {
                    next = next with { FirstReplies = next.FirstReplies.Add(line.Seq, e.Seq) };
                }
            }
        }

        if (OpenTurn is not null && WaysToAct.Offers(e))
        {
            next = next with { OpenActs = OpenActs + 1 };
        }

        if (OpenTurn is { } turn && e is Said or TaskProposed or ForkPut or DraftMade or PassedUp or OwnerAsked)
        {
            next = next with { TurnsOf = next.TurnsOf.SetItem(e.Seq, turn) };
            if (e is Said && next.Lines.Count > 0 && next.Lines[^1].Seq == e.Seq)
            {
                next = next with { Lines = next.Lines.SetItem(next.Lines.Count - 1, next.Lines[^1] with { Turn = turn }) };
            }
        }

        if (e is NoActionNeeded confirmed && confirmed.Turn == OpenTurn)
        {
            next = next with { OpenNoAction = confirmed.Line };
        }

        if (e is ActNudged nudged)
        {
            next = next with
            {
                ActGap = null,
                Nudged = Nudged.Add(nudged.Turn),
                ActOutcomes = ActOutcomes.Add(new ActOutcome(nudged.Turn, nudged.FollowUp, null)
                {
                    Reply = Lines.FindLast(l => l.From == Agent && l.Seq > OpenFrom)?.Seq ?? 0,
                }),
            };
        }

        if (e is TurnFinished closed && closed.Turn == OpenTurn)
        {
            var well = closed is { Succeeded: true, Aborted: false, AtLimit: false };
            var at = ActOutcomes.FindIndex(o => o.FollowUp == closed.Turn && o.Outcome is null);
            if (at >= 0)
            {
                var settled = !well ? ActOutcomes[at] with { Outcome = ActOutcomeKind.Unanswered }
                    : OpenActs > 0 ? ActOutcomes[at] with { Outcome = ActOutcomeKind.Offered }
                    : OpenNoAction is not null ? ActOutcomes[at] with { Outcome = ActOutcomeKind.Confirmed, Line = OpenNoAction }
                    : ActOutcomes[at] with { Outcome = ActOutcomeKind.Unanswered };
                next = next with { ActOutcomes = next.ActOutcomes.SetItem(at, settled) };
            }

            if (well && OpenActs == 0 && OpenNoAction is null && !Nudged.Contains(closed.Turn)
                && OpenCause is ActCauses.Escalation or ActCauses.Gate or ActCauses.Specialist)
            {
                next = next with { ActGap = new ActGapped(closed.Turn, OpenCause) };
            }
        }

        // A turn that moved past lines it was kept from told the agent none of them, and no later turn will.
        if (next.AnsweredUpTo > AnsweredUpTo && OpenWithheld is { Count: > 0 } kept)
        {
            next = next with { Untold = next.Untold.Union(kept) };
        }

        if (e is TurnFinished { Succeeded: true, Aborted: false, AtLimit: false } ended && ended.Turn == OpenTurn)
        {
            next = next.Answered(AnsweredUpTo, OpenUpTo, OpenWithheld, OpenFrom);
        }

        // Not only a turn that succeeded: what it said before it failed or was cut had the evidence behind it.
        if (e is TurnFinished finished && finished.Turn == OpenTurn && Given.Count > 0)
        {
            var reply = next.Lines.FindLastIndex(l => l.From == Agent && l.Seq > OpenFrom);
            next = next with
            {
                Lines = reply < 0 ? next.Lines : next.Lines.SetItem(reply, next.Lines[reply] with { Evidence = Given }),
                Given = [],
            };
        }

        return Handed(next, e) with { LastSeq = e.Seq };
    }

    /// <summary><paramref name="next"/> with the open request for a hand-over and the record of hand-overs as <paramref name="e"/> leaves them.</summary>
    private ConversationState Handed(ConversationState next, TaskEvent e)
    {
        switch (e)
        {
            case HandoverAsked x when HandoverRequest is null:
                return next with { HandoverRequest = new HandoverRequest(x.Seq, x.At, x.Keep) };
            // By the request's number, so that one recorded as the turn began is not taken by a turn never told of it.
            case TurnStarted x when HandoverRequest is { } request && x.Handover == request.Seq:
                return next with { HandoverRequest = request with { Turn = x.Turn, Again = request.Turn is not null } };
            case TurnFinished x when x.Turn == OpenTurn:
            {
                var taken = HandoverRequest is { } open && open.Turn == x.Turn ? open : null;
                var written = HandingOver is { } over && over.Turn == x.Turn;
                var well = x is { Succeeded: true, Aborted: false, AtLimit: false };
                // A first turn that ended well with no note leaves the request open for one follow-up.
                if (HandingOver is { Recorded: true } || (!written && (taken is null || (well && !taken.Again))))
                {
                    return next;
                }

                var reason = x.Aborted ? "The turn was stopped."
                    : !well ? x.Problem
                    : written ? ""
                    : "The agent wrote no note.";
                var record = new HandoverRecord(
                    taken?.Seq ?? HandingOver!.Value.Seq,
                    taken?.At ?? HandingOver!.Value.At,
                    taken is not null,
                    well && written,
                    written ? HandingOver!.Value.Note : "",
                    reason) { Checkout = SessionCheckout };
                return next with { Handovers = next.Handovers.Add(record), HandoverRequest = taken is null ? next.HandoverRequest : null };
            }

            case TurnRefused x when OpenTurn is null && HandoverRequest is not null:
                return Unmade(next, x.Problem);
            case HandoverUnmade x when HandoverRequest is not null:
                return Unmade(next, x.Why);
            // No new session is asked for a note. Age gives up no session a request is to be taken in.
            case SessionLost x when x.SessionId == SessionId && HandoverRequest is not null:
                return Unmade(next, x.MovedTo.Length > 0
                    ? "The role's provider changed, so the session could not be resumed."
                    : "The session was lost, so it could not be resumed.");
            default:
                return next;
        }
    }

    private ConversationState Unmade(ConversationState next, string why) => next with
    {
        HandoverRequest = null,
        Handovers = next.Handovers.Add(new HandoverRecord(HandoverRequest!.Seq, HandoverRequest.At, true, false, "", why)),
        // Only the note of the turn that took this request: another turn's is a hand-over of its own.
        HandingOver = next.HandingOver is { } over && over.Turn == HandoverRequest.Turn ? over with { Recorded = true } : next.HandingOver,
    };

    private ImmutableList<RecommendationMade> Unrecommended(string target, string checkout) =>
        Recommendations.RemoveAll(r => r.Target == target && r.Checkout == checkout);

    /// <summary>The drafts with <paramref name="made"/> added, and a live draft for the same target and act replaced.</summary>
    private ImmutableList<Draft> Drafted(DraftMade made) => Drafts
        .Select(d => d.Current && d.Made.Target == made.Target && d.Made.Act == made.Act ? d with { Replaced = true } : d)
        .Append(new Draft(made))
        .ToImmutableList();

    /// <summary>
    /// How many of the open turn's ways to act end with the withdrawal of this draft: it, and those it replaced in the same turn.
    /// </summary>
    private int ActsTakenBack(Draft withdrawn) => OpenTurn is { } turn
        ? Drafts.Count(d => !d.Ended && d.Made.Target == withdrawn.Made.Target && d.Made.Act == withdrawn.Made.Act && TurnOf(d.Made.Seq) == turn)
        : 0;

    /// <summary>One where the open turn made the fork or proposal of that number in the log, which is withdrawn; none where an earlier turn did.</summary>
    private int ActsTakenBack(long made) => OpenTurn is { } turn && TurnOf(made) == turn ? 1 : 0;

    /// <summary>The checkout of the proposal or fork of that id; null where it has none, or there is no such one.</summary>
    private string? CheckoutOf(string? id) => id is null
        ? null
        : Proposals.Find(p => p.Asked.Id == id)?.Checkout ?? Forks.Find(f => f.Put.Id == id)?.Checkout;

    /// <summary>
    /// Marks the turn's last reply with the questions it answered: those pending when it began that it was not kept
    /// from. One an earlier turn was kept from is passed over for good, and no later turn is told it.
    /// </summary>
    private ConversationState Answered(long after, long upTo, IReadOnlyList<long>? withheld, long from)
    {
        var questions = Lines.Where(l => l.About is not null && l.Seq > after && l.Seq <= upTo && withheld?.Contains(l.Seq) != true).Select(l => l.Seq).ToList();
        var reply = questions.Count > 0 ? Lines.FindLastIndex(l => l.From == Agent && l.Seq > from) : -1;
        return reply < 0 ? this : this with { Lines = Lines.SetItem(reply, Lines[reply] with { Answers = questions }) };
    }

    /// <summary>
    /// What a turn is told: the pending things said, each marked with who said it when salon said any of them.
    /// A session that begins is first told what the agent is, and, where the conversation is older than the
    /// session, the end of what was said before, after what the person said and decided that the end does not
    /// hold, where that is asked for. A session that may already have been told some of it, by a
    /// turn that did not finish, is told so. A session compressed since its last turn began is told what the
    /// agent is again. A session that begins after the agent ended one itself is told what it then wrote
    /// to be kept. Whatever is under a mark of who said it is set in from the
    /// margin, so that nothing said can pass for a mark.
    /// </summary>
    /// <param name="standing">What the agent is and how it is to behave, told once to each session.</param>
    /// <param name="again">The standing text has changed since the session was told it, so a session in being is told it again.</param>
    /// <param name="aside">Something salon has to tell a session in being at this turn only, which is not in the log.</param>
    /// <param name="opening">What a session that begins is told after the standing text, as things then stand. No other session is told it.</param>
    /// <param name="evidence">What salon supplies with a pending question about a quoted passage. It is set in under a mark of salon's own.</param>
    /// <param name="saidAndDecided">Whether a session that begins is told what the person said and decided.</param>
    public string Message(bool first, string standing, bool again = false, string? aside = null, string? opening = null, Func<QuoteReference, string>? evidence = null, bool saidAndDecided = false)
    {
        aside = first || string.IsNullOrWhiteSpace(aside) ? null : aside.Trim();
        again &= !first;
        var shortened = Shortened && !first && !again;
        var pending = Pending.ToList();
        var sb = new StringBuilder();
        if (first)
        {
            sb.Append(standing.Trim()).Append('\n');
            if (!string.IsNullOrWhiteSpace(opening))
            {
                sb.Append('\n').Append(opening.Trim()).Append('\n');
            }

            if (!string.IsNullOrWhiteSpace(Handover))
            {
                sb.Append("\n## What you kept\n\nYou ended an earlier session yourself, and wrote this for the sessions after it:\n\n");
                sb.Append(Fenced(Handover.Trim())).Append('\n');
            }

            // What the agent said comes after what it was answering, so it is never pending and always before.
            var before = Lines.Where(l => l.From == Agent || l.Seq <= AnsweredUpTo).ToList();
            var held = before.Select(l => $"{Who(l.From)}:\n{SetIn(l.Text)}").ToList();
            var recap = string.Join('\n', held);
            // Before the first turn no session has been, so there is nothing one could have lost.
            var kept = saidAndDecided && Turns > 0 ? SaidAndDecided(before.Skip(before.Count - Whole(recap, held, RecapLimit))) : "";
            sb.Append(kept);
            if (before.Count > 0)
            {
                sb.Append("\n## What was said before\n\nThis conversation is older than your memory of it. It ended like this:\n\n");
                sb.Append(Fenced(Ending(recap, RecapLimit))).Append('\n');
            }

            if (before.Count > 0 || kept.Length > 0)
            {
                sb.Append("\n## Now\n");
            }

            sb.Append('\n');
        }

        if (again)
        {
            sb.Append("[Salon]\n  What you are and how you are to behave has changed. This replaces what you were told when this session began:\n\n");
            sb.Append(SetIn(standing.Trim())).Append("\n\n");
        }

        if (shortened)
        {
            sb.Append("[Salon]\n  Your memory of this session was shortened to a summary. What you are and how you are to behave has not changed, and is given again whole:\n\n");
            sb.Append(SetIn(standing.Trim())).Append("\n\n");
        }

        if (aside is not null)
        {
            sb.Append("[Salon]\n").Append(SetIn(aside)).Append("\n\n");
        }

        var retold = !first && pending.Any(l => l.Seq <= ToldUpTo);
        if (retold)
        {
            sb.Append("[Salon]\n  The turn before this one failed or did not finish. You may already have been told some of what follows; answer it once.\n\n");
        }

        // A session that begins is asked for no note.
        var handover = first ? null : HandoverRequest;

        // What salon has to tell comes first, so that the person's words are read knowing it.
        var marked = again || shortened || aside is not null || retold || handover is not null || pending.Any(l => l.From == Salon || l.About is not null);
        foreach (var line in pending.OrderBy(l => l.From == Salon ? 0 : 1))
        {
            sb.Append(marked ? $"[{Who(line.From)}]\n{SetIn(line.Text)}\n\n" : $"{line.Text}\n\n");
            if (line.About is { } about && evidence is not null)
            {
                sb.Append("[Salon]\n").Append(SetIn(evidence(about))).Append("\n\n");
            }
        }

        if (handover is { Turn: not null })
        {
            sb.Append("[Salon]\n").Append(SetIn(Texts.Template("handover-unwritten").Trim())).Append("\n\n");
        }
        else if (handover is not null)
        {
            sb.Append("[Salon]\n").Append(SetIn(Texts.Fill("handover-asked", new Dictionary<string, string> { ["handOver"] = Desk.HandOver }).Trim())).Append("\n\n");
            if (handover.Keep.Trim() is { Length: > 0 } keep)
            {
                sb.Append("[Salon]\n  What the user asks you to keep, in their words:\n\n");
                sb.Append($"[{Who(Human)}]\n{SetIn(keep)}\n\n");
            }
        }

        return sb.ToString().TrimEnd('\n') + "\n";
    }

    /// <summary>
    /// The last whole lines of a recap that fit, so that a cut never leaves the middle of a set-in line standing
    /// at the margin, where it could pass for a mark of who spoke.
    /// </summary>
    private static string Ending(string recap, int limit)
    {
        if (recap.Length <= limit)
        {
            return recap;
        }

        var lines = recap.Split('\n');
        var kept = new List<string>();
        var room = limit;
        for (var i = lines.Length - 1; i >= 0 && lines[i].Length + 1 <= room; i--)
        {
            kept.Insert(0, lines[i]);
            room -= lines[i].Length + 1;
        }

        // One line longer than everything allowed is cut, and stays set in.
        if (kept.Count == 0)
        {
            kept.Add("  …" + lines[^1][^Math.Min(lines[^1].Length, limit)..].TrimStart());
        }

        return "[earlier lines removed]\n" + string.Join('\n', kept);
    }

    /// <summary>How many of the last entries of a recap <see cref="Ending"/> keeps whole.</summary>
    private static int Whole(string recap, IReadOnlyList<string> entries, int limit)
    {
        if (recap.Length <= limit)
        {
            return entries.Count;
        }

        var whole = 0;
        var room = limit;
        while (whole < entries.Count && entries[^(whole + 1)].Length + 1 <= room)
        {
            room -= entries[^(whole + 1)].Length + 1;
            whole++;
        }

        return whole;
    }

    /// <summary>The proposals, forks and questions of the agent's own that still wait, each as a session that begins is told of it.</summary>
    public IEnumerable<string> StillWaiting() =>
        Proposals.Where(p => p.Open || p.Waiting).Select(p => Entry(p)).Concat(Forks.Where(f => f.Open).Select(f => Entry(f)));

    /// <summary>
    /// The part of a new session's message that holds what the end of the talk does not: the proposals and forks,
    /// salon's lines of the person's decisions, and the person's words, each line with the first answer to it.
    /// Empty where there is nothing to hold.
    /// </summary>
    /// <param name="reached">The lines the end of the talk holds whole.</param>
    private string SaidAndDecided(IEnumerable<Line> reached)
    {
        const int waiting = 0, decision = 1, words = 2;
        var found = new List<(int Rank, long At, string Text)>();
        foreach (var proposal in Proposals)
        {
            found.Add((proposal.Open || proposal.Waiting ? waiting : decision, proposal.Decided?.Seq ?? proposal.Asked.Seq, Entry(proposal)));
        }

        foreach (var fork in Forks)
        {
            found.Add((fork.Open ? waiting : decision, fork.Answer?.Seq ?? fork.Put.Seq, Entry(fork)));
        }

        // A key whose line is 0, or was withheld from this checkout, finds no line here, and so counts for nothing.
        var decisions = Told.Where(t => TellsDecision(t.Key)).Select(t => t.Value).ToHashSet();
        var recapped = reached.Select(l => l.Seq).ToHashSet();
        var said = Lines.Where(l => l.From == Agent).ToDictionary(l => l.Seq);
        foreach (var line in Lines.Where(l => l.From != Agent && l.Seq <= AnsweredUpTo && !recapped.Contains(l.Seq)))
        {
            var decided = decisions.Contains(line.Seq);
            if (decided || line.From == Human)
            {
                var reply = FirstReplies.TryGetValue(line.Seq, out var seq) ? said.GetValueOrDefault(seq) : null;
                found.Add((decided ? decision : words, line.Seq, Exchange(line, reply, decided)));
            }
        }

        var entries = found.OrderBy(e => e.Rank).ThenByDescending(e => e.At).Select(e => e.Text).ToList();
        var part = "";
        for (var count = 1; count <= entries.Count; count++)
        {
            var longer = Part(entries.Take(count), entries.Count - count);
            if (longer.Length > SaidAndDecidedLimit)
            {
                break;
            }

            part = longer;
        }

        return part;
    }

    private static string Part(IEnumerable<string> entries, int left) =>
        "\n## What the person said and decided\n\n"
        + "The end of the talk does not hold this. Waiting proposals and forks come first, then the user's decisions, then the user's words, each newest first.\n\n"
        + Fenced(string.Join('\n', entries)) + '\n'
        + (left > 0 ? $"\n{left} {(left == 1 ? "entry is" : "entries are")} left out for room.\n" : "");

    private static bool TellsDecision(string key) =>
        key.StartsWith("change:", StringComparison.Ordinal) || key.StartsWith("answered:", StringComparison.Ordinal)
        || key.StartsWith("landed:", StringComparison.Ordinal) || key.StartsWith("rejected:", StringComparison.Ordinal)
        || Owner.RevisedKey(key)
        || (key.StartsWith("news:", StringComparison.Ordinal) && key.EndsWith(":declined", StringComparison.Ordinal));

    private string Entry(Proposal proposal)
    {
        var task = proposal.Decided?.TaskId;
        var stands = proposal switch
        {
            { Withdrawn: true } => "withdrawn before the user decided it. It no longer waits.",
            { Open: true } => "waits for the user's decision.",
            { Decided.Approved: false } => "the user declined it. It no longer waits.",
            { Dropped: true } => "the user approved it, then dropped it before its task was made. It no longer waits.",
            { Waiting: true, Held: true } => "the user approved it. Work it waits on ended unmerged, so it still waits, for the user to start or drop it.",
            { Waiting: true } => "the user approved it. It still waits on other work or a fork, and can no longer be withdrawn.",
            _ when Reported.Any(r => r.TaskId == task && Desk.DeclinedStanding(r.Standing)) =>
                $"the user approved it, and later declined its task `{task}`. It no longer waits.",
            _ => $"the user approved it{(task is null ? "" : $", and its task is `{task}`")}. It no longer waits.",
        };

        var details = new List<string> { $"Name: {Desk.OneLine(proposal.Asked.Name)}" };
        if (proposal.Decided is { Note.Length: > 0 } noted)
        {
            details.Add($"The user's reason: {noted.Note}");
        }

        if (proposal.Decided?.Description is { } changed)
        {
            details.Add($"The user changed what it asks to: {changed}");
        }

        return Trimmed($"Proposal {proposal.Asked.Id}: {stands}\n{SetIn(string.Join('\n', details))}", EntryLimit);
    }

    private static string Entry(Fork fork)
    {
        var stands = fork switch
        {
            { Open: true, Put.Advice: true } => "advice the user has not answered. No work waits on it.",
            { Open: true } => "waits for the user's answer.",
            { Answer: null } => "withdrawn. It no longer waits.",
            _ => "the user answered it. It no longer waits.",
        };

        var options = fork.Put.Options;
        string Option(string letter) => options.FirstOrDefault(o => o.Id == letter) is { } option ? $"{letter} ({Desk.OneLine(option.Label)})" : letter;
        var details = new List<string>();
        var taken = fork.Answer?.Option ?? "";
        if (taken.Length > 0)
        {
            details.Add($"The user took option {taken}.");
        }

        if (fork.Answer is { Words.Length: > 0 } answer)
        {
            details.Add($"The user's words: {answer.Words}");
        }

        // After the person's words, so that a long label cannot push them past the cut.
        if (options.Any(o => o.Id == taken))
        {
            details.Add($"The option taken: {Option(taken)}");
        }

        details.Add($"Asked: {Desk.OneLine(fork.Put.Fork)}");
        if (fork.Open && options.Count > 0)
        {
            details.Add($"Options: {string.Join("; ", options.Select(o => Option(o.Id)))}");
        }

        return Trimmed($"{(fork.IsQuestion ? "Question" : "Fork")} {fork.Put.Id}: {stands}\n{SetIn(string.Join('\n', details))}", EntryLimit);
    }

    /// <summary>
    /// A line with the first answer to it. A line that tells of a decision is cut by itself, and so is its answer. The
    /// person's words share one entry's room with theirs, so that long words do not leave out the answer.
    /// </summary>
    private static string Exchange(Line line, Line? reply, bool decided)
    {
        var said = $"{Who(line.From)}:\n{SetIn(line.Text)}";
        var limit = decided ? SalonEntryLimit : EntryLimit;
        if (reply is null)
        {
            return Trimmed(said, limit);
        }

        var answer = $"{Who(reply.From)}:\n{SetIn(reply.Text)}";
        if (decided)
        {
            return $"{Trimmed(said, limit)}\n{Trimmed(answer, EntryLimit)}";
        }

        var room = limit - 1;
        var first = Trimmed(said, Math.Max(room - answer.Length, Math.Min(said.Length, room - room / 3)));
        return $"{first}\n{Trimmed(answer, room - first.Length)}";
    }

    private static string Trimmed(string text, int limit)
    {
        const string mark = " […cut]";
        if (text.Length <= limit)
        {
            return text;
        }

        var end = limit - mark.Length;
        if (char.IsHighSurrogate(text[end - 1]))
        {
            end--;
        }

        return text[..end].TrimEnd() + mark;
    }

    private static string SetIn(string text) =>
        string.Join('\n', text.ReplaceLineEndings("\n").Split('\n').Select(line => "  " + line));

    private static string Who(string from) => from switch
    {
        Human => "The user",
        Agent => "You",
        _ => "Salon",
    };

    internal static string Fenced(string text)
    {
        var longest = 0;
        var streak = 0;
        foreach (var c in text)
        {
            streak = c == '~' ? streak + 1 : 0;
            longest = Math.Max(longest, streak);
        }

        var fence = new string('~', Math.Max(3, longest + 1));
        return $"{fence}\n{text}\n{fence}";
    }
}
