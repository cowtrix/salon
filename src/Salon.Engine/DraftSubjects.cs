using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>Where what a draft was written for stands.</summary>
public enum SubjectStanding
{
    Waits,

    /// <summary>It does not wait now, and may again.</summary>
    NotNow,

    /// <summary>It can never wait again, so the draft can never be sent.</summary>
    Over,

    /// <summary>The task or plan was not found, or was not read in full.</summary>
    Unknown,
}

/// <param name="Why">Why it is <see cref="SubjectStanding.Over"/>, as a sentence for the person; else empty.</param>
public sealed record SubjectJudgment(SubjectStanding Standing, string Why = "");

/// <param name="Merged">Whether the task has merged, which only words why it no longer waits.</param>
/// <param name="GateRecord">The record that last opened a gate of the task.</param>
/// <param name="EscalationRecord">The record of its last escalation.</param>
public sealed record TaskFacts(TaskOutcome Outcome, bool Finished, bool GivenUp, bool Merged, string? CurrentStep, long GateRecord, long EscalationRecord);

/// <param name="Waiting">The subject of the landing that waits on the person now; null where none does.</param>
/// <param name="Over">Why the drafted landing can never wait again; null where it may.</param>
public sealed record LandingFacts(string? Waiting, string? Over = null);

/// <param name="Open">Whether the problem stands and is the person's to answer.</param>
/// <param name="Over">Why the problem is gone for good; null where it is not.</param>
public sealed record ProblemFacts(bool Open, string? Over = null);

/// <summary>
/// The one judgment of whether what a Desk's draft was written for still waits. The page asks it of what it shows,
/// and the server's round of the logs.
/// </summary>
public static class DraftSubjects
{
    private static readonly SubjectJudgment Waits = new(SubjectStanding.Waits);
    private static readonly SubjectJudgment NotNow = new(SubjectStanding.NotNow);
    private static readonly SubjectJudgment Unknown = new(SubjectStanding.Unknown);

    /// <param name="task">The facts of the draft's task; null where they cannot be told. Asked only for an act on a task, as the others are for theirs.</param>
    /// <param name="problem">Given the key of the problem a message is tied to.</param>
    public static SubjectJudgment Judge(DraftMade made, Func<TaskFacts?> task, Func<LandingFacts?> landing, Func<string, ProblemFacts?> problem)
    {
        switch (made.Act)
        {
            // A gate or escalation left is not come back to: a task waits again only under a later record.
            case DraftActs.SendBack:
                return task() is not { } gated ? Unknown
                    : gated is { Outcome: TaskOutcome.AwaitingGate, CurrentStep: { } gate } && DraftActs.GateSubject(gate, gated.GateRecord) == made.Subject ? Waits
                    : Over(Ended(gated) ?? "The task no longer waits at the gate this was written for.");
            case DraftActs.Retry:
                return task() is not { } escalated ? Unknown
                    : escalated is { Outcome: TaskOutcome.Escalated, Finished: false, GivenUp: false } && DraftActs.EscalationSubject(escalated.EscalationRecord) == made.Subject ? Waits
                    : Over(Ended(escalated) ?? "The task no longer waits on the escalation this was written for.");
            // A failed recheck clears a landing, and a passing one shows the same gate and commit again.
            case DraftActs.SendBackLanding:
                return landing() is not { } shown ? Unknown
                    : shown.Waiting == made.Subject ? Waits
                    : shown.Over is { } why ? Over(why) : NotNow;
            default:
                if (DraftActs.TiedProblem(made.Subject) is not { } key)
                {
                    return Waits;
                }

                return problem(key) is not { } found ? Unknown
                    : found.Over is { } gone ? Over(gone)
                    : found.Open ? Waits : NotNow;
        }
    }

    private static SubjectJudgment Over(string why) => new(SubjectStanding.Over, why);

    private static string? Ended(TaskFacts task) => task.Merged ? "The task has merged." : task.Finished ? "The task has ended." : null;
}

/// <summary>
/// Withdraws, for salon, the open drafts of one repository's checkout that can never be sent. It reads the Desk's log,
/// and the tasks and plans that open drafts name, and writes the Desk's log alone.
/// </summary>
public sealed class DraftClosings(
    string dataFolder, string repository, string repositoryRoot, TaskArchiveFactory archives, ISourceControl sourceControl, SpendingLimitFactory spending, TimeProvider time)
{
    private readonly TaskStates _tasks = new(repositoryRoot, archives);

    /// <summary>Returns how many drafts were withdrawn.</summary>
    public int Close()
    {
        var folder = DeskRoom.Folder(dataFolder, repository);
        var checkout = GateSources.CheckoutOf(repositoryRoot);
        // Read before the tasks and plans, so that their logs hold all a draft was written from.
        var open = ConversationHost.Read(folder).ToldTo(checkout).Drafts.Where(draft => draft.Current && !draft.Ended).ToList();
        if (open.Count == 0)
        {
            return 0;
        }

        var main = PlanLandings.Open(repositoryRoot, sourceControl);
        var sends = new DraftSends(new ConversationHost(null, time), new ConversationSettings(folder, repositoryRoot, "", ""), checkout, Environment.ProcessId, ProcessIdentity.StartOf(Environment.ProcessId));
        var closed = 0;
        foreach (var draft in open)
        {
            var made = draft.Made;
            var judged = DraftSubjects.Judge(
                made,
                () => Unread(() => Task(made.Target)),
                () => Unread(() => Landing(main, made)),
                key => Unread(() => Problem(main, made.Target, key)));
            // A draft being sent is refused; a claim whose process ended is settled first.
            if (judged.Standing == SubjectStanding.Over
                && sends.Withdraw(made.Id, m => DraftSends.TargetHolds(dataFolder, repository, main.MainRootFolder, _tasks.Archive, sourceControl, m), judged.Why, DraftWithdrawn.Salon).Done)
            {
                closed++;
            }
        }

        return closed;
    }

    /// <summary>What cannot be read is not judged, and keeps no other draft from being judged.</summary>
    private static T? Unread<T>(Func<T?> read) where T : class
    {
        try
        {
            return read();
        }
        catch (Exception e) when (e is SalonSetupException or CatalogueException or SourceControlException or IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return null;
        }
    }

    private TaskFacts? Task(string target)
    {
        var id = Addresses.Parse(target) is { Kind: Addresses.Task } address ? _tasks.Archive.TaskIdOf(address) : target;
        // A log with no record is a task that is not found.
        return id is not null && _tasks.ReadWithRecords(id) is ({ LastSeq: > 0 } state, var gate, var escalation)
            ? new TaskFacts(state.Outcome, state.Finished, state.GivenUp, state.IsMerged, state.CurrentStep, gate, escalation)
            : null;
    }

    private LandingFacts? Landing(IRepository main, DraftMade made)
    {
        if (Addresses.Parse(made.Target) is not { Kind: Addresses.Plan } plan)
        {
            return null;
        }

        var events = new PlanLog(main.MainRootFolder, plan).Read();
        var state = PlanState.Fold(events);
        if (state.Plan is null)
        {
            return null;
        }

        bool Drafted(string gate, string commit) => DraftActs.LandingSubject(gate, commit) == made.Subject;
        var over = state.Declined is not null ? "The plan was declined."
            : state.Landed.Any(landed => made.Subject.StartsWith(DraftActs.LandingSubject(landed.Gate, ""), StringComparison.Ordinal)) ? "The landing was merged."
            : events.OfType<LandingRevised>().Any(e => Drafted(e.Gate, e.Commit)) ? "The landing was sent back."
            : events.OfType<LandingRejected>().Any(e => Drafted(e.Gate, e.Commit)) ? "The landing was reverted."
            : null;
        if (over is not null)
        {
            return new LandingFacts(null, over);
        }

        if (state.Branch is not { } branch || !main.BranchExists(branch))
        {
            return null;
        }

        var tip = main.ResolveBranch(branch);
        if (state.Landing is { } landing && landing.Commit == tip && state.Approving?.Gate != landing.Gate && Drafted(landing.Gate, landing.Commit))
        {
            return new LandingFacts(made.Subject);
        }

        // The plan's branch only moves forward, so a commit it has left is not shown again. A landing under approval
        // moves it before the merge is recorded.
        var left = state is { Approving: null, Squashing: null }
            && events.OfType<LandingChecked>().LastOrDefault(e => Drafted(e.Gate, e.Commit)) is { } shown
            && state.Landing?.Commit != shown.Commit && state.HeldGate?.Commit != shown.Commit
            && shown.Commit != tip && main.IsAncestor(shown.Commit, tip);
        return new LandingFacts(null, left ? "The plan's branch has moved past the commit the landing showed." : null);
    }

    private ProblemFacts? Problem(IRepository main, string target, string key)
    {
        if (Addresses.Parse(target) is not { Kind: Addresses.Plan } plan)
        {
            return null;
        }

        var state = new PlanLog(main.MainRootFolder, plan).State();
        if (state.Plan is null)
        {
            return null;
        }

        if (state.Declined is not null)
        {
            return new ProblemFacts(false, "The plan was declined.");
        }

        if (state.Tasks.Any(task => !task.Dropped && task.Merged is null && !task.NeverBegan && _tasks.Read(task.TaskId) is not { LastSeq: > 0 }))
        {
            return null;
        }

        if (PlanSideBySide.Ended(state) && !Escalations.FailureKeyed(key))
        {
            return new ProblemFacts(false, "The plan has landed.");
        }

        var spent = key.StartsWith("budget:", StringComparison.Ordinal)
            ? spending.Listed(dataFolder, repository, main.MainRootFolder).TryPlan(plan, state)
            : null;
        // A problem being rechecked is still listed, and so is not gone.
        return PlanEscalations.Gone(_tasks.Archive, state, spent, key)
            ? new ProblemFacts(false, "The problem this was written for is gone.")
            : new ProblemFacts(true);
    }
}
