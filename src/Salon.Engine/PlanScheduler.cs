using System.Collections.Concurrent;
using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>A step of a plan that is ready, and the task to start for it.</summary>
/// <param name="Step">The step's address, as <c>SAL-PL-1b</c>.</param>
public sealed record StepToStart(Address Plan, string Step, string Workflow, string Description)
{
    /// <summary>The step's line as approved. Empty for a mend.</summary>
    public string Text { get; init; } = "";

    /// <summary>The task mends the plan's branch, in conflict with the repository's, and is for no step: <see cref="Step"/> is the plan.</summary>
    public bool Mend { get; init; }
}

/// <summary>
/// Says which steps of a repository's approved plans are to be started now. It keeps nothing but what it can read
/// again: the plans' logs and branches say what is done, so another server finds the same steps waiting.
/// Before it gives a step of a plan, it has the plan's branch take in the repository's branch if that has moved,
/// and the step waits until the checks of that are recorded. A plan at a gate starts nothing: once its tasks
/// have ended its branch takes the repository's in, and the landing's checks are run on what that leaves.
/// A plan whose landing was sent back waits for a mend's merge, and one whose landing was rejected starts nothing.
/// A landing the person approved is merged here where the approval could not merge it at once.
/// </summary>
public sealed class PlanScheduler(string folder, ISourceControl? sourceControl = null, TimeProvider? time = null)
{
    /// <summary>The workflow a step's task runs, which has a review of its own.</summary>
    public const string Workflow = "reviewed";

    /// <summary>How long a step whose start failed is left before it is tried again.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromMinutes(5);

    private readonly Dictionary<Address, (long Seq, string Tip, string From, IReadOnlyList<StepToStart> Ready, string? Gate)> _read = [];
    private readonly ConcurrentDictionary<string, DateTimeOffset> _failed = [];
    private IReadOnlyList<Address> _owed = [];
    private IReadOnlyDictionary<Address, (string Gate, string Commit)> _landings = new Dictionary<Address, (string, string)>();
    private IRepository? _repository;
    private RunningTasks? _running;

    // What a step comes after in another plan is met by that plan's log, which moves with no branch or log of
    // this plan moving, so what was read while one was unmet is read again at the next look.
    private bool _unmetPlan;

    /// <summary>Gives the machine's queue for memory and processors, which a check with a claim waits in.</summary>
    public Func<IResourceQueue?>? Resources { get; set; }

    internal ICommandRunner? Commands { get; set; }

    /// <summary>What counts what a plan has used of its budget. Where none is given, a plan's tasks are counted and its owner's turns are not.</summary>
    public SpendingLimit? Spending { get; set; }

    /// <summary>
    /// The steps to start, those of the plan approved first before the rest and no more than the limit on running
    /// tasks leaves room for. Empty when the repository or its settings cannot be read.
    /// </summary>
    public IReadOnlyList<StepToStart> Next(DateTimeOffset now)
    {
        try
        {
            var room = new Lazy<int>(() =>
            {
                var root = _repository!.MainRootFolder;
                var others = (_running ??= new RunningTasks(root, sourceControl)).Others("");
                return Math.Max(0, ConfigLoader.Load(root).RunningOrDefault - others.Running - others.Waiting.Count);
            });
            var ready = Ready(now, room);
            return ready.Count == 0 ? ready : [.. ready.Take(room.Value)];
        }
        catch (Exception e) when (e is SalonSetupException or SourceControlException or IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    /// <summary>A step's start failed: it is left for a while, so that a start that cannot succeed is not made over and over.</summary>
    public void Failed(StepToStart step, DateTimeOffset now) => _failed[step.Step] = now;

    /// <summary>
    /// The plans whose branch took the repository's branch in and has not had its checks, or is at a gate and
    /// has not had its landing's, as the last <see cref="Next"/> found them, without those whose checks could
    /// not be run a short while ago.
    /// </summary>
    public IReadOnlyList<Address> Owed(DateTimeOffset now) =>
        [.. _owed.Where(plan => !_failed.TryGetValue(ChecksOf(plan), out var at) || now - at >= Patience)];

    /// <summary>
    /// Runs the checks a plan's branch is owed, or those of the landing it is at, and records what they said.
    /// Returns why they could not be run, and then they are left for a while; null when they were run or none
    /// were owed.
    /// </summary>
    public async Task<string?> CheckAsync(Address plan, CancellationToken cancellationToken = default)
    {
        try
        {
            var repository = _repository ?? SourceRepositories.Open(sourceControl ?? SourceRepositories.Default(), folder);
            var branches = new PlanBranches(repository, time) { Resources = Resources?.Invoke() };
            if (Commands is not null)
            {
                branches.Commands = Commands;
            }

            var log = new PlanLog(repository.MainRootFolder, plan);
            await branches.CheckAsync(log, cancellationToken);
            if (_landings.TryGetValue(plan, out var landing))
            {
                await branches.CheckLandingAsync(log, landing.Gate, landing.Commit, cancellationToken);
            }

            return null;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _failed[ChecksOf(plan)] = (time ?? TimeProvider.System).GetUtcNow();
            return e.Message;
        }
    }

    private static string ChecksOf(Address plan) => $"checks of {plan}";

    private bool Waits(string step, DateTimeOffset now) => _failed.TryGetValue(step, out var at) && now - at < Patience;

    private List<StepToStart> Ready(DateTimeOffset now, Lazy<int> room)
    {
        var runs = Path.Combine(folder, PlanRuns.Folder.Replace('/', Path.DirectorySeparatorChar));
        if (_repository is null && !Directory.Exists(runs))
        {
            return [];
        }

        _repository ??= SourceRepositories.Open(sourceControl ?? SourceRepositories.Default(), folder);
        var root = _repository.MainRootFolder;

        // A task of a plan is started only in the main checkout, where the plans' logs are.
        if (!string.Equals(Path.GetFullPath(_repository.RootFolder), Path.GetFullPath(root), StringComparison.OrdinalIgnoreCase) || !Directory.Exists(runs))
        {
            return [];
        }

        var plans = new List<(DateTimeOffset Approved, Address Plan, IReadOnlyList<StepToStart> Ready)>();
        var owed = new List<Address>();
        var landings = new Dictionary<Address, (string Gate, string Commit)>();
        foreach (var name in Directory.GetDirectories(runs).Select(Path.GetFileName))
        {
            if (Addresses.Parse(name!) is not { Kind: Addresses.Plan } plan)
            {
                continue;
            }

            try
            {
                var log = new PlanLog(root, plan);
                if (log.State() is not { Approved: true, Declined: null })
                {
                    continue;
                }

                // A start cut off after the plan's log had it would hold its steps for good.
                PlanTasks.DropCutOff(log, time ?? TimeProvider.System, Path.Combine(root, "docs", "salon", "tasks"));
                var state = log.State();
                var tip = _repository.ResolveBranch(state.Branch!);

                // A plan whose repository's branch is gone has nothing to take in, and its steps go on.
                var from = _repository.BranchExists(state.Into!) ? _repository.ResolveBranch(state.Into!) : tip;

                // A plan that has used its budget starts nothing; what it has used moves with no branch or log moving.
                var spent = (Spending ??= new SpendingLimit(root, time, sourceControl: sourceControl)).Plan(plan, state);
                if (!_read.TryGetValue(plan, out var read) || read.Seq != state.LastSeq || read.Tip != tip || read.From != from)
                {
                    _unmetPlan = false;
                    var (ready, settled, gate) = Read(log, state, tip, from, now, room, spent.Out);
                    read = (state.LastSeq, tip, from, ready, gate);
                    if (settled && !_unmetPlan)
                    {
                        _read[plan] = read;
                    }
                    else
                    {
                        _read.Remove(plan);
                    }
                }

                if (read.Gate is not null)
                {
                    landings[plan] = (read.Gate, tip);
                }

                if (read.Gate is not null || log.State().Owed is not null)
                {
                    owed.Add(plan);
                }

                plans.Add((state.ApprovedAt!.Value, plan, spent.Out ? [] : [.. read.Ready.Where(step => !Waits(step.Step, now))]));
            }
            catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException)
            {
            }
        }

        _landings = landings;
        _owed = owed;
        return [.. plans.OrderBy(p => p.Approved).ThenBy(p => p.Plan.Number).SelectMany(p => p.Ready)];
    }

    /// <summary>
    /// The steps of a plan to start, and whether that holds until the plan's log or a branch moves. Where a step
    /// would start and the repository's branch has moved, the plan's branch takes it in first and nothing starts.
    /// A branch whose checks failed after it took the repository's branch in takes it in again once that has moved.
    /// Where the two conflict, what starts is one mend, and nothing more until its merge is in the plan's branch.
    /// <c>Gate</c> is the gate whose landing's checks are to be run on the plan's branch as it stands.
    /// </summary>
    private (IReadOnlyList<StepToStart> Ready, bool Settled, string? Gate) Read(PlanLog log, PlanState state, string tip, string from, DateTimeOffset now, Lazy<int> room, bool spentOut = false)
    {
        var plan = log.Plan;
        if (state.Rejected is not null || _repository!.ReadFileAt(tip, state.Document!) is not { } text)
        {
            return ([], true, null);
        }

        // A branch that has left the landing shown was set back by a rejection cut off before it was recorded.
        if (state.Landing is { } left && !_repository.IsAncestor(left.Commit, tip))
        {
            return ([], true, null);
        }

        // What the repository's branch holds, the plan's branch holds once it has taken that in.
        var behind = !_repository.IsAncestor(from, tip);
        if (state.Conflict is not null && !behind)
        {
            new PlanBranches(_repository, time).TakeIn(log);
            return ([], false, null);
        }

        if (state.Mending is { Merged: null })
        {
            return ([], true, null);
        }

        var asked = behind ? state with { TookInEscalation = null, Conflict = null } : state;
        var document = Plans.Read(plan, text);

        // A landing's merge cut off before it was recorded left the gate ticked; a branch moved by hand ends the approval.
        if (state.Approving is { } approved && (approved.Commit != tip || document.Find(approved.Gate) is { Ticked: true }))
        {
            return ([], !Land(log, state), null);
        }

        bool Met(After after) => Holds(tip, after) || Holds(from, after);

        // Only whether the plan's branch is checked out can change with no branch or log moving.
        (IReadOnlyList<StepToStart>, bool, string?) TakeIn()
        {
            var settled = new PlanBranches(_repository, time).TakeIn(log) is { Held: not null } && _repository.CheckedOutBranch() != state.Branch;
            return (Mend(log.State()), settled, null);
        }

        if (PlanSchedule.Reached(asked, document, Met) is { } gate)
        {
            // A landing is of a branch no task is still to be merged into, and one sent back waits on a mend.
            if (state.Tasks.Any(task => !task.Dropped && task.Merged is null) || state.Revising is not null)
            {
                return ([], true, null);
            }

            // A gate shown stands though the repository's branch moves: that is taken in when the landing is approved.
            if (state.Landing == new PlanLanding(gate.Letter, tip))
            {
                if (state.Approving?.Gate != gate.Letter)
                {
                    return ([], true, null);
                }

                return behind ? TakeIn() : ([], !Land(log, state), null);
            }

            return behind ? TakeIn() : ([], true, state.LandingDue(gate.Letter, tip) ? gate.Letter : null);
        }

        var ready = PlanSchedule.Ready(asked, document, Met);
        if (ready.Count > 0 && behind)
        {
            // Nothing is taken in for a step that would not start now.
            if (spentOut || ready.All(step => Waits(new StepAddress(plan, step.Letter).ToString(), now)) || room.Value == 0)
            {
                return ([], false, null);
            }

            return TakeIn();
        }

        return ([.. ready.Select(step =>
        {
            var address = new StepAddress(plan, step.Letter).ToString();
            return new StepToStart(plan, address, Workflow, $"{step.Text}\n\nThis is step {address} of the plan in {state.Document}.") { Text = step.Text };
        })], true, null);
    }

    /// <summary>
    /// Merges the landing the person approved, where it can be. Whether the plan's log moved: where it did not,
    /// nothing more is tried until a branch or the log moves, or the person approves again.
    /// </summary>
    private bool Land(PlanLog log, PlanState state)
    {
        try
        {
            PlanLandings.Land(_repository!, log, time ?? TimeProvider.System, Spending);
        }
        catch (SourceControlException)
        {
        }

        return log.State().LastSeq != state.LastSeq;
    }

    /// <summary>
    /// The mend to start for a plan's branch in conflict, once for each commit of the repository's branch that
    /// conflicts. None where a file in conflict is one no task of the plan may write: that merge is a person's.
    /// </summary>
    private static IReadOnlyList<StepToStart> Mend(PlanState state)
    {
        if (state.Conflict is not { } conflict
            || Addresses.Parse(state.Plan) is not { } plan
            || state.Tasks.Any(task => task.Mend == conflict.From && !task.NeverBegan)
            || conflict.Paths.Any(path => !Globs.MatchesAny(state.Territory, path) || PlanTasks.IsDocumentOf(plan, path)))
        {
            return [];
        }

        return [new StepToStart(plan, plan.ToString(), Workflow, MendText(state, plan, conflict)) { Mend = true }];
    }

    /// <summary>Whether a conflict is one a task of the plan may mend: every file in it is in the plan's territory and none is the plan's document.</summary>
    public static bool Mendable(PlanState state, Address plan, BranchConflict conflict) =>
        conflict.Paths.All(path => Globs.MatchesAny(state.Territory, path) && !PlanTasks.IsDocumentOf(plan, path));

    /// <summary>What the task that mends a conflict is told.</summary>
    public static string MendText(PlanState state, Address plan, BranchConflict conflict) => $"""
        Mend the merge of {state.Into} into {state.Branch}, the branch of plan {plan}. The two changed the same lines of: {string.Join(", ", conflict.Paths)}.

        Your worktree holds the merge begun. Each of those files has both sides where they differ: the plan's side after a line that begins <<<<<<<, then a line =======, then the side of {state.Into}, ended by a line that begins >>>>>>>. Change each file so that it keeps what both sides meant and holds none of those lines. A file one side deleted has no such lines and is there as the other left it. Do not run git: the merge is finished when your changes are reviewed.
        """;

    /// <summary>The most of a failed check's output that its mend is told, in characters.</summary>
    public const int OutputLimit = 3_000;

    /// <summary>What the task that mends a check failing on a plan's branch is told.</summary>
    public static string FixText(PlanState state, Address plan, BranchEscalation failing) => $"""
        Mend the branch of plan {plan}, {state.Branch}: its check `{failing.Check}` fails at {(failing.Commit.Length > 12 ? failing.Commit[..12] : failing.Commit)}. Your worktree is that branch as it stands. Change what makes the check fail, and nothing more.

        What the check said{(failing.Output.Length > OutputLimit ? ", its end" : "")}:

        {(failing.Output.Length > OutputLimit ? failing.Output[^OutputLimit..] : failing.Output)}
        """;

    /// <summary>What the task that mends a landing the person sent back is told.</summary>
    public static string ReviseText(PlanState state, Address plan, LandingRevision revising) => $"""
        Mend the branch of plan {plan}, {state.Branch}. The user was shown what it holds at gate {revising.Gate} and sent it back with the note below. Your worktree is that branch as it stands. Change what the note asks, and nothing more.

        The user's note:

        {revising.Note}
        """;

    /// <summary>What the task that mends the plan's branch for a merged task the person sent back is told.</summary>
    public static string SentBackText(PlanState state, Address plan, TaskNote note) => $"""
        Mend the branch of plan {plan}, {state.Branch}. The user sent back task {(state.Tasks.LastOrDefault(task => task.TaskId == note.TaskId) is { Address.Length: > 0 } task ? task.Address : note.TaskId)}, whose work is merged into that branch, with the note below. Your worktree is that branch as it stands. Change what the note asks, and nothing more.

        The user's note:

        {note.Note}
        """;

    /// <summary>
    /// Whether a commit holds what a step comes after outside its plan: a task once its merge is in it, a step
    /// of another plan once the landing that carries it is, and a whole plan once its last landing is.
    /// </summary>
    private bool Holds(string tip, After after)
    {
        try
        {
            if (after.Thing.Kind == Addresses.Plan)
            {
                var other = new PlanLog(_repository!.MainRootFolder, after.Thing).State();
                if (other is not { Approved: true, Document: { } path } || _repository.ReadFileAt(tip, path) is not { } text)
                {
                    _unmetPlan = true;
                    return false;
                }

                // A step done before its plan was approved was never a landing's to carry.
                if (after.Letter is { } letter && other.Steps.Any(step => step.Letter == letter && step.Ticked))
                {
                    var done = other.Base is { } approvedAt && _repository.IsAncestor(approvedAt, tip);
                    _unmetPlan |= !done;
                    return done;
                }

                var document = Plans.Read(after.Thing, text);
                var gate = after.Letter is null ? document.LastGate : document.GateCarrying(after.Letter);
                var held = gate is not null && other.Landed.Any(landed => landed.Gate == gate.Letter && _repository.IsAncestor(landed.Commit, tip));
                _unmetPlan |= !held;
                return held;
            }

            var archive = new TaskArchive(_repository!.MainRootFolder, sourceControl);
            if (archive.TaskIdOf(after.Thing) is not { } taskId || archive.Events(taskId).ReadFrom(0) is not { Problem: null } read)
            {
                return false;
            }

            return TaskState.Fold(read.Events).Merge?.Commit is { } commit && _repository.IsAncestor(commit, tip);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SourceControlException or JsonException)
        {
            _unmetPlan |= after.Thing.Kind == Addresses.Plan;
            return false;
        }
    }
}
