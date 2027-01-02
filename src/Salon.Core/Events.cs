using System.Text.Json.Serialization;

namespace Salon.Core;

public enum TaskOutcome
{
    Running,
    AwaitingGate,
    Approved,
    Rejected,
    Escalated,
    BudgetExceeded,

    /// <summary>The provider's usage limit ended a step: nothing was found wrong, and the task waits to be resumed.</summary>
    ProviderLimit,

    /// <summary>A pause holds the task (SAL-CN-15): nothing drives it, and it goes on once resumed.</summary>
    Paused,
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(TaskStarted), "taskStarted")]
[JsonDerivedType(typeof(TaskNamed), "taskNamed")]
[JsonDerivedType(typeof(ConceptAddressed), "conceptAddressed")]
[JsonDerivedType(typeof(ChangeDescribed), "changeDescribed")]
[JsonDerivedType(typeof(FollowUpLeft), "followUpLeft")]
[JsonDerivedType(typeof(FrictionReported), "frictionReported")]
[JsonDerivedType(typeof(StepStarted), "stepStarted")]
[JsonDerivedType(typeof(StepSessionLost), "stepSessionLost")]
[JsonDerivedType(typeof(RightsGranted), "rightsGranted")]
[JsonDerivedType(typeof(AgentOutput), "agentOutput")]
[JsonDerivedType(typeof(FileChanged), "fileChanged")]
[JsonDerivedType(typeof(UsageReported), "usageReported")]
[JsonDerivedType(typeof(ModelsReported), "modelsReported")]
[JsonDerivedType(typeof(ProviderVersionReported), "providerVersionReported")]
[JsonDerivedType(typeof(TurnModelsReported), "turnModelsReported")]
[JsonDerivedType(typeof(SessionCompressed), "sessionCompressed")]
[JsonDerivedType(typeof(SessionCompressionFailed), "sessionCompressionFailed")]
[JsonDerivedType(typeof(LibraryBranchLeft), "libraryBranchLeft")]
[JsonDerivedType(typeof(ScopeViolation), "scopeViolation")]
[JsonDerivedType(typeof(FilesPutBack), "filesPutBack")]
[JsonDerivedType(typeof(CheckResult), "checkResult")]
[JsonDerivedType(typeof(CheckSkipped), "checkSkipped")]
[JsonDerivedType(typeof(ToolCallStarted), "toolCallStarted")]
[JsonDerivedType(typeof(ToolCallFinished), "toolCallFinished")]
[JsonDerivedType(typeof(ToolCallRefused), "toolCallRefused")]
[JsonDerivedType(typeof(ResourceQueued), "resourceQueued")]
[JsonDerivedType(typeof(ResourceGranted), "resourceGranted")]
[JsonDerivedType(typeof(StartQueued), "startQueued")]
[JsonDerivedType(typeof(StartAdmitted), "startAdmitted")]
[JsonDerivedType(typeof(MergeQueued), "mergeQueued")]
[JsonDerivedType(typeof(MergeTurnCame), "mergeTurnCame")]
[JsonDerivedType(typeof(StepFinished), "stepFinished")]
[JsonDerivedType(typeof(LoopIteration), "loopIteration")]
[JsonDerivedType(typeof(Escalated), "escalated")]
[JsonDerivedType(typeof(GateOpened), "gateOpened")]
[JsonDerivedType(typeof(GateDecided), "gateDecided")]
[JsonDerivedType(typeof(GateSentBack), "gateSentBack")]
[JsonDerivedType(typeof(Retried), "retried")]
[JsonDerivedType(typeof(WaitSet), "waitSet")]
[JsonDerivedType(typeof(WaitEnded), "waitEnded")]
[JsonDerivedType(typeof(BudgetRaised), "budgetRaised")]
[JsonDerivedType(typeof(BudgetAdded), "budgetAdded")]
[JsonDerivedType(typeof(GivenUp), "givenUp")]
[JsonDerivedType(typeof(BudgetExceeded), "budgetExceeded")]
[JsonDerivedType(typeof(ProviderLimitReached), "providerLimitReached")]
[JsonDerivedType(typeof(StepHeld), "stepHeld")]
[JsonDerivedType(typeof(ProviderLimitResumed), "providerLimitResumed")]
[JsonDerivedType(typeof(TaskPaused), "taskPaused")]
[JsonDerivedType(typeof(TaskResumed), "taskResumed")]
[JsonDerivedType(typeof(TerritoryTaken), "territoryTaken")]
[JsonDerivedType(typeof(DriverDied), "driverDied")]
[JsonDerivedType(typeof(TaskFinished), "taskFinished")]
[JsonDerivedType(typeof(SummaryRecorded), "summaryRecorded")]
[JsonDerivedType(typeof(OutcomeRecorded), "outcomeRecorded")]
[JsonDerivedType(typeof(Merged), "merged")]
[JsonDerivedType(typeof(SquashMade), "squashMade")]
[JsonDerivedType(typeof(MergeHeld), "mergeHeld")]
[JsonDerivedType(typeof(MergeReopened), "mergeReopened")]
[JsonDerivedType(typeof(BroughtUpToDate), "broughtUpToDate")]
[JsonDerivedType(typeof(ConflictBegun), "conflictBegun")]
[JsonDerivedType(typeof(UpToDateHeld), "upToDateHeld")]
[JsonDerivedType(typeof(BranchTagged), "branchTagged")]
[JsonDerivedType(typeof(Said), "said")]
[JsonDerivedType(typeof(TurnStarted), "turnStarted")]
[JsonDerivedType(typeof(ActNudged), "actNudged")]
[JsonDerivedType(typeof(NoActionNeeded), "noActionNeeded")]
[JsonDerivedType(typeof(TurnFinished), "turnFinished")]
[JsonDerivedType(typeof(TurnRefused), "turnRefused")]
[JsonDerivedType(typeof(TurnUsage), "turnUsage")]
[JsonDerivedType(typeof(SessionLost), "sessionLost")]
[JsonDerivedType(typeof(TurnToolCall), "turnToolCall")]
[JsonDerivedType(typeof(TaskProposed), "taskProposed")]
[JsonDerivedType(typeof(ProposalRefused), "proposalRefused")]
[JsonDerivedType(typeof(ForkPut), "forkPut")]
[JsonDerivedType(typeof(ForkAnswered), "forkAnswered")]
[JsonDerivedType(typeof(ForkWithdrawn), "forkWithdrawn")]
[JsonDerivedType(typeof(ForkReleased), "forkReleased")]
[JsonDerivedType(typeof(DraftMade), "draftMade")]
[JsonDerivedType(typeof(DraftClaimed), "draftClaimed")]
[JsonDerivedType(typeof(DraftReleased), "draftReleased")]
[JsonDerivedType(typeof(DraftSent), "draftSent")]
[JsonDerivedType(typeof(DraftDismissed), "draftDismissed")]
[JsonDerivedType(typeof(DraftWithdrawn), "draftWithdrawn")]
[JsonDerivedType(typeof(RecommendationMade), "recommendationMade")]
[JsonDerivedType(typeof(RecommendationWithdrawn), "recommendationWithdrawn")]
[JsonDerivedType(typeof(ProposalDecided), "proposalDecided")]
[JsonDerivedType(typeof(ProposalWithdrawn), "proposalWithdrawn")]
[JsonDerivedType(typeof(ProposalClaimed), "proposalClaimed")]
[JsonDerivedType(typeof(WaitingProposalStarted), "waitingProposalStarted")]
[JsonDerivedType(typeof(ProposalHeld), "proposalHeld")]
[JsonDerivedType(typeof(ProposalDropped), "proposalDropped")]
[JsonDerivedType(typeof(TaskReported), "taskReported")]
[JsonDerivedType(typeof(TurnCompressed), "turnCompressed")]
[JsonDerivedType(typeof(HandedOver), "handedOver")]
[JsonDerivedType(typeof(HandoverAsked), "handoverAsked")]
[JsonDerivedType(typeof(HandoverUnmade), "handoverUnmade")]
[JsonDerivedType(typeof(EvidenceShown), "evidenceShown")]
[JsonDerivedType(typeof(OwnerTold), "ownerTold")]
[JsonDerivedType(typeof(OwnerBriefed), "ownerBriefed")]
[JsonDerivedType(typeof(OwnerAsked), "ownerAsked")]
[JsonDerivedType(typeof(OwnerAskSettled), "ownerAskSettled")]
[JsonDerivedType(typeof(PassedUp), "passedUp")]
[JsonDerivedType(typeof(OwnerActsReset), "ownerActsReset")]
[JsonDerivedType(typeof(QuestionAsked), "questionAsked")]
[JsonDerivedType(typeof(ChoicesOffered), "choicesOffered")]
[JsonDerivedType(typeof(QuestionReplied), "questionReplied")]
[JsonDerivedType(typeof(QuestionWithdrawn), "questionWithdrawn")]
[JsonDerivedType(typeof(QuestionRecorded), "questionRecorded")]
[JsonDerivedType(typeof(ReportSent), "reportSent")]
[JsonDerivedType(typeof(MessageReported), "messageReported")]
public abstract record TaskEvent
{
    public long Seq { get; init; }
    public DateTimeOffset At { get; init; }

    /// <summary>
    /// Whether a build that never saw this event may read past its line. It is written as <c>"passable":true</c>, only
    /// where true. An event is marked only where a build that skipped it would show the same task and act in the same
    /// way: no budget, limit, gate, wait, resume, check, landing or decision reads it, no fold of
    /// <see cref="TaskState"/> or <see cref="TaskView"/> changes because of it, and no <see cref="Delivery"/> turns
    /// on it. Where the author is unsure, the event is not marked.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public virtual bool Passable => false;
}

/// <summary>A plan a task rewrites in place, and its document as a path in the repository.</summary>
public sealed record RewrittenPlanStart(string Plan, string Document);

public sealed record TaskStarted : TaskEvent
{
    public required string TaskId { get; init; }
    public required string WorkflowId { get; init; }

    /// <summary>
    /// <see cref="Workflow.GrantName"/> of the workflow the task started with. Null where it had none, and in a log from
    /// before it was recorded.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? WorkflowGrantName { get; init; }

    public required string BaseCommit { get; init; }
    public required string TaskBranch { get; init; }
    public string Description { get; init; } = "";
    public IReadOnlyDictionary<string, string> Models { get; init; } = new Dictionary<string, string>();
    public long Budget { get; init; }

    /// <summary>
    /// What the task of an approved plan was expected to cost as it started, in weighted tokens. It is never worked
    /// out again. Null where it has none.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? ExpectedCost { get; init; }

    /// <summary>The provider the task runs on. Empty in a log from before it was recorded.</summary>
    public string Provider { get; init; } = "";

    /// <summary>Who dispatched the task: empty for the human themselves, or <see cref="Desk.Dispatcher"/>.</summary>
    public string DispatchedBy { get; init; } = "";

    /// <summary>
    /// The Specialist that delegated the task, whose cap its tokens count against as well as the repository's limit.
    /// Null for any other task.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Specialist { get; init; }

    /// <summary>The proposal of a Desk or a Specialist that the task was started for, as <c>SAL-PR-3</c>. Null for any other task.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Proposal { get; init; }

    /// <summary>The task's address, as the repository's catalogue gave it. Null in a task from before addresses were given.</summary>
    public string? Address { get; init; }

    /// <summary>
    /// For a task of the <c>plan</c> workflow, the address the catalogue gave the plan it writes. Null for any other task.
    /// For a rewrite of several plans, the lead plan: the first one named.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? WritesPlan { get; init; }

    /// <summary>The address of the new concept the task asked for as it started. Null where it asked for none then.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Concept { get; init; }

    /// <summary>
    /// For a task that rewrites the plan it writes: that plan's document, as a path in the repository, which was there
    /// where the task began. Null for any other task. For a rewrite of several plans, the lead plan's document.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? RewrittenDocument { get; init; }

    /// <summary>
    /// Every plan the task rewrites in place, the lead first. Null where the task rewrites none or one, and in a log
    /// written before several could be rewritten: <see cref="WritesPlan"/> and <see cref="RewrittenDocument"/> then say it.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<RewrittenPlanStart>? RewrittenPlans { get; init; }

    /// <summary>The plans the task splits or rewrites, as <c>SAL-PL-4</c>, which salon's posts of the task name. Null for none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Reshapes { get; init; }

    /// <summary>Why the catalogue's file could not be committed as the task was given its addresses. Null where there was nothing to report.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CatalogueUncommitted { get; init; }

    /// <summary>The steps of a plan the task is for, each as <c>SAL-PL-1a</c>. Null for a task that has no plan.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Steps { get; init; }

    /// <summary>The plan those steps are of, whose branch the task starts from and is merged into. Null for a task that has no plan.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Plan { get; init; }

    /// <summary>The paths the plan's tasks may write, as globs. Null for a task that has no plan.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Territory { get; init; }

    /// <summary>
    /// For a task that mends a merge into its plan's branch: the commit of the repository's branch that
    /// conflicted. The task began from a merge of the two with the marks left in the files.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Mend { get; init; }

    /// <summary>
    /// The libraries the task was given behind the submodules its repository shares. It writes in no other one. Null
    /// where it was given none, and in a log written before this was recorded.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<TaskLibrary>? Libraries { get; init; }
}

/// <summary>A library a task was given.</summary>
/// <param name="Path">The submodule's path, as <c>.gitmodules</c> spells it.</param>
/// <param name="Folder">The folder of the listed library behind it.</param>
/// <param name="Start">The commit the submodule's pointer named at the task's start; null where it had none.</param>
public sealed record TaskLibrary(string Path, string Folder, string? Start);

/// <summary>Something an agent of the task put to the person, with <see cref="Questions"/>. Its number is its <see cref="TaskEvent.Seq"/>.</summary>
public abstract record QuestionPut : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
}

/// <summary>An open question: what the agent lacks that only the person has.</summary>
public sealed record QuestionAsked : QuestionPut
{
    public required string Question { get; init; }
    public string Background { get; init; } = "";

    /// <summary>Which part of the work waits on the answer.</summary>
    public required string Blocks { get; init; }
}

/// <summary>A fork with a closed list of options.</summary>
public sealed record ChoicesOffered : QuestionPut
{
    public required string Fork { get; init; }
    public required IReadOnlyList<ForkOption> Options { get; init; }

    /// <summary>The id of the option the agent elevates; null when it elevates none.</summary>
    public string? Elevated { get; init; }
    public string Why { get; init; } = "";

    /// <summary>Any stake the agent has in the outcome.</summary>
    public string Stake { get; init; } = "";

    /// <summary>The work may go on on the elevated option meanwhile, so the fork blocks nothing. No step puts one now; earlier logs hold them.</summary>
    public bool ProceedsMeanwhile { get; init; }
}

/// <summary>The person's move on a question, named by its number.</summary>
public abstract record QuestionMove : TaskEvent
{
    public required long Question { get; init; }
    public string By { get; init; } = "";

    /// <summary>The name the move was kept under before it was recorded; null for one that was not kept.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? KeptAs { get; init; }
}

/// <summary>A reply in the question's thread. The first answers it; a later one follows it up.</summary>
public sealed record QuestionReplied : QuestionMove
{
    public string Text { get; init; } = "";

    /// <summary>The letter of the option of a choice taken; null for a reply in words alone.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Option { get; init; }
}

/// <summary>The person withdrew the question: it is not to be answered, and the work no longer waits on it.</summary>
public sealed record QuestionWithdrawn : QuestionMove;

/// <summary>Salon wrote the first reply to a question, or its withdrawal, into the plan's document on the task's branch.</summary>
public sealed record QuestionRecorded : TaskEvent
{
    public required long Question { get; init; }

    /// <summary>The commit that wrote it, which is the task branch's head.</summary>
    public required string Commit { get; init; }
}

/// <summary>A step's agent asked for the address of a new concept, and the catalogue gave the task one.</summary>
public sealed record ConceptAddressed : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required string Address { get; init; }

    /// <summary>Why the catalogue's file could not be committed with it. Null where there was nothing to report.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CatalogueUncommitted { get; init; }
}

/// <summary>An agent of the task gave it a name and an icon. A later one replaces an earlier.</summary>
public sealed record TaskNamed : TaskEvent
{
    public required string Name { get; init; }
    public required string Icon { get; init; }
}

/// <summary>An author said what its change does. A later one of the same attempt replaces an earlier.</summary>
public sealed record ChangeDescribed : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required string Text { get; init; }
}

/// <summary>An author left a follow-up. A later one of the task replaces an earlier, whatever its attempt.</summary>
public sealed record FollowUpLeft : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required string Title { get; init; }
    public required string Try { get; init; }
    public required string Judge { get; init; }
    public required int Days { get; init; }
}

/// <summary>An agent sent its report. A later one of the same attempt replaces an earlier.</summary>
public sealed record ReportSent : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required IReadOnlyList<Finding> Findings { get; init; }

    /// <summary>An author's; null for a reviewer's report, whose verdict ends its step.</summary>
    public ReportVerdict? Verdict { get; init; }

    /// <summary>The act the agent suggests; null where it suggests none, and in logs from before there were any.</summary>
    public SuggestedAct? Suggestion { get; init; }

    /// <summary>The pictures the agent chose to show the person; null where it chose none, and in older logs.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<ChosenPicture>? Shown { get; init; }
}

/// <summary>A kept picture an agent chose to show, as its own evidence. The task's limit of kept pictures spares it.</summary>
/// <param name="Name">The file's name in <c>looks/</c> of the task's folder.</param>
public sealed record ChosenPicture(string Name, string Caption);

/// <summary>A step's agent said what got in its way. Each is kept, a later one replacing none.</summary>
public sealed record FrictionReported : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }

    /// <summary>The agent's own words, to be shown only as a quotation.</summary>
    public required string Text { get; init; }
}

public sealed record StepStarted : TaskEvent
{
    public string? Provider { get; init; }
    public required string StepId { get; init; }
    public required int Attempt { get; init; }

    /// <summary>The task branch head when the attempt began. A resumed attempt rewinds to it.</summary>
    public required string BaseCommit { get; init; }

    public string? Model { get; init; }

    /// <summary>The effort salon asked the provider for; null where it asked for none, and in older logs.</summary>
    public string? Effort { get; init; }

    /// <summary>The mark of the instructions the attempt's agent was given; empty for a step with no agent, and in a log from before marks.</summary>
    public string RoleMark { get; init; } = "";

    /// <summary>The mark of all the templates of the build that ran the attempt; empty in a log from before marks.</summary>
    public string TextsMark { get; init; } = "";

    /// <summary>The version of the build that ran the attempt; empty where it knew none, and in a log from before this was recorded.</summary>
    public string BuildVersion { get; init; } = "";

    /// <summary>The session that is kept after the attempt; null where none is, and in older logs.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AttemptSession? Session { get; init; }

    /// <summary>The task's arm, of an author's attempt under <c>trial</c>; null of any other, and in older logs.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TrialArm? Arm { get; init; }
}

public sealed record AttemptSession
{
    public required string Id { get; init; }

    /// <summary>The provider that runs it, by name, the task's own too.</summary>
    public required string Provider { get; init; }

    /// <summary>Whether the attempt goes on in the session of the attempt before it.</summary>
    public required bool WentOn { get; init; }

    /// <summary>Why it does not; null where it does.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FreshBecause? Fresh { get; init; }

    /// <summary>The attempt's working copy is not in the folder that the step's sessions are gone on in.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Elsewhere { get; init; }
}

/// <summary>
/// The provider no longer had the session an attempt was to go on in, so nothing was said to its agent. The attempt
/// is run again, under its own number, in a new session.
/// </summary>
public sealed record StepSessionLost : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required string Lost { get; init; }

    /// <summary>The session begun in its place.</summary>
    public required string SessionId { get; init; }
}

/// <summary>
/// A step that holds rights started its attempt with them: each with its parameters, as the approved workflow
/// carries it. Not recorded for a step with none. A log from before rights has none.
/// </summary>
public sealed record RightsGranted : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required IReadOnlyList<StepRight> Rights { get; init; }
}

public sealed record AgentOutput : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required string Kind { get; init; }
    public required string Text { get; init; }
}

public sealed record FileChanged : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required string Path { get; init; }
}

/// <summary>
/// The models the provider reported running an attempt, beside the one <see cref="StepStarted.Model"/> says was
/// asked for. Not recorded where the provider reports none.
/// </summary>
public sealed record ModelsReported : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public IReadOnlyList<string> Models { get; init; } = [];

    /// <summary>
    /// What is worth saying beside the model asked for: every model reported, where the one asked for is not among
    /// them, and otherwise nothing. A provider may report others it used along the way.
    /// </summary>
    public static IReadOnlyList<string> Unlike(string? asked, IReadOnlyList<string> reported) =>
        asked is null || reported.Contains(asked, StringComparer.OrdinalIgnoreCase) ? [] : reported;
}

/// <summary>
/// The version of the program the provider's session itself reported running an attempt. One is logged for each
/// session, so an attempt that was resumed after the program updated holds two, in the order they came. Not recorded
/// where the provider reports none.
/// </summary>
public sealed record ProviderVersionReported : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required string Version { get; init; }
}

public sealed record UsageReported : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public long InputTokens { get; init; }
    public long OutputTokens { get; init; }

    /// <summary>The part of <see cref="InputTokens"/> read from the provider's cache.</summary>
    public long CachedInputTokens { get; init; }

    /// <summary>The figures are a lower bound: the session used these tokens and may have used more.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AtLeast { get; init; }

    /// <summary>The part of <see cref="InputTokens"/> written to the provider's cache to be kept five minutes. Null where it did not say.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? FiveMinuteWriteTokens { get; init; }

    /// <summary>The part of <see cref="InputTokens"/> written to the provider's cache to be kept an hour. Null where it did not say.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? HourWriteTokens { get; init; }

    /// <summary>The tokens the session held at the attempt's last model call. Null where the provider did not say.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? SessionTokens { get; init; }

    /// <summary>How long the provider keeps what the attempt wrote. Null where it did not say.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TimeSpan? KeptFor { get; init; }

    /// <summary>The fresh tokens of the attempt's first model call. Null where the provider did not say.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? FirstCallFresh { get; init; }

    /// <summary>What the session had used in all when the run ended. Null where the provider did not say.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SessionTotals? Totals { get; init; }

    /// <summary>The figures are those of a compression of the session, not of the step's own run.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Compression { get; init; }
}

/// <summary>An agent called one of salon's tools. The event's sequence number names the call.</summary>
public sealed record ToolCallStarted : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required string Tool { get; init; }
    public IReadOnlyList<string> Select { get; init; } = [];

    /// <summary>The call was a <c>fetch</c> answered from text salon had kept: it sent no request and counts as no fetch.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Kept { get; init; }
}

public sealed record ToolCallFinished : TaskEvent
{
    public const string Completed = "completed";
    public const string TimedOut = "timedOut";
    public const string Stopped = "stopped";

    /// <summary>The call waited its while in the machine's line and was answered that it still waits, its place kept.</summary>
    public const string Waiting = "waiting";

    /// <summary>Salon could not carry the call out. <see cref="Output"/> says why.</summary>
    public const string Failed = "failed";

    public required string StepId { get; init; }
    public required int Attempt { get; init; }

    /// <summary>The sequence number of the call's <see cref="ToolCallStarted"/>.</summary>
    public required long Call { get; init; }
    public required int ExitCode { get; init; }
    public string Output { get; init; } = "";
    public string End { get; init; } = Completed;
    public long DurationMs { get; init; }

    /// <summary>The most memory the command and everything it started had committed at once, in megabytes; null where it was not measured.</summary>
    public long? PeakMemoryMb { get; init; }

    /// <summary>The processor time the command and everything it started took; null where it was not measured.</summary>
    public long? ProcessorMs { get; init; }

    /// <summary>Paths the call left changed that were clean before it.</summary>
    public IReadOnlyList<string> ChangedPaths { get; init; } = [];

    /// <summary>
    /// The URLs a <c>search</c> returned, each exactly as the service gave it and never cut. A page is matched against
    /// them character for character, which <see cref="Output"/> cannot serve.
    /// </summary>
    public IReadOnlyList<string> Urls { get; init; } = [];

    /// <summary>
    /// The pictures a <c>look</c> took, in the order taken, each kept in <c>looks/</c> of the task's folder or with why
    /// not. A kept one may have been removed since, to make room for later ones. Null for a call with no picture, and in
    /// older logs.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<LookPicture>? Pictures { get; init; }
}

/// <summary>One picture of a <c>look</c>, with the page it shows and the window it was taken in.</summary>
/// <param name="Name">The file's name in <c>looks/</c> of the task's folder.</param>
/// <param name="Page">The path that was looked at.</param>
/// <param name="View">What the project was asked to serve; empty where its page takes no view.</param>
public sealed record LookPicture(string Name, string Page, string View, int Width, int Height, bool Dark)
{
    /// <summary>The most pictures a task keeps.</summary>
    public const int MostKept = 200;

    /// <summary>Why the file was not kept; null for one that was.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? NotKept { get; init; }
}

/// <summary>A call salon would not carry out.</summary>
public sealed record ToolCallRefused : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required string Tool { get; init; }
    public IReadOnlyList<string> Select { get; init; } = [];
    public required string Reason { get; init; }
}

/// <summary>
/// A tool call or a check could not have its claim on the machine's resources at once, and waits in the line.
/// For a tool call <see cref="Call"/> is the sequence number of its <see cref="ToolCallStarted"/>; for a check
/// <see cref="Check"/> is its name. Not recorded for a claim granted at the first try.
/// </summary>
public sealed record ResourceQueued : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }

    /// <summary>The call's sequence number, or null for a check.</summary>
    public long? Call { get; init; }

    /// <summary>The check's name, or null for a tool call.</summary>
    public string? Check { get; init; }

    public IReadOnlyDictionary<string, int> Claim { get; init; } = new Dictionary<string, int>();

    /// <summary>The caller's place in the line when it was found waiting: 1 for first.</summary>
    public int Place { get; init; }

    /// <summary>How many waited in all, the caller among them.</summary>
    public int Total { get; init; }
}

/// <summary>The claim a <see cref="ResourceQueued"/> waited for was granted.</summary>
public sealed record ResourceGranted : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public long? Call { get; init; }
    public string? Check { get; init; }
    public IReadOnlyDictionary<string, int> Claim { get; init; } = new Dictionary<string, int>();

    /// <summary>How long the caller waited, in milliseconds.</summary>
    public long WaitedMs { get; init; }

    /// <summary>How much of <see cref="WaitedMs"/> went by with the line held by each resource; null in a log written before it was kept.</summary>
    public WaitShares? Shares { get; init; }
}

/// <summary>
/// The task had work to run and as many of the repository's tasks were running as may at once, so it waits its
/// turn. Not recorded for a task that could go on at once.
/// </summary>
public sealed record StartQueued : TaskEvent
{
    /// <summary>How many of the repository's other tasks were running.</summary>
    public int Running { get; init; }

    /// <summary>How many may run at once.</summary>
    public int Limit { get; init; }
}

/// <summary>The turn a <see cref="StartQueued"/> waited for came.</summary>
public sealed record StartAdmitted : TaskEvent
{
    /// <summary>How long the task waited, in milliseconds.</summary>
    public long WaitedMs { get; init; }
}

/// <summary>
/// The task is not the head of the queue of the branch its merge goes to, its plan's or the one the repository is on,
/// so it waits for its place. Not recorded for a task that is the head at once.
/// </summary>
public sealed record MergeQueued : TaskEvent
{
    /// <summary>The branch whose queue it waits in.</summary>
    public required string Branch { get; init; }
}

/// <summary>The turn a <see cref="MergeQueued"/> waited for came: the task is the head.</summary>
public sealed record MergeTurnCame : TaskEvent
{
    /// <summary>How long the task waited, in milliseconds.</summary>
    public long WaitedMs { get; init; }
}

/// <summary>Files an attempt wrote that it may not keep, for which the whole attempt failed.</summary>
public sealed record ScopeViolation : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public IReadOnlyList<string> Paths { get; init; } = [];
}

/// <summary>
/// Files salon put back as they were before the attempt, the rest of whose work stands: those a command of the attempt
/// left, and those written outside where it may. Written when the attempt ends, and before a command where an earlier
/// one left files outside, so one attempt may have several, which may name a path again.
/// </summary>
public sealed record FilesPutBack : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public IReadOnlyList<string> Paths { get; init; } = [];

    /// <summary>Those of <see cref="Paths"/> that a command left. The others were written outside where the step may write.</summary>
    public IReadOnlyList<string> ByCommand { get; init; } = [];

    /// <summary>Those of each attempt as one, which names a path once however often it was put back.</summary>
    public static IEnumerable<FilesPutBack> ByAttempt(IEnumerable<FilesPutBack> put) => put
        .GroupBy(p => (p.StepId, p.Attempt))
        .Select(attempt => attempt.First() with
        {
            Paths = attempt.SelectMany(p => p.Paths).Distinct(StringComparer.Ordinal).ToList(),
            ByCommand = attempt.SelectMany(p => p.ByCommand).Distinct(StringComparer.Ordinal).ToList(),
        });
}

public sealed record CheckResult : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required string Name { get; init; }
    public required int ExitCode { get; init; }
    public string Output { get; init; } = "";

    /// <inheritdoc cref="ToolCallFinished.PeakMemoryMb"/>
    public long? PeakMemoryMb { get; init; }

    /// <inheritdoc cref="ToolCallFinished.ProcessorMs"/>
    public long? ProcessorMs { get; init; }

    /// <summary>The two runs, where the check was run once more; <see cref="Output"/> is then what the run that settled it said.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CheckRerun? Rerun { get; init; }

    /// <summary>The commit checked, set for every result; a log from before may lack it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Commit { get; init; }

    /// <summary>How the run was slower than usual, where it was.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SlowCheck? Slower { get; init; }

    /// <summary>
    /// The mark of the check's command and settings as it was run. A result with none, as in a log from before, is not
    /// kept over a pause.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Mark { get; init; }

    /// <summary>Of a failure, the folder the check ran in, which its output names and a base's run is compared without.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Folder { get; init; }

    /// <summary>
    /// The record repeats a result from before a pause, which this start of the attempt takes as it stands: nothing was
    /// run for it, so what counts runs passes it over.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Kept { get; init; }

    [JsonIgnore]
    public bool PassedUnchanged => ExitCode == 0 && Rerun is not null;
}

/// <summary>
/// A check of a task's step that was not run, since it ignores every path the task changed from its base. It is no
/// <see cref="CheckResult"/>, so that nothing takes it for a pass.
/// </summary>
public sealed record CheckSkipped : TaskEvent
{
    public const string Why = "nothing it reads changed";

    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required string Name { get; init; }
}

/// <summary>A check's run that took longer than usual.</summary>
/// <param name="UsualMs">The median of the earlier runs it was compared with.</param>
/// <param name="Projects">The test projects that were slower by the same measure.</param>
public sealed record SlowCheck(long TakenMs, long UsualMs, IReadOnlyList<SlowProject> Projects);

public sealed record SlowProject(string Name, string? Framework, long TakenMs, long UsualMs);

public sealed record StepFinished : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required bool Succeeded { get; init; }

    /// <summary>Set when the step's changes were committed to the task branch.</summary>
    public string? Commit { get; init; }

    public string Result { get; init; } = "";

    /// <summary>The step's agent said the work cannot be done as asked: running it again would not help.</summary>
    public bool Blocked { get; init; }

    /// <summary>A check of the step was a fault both times it was run, or could not be run: the work is not sent back for it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Faulted { get; init; }

    /// <summary>Every failure of the step's failed check is the base's too: the work is not sent back for it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool BaseFailed { get; init; }

    /// <summary>
    /// The step's agent gave no answer: its provider said so, or ended without saying how the agent ended. The step
    /// counts as failed all the same. A log from before this was recorded reads as unset.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool NoAnswer { get; init; }

    /// <summary>
    /// The step ended with a question to the person that blocks it, so it neither passed nor failed: its work is
    /// committed, and it runs again once the person has answered.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Asking { get; init; }

    /// <summary>An author stopped at its time that had written something: it failed, and what it wrote within its scope is committed for the next attempt to go on from.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool TimedOut { get; init; }

    /// <summary>The step's agent was stopped at the step's time, whatever it was and whatever it kept. A log from before this was recorded shows it only by <see cref="TimedOut"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool StoppedAtTime { get; init; }

    /// <summary>
    /// The person declined the task while the attempt ran or lay cut off: salon wrote this end of it, and no agent or
    /// check of the attempt did. A log from before this was recorded reads as unset.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Declined { get; init; }

    /// <summary>
    /// The paths of the attempt's commit, relative to the worktree with forward slashes, sorted; empty when it made none.
    /// Null in a log written before this was recorded.
    /// </summary>
    public IReadOnlyList<string>? Files { get; init; }
}

public sealed record LoopIteration : TaskEvent
{
    public required string From { get; init; }
    public required string BackTo { get; init; }
    public required int Count { get; init; }
}

public sealed record Escalated : TaskEvent
{
    public required string StepId { get; init; }
    public required string Reason { get; init; }

    /// <summary>
    /// Every step had passed, and it was the task's finish that could not be made: nothing was found wrong with the
    /// work. <see cref="StepId"/> is then the workflow's last step.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool OfFinish { get; init; }

    /// <summary>
    /// <see cref="StepId"/> was stopped before it ran, so a retry runs it and not the step that ran last, with what
    /// it was to run with: why it was sent back, its note and the rewind of an interrupted attempt.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool BeforeRun { get; init; }
}

public sealed record GateOpened : TaskEvent
{
    public required string StepId { get; init; }
}

public sealed record GateDecided : TaskEvent
{
    public required string StepId { get; init; }
    public required bool Approved { get; init; }
    public string By { get; init; } = "";
    public string Reason { get; init; } = "";
}

/// <summary>The human at a gate sent the work back to an earlier step, with a note for its agent.</summary>
public sealed record GateSentBack : TaskEvent
{
    public required string StepId { get; init; }
    public required string BackTo { get; init; }
    public string Note { get; init; } = "";
    public string By { get; init; } = "";

    /// <summary>Salon sent the work back by itself, as a person's reply is not yet in the plan: the work was not found wanting.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ForReplies { get; init; }

    /// <summary>The id of the Desk's draft this was sent from; null where the person sent it from the toolbar.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Draft { get; init; }

    /// <summary>Where it was sent from a draft, whether the note differs from the draft's text (<see cref="DraftActs.Differs"/>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Edited { get; init; }
}

/// <summary>
/// The human had an escalated task go on: <see cref="StepId"/> runs again after <see cref="From"/>, the step
/// that failed, and every loop of the task has its limit once more. Where only the finish had failed
/// (<see cref="Escalated.OfFinish"/>), nothing failed: either no step runs (<see cref="FinishOnly"/>) or, the task
/// having been brought up to date since, <see cref="StepId"/> is the first of the steps that run again. It is that
/// step too where passed work escalated for another reason, was brought up to date and holds no mark of a merge.
/// </summary>
public sealed record Retried : TaskEvent
{
    public required string StepId { get; init; }
    public required string From { get; init; }
    public string Note { get; init; } = "";
    public string By { get; init; } = "";

    /// <summary>
    /// The escalation stopped <see cref="StepId"/> before it ran (<see cref="Escalated.BeforeRun"/>). Nothing failed:
    /// <see cref="From"/> is the same step, and what had sent it back still holds.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool BeforeRun { get; init; }

    /// <summary>The finish is tried again and no step runs. <see cref="StepId"/> and <see cref="From"/> are the last step.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool FinishOnly { get; init; }

    /// <summary>The id of the Desk's draft this was sent from; null where the person sent it from the toolbar.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Draft { get; init; }

    /// <summary>Where it was sent from a draft, whether the note differs from the draft's text (<see cref="DraftActs.Differs"/>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Edited { get; init; }
}

/// <summary>
/// The human said an escalated task is to be retried after <see cref="Address"/>, another task, is merged. The task
/// stays escalated and nothing is run; the wait lasts until the task leaves its escalation or the human sets another.
/// </summary>
public sealed record WaitSet : TaskEvent
{
    public required string Address { get; init; }
    public string Note { get; init; } = "";
    public string By { get; init; } = "";
}

/// <summary>
/// Salon cleared the wait for <see cref="Address"/> without retrying the task, which goes on waiting on the human.
/// </summary>
public sealed record WaitEnded : TaskEvent
{
    public required string Address { get; init; }
    public required string Reason { get; init; }
}

/// <summary>The human added to the budget of a task that had stopped for it, and the task goes on.</summary>
public sealed record BudgetRaised : TaskEvent
{
    public required long Tokens { get; init; }
    public string By { get; init; } = "";

    /// <summary>What names the raise where it was kept for the process that held the task; null otherwise.</summary>
    public string? KeptAs { get; init; }
}

/// <summary>
/// The human added to a bound of a task that had not stopped at it. Nothing else changes. It is a type of its own, so
/// that a salon that reads <see cref="BudgetRaised"/> as resuming the task refuses the log rather than misreads it.
/// </summary>
public sealed record BudgetAdded : TaskEvent
{
    public required long Tokens { get; init; }

    /// <summary>The tokens went to the step's bound, not to the task's budget.</summary>
    public bool Step { get; init; }

    public string By { get; init; } = "";

    /// <inheritdoc cref="BudgetRaised.KeptAs"/>
    public string? KeptAs { get; init; }
}

/// <summary>The human ended a task that was waiting on them after it escalated or stopped for budget.</summary>
public sealed record GivenUp : TaskEvent
{
    public string By { get; init; } = "";
    public string Reason { get; init; } = "";
}

public sealed record BudgetExceeded : TaskEvent
{
    public required long Used { get; init; }
    public required long Budget { get; init; }

    /// <summary>
    /// Set when it was the repository's limit for the period that was reached, not the task's own budget: when
    /// the period ends. <see cref="Used"/> and <see cref="Budget"/> are then the repository's, in weighted tokens.
    /// </summary>
    public DateTimeOffset? Until { get; init; }

    /// <summary>
    /// Set when it was the budget of the task's plan that was used up: the plan's address. <see cref="Used"/>
    /// and <see cref="Budget"/> are then the plan's.
    /// </summary>
    public string? Plan { get; init; }

    /// <summary>
    /// Set with <see cref="Until"/> when what holds the task is not the repository's limit but the cap of the
    /// Specialist that delegated it: its name. <see cref="Used"/> and <see cref="Budget"/> are then the Specialist's.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Specialist { get; init; }

    /// <summary>
    /// Set when the task reached the bound of its step, twice what it was expected to cost and what has been added
    /// to that. <see cref="Budget"/> is then that bound.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Step { get; init; }
}

/// <summary>
/// The provider's usage limit ended the step's agent. The attempt has not finished: resumed, it is run again from
/// where it began, as an interrupted one is.
/// </summary>
public sealed record ProviderLimitReached : TaskEvent
{
    public string? Provider { get; init; }
    public required string StepId { get; init; }
    public required int Attempt { get; init; }

    /// <summary>When the provider said it may be used again; null where it did not say so readably.</summary>
    public DateTimeOffset? Until { get; init; }

    /// <summary>What the provider said.</summary>
    public string Said { get; init; } = "";
}

/// <summary>
/// A pause gave up a job the step's agent waited for, or was refused, and the driver ended the agent's run; or a pause
/// left a check step with checks to run. Recorded in place of <see cref="StepFinished"/>: the attempt is not judged,
/// and runs again under the same number from the new head.
/// </summary>
public sealed record StepHeld : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }

    /// <summary>What an author had written by then, committed to the task's branch; null where there was nothing.</summary>
    public string? Commit { get; init; }

    /// <summary>The files of that commit; null where there is none.</summary>
    public IReadOnlyList<string>? Files { get; init; }
}

/// <summary>A task stopped at the provider's limit was resumed: by the human, or by the server once <see cref="LimitRetry"/> allowed.</summary>
public sealed record ProviderLimitResumed : TaskEvent
{
    /// <summary>The repository's user name, whichever of the two resumed it.</summary>
    public string By { get; init; } = "";
}

/// <summary>A pause held the task at its next safe point, and its driver let it go.</summary>
public sealed record TaskPaused : TaskEvent
{
    /// <summary>Each pause that held it, as <see cref="PauseHolds.Reasons"/> says it, and the address of each fork that did.</summary>
    public required IReadOnlyList<string> Held { get; init; }

    /// <summary>The addresses of the forks among <see cref="Held"/>; null where none was.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Forks { get; init; }

    /// <summary>Whether nothing of the person's stopped it, so that it goes on by itself once no fork holds it.</summary>
    [JsonIgnore]
    public bool ForForksAlone => !Aborted && Forks is { Count: > 0 } forks && Held.Count == forks.Count;

    /// <summary>An abort stopped it, in the middle of whatever it was doing.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Aborted { get; init; }
}

/// <summary>
/// A continued task of a plan takes the territory the plan holds now, in place of the one it ran under. It is
/// recorded only where the two differ. It is not marked passable: a build that skipped it would enforce the wrong
/// permissions without saying so, so a build that does not know it must refuse the log.
/// </summary>
public sealed record TerritoryTaken : TaskEvent
{
    public required IReadOnlyList<string> Territory { get; init; }
    public required IReadOnlyList<string> Previous { get; init; }
}

/// <summary>A paused task that nothing holds any longer is driven on.</summary>
public sealed record TaskResumed : TaskEvent
{
    public string By { get; init; } = "";
}

/// <summary>
/// The driver before this one ended without finishing: it was killed, or ended by an error. The next driver of the
/// task records it before it does anything else.
/// </summary>
public sealed record DriverDied : TaskEvent;

public sealed record TaskFinished : TaskEvent
{
    public required TaskOutcome Outcome { get; init; }
}

/// <summary>The summary was written. Events from this one on are not part of it.</summary>
public sealed record SummaryRecorded : TaskEvent
{
    /// <summary>Set when the summary was committed to the task branch; null when it was left in the task folder.</summary>
    public string? Commit { get; init; }

    /// <summary>Set when a declined task's summary was committed in the main checkout. It does not move the task's branch.</summary>
    public string? MainCommit { get; init; }
}

public sealed record OutcomeRecorded : TaskEvent
{
    /// <summary>Set when the outcome was committed to the task branch; null when it was left in the task folder.</summary>
    public string? Commit { get; init; }
}

/// <summary>The task's branch is in <see cref="Into"/>: salon merged it there, or found it there already.</summary>
public sealed record Merged : TaskEvent
{
    public required string Into { get; init; }

    /// <summary>The commit <see cref="Into"/> was at once it held the task's work.</summary>
    public required string Commit { get; init; }

    /// <summary>The work is in <see cref="Commit"/> as one commit of its own, and the task's branch is not behind it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Squashed { get; init; }
}

/// <summary>
/// Salon made the one commit that holds the task's work, and is about to move <see cref="Into"/> to it. Written
/// first because no ancestry shows a squash that was cut off before <see cref="Merged"/> was recorded.
/// </summary>
public sealed record SquashMade : TaskEvent
{
    public required string Into { get; init; }
    public required string Commit { get; init; }
}

/// <summary>The task's branch was not merged, and nothing in the repository was changed in trying.</summary>
public sealed record MergeHeld : TaskEvent
{
    /// <summary>The branch it would have gone to; null when the repository was on none.</summary>
    public string? Into { get; init; }
    public required string Reason { get; init; }
}

/// <summary>
/// The approved task of no plan conflicts with the branch it was to be merged into, so it is no longer finished: it
/// goes on to resolve the conflict, or to escalate. The person's approval stands until it escalates.
/// </summary>
public sealed record MergeReopened : TaskEvent;

/// <summary>
/// The task was brought up to the commit the repository was on, or for a task of a plan the plan's branch: when
/// asked to, or by salon itself where the two conflicted in the plan's document alone. From here that commit is the
/// task's base: what the task changed is what lies between it and the task's head.
/// </summary>
public sealed record BroughtUpToDate : TaskEvent
{
    /// <summary>The branch the repository was on; null when it was on none.</summary>
    public string? With { get; init; }
    public required string Base { get; init; }

    /// <summary>Where the task's branch is now: <see cref="Base"/>, or a commit that merges it into the task's own work,
    /// or the commit <see cref="MarksTakenOut"/> speaks of.</summary>
    public required string Head { get; init; }
    public string By { get; init; } = "";

    /// <summary>
    /// Nothing was taken in: <see cref="Head"/> is a commit made by hand that takes marks of a merge out of the task's
    /// files, and <see cref="Base"/> is the base the task had.
    /// </summary>
    public bool MarksTakenOut { get; init; }
}

/// <summary>
/// The task's work, which would have ended approved, conflicted with the branch it was to be merged into, its plan's
/// or the one the repository is on. Salon merged that branch into the task's with the marks left, and an author runs
/// again to resolve them. From here <see cref="Base"/> is the task's base.
/// </summary>
public sealed record ConflictBegun : TaskEvent
{
    /// <summary>The author that runs again.</summary>
    public required string StepId { get; init; }

    /// <summary>The branch that was merged: the plan's, or for a task of no plan the one the repository is on.</summary>
    public required string With { get; init; }

    /// <summary>The commit that branch was at, which was merged.</summary>
    public required string Base { get; init; }

    /// <summary>Where the task's branch is now.</summary>
    public required string Head { get; init; }

    /// <summary>The files that were in conflict.</summary>
    public required IReadOnlyList<string> Files { get; init; }

    /// <summary>Those the author resolves, which may hold marks: all but the plan's document, which salon wrote.
    /// Empty only in logs from before salon merged a conflict in the document alone by itself.</summary>
    public required IReadOnlyList<string> Marked { get; init; }
}

/// <summary>The task was not brought up to date, and its branch was left where it was.</summary>
public sealed record UpToDateHeld : TaskEvent
{
    public string? With { get; init; }
    public required string Reason { get; init; }
}

/// <summary>The task's branch was tagged as one that is not to be merged.</summary>
public sealed record BranchTagged : TaskEvent
{
    public const string Rejected = "salon/rejected/";
    public const string Declined = "salon/declined/";

    public required string Tag { get; init; }
    public required string Commit { get; init; }
}

public sealed record SessionCompressed : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }

    /// <summary>"auto" when the provider chose to, "requested" when it was asked.</summary>
    public required string Trigger { get; init; }

    public long TokensBefore { get; init; }

    /// <summary>The tokens the session held after it. Null where the provider did not say.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? TokensAfter { get; init; }

    /// <summary>Only shown: no fold acts on it. What a requested compression changes is in the prompt the driver builds.</summary>
    public override bool Passable => true;
}

/// <summary>
/// A library's branch for a branch of this repository was not set to the pointer of its submodule. It holds nothing:
/// what was merged stays merged, and the task goes on.
/// </summary>
public sealed record LibraryBranchLeft : TaskEvent
{
    /// <summary>The submodule's path.</summary>
    public required string Path { get; init; }

    /// <summary>This repository's branch, whose pointer the library's branch was to be set to.</summary>
    public required string Branch { get; init; }

    public required string Reason { get; init; }

    /// <summary>Only told: no fold acts on it.</summary>
    public override bool Passable => true;
}

/// <summary>A session could not be compressed before an attempt, so its author went on in it as it was.</summary>
public sealed record SessionCompressionFailed : TaskEvent
{
    public required string StepId { get; init; }
    public required int Attempt { get; init; }
    public required string Reason { get; init; }
}
