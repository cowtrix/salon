using System.Collections.Immutable;

namespace Salon.Core;

public enum StepPhase
{
    NotStarted,
    Ready,
    InProgress,
    Succeeded,
    Failed,

    /// <summary>The step ended with a question to the person that blocks it: neither passed nor failed.</summary>
    Asking,
}

/// <summary>The state of a task, rebuilt by folding its events in order.</summary>
public sealed record TaskState
{
    public static TaskState Initial { get; } = new();

    public string? TaskId { get; init; }
    public string? WorkflowId { get; init; }

    /// <summary>
    /// The name a Specialist's grant is held to for the task's workflow: the one recorded as it started, or its id in a
    /// log that records none.
    /// </summary>
    public string? WorkflowGrantName { get; init; }

    public string? TaskBranch { get; init; }
    public string? BaseCommit { get; init; }
    public string Description { get; init; } = "";

    /// <summary>When the task was started, and so when its description was given.</summary>
    public DateTimeOffset StartedAt { get; init; }

    /// <summary>Who dispatched the task: empty for the human themselves.</summary>
    public string DispatchedBy { get; init; } = "";

    /// <summary>The Specialist that delegated the task; null for any other.</summary>
    public string? Specialist { get; init; }

    /// <summary>The steps of a plan the task is for. Empty for a task that has no plan.</summary>
    public IReadOnlyList<string> PlanSteps { get; init; } = [];

    /// <summary>The plan the task is of. Null for a task that has no plan.</summary>
    public string? Plan { get; init; }

    /// <summary>The paths the plan lets its tasks write. Null for a task that has no plan.</summary>
    public IReadOnlyList<string>? Territory { get; init; }

    /// <summary>The commit of the repository's branch whose merge into the plan's branch the task mends. Null for any other task.</summary>
    public string? Mend { get; init; }

    /// <summary>
    /// The holder of a merge queue's place that the task works for: the task itself where it is of no plan, and its plan
    /// where it mends that plan's branch, which is a task of the plan that builds none of its steps. Null for any other.
    /// </summary>
    public string? WorksFor => Plan is null ? TaskId : PlanSteps.Count == 0 ? Plan : null;

    /// <summary>What the task was expected to cost as it started, in weighted tokens; null where it has no such figure.</summary>
    public long? ExpectedCost { get; init; }

    /// <summary>The task's address. Null in a task from before addresses were given.</summary>
    public string? Address { get; init; }

    /// <summary>The address of the plan the task writes. Null for a task not of the <c>plan</c> workflow.</summary>
    public string? WritesPlan { get; init; }

    /// <summary>The address of the new concept the task was given; null when it was given none.</summary>
    public string? Concept { get; init; }

    /// <summary>The document of the plan the task rewrites in place. Null for a task that rewrites none.</summary>
    public string? RewrittenDocument { get; init; }

    /// <summary>Every plan the task rewrites in place, the lead first: <see cref="WritesPlan"/>. Empty for a task that rewrites none.</summary>
    public IReadOnlyList<RewrittenPlanStart> RewrittenPlans { get; init; } = [];

    /// <summary>The plans the task splits or rewrites. Empty for most tasks.</summary>
    public IReadOnlyList<string> Reshapes { get; init; } = [];

    /// <summary>Why the catalogue's file was left uncommitted when the task was given its addresses. Null where there was nothing to report.</summary>
    public string? CatalogueUncommitted { get; init; }

    /// <summary>What an agent named the task, and the icon it chose. Null until one has.</summary>
    public string? Name { get; init; }
    public string? Icon { get; init; }

    /// <summary>The follow-up an author of the task last left; null where none has.</summary>
    public FollowUpLeft? FollowUp { get; init; }

    /// <summary>Per step, what an author last said its change does, and in which attempt.</summary>
    public ImmutableDictionary<string, ChangeDescribed> ChangesDescribed { get; init; } = ImmutableDictionary<string, ChangeDescribed>.Empty;

    /// <summary>What that attempt of the step said its change does; null where it said nothing.</summary>
    public string? ChangeOf(string step, int attempt) =>
        ChangesDescribed.TryGetValue(step, out var said) && said.Attempt == attempt ? said.Text : null;

    /// <summary>Per step, the findings an agent last reported, and in which attempt.</summary>
    public ImmutableDictionary<string, ReportSent> ReportsSent { get; init; } = ImmutableDictionary<string, ReportSent>.Empty;

    /// <summary>What that attempt of the step reported; null where it sent no report.</summary>
    public IReadOnlyList<Finding>? ReportOf(string step, int attempt) =>
        ReportsSent.TryGetValue(step, out var sent) && sent.Attempt == attempt ? sent.Findings : null;

    /// <summary>Per step and attempt, the pictures its last report chose to show. An attempt that chose none is not in it.</summary>
    public ImmutableDictionary<(string StepId, int Attempt), IReadOnlyList<ChosenPicture>> ChosenPictures { get; init; } =
        ImmutableDictionary<(string StepId, int Attempt), IReadOnlyList<ChosenPicture>>.Empty;

    /// <summary>What the task's agents have put to the person, in the order put.</summary>
    public ImmutableList<QuestionPut> Questions { get; init; } = [];

    /// <summary>The person's replies to the questions, and their withdrawals of them, in the order made.</summary>
    public ImmutableList<QuestionMove> Answers { get; init; } = [];

    /// <summary>Each question put, with its thread.</summary>
    public IReadOnlyList<QuestionThread> Threads => [.. Questions.Select(q => new QuestionThread(
        q,
        [.. Answers.OfType<QuestionReplied>().Where(a => a.Question == q.Seq)],
        Answers.OfType<QuestionWithdrawn>().FirstOrDefault(a => a.Question == q.Seq)))];

    /// <summary>The moves among <paramref name="kept"/> that the log does not hold.</summary>
    public IReadOnlyList<QuestionMove> NotRecordedOf(IEnumerable<QuestionMove> kept)
    {
        var recorded = Answers.Select(move => move.KeptAs).ToHashSet();
        return [.. kept.Where(move => !recorded.Contains(move.KeptAs))];
    }

    /// <summary>The state as it will be once <paramref name="kept"/> is recorded, for what a further move is held to.</summary>
    public TaskState WithKept(IEnumerable<QuestionMove> kept) => this with { Answers = Answers.AddRange(NotRecordedOf(kept)) };

    /// <summary>
    /// Whether the step has put something that blocks and that its latest attempt began without an answer to. A reply
    /// recorded while that attempt ran does not count: the step has not seen it.
    /// </summary>
    public bool AsksStill(string step) => Questions.Any(q =>
        q.StepId == step && Salon.Core.Questions.Blocks(q) && !Answers.Any(a => a.Question == q.Seq && a.Seq < Began.GetValueOrDefault(step)));

    /// <summary>The threads without the replies and withdrawals that no attempt of the asking step has begun after, unless salon wrote them into the plan.</summary>
    public IReadOnlyList<QuestionThread> ThreadsSeen => [.. Threads.Select(t => Recorded.Contains(t.Number) ? t : t with
    {
        Replies = [.. t.Replies.Where(Seen)],
        Withdrawn = t.Withdrawn is { } withdrawn && Seen(withdrawn) ? withdrawn : null,
    })];

    private bool Seen(QuestionMove move) =>
        Questions.FirstOrDefault(q => q.Seq == move.Question) is { } put && move.Seq < Began.GetValueOrDefault(put.StepId);

    /// <summary>The numbers of the questions with a reply or withdrawal that no attempt of the asking step has begun after.</summary>
    public IReadOnlyList<long> NotSeen => [.. Answers.Where(move => !Seen(move)).Select(move => move.Question).Distinct().Order()];

    /// <summary>The numbers of the questions whose first reply or withdrawal salon wrote into the plan's document.</summary>
    public ImmutableHashSet<long> Recorded { get; init; } = [];

    /// <summary>Per step, where in the log its latest attempt began.</summary>
    private ImmutableDictionary<string, long> Began { get; init; } = ImmutableDictionary<string, long>.Empty;

    /// <summary>The seq of the latest StepStarted of a step; 0 where it has not started.</summary>
    public long BeganAt(string step) => Began.GetValueOrDefault(step);

    /// <summary>Per step, where in the log the latest of its attempts that succeeded began.</summary>
    private ImmutableDictionary<string, long> PassedFrom { get; init; } = ImmutableDictionary<string, long>.Empty;

    /// <summary>
    /// The replies and withdrawals that are not in the plan the task writes, in the order made: salon did not write
    /// them there, and no attempt of the step that asked began after them and succeeded. Empty for a task that writes no plan.
    /// </summary>
    public IReadOnlyList<QuestionMove> NotInPlan => WritesPlan is null ? [] : [.. Answers.Where(move => !InPlan(move))];

    private bool InPlan(QuestionMove move) =>
        (Recorded.Contains(move.Question) && Answers.First(a => a.Question == move.Question).Seq == move.Seq)
        || (Questions.FirstOrDefault(q => q.Seq == move.Question) is { } put && PassedFrom.TryGetValue(put.StepId, out var from) && from > move.Seq);

    /// <summary>
    /// The numbers of the questions neither answered nor withdrawn, of a task that writes a plan: the plan is not
    /// approved while there is one. Empty for a task that writes no plan.
    /// </summary>
    public IReadOnlyList<long> OpenForPlan => WritesPlan is null ? [] : [.. Threads.Where(t => t.Open).Select(t => t.Number)];

    /// <summary>The questions put that the work waits on: those that block, neither answered nor withdrawn.</summary>
    public IReadOnlyList<QuestionPut> Unanswered => [.. Questions.Where(q => Salon.Core.Questions.Blocks(q) && Answers.All(a => a.Question != q.Seq))];

    /// <summary>A step ended asking, and the task waits on the person's answers before it runs the step again.</summary>
    public bool WaitsOnAnswers => Phase == StepPhase.Asking && !Finished && Outcome == TaskOutcome.Running && Unanswered.Count > 0;

    /// <summary>The step under way, as far as the log knows, has a question open that blocks. The step is not held for it.</summary>
    public bool RunningStepAsks => Phase == StepPhase.InProgress && !Finished && Outcome == TaskOutcome.Running && Unanswered.Any(q => q.StepId == CurrentStep);
    public long Budget { get; init; }

    /// <summary>
    /// The step's bound: twice <see cref="ExpectedCost"/> and what has been added to it, apart from
    /// <see cref="Budget"/>. Null where the task has no expected cost.
    /// </summary>
    public long? StepBound { get; init; }

    /// <summary>Set while the task waits because it reached <see cref="StepBound"/>.</summary>
    public bool StepStop { get; init; }

    /// <summary>The bound that stopped the task, or else the lowest one set; 0 where none is.</summary>
    public long BoundingBudget =>
        StepStop && StepBound is { } stopped ? stopped
        : Outcome == TaskOutcome.BudgetExceeded && LimitUntil is null && !PlanStop ? Budget
        : StepBound is { } bound && (Budget <= 0 || bound < Budget) ? bound
        : Budget;

    /// <summary>The task waits because it reached a bound of its own, so a raise has it go on.</summary>
    public bool StoppedAtBound => Outcome == TaskOutcome.BudgetExceeded && LimitUntil is null && !PlanStop && !Finished && !GivenUp;

    /// <summary>What recording a raise of <paramref name="tokens"/> writes, the task standing as it does: to the bound shown.</summary>
    public TaskEvent Raise(long tokens, string by, string? keptAs = null) =>
        StoppedAtBound
            ? new BudgetRaised { Tokens = tokens, By = by, KeptAs = keptAs }
            : new BudgetAdded { Tokens = tokens, Step = StepBound is { } bound && (Budget <= 0 || bound < Budget), By = by, KeptAs = keptAs };

    /// <summary>The names of the kept raises the log holds.</summary>
    public ImmutableHashSet<string> RaisesRecorded { get; init; } = [];

    /// <summary>The raises among <paramref name="kept"/> that the log does not hold.</summary>
    public IReadOnlyList<BudgetAdded> NotRecordedOf(IEnumerable<BudgetAdded> kept) =>
        [.. kept.Where(raise => raise.KeptAs is { } name && !RaisesRecorded.Contains(name))];

    /// <summary>The state as it will be once <paramref name="kept"/> is recorded, for what a further raise is held to.</summary>
    public TaskState WithKept(IEnumerable<BudgetAdded> kept) =>
        NotRecordedOf(kept).Aggregate(this, (state, raise) => state.Apply(state.Raise(raise.Tokens, raise.By, raise.KeptAs) with { Seq = state.LastSeq }));

    /// <summary>Set while the task waits because its repository reached its limit for a period: when that period ends.</summary>
    public DateTimeOffset? LimitUntil { get; init; }

    /// <summary>Set while the task waits because its plan's budget was used up.</summary>
    public bool PlanStop { get; init; }

    /// <summary>The latest stop at the provider's usage limit, until the task is resumed from it; null otherwise.</summary>
    public ProviderLimitReached? ProviderStop { get; init; }
    public ImmutableDictionary<string, string> Models { get; init; } = ImmutableDictionary<string, string>.Empty;

    public string? CurrentStep { get; init; }
    public StepPhase Phase { get; init; }
    public int CurrentAttempt { get; init; }
    public string? CurrentBaseCommit { get; init; }

    /// <summary>The task branch head as far as the log knows.</summary>
    public string? Head { get; init; }

    /// <summary>Per step, the number of the last attempt that finished.</summary>
    public ImmutableDictionary<string, int> FinishedAttempts { get; init; } = ImmutableDictionary<string, int>.Empty;

    /// <summary>Per step, how many of its attempts in a row were stopped at their time, up to its last.</summary>
    public ImmutableDictionary<string, int> TimeOuts { get; init; } = ImmutableDictionary<string, int>.Empty;

    /// <summary>Per loop, keyed by its From step. Reset only when the human has an escalated task try again.</summary>
    public ImmutableDictionary<string, int> LoopCounts { get; init; } = ImmutableDictionary<string, int>.Empty;

    /// <summary>Per step, the result text of its last finished attempt.</summary>
    public ImmutableDictionary<string, string> Results { get; init; } = ImmutableDictionary<string, string>.Empty;

    /// <summary>Per step, every finished attempt, in the order finished.</summary>
    public ImmutableDictionary<string, ImmutableList<FinishedAttempt>> AttemptHistory { get; init; } = ImmutableDictionary<string, ImmutableList<FinishedAttempt>>.Empty;

    /// <summary>Whether salon refused what the attempt under way wrote, so that its result will be salon's reason.</summary>
    private bool Violating { get; init; }

    /// <summary>Every time files were put back, over all attempts, in the order made.</summary>
    public ImmutableList<FilesPutBack> PutBack { get; init; } = [];

    /// <summary>The calls to <c>look</c> that were carried out, in the order made, whatever came of them.</summary>
    public ImmutableList<LookMade> Looks { get; init; } = [];

    /// <summary>Per step, the rights its latest attempt was granted. A step never granted any is not in it.</summary>
    public ImmutableDictionary<string, IReadOnlyList<StepRight>> Granted { get; init; } = ImmutableDictionary<string, IReadOnlyList<StepRight>>.Empty;

    /// <summary>Per step, the fetches it has made over all its attempts. A refused call is none.</summary>
    public ImmutableDictionary<string, int> Fetches { get; init; } = ImmutableDictionary<string, int>.Empty;

    /// <summary>Per step, the searches it has sent over all its attempts. A refused call is none.</summary>
    public ImmutableDictionary<string, int> Searches { get; init; } = ImmutableDictionary<string, int>.Empty;

    /// <summary>Per step, the URLs its searches returned over all its attempts, each as the service gave it.</summary>
    public ImmutableDictionary<string, ImmutableHashSet<string>> FoundUrls { get; init; } = ImmutableDictionary<string, ImmutableHashSet<string>>.Empty;

    /// <summary>Per step and attempt, the reports of friction it has left. A refused call is none.</summary>
    public ImmutableDictionary<(string StepId, int Attempt), int> FrictionReports { get; init; } = ImmutableDictionary<(string StepId, int Attempt), int>.Empty;

    /// <summary>Per step and attempt, the posts it has put on the project board. A refused call is none.</summary>
    public ImmutableDictionary<(string StepId, int Attempt), int> BoardPosts { get; init; } = ImmutableDictionary<(string StepId, int Attempt), int>.Empty;

    /// <summary>Per check name, its latest result.</summary>
    public ImmutableDictionary<string, CheckResult> Checks { get; init; } = ImmutableDictionary<string, CheckResult>.Empty;

    /// <summary>The checks that were skipped when last their turn came. None of them is in <see cref="Checks"/>.</summary>
    public ImmutableSortedSet<string> SkippedChecks { get; init; } = ImmutableSortedSet.Create<string>(StringComparer.Ordinal);

    /// <summary>
    /// The step whose failure caused the latest loop back or the human's retry, which may be the step that runs
    /// again itself; or the gate the human sent the work back from. After an escalation of work that had passed, the
    /// step the task stood at, which did not fail: see <see cref="SentBackUnfinished"/>.
    /// </summary>
    public string? SentBackBy { get; init; }

    /// <summary>
    /// The reason of the escalation the human's retry came from, where the work had passed and the task could not be
    /// finished; null where anything else sent the work back. Lives and ends with <see cref="SentBackBy"/>.
    /// </summary>
    public string? SentBackUnfinished { get; init; }

    /// <summary>The steps whose latest attempt a pause stopped, until one finishes.</summary>
    public ImmutableHashSet<string> StoppedByPause { get; init; } = [];

    /// <summary>The reason of the latest escalation, where the step last finished had passed; a stop before a step ran leaves it as it was.</summary>
    private string? UnfinishedReason { get; init; }

    /// <summary>Per step, what was said by whoever had it run again. Dropped once the step finishes an attempt.</summary>
    public ImmutableDictionary<string, StepNote> Notes { get; init; } = ImmutableDictionary<string, StepNote>.Empty;

    /// <summary>Every note the task was retried with, in the order given. None is ever dropped: it may amend what the task asks.</summary>
    public ImmutableList<RetryNote> RetryNotes { get; init; } = [];

    /// <summary>
    /// The gate the person approved the task at, while that approval stands: merging the branch the task goes to
    /// into its work, to resolve a conflict, does not ask them again. Null once the task escalates.
    /// </summary>
    public string? ApprovedGate { get; init; }

    /// <summary>The latest conflict, with its plan's branch or the one it is merged into, that the task set out to resolve; null when it has had none.</summary>
    public ConflictBegun? Conflict { get; init; }

    /// <summary>The resolution of <see cref="Conflict"/> is still what is under way: the task has not since reached a gate or its end.</summary>
    public bool ResolvingConflict { get; init; }

    /// <summary>
    /// A resolution is under way and the approval it was made under still stands, with a gate or without one: no
    /// escalation has withdrawn it. <see cref="ResolvingConflict"/> outlives an escalation, and so does not say this.
    /// </summary>
    public bool MendsApproved { get; init; }

    /// <summary>The branch in whose merge queue the task waits for its place; null when it does not wait.</summary>
    public string? MergeWaitsFor { get; init; }

    /// <summary>Since when it has waited so; null when it does not.</summary>
    public DateTimeOffset? MergeWaitsSince { get; init; }

    /// <summary>How many times, over its whole life, the task has set out to resolve its own conflict.</summary>
    public int ConflictsBegun { get; init; }

    /// <summary>Every file the task has had to resolve itself, none of which it may end with a mark in.</summary>
    public ImmutableSortedSet<string> ConflictMarked { get; init; } = ImmutableSortedSet.Create<string>(StringComparer.Ordinal);

    /// <summary>The human ended the task while it waited on them after escalating or stopping for budget.</summary>
    public bool GivenUp { get; init; }

    /// <summary>The task waits after an escalation of its finish, not of a step.</summary>
    public bool FinishEscalated { get; init; }

    /// <summary>The latest escalation stopped <see cref="CurrentStep"/> before it ran.</summary>
    public bool StoppedBeforeRun { get; init; }

    /// <summary>The task was brought up to date since it last escalated.</summary>
    public bool BroughtUpSinceEscalated { get; init; }

    /// <summary>The step last finished was one its agent said cannot be done.</summary>
    public bool Blocked { get; init; }

    /// <summary>The step last finished had a check that was a fault both times it was run.</summary>
    public bool Faulted { get; init; }

    /// <summary>The step last finished had a check whose every failure was the base's too.</summary>
    public bool BaseFailed { get; init; }

    /// <summary>The commit the task started from, which bringing it up to date does not move.</summary>
    public string? StartCommit { get; init; }

    /// <summary>The libraries the task was given at its start, as <see cref="TaskStarted.Libraries"/> records them.</summary>
    public IReadOnlyList<TaskLibrary> Libraries { get; init; } = [];

    /// <summary>The files of those libraries that the task's commits wrote, each once.</summary>
    public ImmutableSortedSet<string> LibraryFiles { get; init; } = ImmutableSortedSet.Create<string>(StringComparer.Ordinal);

    /// <summary>Those libraries whose pointer a commit of the task moved as itself, which committing files does not.</summary>
    public ImmutableHashSet<string> MovedPointers { get; init; } = ImmutableHashSet.Create<string>(StringComparer.Ordinal);

    /// <summary>
    /// The pointers that only salon has moved, by committing the files of a library. Their move is no change of the
    /// task's to judge: <see cref="LibraryFiles"/> are.
    /// </summary>
    public IEnumerable<string> SalonsPointers => Libraries.Select(library => library.Path)
        .Where(path => !MovedPointers.Contains(path) && LibraryFiles.Any(file => file.StartsWith(path + "/", StringComparison.Ordinal)));

    /// <summary>Since when the task has waited its turn to run, the repository having as many running as may; null when it does not wait.</summary>
    public DateTimeOffset? QueuedSince { get; init; }

    /// <summary>A driver died and no step has finished since. The server resumes a stalled task only while this is false.</summary>
    public bool DiedSinceStep { get; init; }

    /// <summary>The tokens the task's steps used, unweighted, by the model that used them: under the empty name where the log names none.</summary>
    public ImmutableDictionary<string, long> TokensByModel { get; init; } = ImmutableDictionary<string, long>.Empty;

    /// <summary>Per attempt of a step, the model it ran on, where the log names one.</summary>
    private ImmutableDictionary<(string Step, int Attempt), string> AttemptModels { get; init; } = ImmutableDictionary<(string Step, int Attempt), string>.Empty;

    /// <summary>Per step, the last size its session was reported to hold. A step whose provider never said is not in it.</summary>
    public ImmutableDictionary<string, SessionSize> SessionSizes { get; init; } = ImmutableDictionary<string, SessionSize>.Empty;

    /// <summary>Per step, the session of its last attempt, where one is kept. Empty once the task is over.</summary>
    public ImmutableDictionary<string, AuthorSession> AuthorSessions { get; init; } = ImmutableDictionary<string, AuthorSession>.Empty;

    /// <summary>Every session kept by an attempt of the task, given up or not: what there is to remove once it is over.</summary>
    public ImmutableList<BegunSession> BegunSessions { get; init; } = [];

    /// <summary>What the task has used of its budget, in weighted tokens, under the weights given.</summary>
    public long WeightedTokens(SalonConfig weights) => Spending.Weighted(TokensByModel, weights);

    public TaskOutcome Outcome { get; init; } = TaskOutcome.Running;

    /// <summary>Of a paused task: forks alone stopped it, as <see cref="TaskPaused.ForForksAlone"/> says.</summary>
    public bool PausedForForks { get; init; }

    public bool Finished { get; init; }
    public bool SummaryRecorded { get; init; }
    public bool OutcomeRecorded { get; init; }

    /// <summary>Where an approved task's branch stands; null until a merge was tried.</summary>
    public MergeStanding? Merge { get; init; }

    /// <summary>Why the task was last not brought up to date; null once it was, or once it runs again.</summary>
    public string? NotUpToDate { get; init; }

    /// <summary>The address of the task this one, escalated, is to be retried after; null when it waits on none.</summary>
    public string? WaitsOn { get; init; }

    /// <summary>Why salon last cleared the task's wait without retrying it; null once it is moved or given another wait.</summary>
    public string? WaitEndReason { get; init; }

    public bool IsMerged => Merge is { Done: true };

    /// <summary>The task has ended in a way that leaves it never merged.</summary>
    public bool EndedUnmerged => !IsMerged && (GivenUp || Outcome == TaskOutcome.Rejected || (Finished && Outcome != TaskOutcome.Approved));

    /// <summary>The tag that marks the task's branch as not to be merged; null when it has none.</summary>
    public string? Tag { get; init; }
    public long LastSeq { get; init; }

    public static TaskState Fold(IEnumerable<TaskEvent> events) => events.Aggregate(Initial, (s, e) => s.Apply(e));

    private TaskState NotWaitingToMerge() => this with { MergeWaitsFor = null, MergeWaitsSince = null };

    // A commit's files name a library's files by their paths from the top, and its pointer only where that was moved itself.
    private TaskState Wrote(IReadOnlyList<string>? files) => files is null || Libraries.Count == 0 ? this : this with
    {
        LibraryFiles = LibraryFiles.Union(files.Where(file => Libraries.Any(library => file.StartsWith(library.Path + "/", StringComparison.Ordinal)))),
        MovedPointers = MovedPointers.Union(files.Where(file => Libraries.Any(library => file == library.Path))),
    };

    public TaskState Apply(TaskEvent e)
    {
        var next = e switch
        {
            TerritoryTaken x => this with { Territory = x.Territory },
            TaskStarted x => this with
            {
                TaskId = x.TaskId,
                WorkflowId = x.WorkflowId,
                WorkflowGrantName = x.WorkflowGrantName ?? x.WorkflowId,
                TaskBranch = x.TaskBranch,
                BaseCommit = x.BaseCommit,
                StartCommit = x.BaseCommit,
                Description = x.Description,
                StartedAt = x.At,
                DispatchedBy = x.DispatchedBy,
                Specialist = x.Specialist,
                PlanSteps = x.Steps ?? [],
                Plan = x.Plan,
                Libraries = x.Libraries ?? [],
                Territory = x.Territory,
                Mend = x.Mend,
                Address = x.Address,
                WritesPlan = x.WritesPlan,
                Concept = x.Concept,
                RewrittenDocument = x.RewrittenDocument,
                RewrittenPlans = x.RewrittenPlans
                    ?? (x.WritesPlan is { } written && x.RewrittenDocument is { } document ? [new RewrittenPlanStart(written, document)] : []),
                Reshapes = x.Reshapes ?? [],
                CatalogueUncommitted = x.CatalogueUncommitted,
                Budget = x.Budget,
                ExpectedCost = x.ExpectedCost,
                // A figure of nothing bounds nothing, as a budget of 0 does not.
                StepBound = x.ExpectedCost is > 0 and var expected ? 2 * expected : null,
                Models = x.Models.ToImmutableDictionary(),
                Head = x.BaseCommit,
            },
            TaskNamed x => this with { Name = x.Name, Icon = x.Icon },
            ConceptAddressed x => this with { Concept = x.Address, CatalogueUncommitted = x.CatalogueUncommitted ?? CatalogueUncommitted },
            ChangeDescribed x => this with { ChangesDescribed = ChangesDescribed.SetItem(x.StepId, x) },
            FollowUpLeft x => this with { FollowUp = x },
            ReportSent x => this with
            {
                ReportsSent = ReportsSent.SetItem(x.StepId, x),
                ChosenPictures = x.Shown is { } shown ? ChosenPictures.SetItem((x.StepId, x.Attempt), shown) : ChosenPictures.Remove((x.StepId, x.Attempt)),
            },
            QuestionPut x => this with { Questions = Questions.Add(x) },
            QuestionMove x => this with { Answers = Answers.Add(x) },
            QuestionRecorded x => this with { Recorded = Recorded.Add(x.Question), Head = x.Commit },
            StepStarted x => NotWaitingToMerge() with
            {
                Began = Began.SetItem(x.StepId, x.Seq),
                CurrentStep = x.StepId,
                Phase = StepPhase.InProgress,
                CurrentAttempt = x.Attempt,
                CurrentBaseCommit = x.BaseCommit,
                Head = x.BaseCommit,
                QueuedSince = null,
                AttemptModels = AttemptModels.SetItem((x.StepId, x.Attempt), x.Model ?? ""),
                // An attempt cut off after its violation was recorded is run again under the same number.
                Violating = false,
                // Findings sent before the attempt was cut off are not those of the agent that now begins.
                ReportsSent = ReportsSent.Remove(x.StepId),
                // Nor is the choice of pictures, where this attempt is run again under its number.
                ChosenPictures = ChosenPictures.Remove((x.StepId, x.Attempt)),
                // An attempt that keeps none leaves none to go on in: an older one missed what this one did.
                AuthorSessions = x.Session is { } s
                    ? AuthorSessions.SetItem(x.StepId, new AuthorSession(s.Id, s.Provider, x.Model ?? "") { Elsewhere = s.Elsewhere, WentOn = s.WentOn })
                    : AuthorSessions.Remove(x.StepId),
                BegunSessions = x.Session is { WentOn: false } begun ? BegunSessions.Add(new(begun.Id, begun.Provider)) : BegunSessions,
            },
            StepSessionLost x => Losing(x),
            ScopeViolation =>this with { Violating = true },
            StartQueued x => this with { QueuedSince = QueuedSince ?? x.At },
            StartAdmitted => this with { QueuedSince = null },
            MergeQueued x => this with { MergeWaitsFor = x.Branch, MergeWaitsSince = MergeWaitsSince ?? x.At },
            MergeTurnCame => NotWaitingToMerge(),
            ToolCallStarted { Tool: ToolCommands.Look } x => this with { Looks = Looks.Add(LookMade.Of(x)) },
            // A call answered that it still waits looked at nothing, and the call that takes up its place is recorded anew.
            ToolCallFinished { End: ToolCallFinished.Waiting } x => this with { Looks = Looks.RemoveAll(look => look.Call == x.Call) },
            RightsGranted x => this with { Granted = Granted.SetItem(x.StepId, x.Rights) },
            ToolCallStarted { Tool: Rights.FetchTool, Kept: false } x => this with { Fetches = Fetches.SetItem(x.StepId, Fetches.GetValueOrDefault(x.StepId) + 1) },
            ToolCallStarted { Tool: Rights.SearchTool } x => this with { Searches = Searches.SetItem(x.StepId, Searches.GetValueOrDefault(x.StepId) + 1) },
            ToolCallFinished { Urls.Count: > 0 } x => this with { FoundUrls = FoundUrls.SetItem(x.StepId, FoundUrls.GetValueOrDefault(x.StepId, []).Union(x.Urls)) },
            ToolCallStarted { Tool: BoardTools.Post } x => this with { BoardPosts = BoardPosts.SetItem((x.StepId, x.Attempt), BoardPosts.GetValueOrDefault((x.StepId, x.Attempt)) + 1) },
            FrictionReported x => this with { FrictionReports = FrictionReports.SetItem((x.StepId, x.Attempt), FrictionReports.GetValueOrDefault((x.StepId, x.Attempt)) + 1) },
            UsageReported x => Counting(x),
            DriverDied => this with { DiedSinceStep = true },
            StepFinished x => Wrote(x.Commit is null ? null : x.Files) with
            {
                DiedSinceStep = false,
                CurrentStep = x.StepId,
                Phase = x.Asking ? StepPhase.Asking : x.Succeeded ? StepPhase.Succeeded : StepPhase.Failed,
                Blocked = x.Blocked,
                Faulted = x.Faulted,
                BaseFailed = x.BaseFailed,
                CurrentBaseCommit = null,
                Head = x.Commit ?? Head,
                FinishedAttempts = FinishedAttempts.SetItem(x.StepId, x.Attempt),
                TimeOuts = x.TimedOut ? TimeOuts.SetItem(x.StepId, TimeOuts.GetValueOrDefault(x.StepId) + 1) : TimeOuts.Remove(x.StepId),
                Results = Results.SetItem(x.StepId, x.Result),
                AttemptHistory = AttemptHistory.SetItem(x.StepId, AttemptHistory.GetValueOrDefault(x.StepId, []).Add(Ended(x))),
                AuthorSessions = Kept(x.StepId, s => s with { Left = new(x.At, x.Commit ?? Head!, StepSessions.Keeps(x)) }),
                Violating = false,
                StoppedByPause = StoppedByPause.Remove(x.StepId),
                Notes = Notes.Remove(x.StepId),
                PassedFrom = x.Succeeded && !x.Asking && Began.TryGetValue(x.StepId, out var began) ? PassedFrom.SetItem(x.StepId, began) : PassedFrom,
            },
            // Not finished, so nothing a finish settles changes; it waits to start from what was committed.
            StepHeld x => Wrote(x.Files) with
            {
                DiedSinceStep = false,
                CurrentStep = x.StepId,
                Phase = StepPhase.Ready,
                CurrentBaseCommit = null,
                Head = x.Commit ?? Head,
                Violating = false,
                StoppedByPause = StoppedByPause.Add(x.StepId),
            },
            LoopIteration x => this with
            {
                CurrentStep = x.BackTo,
                Phase = StepPhase.Ready,
                LoopCounts = LoopCounts.SetItem(x.From, x.Count),
                SentBackBy = x.From,
                SentBackUnfinished = null,
                AuthorSessions = Kept(x.BackTo, s => s with { SentBack = true }),
            },
            CheckResult x => this with { Checks = Checks.SetItem(x.Name, x), SkippedChecks = SkippedChecks.Remove(x.Name) },
            CheckSkipped x => this with { Checks = Checks.Remove(x.Name), SkippedChecks = SkippedChecks.Add(x.Name) },
            FilesPutBack x => this with { PutBack = PutBack.Add(x) },
            Escalated x => this with
            {
                Outcome = TaskOutcome.Escalated,
                FinishEscalated = x.OfFinish,
                BroughtUpSinceEscalated = false,
                ApprovedGate = null,
                MendsApproved = false,
                MergeWaitsFor = null,
                MergeWaitsSince = null,
                StoppedBeforeRun = x.BeforeRun,
                UnfinishedReason = x.BeforeRun ? UnfinishedReason : Phase == StepPhase.Succeeded ? x.Reason : null,
                CurrentStep = x.BeforeRun ? x.StepId : CurrentStep,
                // An interrupted attempt stays one, so that its rewind still comes.
                Phase = x.BeforeRun && Phase != StepPhase.InProgress ? StepPhase.Ready : Phase,
            },
            BudgetExceeded x => NotWaitingToMerge() with { Outcome = TaskOutcome.BudgetExceeded, LimitUntil = x.Until, PlanStop = x.Plan is not null, StepStop = x.Step },
            ProviderLimitReached x => NotWaitingToMerge() with { Outcome = TaskOutcome.ProviderLimit, ProviderStop = x },
            ProviderLimitResumed => this with { Outcome = TaskOutcome.Running, GivenUp = false, ProviderStop = null },
            TaskPaused paused => NotWaitingToMerge() with { Outcome = TaskOutcome.Paused, QueuedSince = null, PausedForForks = paused.ForForksAlone },
            TaskResumed => this with { Outcome = TaskOutcome.Running },
            GateOpened x => this with
            {
                CurrentStep = x.StepId,
                Phase = StepPhase.InProgress,
                Outcome = TaskOutcome.AwaitingGate,
                WaitsOn = null,
                ResolvingConflict = false,
                MendsApproved = false,
            },
            GateDecided x => x.Approved
                ? this with { CurrentStep = x.StepId, Phase = StepPhase.Succeeded, Outcome = TaskOutcome.Running, WaitsOn = null, ApprovedGate = x.StepId }
                : this with { CurrentStep = x.StepId, Phase = StepPhase.Failed, Outcome = TaskOutcome.Rejected, WaitsOn = null },
            GateSentBack x => this with
            {
                CurrentStep = x.BackTo,
                Phase = StepPhase.Ready,
                Outcome = TaskOutcome.Running,
                WaitsOn = null,
                SentBackBy = x.StepId,
                SentBackUnfinished = null,
                // Salon's own send-back keeps the session as an answered question does: the author is not stuck.
                AuthorSessions = x.ForReplies ? AuthorSessions : Kept(x.BackTo, s => s with { SentBack = true }),
                Notes = Noted(x.BackTo, x.Note, x.At),
                RetryNotes = x.Note.Length == 0 ? RetryNotes : RetryNotes.Add(new RetryNote(x.BackTo, new StepNote(x.Note, x.At))),
                SummaryRecorded = false,
                WaitEndReason = null,
            },
            Retried x => this with
            {
                CurrentStep = x.StepId,
                // Left as passed, the last step has the planner finish the task and run nothing.
                Phase = x.FinishOnly ? StepPhase.Succeeded : x.BeforeRun ? Phase : StepPhase.Ready,
                Outcome = TaskOutcome.Running,
                FinishEscalated = false,
                LoopCounts = ImmutableDictionary<string, int>.Empty,
                TimeOuts = TimeOuts.Where(t => t.Key == x.StepId).ToImmutableDictionary(),
                SentBackBy = x.BeforeRun ? SentBackBy : x.From,
                SentBackUnfinished = x.BeforeRun ? SentBackUnfinished : UnfinishedReason,
                AuthorSessions = Kept(x.StepId, s => s with { Retried = true }),
                Notes = x.BeforeRun && x.Note.Length == 0 ? Notes : Noted(x.StepId, x.Note, x.At),
                RetryNotes = x.Note.Length == 0 ? RetryNotes : RetryNotes.Add(new RetryNote(x.StepId, new StepNote(x.Note, x.At))),
                GivenUp = false,
                NotUpToDate = null,
                WaitsOn = null,
                WaitEndReason = null,
            },
            WaitSet x => this with { WaitsOn = x.Address, WaitEndReason = null },
            WaitEnded x => this with { WaitsOn = null, WaitEndReason = x.Reason },
            // An interrupted attempt is rewound to the new head, as its own start would drop what was brought in.
            BroughtUpToDate x => this with { BaseCommit = x.Base, Head = x.Head, CurrentBaseCommit = CurrentBaseCommit is null ? null : x.Head, NotUpToDate = null, BroughtUpSinceEscalated = true },
            // Nobody sent the work back: the author runs again for the conflict alone, and loops count from nothing.
            ConflictBegun x => this with
            {
                BaseCommit = x.Base,
                Head = x.Head,
                CurrentStep = x.StepId,
                Phase = StepPhase.Ready,
                LoopCounts = ImmutableDictionary<string, int>.Empty,
                TimeOuts = ImmutableDictionary<string, int>.Empty,
                SentBackBy = null,
                SentBackUnfinished = null,
                NotUpToDate = null,
                // One written at the gate says nothing of the resolution.
                SummaryRecorded = false,
                Conflict = x,
                ResolvingConflict = true,
                MendsApproved = true,
                ConflictsBegun = ConflictsBegun + 1,
                ConflictMarked = ConflictMarked.Union(x.Marked),
            },
            UpToDateHeld x => this with { NotUpToDate = x.Reason },
            // An addition goes to the bound the task stopped at, and to no other.
            BudgetRaised x => this with { Budget = StepStop ? Budget : Budget + x.Tokens, StepBound = StepStop ? StepBound + x.Tokens : StepBound, StepStop = false, Outcome = TaskOutcome.Running, GivenUp = false, LimitUntil = null, PlanStop = false, WaitsOn = null, WaitEndReason = null, RaisesRecorded = x.KeptAs is { } raise ? RaisesRecorded.Add(raise) : RaisesRecorded },
            // Outside a stop at the task's own bound, a raise is to the bound and to nothing else.
            BudgetAdded x => this with { Budget = x.Step ? Budget : Budget + x.Tokens, StepBound = x.Step ? StepBound + x.Tokens : StepBound, RaisesRecorded = x.KeptAs is { } raise ? RaisesRecorded.Add(raise) : RaisesRecorded },
            // A summary written before the task was declined does not say so, and is committed where nothing merges it.
            Salon.Core.GivenUp => NotWaitingToMerge() with { GivenUp = true, NotUpToDate = null, WaitsOn = null, WaitEndReason = null, SummaryRecorded = false, AuthorSessions = AuthorSessions.Clear() },
            TaskFinished x => NotWaitingToMerge() with { Outcome = x.Outcome, Finished = true, WaitsOn = null, ResolvingConflict = false, MendsApproved = false, AuthorSessions = AuthorSessions.Clear() },
            SummaryRecorded x => this with { SummaryRecorded = true, Head = x.Commit ?? Head },
            OutcomeRecorded x => this with { OutcomeRecorded = true, Head = x.Commit ?? Head },
            Merged x => NotWaitingToMerge() with { Merge = new MergeStanding(x.Into, x.Commit, null) },
            MergeHeld x => NotWaitingToMerge() with { Merge = new MergeStanding(x.Into, null, x.Reason) },
            MergeReopened => this with { Outcome = TaskOutcome.Running, Finished = false, Merge = null, SummaryRecorded = false, OutcomeRecorded = false },
            BranchTagged x => this with { Tag = x.Tag },
            _ => this,
        };

        return next with { LastSeq = e.Seq };
    }

    private ImmutableDictionary<string, AuthorSession> Kept(string stepId, Func<AuthorSession, AuthorSession> change) =>
        AuthorSessions.TryGetValue(stepId, out var session) ? AuthorSessions.SetItem(stepId, change(session)) : AuthorSessions;

    private TaskState Losing(StepSessionLost x)
    {
        if (!AuthorSessions.TryGetValue(x.StepId, out var lost))
        {
            return this;
        }

        return this with
        {
            AuthorSessions = AuthorSessions.SetItem(x.StepId, lost with { Id = x.SessionId, WentOn = false, KeptFor = null, Size = null, Totals = null }),
            BegunSessions = BegunSessions.Add(new(x.SessionId, lost.Provider)),
        };
    }

    private TaskState Counting(UsageReported x)
    {
        var model = AttemptModels.GetValueOrDefault((x.StepId, x.Attempt), "");
        var used = Spending.Uncached(x.InputTokens, x.CachedInputTokens) + x.OutputTokens;
        return this with
        {
            // A compression's figures are not the run's: only its tokens count.
            AuthorSessions = x.Compression
                ? AuthorSessions
                : Kept(x.StepId, s => s with { KeptFor = x.KeptFor ?? s.KeptFor, Size = x.SessionTokens, Totals = x.Totals }),
            TokensByModel = TokensByModel.SetItem(model, TokensByModel.GetValueOrDefault(model) + used),
            SessionSizes = x.SessionTokens is { } size ? SessionSizes.SetItem(x.StepId, new SessionSize(size, x.At)) : SessionSizes,
        };
    }

    /// <summary>The attempts in which a Verify step gave a review, oldest first. A question that blocks it is not one.</summary>
    public IReadOnlyList<FinishedAttempt> ReviewsBy(string stepId) =>
        AttemptHistory.GetValueOrDefault(stepId)?.FindAll(a => a.NoAccount is null && !a.Asking) ?? [];

    /// <summary>
    /// The step a retry of an escalation at <paramref name="failed"/> runs: the one its loop goes back to; with no
    /// loop, the last author before a check that failed or a review that failed the work; or else the step itself. With
    /// <paramref name="ofFinish"/> the retry is one of a finish, as where the finish escalated or passed work was brought
    /// up to date since it did: it counts as of the last step of the work, and with no loop a note sends it back to that
    /// step's author though the step passed. With <paramref name="marksLeft"/> files still
    /// hold marks of a merge, and an escalation of work that had passed, not of the finish, was for them: it too counts
    /// as of the last step of the work, and with no loop that step's author runs, with a note or without.
    /// </summary>
    public string RetryStep(Workflow workflow, string failed, bool noted, bool ofFinish, bool marksLeft)
    {
        // A check that faulted, or failed only as the base does, said nothing of the work, so it is the check that runs again.
        if (Phase == StepPhase.Failed && (Faulted || BaseFailed))
        {
            return failed;
        }

        // Passed work also escalates where a Specialist's grant no longer allows it, which is asked only once no mark is left.
        var forMarks = marksLeft && !ofFinish && Phase == StepPhase.Succeeded;
        var from = forMarks || ofFinish && failed == workflow.Steps[^1].Id ? workflow.LastOfTheWork() : failed;
        if (workflow.Loops.FirstOrDefault(l => l.From == from) is { } loop)
        {
            return loop.BackTo;
        }

        var step = workflow.FindStep(from)!;
        var toAuthor = forMarks || (ofFinish
            ? noted
            : Phase == StepPhase.Failed && step.Kind switch
            {
                StepKind.Check => true,
                StepKind.Verify => AttemptHistory.GetValueOrDefault(from) is [.., { Passed: false, NoAccount: null, Asking: false }],
                _ => false,
            });
        // The step itself is in reach, so a last step of the work that is an author is its own.
        var author = workflow.Steps.Take(workflow.IndexOf(from) + 1)
            .LastOrDefault(s => s.Kind == StepKind.Author && (step.Verifies.Count == 0 || step.Verifies.Contains(s.Id)));
        return toAuthor && author is not null ? author.Id : failed;
    }

    private FinishedAttempt Ended(StepFinished x)
    {
        // Where more than one holds, the first says whose words the result is.
        NoAccount? none = x.Blocked ? NoAccount.CannotBeDone
            : Violating ? NoAccount.ScopeViolation
            : x.StoppedAtTime || x.TimedOut ? NoAccount.StoppedAtTime
            : x.NoAnswer ? NoAccount.NoAnswer
            : null;
        return new FinishedAttempt(x.Attempt, x.Result, x.Succeeded, none, x.Asking, x.StepId == CurrentStep ? CurrentBaseCommit : null)
        {
            Files = x.Files ?? (x.Commit is null ? [] : null),
        };
    }

    private ImmutableDictionary<string, StepNote> Noted(string stepId, string note, DateTimeOffset at) =>
        note.Length == 0 ? Notes.Remove(stepId) : Notes.SetItem(stepId, new StepNote(note, at));
}

/// <summary>Why an attempt of a step gave no account of its own.</summary>
public enum NoAccount
{
    /// <summary>Its agent gave no answer, or it was stopped by a person while it ran.</summary>
    NoAnswer,
    StoppedAtTime,

    /// <summary>Its agent said the work cannot be done: the result is why.</summary>
    CannotBeDone,

    /// <summary>It wrote what it may not keep: the result is salon's reason and not the agent's words.</summary>
    ScopeViolation,
}

/// <summary>One finished attempt of a step.</summary>
/// <param name="Passed">False too for one that ended asking.</param>
/// <param name="NoAccount">Null where the result is what the attempt's agent, or its checks, had to say.</param>
/// <param name="Asking">It ended with a question that blocks it. Its work is committed.</param>
/// <param name="BaseCommit">The task branch head when it began; null where the log holds no start of it.</param>
public sealed record FinishedAttempt(int Number, string Result, bool Passed, NoAccount? NoAccount, bool Asking, string? BaseCommit)
{
    /// <summary>The paths its commit changed. Null where it made a commit and the log has no record of them.</summary>
    public IReadOnlyList<string>? Files { get; init; }
}

/// <summary>One carried-out call to <c>look</c>.</summary>
/// <param name="Call">The sequence number of its <see cref="ToolCallStarted"/>.</param>
/// <param name="View">Empty where the project's page takes none.</param>
public sealed record LookMade(long Call, string StepId, string View, IReadOnlyList<string> Paths)
{
    public static LookMade Of(ToolCallStarted call)
    {
        var (view, paths) = ToolCommands.ViewAndPaths(call.Select);
        return new LookMade(call.Seq, call.StepId, view, paths);
    }
}

/// <summary>What was said to a step that was to run again, and when.</summary>
public sealed record StepNote(string Text, DateTimeOffset At);

/// <summary>The tokens a step's session held at its last model call, and when that was reported.</summary>
public sealed record SessionSize(long Tokens, DateTimeOffset At);

/// <summary>A note a task was retried with, and the step the retry had run again.</summary>
public sealed record RetryNote(string StepId, StepNote Note);
