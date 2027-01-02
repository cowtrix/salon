namespace Salon.Core;

public enum StepStatus
{
    Waiting,
    Running,
    AwaitingDecision,
    Passed,
    Failed,
    Escalated,

    /// <summary>The step ended with a question to the person that blocks it, and runs again once it is answered.</summary>
    Asking,

    /// <summary>The provider's usage limit ended the step's agent, and it runs again once the task is resumed.</summary>
    AtLimit,

    /// <summary>A pause stopped the step's attempt, and it runs again once the pause is lifted.</summary>
    Paused,
}

/// <summary>Waiting in the line for the machine's resources: the place when it began to wait (1 is first), how many waited, and since when.</summary>
public sealed record QueueWait(int Place, int Total, DateTimeOffset Since);

/// <summary>A check of the attempt that is waiting for resources and has no result yet.</summary>
public sealed record QueuedCheck(string Name, int Place, int Total, DateTimeOffset Since);

/// <summary>A call to one of salon's tools, as far as the log has it.</summary>
public sealed record ToolCallView
{
    public const string Running = "running";
    public const string Queued = "queued";
    public const string Refused = "refused";
    public const string Interrupted = "interrupted";

    public required string Tool { get; init; }
    public IReadOnlyList<string> Select { get; init; } = [];

    /// <summary>Running, refused, interrupted, or how the call ended (see <see cref="ToolCallFinished.End"/>).</summary>
    public string State { get; init; } = Running;

    /// <summary>Set only while <see cref="State"/> is <see cref="Queued"/>.</summary>
    public QueueWait? Wait { get; init; }

    /// <summary>Null unless the command ran to its end.</summary>
    public int? ExitCode { get; init; }
    public long DurationMs { get; init; }
    public string Output { get; init; } = "";
    public IReadOnlyList<string> ChangedPaths { get; init; } = [];

    /// <summary>The pictures of a <c>look</c> (see <see cref="ToolCallFinished.Pictures"/>).</summary>
    public IReadOnlyList<LookPicture> Pictures { get; init; } = [];

    /// <summary>
    /// What the output said, for a <c>build</c> or <c>test</c> call whose check has a reader. Derived, never recorded.
    /// Null when there is no reader, the reader does not know the text, or the call did not run to its end
    /// (unless the reader calls it a broken-off run).
    /// </summary>
    public CommandReport? Report { get; init; }
}

/// <summary>A check's result with what its output said. <see cref="Report"/> is null when the check has no reader or the reader does not know the text.</summary>
public sealed record CheckView(CheckResult Result, CommandReport? Report);

/// <summary>One thing an agent said or did. Kind is "text", "toolCall", or "salonTool" for a call salon carried out.</summary>
public sealed record TranscriptItem(DateTimeOffset At, string Kind, string Text)
{
    public const string SalonTool = "salonTool";

    /// <summary>Set when <see cref="Kind"/> is <see cref="SalonTool"/>.</summary>
    public ToolCallView? Call { get; init; }
}

/// <param name="SentBack">The gate neither approved nor rejected: the work was sent back to be changed.</param>
public sealed record GateDecision(bool Approved, string By, string Reason, DateTimeOffset At, bool SentBack = false);

/// <summary>One attempt at a step, or for a gate, one time it was opened.</summary>
public sealed record AttemptView
{
    public required int Number { get; init; }
    public DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset? FinishedAt { get; init; }

    /// <summary>Null until the attempt finishes, and for one that ended asking.</summary>
    public bool? Succeeded { get; init; }

    /// <summary>The attempt ended with a question to the person that blocks the step: neither passed nor failed.</summary>
    public bool Asked { get; init; }

    /// <summary>True when the step was started again before this attempt finished.</summary>
    public bool Interrupted { get; init; }

    /// <summary>A pause stopped the attempt: neither passed nor failed, and run again under the same number.</summary>
    public bool Held { get; init; }

    public string Result { get; init; } = "";

    /// <summary>The findings the attempt's agent last reported. Null where it sent no report; empty is a report that found nothing.</summary>
    public IReadOnlyList<Finding>? Report { get; init; }

    /// <summary>How the attempt's author said it went. Null for a reviewer's and where no report was sent.</summary>
    public ReportVerdict? Verdict { get; init; }

    /// <summary>The act the attempt's agent suggests, as it was sent; not yet checked against what the toolbar offers.</summary>
    public SuggestedAct? Suggestion { get; init; }

    /// <summary>The attempt finished without judging anything itself: its agent gave no answer, or salon failed it on other grounds.</summary>
    public bool NoVerdict { get; init; }

    public string? Commit { get; init; }

    /// <summary>The commit the attempt began on.</summary>
    public string? BaseCommit { get; init; }

    /// <summary>The pictures the attempt's report chose to show.</summary>
    public IReadOnlyList<ChosenPicture> Shown { get; init; } = [];

    /// <summary>
    /// What a finished attempt is taken to have said. Null for one held or interrupted, which says nothing.
    /// An author's word does not outweigh salon failing the attempt.
    /// </summary>
    public Judgement? Judged(StepKind kind) =>
        Held || Interrupted ? null
        : Verdict is { } said && (Succeeded != false || said == ReportVerdict.NeedsYou)
            ? said switch
            {
                ReportVerdict.Done => Judgement.Done,
                ReportVerdict.PartlyDone => Judgement.PartlyDone,
                _ => Judgement.NeedsYou,
            }
        : kind == StepKind.Verify && (NoVerdict || Succeeded is null) ? Judgement.NoVerdict
        : Asked ? Judgement.Asked
        : Succeeded == true ? Judgement.Passed
        : Judgement.Failed;

    public string? Model { get; init; }

    /// <summary>The models the provider reported running; empty where it reported none, and in older logs.</summary>
    public IReadOnlyList<string> ReportedModels { get; init; } = [];

    /// <summary><see cref="ModelsReported.Unlike"/>.</summary>
    public IReadOnlyList<string> UnlikeModels => ModelsReported.Unlike(Model, ReportedModels);
    public long InputTokens { get; init; }
    public long OutputTokens { get; init; }

    /// <summary>The log reports tokens for the attempt. Where it does not, what an agent's attempt used is unknown, not zero.</summary>
    public bool HasUsage { get; init; }

    /// <summary>A report of the attempt's tokens is a lower bound.</summary>
    public bool UsageAtLeast { get; init; }
    public IReadOnlyList<TranscriptItem> Transcript { get; init; } = [];

    /// <summary>A call in the transcript is queued for resources. Kept apart so that no list needs the transcript.</summary>
    public bool HasQueuedCall { get; init; }

    /// <summary>What the latest call of the transcript that ran tests reported; null where none did.</summary>
    public CommandReport? LatestTests { get; init; }
    public IReadOnlyList<string> Files { get; init; } = [];
    public IReadOnlyList<CheckResult> Checks { get; init; } = [];

    /// <summary>The same checks, in the same order, each with its report. Empty reports when no configuration was given to Build.</summary>
    public IReadOnlyList<CheckView> CheckReports { get; init; } = [];

    /// <summary>The names of the checks not run, since nothing they read changed.</summary>
    public IReadOnlyList<string> SkippedChecks { get; init; } = [];

    /// <summary>The check now waiting for resources, when one is. Null once it has its result or the attempt has ended.</summary>
    public QueuedCheck? QueuedCheck { get; init; }
    public IReadOnlyList<string> ScopeViolations { get; init; } = [];

    /// <summary>What salon put back, keeping the rest of the attempt's work.</summary>
    public IReadOnlyList<string> PutBack { get; init; } = [];

    /// <inheritdoc cref="FilesPutBack.ByCommand"/>
    public IReadOnlyList<string> PutBackByCommand { get; init; } = [];
    public IReadOnlyList<SessionCompressed> Compressions { get; init; } = [];

    /// <summary>The rights the attempt was granted when it started; empty for a step with none, and in a log from before rights.</summary>
    public IReadOnlyList<StepRight> Granted { get; init; } = [];
    public GateDecision? Decision { get; init; }

    public long Tokens => InputTokens + OutputTokens;
}

public sealed record StepView
{
    public required Step Step { get; init; }
    public StepStatus Status { get; init; }

    /// <summary>The concrete model the step's role level maps to in this task, when it runs on a provider.</summary>
    public string? Model { get; init; }

    public IReadOnlyList<AttemptView> Attempts { get; init; } = [];

    /// <summary>Added without an overflow check: a log may claim any number, and a page must not fail on one.</summary>
    public long InputTokens => Attempts.Aggregate(0L, (total, a) => total + a.InputTokens);

    public long OutputTokens => Attempts.Aggregate(0L, (total, a) => total + a.OutputTokens);

    public long Tokens => InputTokens + OutputTokens;

    /// <summary>What the step's attempts used of the task's budget, in weighted tokens. Null where the view was given no weights.</summary>
    public long? WeightedTokens { get; init; }
}

public sealed record LoopView(string From, string BackTo, int Limit, int Count);

/// <param name="Until">Set when the repository's limit for a period was what stopped the task: when the period ends.</param>
/// <param name="Plan">Set when the budget of the task's plan was what stopped it: the plan's address.</param>
public sealed record BudgetStop(long Used, long Budget, DateTimeOffset? Until = null, string? Plan = null, string? Specialist = null)
{
    /// <summary>The bound of the task's step was what stopped it: twice what it was expected to cost, and what was added.</summary>
    public bool Step { get; init; }
}

/// <param name="At">When the stop was recorded.</param>
/// <param name="Until">When the provider said it may be used again; null where it did not say.</param>
public sealed record ProviderStop(DateTimeOffset At, DateTimeOffset? Until)
{
    public string? Provider { get; init; }

    /// <summary>When salon's server tries again, where that is not the reset the provider named; null where it is.</summary>
    public DateTimeOffset? TriesAgain => Until > At ? null : LimitRetry.At(At, Until);
}

/// <summary>
/// Where an approved task's branch stands after a merge was tried: in <paramref name="Into"/> as of
/// <paramref name="Commit"/>, or not merged for the reason in <paramref name="Problem"/>.
/// </summary>
public sealed record MergeStanding(string? Into, string? Commit, string? Problem)
{
    public bool Done => Commit is not null;
}

/// <summary>What a person watching a task is shown, built from its workflow and its events alone.</summary>
public sealed record TaskView
{
    public required string TaskId { get; init; }
    public string WorkflowId { get; init; } = "";

    /// <summary><see cref="TaskState.PausedForForks"/>.</summary>
    public bool PausedForForks { get; init; }

    /// <summary>The forks that hold the task. <see cref="Build"/> leaves it to whoever read the conversations.</summary>
    public IReadOnlyList<ForkWait> Forks { get; init; } = [];
    public string Description { get; init; } = "";

    /// <summary>Who dispatched the task: empty for the human themselves.</summary>
    public string DispatchedBy { get; init; } = "";

    /// <summary>The Specialist that commissioned the task; null where none did.</summary>
    public string? Specialist { get; init; }

    /// <summary>What holds it where a pause does, as a person is told of it. Set by a reader that looked.</summary>
    public string? PausedBy { get; init; }

    /// <summary>Why a reader that looked could not read the pauses; null otherwise.</summary>
    public string? PauseProblem { get; init; }

    /// <summary>The steps of a plan the task is for, each as <c>SAL-PL-1a</c>. Empty for a task that has no plan.</summary>
    public IReadOnlyList<string> PlanSteps { get; init; } = [];

    /// <summary>The plan the task is of. Null for a task that has no plan.</summary>
    public string? Plan { get; init; }

    /// <summary>The plan whose branch the task mends: one of a plan that builds none of its steps. Null for any other task.</summary>
    public string? Mends => PlanSteps.Count == 0 ? Plan : null;

    /// <summary>The paths the plan lets its tasks write. Null for a task that has no plan.</summary>
    public IReadOnlyList<string>? Territory { get; init; }

    /// <summary><see cref="TaskState.FollowUp"/>.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public FollowUpLeft? FollowUp { get; init; }

    /// <summary><see cref="TaskState.WritesPlan"/>.</summary>
    public string? WritesPlan { get; init; }

    /// <summary><see cref="TaskState.RewrittenDocument"/>.</summary>
    public string? RewrittenDocument { get; init; }

    /// <summary>The task's address. Null in a task from before addresses were given, whose id serves.</summary>
    public string? Address { get; init; }

    /// <summary>How the task is referred to: its address, or its id where it has none.</summary>
    public string Reference => Address ?? TaskId;

    /// <summary>Whether the task is the one meant by what someone wrote: its id, or its address however its number was written.</summary>
    public bool Is(string given) =>
        TaskId == given || (Address is not null && Addresses.Parse(given) is { } address && Addresses.Parse(Address) == address);

    /// <summary>What an agent named the task, and the icon it chose. Null until one has.</summary>
    public string? Name { get; init; }
    public string? Icon { get; init; }
    public string? TaskBranch { get; init; }
    public string? BaseCommit { get; init; }
    public string? Head { get; init; }

    /// <summary>The task branch head before salon added its own records: the end of the work itself.</summary>
    public string? WorkHead { get; init; }

    public TaskOutcome Outcome { get; init; }
    public bool Finished { get; init; }

    /// <summary><see cref="TaskState.BoundingBudget"/>.</summary>
    public long Budget { get; init; }

    /// <summary>The bound the task has beside <see cref="Budget"/>, where it has two.</summary>
    public long? OtherBudget { get; init; }

    /// <summary>The weighted tokens of <see cref="Budget"/> that are kept and not yet recorded in the task's log.</summary>
    public long BudgetNotRecorded { get; init; }

    /// <summary><see cref="TaskState.RaisesRecorded"/>.</summary>
    public IReadOnlyList<string> RaisesRecorded { get; init; } = [];

    /// <summary>The view with the kept raises its log does not hold yet counted in the bound shown.</summary>
    public TaskView WithKept(IReadOnlyList<BudgetAdded> kept)
    {
        var pending = kept.Where(raise => !RaisesRecorded.Contains(raise.KeptAs ?? "")).ToList();
        if (pending.Count == 0 || Budget <= 0)
        {
            return this;
        }

        var (shown, other) = (Budget, OtherBudget);
        foreach (var raise in pending)
        {
            shown += raise.Tokens;
            if (other < shown)
            {
                (shown, other) = (other.Value, shown);
            }
        }

        return this with { Budget = shown, OtherBudget = other, BudgetNotRecorded = pending.Sum(raise => raise.Tokens) };
    }

    /// <summary>What the task has used of its budget, in weighted tokens. Null where the view was given no weights.</summary>
    public long? WeightedTokens { get; init; }

    /// <summary>What the task was expected to cost as it started, in weighted tokens; null where it has no such figure.</summary>
    public long? ExpectedCost { get; init; }

    /// <summary>By how much <see cref="WeightedTokens"/> is past <see cref="ExpectedCost"/>; null where it is not, or either is unknown.</summary>
    public long? PastExpectedCost => WeightedTokens - ExpectedCost is > 0 and var past ? past : null;

    public DateTimeOffset? StartedAt { get; init; }
    public DateTimeOffset? LastEventAt { get; init; }
    public int EventCount { get; init; }
    public string? CurrentStep { get; init; }
    public IReadOnlyList<StepView> Steps { get; init; } = [];
    public IReadOnlyList<LoopView> Loops { get; init; } = [];
    public string? EscalatedStep { get; init; }

    /// <summary>The latest tests a step's call or a check ran, in the steps that are not gates; null where none ran. Lists read this, not the transcripts.</summary>
    public CommandReport? LatestTests { get; init; }
    public string? EscalationReason { get; init; }

    /// <summary>The record of the log that opened the gate last opened, and that of the last escalation; zero where there is none.</summary>
    public long GateRecord { get; init; }
    public long EscalationRecord { get; init; }

    /// <summary>
    /// The record of the first usage limit reached by the attempt that has not finished since, and that of the last death
    /// of a driver; zero where there is none. A resume keeps the first, so all the attempt's stops go by one number.
    /// </summary>
    public long LimitRecord { get; init; }
    public long DiedRecord { get; init; }

    /// <summary>The record of the last stop for budget, and that of the last end in approval; zero where there is none.</summary>
    public long BudgetRecord { get; init; }
    public long ApprovedRecord { get; init; }

    /// <summary>How many escalations came with no attempt made since the one before. <see cref="Desk.Attempts"/> tells them apart by it.</summary>
    public int RepeatedEscalations { get; init; }

    /// <summary>The step last finished was one its agent said cannot be done as asked.</summary>
    public bool Blocked { get; init; }
    public BudgetStop? BudgetStop { get; init; }

    /// <summary>Set while the task is stopped at the provider's usage limit.</summary>
    public ProviderStop? ProviderStop { get; init; }

    /// <summary>The human ended the task where it had stopped or while it ran. <see cref="GivenUpBy"/> is who.</summary>
    public bool GivenUp => GivenUpBy is not null;
    public string? GivenUpBy { get; init; }
    public string GivenUpReason { get; init; } = "";
    public bool SummaryRecorded { get; init; }

    /// <summary>The task-branch commit holding the summary; null when it is in the task folder or not written.</summary>
    public string? SummaryCommit { get; init; }

    public bool OutcomeRecorded { get; init; }
    public string? OutcomeCommit { get; init; }

    /// <summary>Where an approved task's branch stands; null for a task no merge was tried for.</summary>
    public MergeStanding? Merge { get; init; }

    /// <summary>Why the task was last not brought up to date; null when nothing stands in the way.</summary>
    public string? NotUpToDate { get; init; }

    /// <summary>The address of the task this one, escalated, is to be retried after; null when it waits on none.</summary>
    public string? WaitsOn { get; init; }

    /// <summary>Why salon cleared the task's wait without retrying it; null when it has not.</summary>
    public string? WaitEndReason { get; init; }

    /// <summary>Since when the task has waited its turn to run; null when it does not wait.</summary>
    public DateTimeOffset? QueuedSince { get; init; }

    /// <summary>It has work to run and waits for fewer of the repository's tasks to be running.</summary>
    public bool WaitsToStart => QueuedSince is not null && Outcome == TaskOutcome.Running && !Finished;

    /// <summary>Where the task waits in a merge queue; null where it does not. It is in no log: whoever reads the queues sets it.</summary>
    public MergeWait? Queued { get; init; }

    /// <summary><see cref="TaskState.ResolvingConflict"/>.</summary>
    public bool ResolvingConflict { get; init; }

    /// <summary>What the task is doing at the head of the merge queue of <paramref name="into"/>; null where its state does not tell.</summary>
    public string? HeadDoing(string into) =>
        Steps.FirstOrDefault(step => step.Status == StepStatus.Running) is { } under
            ? under.Step.Kind == StepKind.Check ? "checking" : ResolvingConflict ? "mending" : null
            : Outcome == TaskOutcome.Approved && Merge is not { Done: true } ? "merging"
            : Outcome == TaskOutcome.Running && ResolvingConflict ? $"taking {into} in"
            : null;

    /// <summary>The task is shown waiting on the person's answers: a step ended asking, or the step a process is running has asked.</summary>
    public bool WaitsOnAnswers => EndedAsking || (RunningStepAsks && DrivenBy is not null);

    /// <summary>Under way with nothing driving it. It means nothing where <see cref="DrivenBy"/> was never read.</summary>
    public bool Stalled => Outcome == TaskOutcome.Running && !Finished && !GivenUp && DrivenBy is null && !WaitsOnAnswers;

    /// <summary><see cref="TaskState.DiedSinceStep"/>.</summary>
    public bool DiedSinceStep { get; init; }

    /// <summary>A task that died again after being taken up: the server leaves it, and it waits on the person.</summary>
    public bool LeftStalled => Stalled && DiedSinceStep;

    /// <summary>A step ended asking, and the task waits on the person's answers before it runs the step again.</summary>
    public bool EndedAsking { get; init; }

    /// <summary>The step under way in the log has a question open that blocks. With no <see cref="DrivenBy"/> the task is stalled instead.</summary>
    public bool RunningStepAsks { get; init; }

    /// <summary>What the task's agents put to the person, each with its thread, in the order put.</summary>
    public IReadOnlyList<QuestionThread> Questions { get; init; } = [];

    /// <summary>The numbers of the questions with a reply or withdrawal that is not in the plan the task writes. Its gate is not approved while there is one.</summary>
    public IReadOnlyList<long> QuestionsNotInPlan { get; init; } = [];

    /// <summary><see cref="TaskState.OpenForPlan"/>. The task's gate is not approved while there is one.</summary>
    public IReadOnlyList<long> QuestionsOpenForPlan { get; init; } = [];

    /// <summary>The numbers of the questions with a recorded reply or withdrawal that no attempt of the asking step has begun after.</summary>
    public IReadOnlyList<long> QuestionsNotSeen { get; init; } = [];

    /// <summary>The numbers of the questions with a reply or withdrawal that is kept and not yet recorded in the task's log.</summary>
    public IReadOnlyList<long> QuestionsNotRecorded { get; init; } = [];

    /// <summary>The view with the kept moves its log does not hold yet shown in their threads, as taken.</summary>
    public TaskView WithKept(IReadOnlyList<QuestionMove> kept)
    {
        var recorded = Questions.SelectMany(t => t.Replies.Cast<QuestionMove>().Append(t.Withdrawn!)).Select(move => move?.KeptAs).ToHashSet();
        var pending = kept.Where(move => !recorded.Contains(move.KeptAs)).ToList();
        return pending.Count == 0 ? this : this with
        {
            Questions = [.. Questions.Select(t => t with
            {
                Replies = [.. t.Replies, .. pending.OfType<QuestionReplied>().Where(m => m.Question == t.Number)],
                Withdrawn = t.Withdrawn ?? pending.OfType<QuestionWithdrawn>().FirstOrDefault(m => m.Question == t.Number),
            })],
            QuestionsNotRecorded = [.. pending.Select(move => move.Question).Distinct().Order()],
        };
    }

    /// <summary>Approved, and its branch is not in the branch the repository is on until the person sees to it.</summary>
    public bool MergeWaits => Outcome == TaskOutcome.Approved && Merge is { Done: false } && !GivenUp;

    /// <summary>The tag that marks the task's branch as not to be merged; null when it has none.</summary>
    public string? Tag { get; init; }

    /// <summary>Unweighted tokens per concrete model name.</summary>
    public IReadOnlyDictionary<string, long> TokensByModel { get; init; } = new Dictionary<string, long>();

    /// <summary>The same in weighted tokens, each model's rounded up by itself. Null where the view was given no weights.</summary>
    public IReadOnlyDictionary<string, long>? WeightedByModel { get; init; }

    /// <summary>Every report of tokens, in the order of the log.</summary>
    public IReadOnlyList<Spent> Spending { get; init; } = [];

    /// <summary>
    /// When each web search was sent, in the order of the log, over all attempts. A refused search was not sent;
    /// one that failed or was stopped was.
    /// </summary>
    public IReadOnlyList<DateTimeOffset> Searches { get; init; } = [];

    /// <summary>Set by the reader: the key of the repository the task is in, where there are several.</summary>
    public string Repository { get; init; } = "";

    /// <summary>Set by the reader when the log could not be read to its end.</summary>
    public string? Problem { get; init; }

    /// <summary>Set by the reader: the id of the process driving the task at this moment, when there is one.</summary>
    public int? DrivenBy { get; init; }

    /// <summary>Set by the reader for a task nothing drives: the last line its process wrote before it stopped, when it left one.</summary>
    public string? LastWords { get; init; }

    /// <summary>Set by the reader: the folder on this machine the task's steps work in while it is driven.</summary>
    public string? Worktree { get; init; }

    /// <summary>The view was made by <see cref="WithoutLogs"/>: it lacks the long words that only a view of one task shows.</summary>
    public bool Stripped { get; init; }

    /// <summary>
    /// How much of a description and of a reason is kept: two characters past what a list shows of a first line, which
    /// is 200 of a title and 120 of a reason in <c>status</c>, so that a list still marks a longer one as cut.
    /// </summary>
    private const int DescriptionKept = 202, ReasonKept = 122;

    private static string Kept(string text, int length)
    {
        var trimmed = text.Trim();
        if (trimmed.Length <= length)
        {
            return text;
        }

        // A surrogate pair is kept whole. The mark leaves a cut text as it is when it is cut again.
        var end = char.IsHighSurrogate(trimmed[length - 1]) ? length + 1 : length;
        return trimmed.Length == end ? text : $"{trimmed[..end]}…";
    }

    /// <summary>
    /// The view as lists need it. Left out are transcripts, the output of checks, of calls and of reruns, each attempt's
    /// closing words, the words of its report's findings and each step's role instructions. The description, the reason
    /// for an escalation and the reason for declining are kept cut. <see cref="AttemptView.HasQueuedCall"/> and
    /// <see cref="AttemptView.LatestTests"/>, which are kept apart for lists, stand. What a view of one task needs of
    /// the rest is read from its log again.
    /// </summary>
    public TaskView WithoutLogs() => this with
    {
        Stripped = true,
        Description = Kept(Description, DescriptionKept),
        EscalationReason = EscalationReason is { } reason ? Kept(reason, ReasonKept) : null,
        GivenUpReason = Kept(GivenUpReason, ReasonKept),
        Steps = [.. Steps.Select(step => step with
        {
            Step = step.Step with { Role = "" },
            Attempts = [.. step.Attempts.Select(attempt => attempt with
            {
                Result = "",
                Report = attempt.Report is { } findings ? [.. findings.Select(finding => finding with { Title = "", Detail = "" })] : null,
                Transcript = [],
                CheckReports = [],
                Checks = [.. attempt.Checks.Select(check => check with
                {
                    Output = "",
                    Rerun = check.Rerun is { } rerun ? rerun with { First = "", Second = "" } : null,
                })],
            })],
        })],
    };

    public StepView? FindStep(string id) => Steps.FirstOrDefault(s => s.Step.Id == id);

    /// <param name="config">
    /// Names the reader of each check's output. When null, no report is made and the view is as it was before reports.
    /// </param>
    /// <param name="weights">
    /// The main checkout's configuration as it is now, whose weights the use of the task is counted with. When null,
    /// as where it cannot be read, the view gives no weighted use.
    /// </param>
    public static TaskView Build(string taskId, Workflow workflow, IReadOnlyList<TaskEvent> events, SalonConfig? config = null, SalonConfig? weights = null)
    {
        var state = TaskState.Fold(events);
        // A plan's territory takes the place of a step's scope, except in a delegated task, where it only narrows it.
        workflow = state.Specialist is null ? workflow.WithinTerritory(state.Territory) : workflow;
        var steps = workflow.Steps.DistinctBy(s => s.Id).Select(s => new StepBuilder(s)).ToList();
        var byId = new Dictionary<string, StepBuilder>();
        foreach (var each in steps)
        {
            byId.TryAdd(each.Step.Id, each);
        }

        var tokensByModel = new Dictionary<string, long>();
        var spending = new List<Spent>();
        var searches = new List<DateTimeOffset>();
        var provider = "";
        string? escalatedStep = null, escalationReason = null, givenUpBy = null, givenUpReason = null, summaryCommit = null, outcomeCommit = null, workHead = null;
        BudgetStop? budgetStop = null;
        ProviderStop? providerStop = null;
        var (escalatedAfter, repeatedEscalations) = (-1, 0);

        StepBuilder? Find(string id) => byId.GetValueOrDefault(id);

        // The steps from one that is to run again up to the one the task had reached wait once more.
        void Again(string first, string last)
        {
            var to = steps.FindIndex(s => s.Step.Id == last);
            for (var i = Math.Max(0, steps.FindIndex(s => s.Step.Id == first)); i <= to; i++)
            {
                steps[i].Status = StepStatus.Waiting;
            }
        }

        string? approvedGate = null;
        var (gateRecord, escalationRecord) = (0L, 0L);
        var (limitRecord, diedRecord) = (0L, 0L);
        var (budgetRecord, approvedRecord) = (0L, 0L);
        foreach (var e in events)
        {
            // Apart from the transcript below, which takes a call only where its step has an attempt and is stripped for lists.
            if (e is ToolCallStarted { Tool: Rights.SearchTool })
            {
                searches.Add(e.At);
            }

            switch (e)
            {
                case TaskStarted x:
                    workHead = x.BaseCommit;
                    provider = x.Provider;
                    break;
                case StepStarted x when Find(x.StepId) is { } step:
                    workHead = x.BaseCommit;
                    step.Start(new AttemptBuilder { Number = x.Attempt, StartedAt = x.At, BaseCommit = x.BaseCommit, Model = x.Model, Provider = x.Provider ?? provider });
                    step.Status = StepStatus.Running;
                    break;
                case RightsGranted x when Find(x.StepId)?.Latest is { } attempt:
                    attempt.Granted = x.Rights;
                    break;
                case AgentOutput x when Find(x.StepId)?.Latest is { } attempt:
                    attempt.Transcript.Add(new TranscriptItem(x.At, x.Kind, x.Text));
                    break;
                case ToolCallStarted x when Find(x.StepId)?.Latest is { } attempt:
                    attempt.OpenCalls[x.Seq] = attempt.Transcript.Count;
                    attempt.Transcript.Add(CallItem(x.At, new ToolCallView { Tool = x.Tool, Select = x.Select }));
                    break;
                case ToolCallFinished x when Find(x.StepId)?.Latest is { } attempt && attempt.OpenCalls.Remove(x.Call, out var at):
                    var open = attempt.Transcript[at];
                    attempt.Transcript[at] = open with
                    {
                        Call = open.Call! with
                        {
                            State = x.End,
                            Wait = null,
                            ExitCode = x.End == ToolCallFinished.Completed ? x.ExitCode : null,
                            DurationMs = x.DurationMs,
                            Output = x.Output,
                            ChangedPaths = x.ChangedPaths,
                            Pictures = x.Pictures ?? [],
                            Report = config is null ? null : CallReport(config, open.Call.Tool, open.Call.Select, x),
                        },
                    };
                    break;
                case ResourceQueued x when Find(x.StepId)?.Latest is { } attempt:
                    if (x.Call is { } queuedCall)
                    {
                        if (attempt.OpenCalls.TryGetValue(queuedCall, out var queuedAt))
                        {
                            var item = attempt.Transcript[queuedAt];
                            attempt.Transcript[queuedAt] = item with
                            {
                                Call = item.Call! with { State = ToolCallView.Queued, Wait = new QueueWait(x.Place, x.Total, x.At) },
                            };
                        }
                    }
                    else if (x.Check is { } queuedName)
                    {
                        attempt.QueuedCheck = new QueuedCheck(queuedName, x.Place, x.Total, x.At);
                    }

                    break;
                case ResourceGranted x when Find(x.StepId)?.Latest is { } attempt:
                    if (x.Call is { } grantedCall)
                    {
                        if (attempt.OpenCalls.TryGetValue(grantedCall, out var grantedAt)
                            && attempt.Transcript[grantedAt] is { Call.State: ToolCallView.Queued } granted)
                        {
                            attempt.Transcript[grantedAt] = granted with { Call = granted.Call! with { State = ToolCallView.Running, Wait = null } };
                        }
                    }
                    else if (x.Check is not null && attempt.QueuedCheck?.Name == x.Check)
                    {
                        attempt.QueuedCheck = null;
                    }

                    break;
                case ToolCallRefused x when Find(x.StepId)?.Latest is { } attempt:
                    attempt.Transcript.Add(CallItem(x.At, new ToolCallView { Tool = x.Tool, Select = x.Select, State = ToolCallView.Refused, Output = x.Reason }));
                    break;
                case FileChanged x when Find(x.StepId)?.Latest is { } attempt:
                    if (!attempt.Files.Contains(x.Path))
                    {
                        attempt.Files.Add(x.Path);
                    }

                    break;
                case ModelsReported x when Find(x.StepId)?.Latest is { } attempt && attempt.Number == x.Attempt:
                    attempt.ReportedModels = x.Models;
                    break;
                case UsageReported x when Find(x.StepId)?.Latest is { } attempt:
                    var uncached = global::Salon.Core.Spending.Uncached(x.InputTokens, x.CachedInputTokens);
                    attempt.InputTokens += uncached;
                    attempt.OutputTokens += x.OutputTokens;
                    attempt.HasUsage = true;
                    attempt.UsageAtLeast |= x.AtLeast;
                    var model = attempt.Model ?? "";
                    tokensByModel[model] = tokensByModel.GetValueOrDefault(model) + uncached + x.OutputTokens;
                    spending.Add(new Spent(x.At, attempt.Provider, model, x.InputTokens, x.OutputTokens, x.CachedInputTokens));
                    break;
                case SessionCompressed x when Find(x.StepId)?.Latest is { } attempt:
                    attempt.Compressions.Add(x);
                    break;
                case ReportSent x when Find(x.StepId)?.Latest is { } attempt && attempt.Number == x.Attempt:
                    attempt.Report = x.Findings;
                    attempt.Verdict = x.Verdict;
                    attempt.Suggestion = x.Suggestion;
                    attempt.Shown = x.Shown ?? [];
                    break;
                case ScopeViolation x when Find(x.StepId)?.Latest is { } attempt:
                    attempt.ScopeViolations.AddRange(x.Paths);
                    break;
                case FilesPutBack x when Find(x.StepId)?.Latest is { } attempt:
                    attempt.PutBack.AddRange([.. x.Paths.Except(attempt.PutBack)]);
                    attempt.PutBackByCommand.AddRange([.. x.ByCommand.Except(attempt.PutBackByCommand)]);
                    break;
                case CheckResult x when Find(x.StepId)?.Latest is { } attempt:
                    attempt.Checks.Add(x);
                    attempt.QueuedCheck = null;
                    if (config is not null)
                    {
                        attempt.CheckReports.Add(new CheckView(x, Read(config.ReaderOf(x.Name), x.Output)));
                    }

                    break;
                case CheckSkipped x when Find(x.StepId)?.Latest is { } attempt:
                    attempt.SkippedChecks.Add(x.Name);
                    break;
                case StepFinished x when Find(x.StepId) is { Latest: { } attempt } step:
                    attempt.FinishedAt = x.At;
                    attempt.Succeeded = x.Asking ? null : x.Succeeded;
                    attempt.Asked = x.Asking;
                    attempt.Result = x.Result;
                    attempt.NoVerdict = x.NoAnswer || x.Blocked || x.StoppedAtTime || x.TimedOut || attempt.ScopeViolations.Count > 0;
                    attempt.Commit = x.Commit;
                    if (x.Files is { } recorded)
                    {
                        attempt.Files.Clear();
                        attempt.Files.AddRange(recorded);
                    }

                    workHead = x.Commit ?? workHead;
                    step.Status = x.Asking ? StepStatus.Asking : x.Succeeded ? StepStatus.Passed : StepStatus.Failed;
                    limitRecord = 0;
                    break;
                case StepHeld x when Find(x.StepId) is { Latest: { } attempt } step:
                    attempt.FinishedAt = x.At;
                    attempt.Held = true;
                    attempt.Result = "A pause stopped this attempt. It was not judged, and runs again once the pause is lifted.";
                    attempt.Commit = x.Commit;
                    // What was found before the cut does not count, as with one begun again.
                    attempt.Report = null;
                    attempt.Verdict = null;
                    attempt.Suggestion = null;
                    attempt.Shown = [];
                    if (x.Files is { } written)
                    {
                        attempt.Files.Clear();
                        attempt.Files.AddRange(written);
                    }

                    workHead = x.Commit ?? workHead;
                    step.Status = StepStatus.Paused;
                    break;
                case GateOpened x when Find(x.StepId) is { } step:
                    gateRecord = x.Seq;
                    step.Start(new AttemptBuilder { Number = step.Attempts.Count + 1, StartedAt = x.At });
                    step.Status = StepStatus.AwaitingDecision;
                    break;
                case GateDecided x when Find(x.StepId) is { Latest: { } attempt } step:
                    attempt.FinishedAt = x.At;
                    attempt.Succeeded = x.Approved;
                    attempt.Decision = new GateDecision(x.Approved, x.By, x.Reason, x.At);
                    step.Status = x.Approved ? StepStatus.Passed : StepStatus.Failed;
                    approvedGate = x.Approved ? x.StepId : null;
                    break;
                case LoopIteration x:
                    var from = steps.FindIndex(s => s.Step.Id == x.From);
                    for (var i = Math.Max(0, steps.FindIndex(s => s.Step.Id == x.BackTo)); i <= from; i++)
                    {
                        steps[i].Status = StepStatus.Waiting;
                    }

                    break;
                case Escalated x:
                    escalatedStep = x.StepId;
                    escalationReason = x.Reason;
                    escalationRecord = x.Seq;
                    var made = steps.Sum(s => s.Attempts.Count);
                    repeatedEscalations += made == escalatedAfter ? 1 : 0;
                    escalatedAfter = made;
                    // The approval no longer stands, and the gate is to be asked again.
                    if (approvedGate is not null && approvedGate != x.StepId && Find(approvedGate) is { } unapproved)
                    {
                        unapproved.Status = StepStatus.Waiting;
                    }

                    approvedGate = null;
                    if (Find(x.StepId) is { } escalated)
                    {
                        escalated.Status = StepStatus.Escalated;
                        if (escalated.Latest is { } stopped)
                        {
                            stopped.QueuedCheck = null;
                        }
                    }

                    break;
                case BudgetExceeded x:
                    budgetRecord = x.Seq;
                    budgetStop = new BudgetStop(x.Used, x.Budget, x.Until, x.Plan, x.Specialist) { Step = x.Step };
                    break;
                case TaskFinished { Outcome: TaskOutcome.Approved } x:
                    approvedRecord = x.Seq;
                    break;
                case DriverDied x:
                    diedRecord = x.Seq;
                    break;
                case ProviderLimitReached x:
                    limitRecord = limitRecord == 0 ? x.Seq : limitRecord;
                    providerStop = new ProviderStop(x.At, x.Until) { Provider = x.Provider ?? provider };
                    if (Find(x.StepId) is { } limited)
                    {
                        limited.Status = StepStatus.AtLimit;
                    }

                    break;
                case ProviderLimitResumed:
                    providerStop = null;
                    (givenUpBy, givenUpReason) = (null, null);
                    break;
                case BudgetRaised:
                    budgetStop = null;
                    (givenUpBy, givenUpReason) = (null, null);
                    break;
                case Salon.Core.GivenUp x:
                    (givenUpBy, givenUpReason) = (x.By.Trim(), x.Reason);
                    // Nobody is waited on at a step of a task that was ended.
                    foreach (var one in steps.Where(s => s.Status == StepStatus.Escalated))
                    {
                        one.Status = StepStatus.Failed;
                    }

                    break;
                case BroughtUpToDate x:
                    workHead = x.Head;
                    break;
                case ConflictBegun x:
                    workHead = x.Head;
                    // The author and what follows it are to run again, short of a gate already approved.
                    Again(x.StepId, approvedGate == steps[^1].Step.Id ? steps[^2].Step.Id : steps[^1].Step.Id);
                    break;
                case Retried x:
                    (escalatedStep, escalationReason, givenUpBy, givenUpReason) = (null, null, null, null);
                    if (!x.FinishOnly)
                    {
                        Again(x.StepId, x.From);
                    }
                    else if (Find(x.StepId) is { } passed)
                    {
                        passed.Status = StepStatus.Passed;
                    }

                    break;
                case QuestionRecorded x:
                    workHead = x.Commit;
                    break;
                case GateSentBack x:
                    // Work sent back for replies may leave before its gate opens, and an earlier opening is closed.
                    if (Find(x.StepId) is { Latest: { FinishedAt: null } sent })
                    {
                        sent.FinishedAt = x.At;
                        sent.Succeeded = false;
                        sent.Decision = new GateDecision(false, x.By, x.Note.Length > 0 ? $"Sent back to {x.BackTo}: {x.Note}" : $"Sent back to {x.BackTo}.", x.At, SentBack: true);
                    }

                    Again(x.BackTo, x.StepId);
                    break;
                case SummaryRecorded x:
                    summaryCommit = x.Commit ?? x.MainCommit;
                    break;
                case OutcomeRecorded x:
                    outcomeCommit = x.Commit;
                    break;
            }
        }

        var builtSteps = steps.Select(s => s.Build(state)).ToList();
        var latestTests = builtSteps
            .Where(s => s.Step.Kind != StepKind.HumanGate)
            .SelectMany(s => s.Attempts)
            .SelectMany(a => a.Transcript.Where(t => t.Call?.Report is not null).Select(t => (t.At, Report: t.Call!.Report!))
                .Concat(a.CheckReports.Where(c => c.Report is not null).Select(c => (c.Result.At, Report: c.Report!))))
            .Where(run => run.Report.IsTests)
            .OrderBy(run => run.At)
            .LastOrDefault().Report;

        var view = new TaskView
        {
            TaskId = taskId,
            LatestTests = latestTests,
            WorkflowId = state.WorkflowId ?? workflow.Id,
            Description = state.Description,
            DispatchedBy = state.DispatchedBy,
            Specialist = state.Specialist,
            PlanSteps = state.PlanSteps,
            Plan = state.Plan,
            Territory = state.Territory,
            WritesPlan = state.WritesPlan,
            FollowUp = state.FollowUp,
            RewrittenDocument = state.RewrittenDocument,
            Address = state.Address,
            Name = state.Name,
            Icon = state.Icon,
            TaskBranch = state.TaskBranch,
            BaseCommit = state.BaseCommit,
            Head = state.Head,
            WorkHead = workHead,
            Outcome = state.Outcome,
            Finished = state.Finished,
            Budget = state.BoundingBudget,
            OtherBudget = state is { Budget: > 0, StepBound: { } stepBound } ? state.BoundingBudget == stepBound ? state.Budget : stepBound : null,
            RaisesRecorded = [.. state.RaisesRecorded],
            ExpectedCost = state.ExpectedCost,
            StartedAt = events.Count > 0 ? events[0].At : null,
            LastEventAt = events.Count > 0 ? events[^1].At : null,
            EventCount = events.Count,
            CurrentStep = state.CurrentStep,
            ResolvingConflict = state.ResolvingConflict,
            Steps = builtSteps,
            Loops = [.. workflow.Loops.Select(l => new LoopView(l.From, l.BackTo, l.Limit, state.LoopCounts.GetValueOrDefault(l.From)))],
            EscalatedStep = escalatedStep,
            EscalationReason = escalationReason,
            GateRecord = gateRecord,
            EscalationRecord = escalationRecord,
            LimitRecord = limitRecord,
            DiedRecord = diedRecord,
            BudgetRecord = budgetRecord,
            ApprovedRecord = approvedRecord,
            RepeatedEscalations = repeatedEscalations,
            Blocked = state.Blocked,
            EndedAsking = state.WaitsOnAnswers,
            DiedSinceStep = state.DiedSinceStep,
            RunningStepAsks = state.RunningStepAsks,
            Questions = state.Threads,
            QuestionsNotInPlan = [.. state.NotInPlan.Select(move => move.Question).Distinct().Order()],
            QuestionsOpenForPlan = state.OpenForPlan,
            QuestionsNotSeen = state.Finished ? [] : state.NotSeen,
            BudgetStop = budgetStop,
            ProviderStop = providerStop,
            GivenUpBy = givenUpBy,
            GivenUpReason = givenUpReason ?? "",
            PausedForForks = state.PausedForForks,
            SummaryRecorded = state.SummaryRecorded,
            SummaryCommit = summaryCommit,
            OutcomeRecorded = state.OutcomeRecorded,
            OutcomeCommit = outcomeCommit,
            Merge = state.Merge,
            NotUpToDate = state.NotUpToDate,
            WaitsOn = state.WaitsOn,
            WaitEndReason = state.WaitEndReason,
            QueuedSince = state.QueuedSince,
            Tag = state.Tag,
            TokensByModel = tokensByModel,
            Spending = spending,
            Searches = searches,
        };
        return weights is null ? view : view.Weighed(state.TokensByModel, weights);
    }

    /// <summary>The view with every weighted figure worked out from its tokens with <paramref name="weights"/>.</summary>
    /// <param name="counted">The tokens by model that count against the task's budget: <see cref="TaskState.TokensByModel"/>.</param>
    internal TaskView Weighed(IReadOnlyDictionary<string, long> counted, SalonConfig weights) => this with
    {
        WeightedTokens = global::Salon.Core.Spending.Weighted(counted, weights),
        WeightedByModel = TokensByModel.ToDictionary(m => m.Key, m => global::Salon.Core.Spending.Weighted([m], weights)),
        Steps = [.. Steps.Select(step => step with
        {
            WeightedTokens = global::Salon.Core.Spending.Weighted(step.Attempts.Select(a => KeyValuePair.Create(a.Model ?? "", a.InputTokens + a.OutputTokens)), weights),
        })],
    };

    /// <summary>The reader's report, or null. A reader must not throw, and a view must not fail if one does.</summary>
    private static CommandReport? Read(ICommandReader? reader, string output)
    {
        try
        {
            return reader?.Read(output);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// A completed call of a check is read with its check's reader. One that failed has no report where the report
    /// reads as passed, since that says nothing true of the failure. A call that timed out, was stopped or failed to
    /// start has a report only when the reader says the run was broken off.
    /// </summary>
    private static CommandReport? CallReport(SalonConfig config, string tool, IReadOnlyList<string> select, ToolCallFinished finished)
    {
        if (ToolCommands.CheckOf(tool, select) is not { } check || !config.Checks.ContainsKey(check))
        {
            return null;
        }

        var report = Read(config.ReaderOf(check), finished.Output);
        if (finished.End != ToolCallFinished.Completed)
        {
            return report?.End == ReportEnd.BrokenOff ? report : null;
        }

        return finished.ExitCode != 0 && report?.End == ReportEnd.Passed ? null : report;
    }

    private static TranscriptItem CallItem(DateTimeOffset at, ToolCallView call) =>
        new(at, TranscriptItem.SalonTool, call.Select.Count == 0 ? call.Tool : $"{call.Tool} {string.Join(", ", call.Select)}") { Call = call };

    private sealed class AttemptBuilder
    {
        public string Provider { get; init; } = "";
        /// <summary>Calls started and not yet ended: the start's sequence number to its place in the transcript.</summary>
        public readonly Dictionary<long, int> OpenCalls = [];

        public int Number;
        public DateTimeOffset StartedAt;
        public DateTimeOffset? FinishedAt;
        public bool? Succeeded;
        public bool Asked;
        public bool Interrupted;
        public bool Held;
        public string Result = "";
        public IReadOnlyList<Finding>? Report;
        public ReportVerdict? Verdict;
        public SuggestedAct? Suggestion;
        public bool NoVerdict;
        public string? Commit;
        public string? BaseCommit;
        public IReadOnlyList<ChosenPicture> Shown = [];
        public string? Model;
        public IReadOnlyList<string> ReportedModels = [];
        public long InputTokens;
        public long OutputTokens;
        public bool HasUsage;
        public bool UsageAtLeast;
        public GateDecision? Decision;
        public readonly List<TranscriptItem> Transcript = [];
        public readonly List<string> Files = [];
        public readonly List<CheckResult> Checks = [];
        public readonly List<CheckView> CheckReports = [];
        public readonly List<string> SkippedChecks = [];
        public readonly List<string> ScopeViolations = [];
        public readonly List<string> PutBack = [];
        public readonly List<string> PutBackByCommand = [];
        public readonly List<SessionCompressed> Compressions = [];
        public QueuedCheck? QueuedCheck;
        public IReadOnlyList<StepRight> Granted = [];

        public AttemptView Build()
        {
            // A call cannot still be running or queued once its attempt is over or has been started again, nor a check queued.
            if (FinishedAt is not null || Interrupted)
            {
                foreach (var at in OpenCalls.Values)
                {
                    Transcript[at] = Transcript[at] with { Call = Transcript[at].Call! with { State = ToolCallView.Interrupted, Wait = null } };
                }

                QueuedCheck = null;
            }

            return View();
        }

        private AttemptView View() => new()
        {
            Number = Number,
            StartedAt = StartedAt,
            FinishedAt = FinishedAt,
            Succeeded = Succeeded,
            Asked = Asked,
            Interrupted = Interrupted,
            Held = Held,
            Result = Result,
            Report = Report,
            Verdict = Verdict,
            Suggestion = Suggestion,
            NoVerdict = NoVerdict,
            Commit = Commit,
            BaseCommit = BaseCommit,
            Shown = Shown,
            Model = Model,
            ReportedModels = ReportedModels,
            InputTokens = InputTokens,
            OutputTokens = OutputTokens,
            HasUsage = HasUsage,
            UsageAtLeast = UsageAtLeast,
            Decision = Decision,
            Transcript = Transcript,
            HasQueuedCall = Transcript.Any(t => t.Call is { State: ToolCallView.Queued }),
            LatestTests = Transcript.LastOrDefault(t => t.Call?.Report is { IsTests: true })?.Call?.Report,
            Files = Files,
            Checks = Checks,
            CheckReports = CheckReports,
            SkippedChecks = SkippedChecks,
            QueuedCheck = QueuedCheck,
            ScopeViolations = ScopeViolations,
            PutBack = PutBack,
            PutBackByCommand = PutBackByCommand,
            Compressions = Compressions,
            Granted = Granted,
        };
    }

    private sealed class StepBuilder(Step step)
    {
        public Step Step { get; } = step;

        public StepStatus Status { get; set; }

        public List<AttemptBuilder> Attempts { get; } = [];

        public AttemptBuilder? Latest => Attempts.Count > 0 ? Attempts[^1] : null;

        public void Start(AttemptBuilder attempt)
        {
            if (Latest is { FinishedAt: null } unfinished)
            {
                unfinished.Interrupted = true;
                // What was found before the cut does not count: the attempt is begun again.
                unfinished.Report = null;
                unfinished.Verdict = null;
                unfinished.Suggestion = null;
                unfinished.Shown = [];
            }

            Attempts.Add(attempt);
        }

        public StepView Build(TaskState state) => new()
        {
            Step = Step,
            Status = Status,
            Model = Step.RunsOnProvider ? state.Models.GetValueOrDefault(Step.SelectedModel) : null,
            Attempts = [.. Attempts.Select(a => a.Build())],
        };
    }
}
