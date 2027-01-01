using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>A step of a plan that is ready, and the task to start for it.</summary>
/// <param name="Step">The step's address, as <c>SAL-PL-1b</c>.</param>
public sealed record StepToStart(Address Plan, string Step, string Workflow, string Description)
{
    /// <summary>The step's line as approved, or the part's as its step was split. Empty for a mend.</summary>
    public string Text { get; init; } = "";

    /// <summary>For a part, its step's line as approved; null for a step.</summary>
    public string? Of { get; init; }

    /// <summary>The task mends the plan's branch, in conflict with the repository's, and is for no step: <see cref="Step"/> is the plan.</summary>
    public bool Mend { get; init; }
}

/// <summary>
/// Says which steps of a repository's approved plans are to be started now. It keeps nothing but what it can read
/// again: the plans' logs and branches say what is done, so another server finds the same steps waiting.
/// Before it gives a step of a plan, it has the plan's branch take in the repository's branch if that has moved,
/// unless <see cref="PlanSchedule.StartsAsItIs"/>. The step does not wait on the checks of that, which run alongside.
/// A plan at a gate starts nothing: once its tasks
/// have ended its branch takes the repository's in, and the landing's checks are run on what that leaves.
/// A plan whose landing was sent back waits for a mend's merge, and one whose landing was rejected starts nothing.
/// A landing the person approved is merged here where the approval could not merge it at once.
/// What it only reads it asks of <c>reader</c>, which it makes forget after each landing and taking in, and at each
/// <see cref="Next"/> where <c>forgets</c>. What lands, takes in or checks asks git.
/// Its looks judge by the plans' <c>states</c>, which the repository's <see cref="OwnerNews"/> may share.
/// With <c>queues</c>, a plan at a gate or with an approved landing holds a place for the repository's branch for as
/// long as it is salon at work (<see cref="Wanted"/>), and only the head takes in, mends and runs the landing's checks,
/// save that advisory checks hold no place: a gate that nothing left to run can fail is checked off the head.
/// </summary>
public sealed class PlanScheduler(
    string folder, ISourceControl sourceControl, RepositoryReader reader, bool forgets, PlanStates states, TimeProvider time,
    RunningTasksFactory running, PlanBranchesFactory planBranches,
    PlanTasks planTasks, PlanLandings landings, OutsideMet outside,
    Func<IResourceQueue?>? resources, string? dataFolder, Func<string, SpendingLimit> counting, IMergeQueues? queues)
{
    /// <summary>The workflow a step's task runs, which has a review of its own.</summary>
    public const string Workflow = "reviewed";

    /// <summary>How long a step whose start failed is left before it is tried again.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromMinutes(5);

    private readonly Dictionary<Address, Reading> _read = [];

    // Approved landings whose merge was held back, and the branches they were held back on.
    private readonly Dictionary<Address, (string Tip, string From, DateTimeOffset At)> _heldBack = [];

    // Tasks whose claimed place is still to be given up.
    private readonly HashSet<string> _unclaimed = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, DateTimeOffset> _failed = [];
    private IReadOnlyList<Address> _owed = [];
    private IReadOnlyList<(Address Plan, TaskChecksHeld Checks)> _held = [];
    private IReadOnlyDictionary<Address, (string Gate, string Commit)> _landings = new Dictionary<Address, (string, string)>();
    // Asks git, for what writes and for CheckAsync, which runs after the round and so must never touch the reader.
    private IRepository? _repository;
    private IRepository? _reading;
    private PlanBranches? _branches;
    private RunningTasks? _running;

    // As the last look found them: the plans at the head of a queue, and those whose landing is approved and may
    // run checks under a pause that need none.
    private IReadOnlySet<Address> _heads = new HashSet<Address>();
    private IReadOnlySet<Address> _approvedHeads = new HashSet<Address>();

    // Paused plans that let their place go for a mend or checks: they take none again before Resume.
    private readonly ConcurrentDictionary<Address, bool> _needsResume = [];

    // What OnlyAdvisoryLeft last found of each plan, and what it found it for.
    private readonly Dictionary<Address, ((string Tip, long Seq, bool Running, string Settings) For, bool Only)> _advisoryLeft = [];

    private static readonly (MergeGate? Gate, bool OffHead) NoPlace = (null, false);

    // What a step comes after in another plan is met by that plan's log, which moves with no branch or log of
    // this plan moving, so the waits of a reading made while one was unmet are judged again at each look.
    private bool _unmetPlan;

    // Of the reading under way: what it asked of what steps come after outside the plan, whether it asked git to
    // move something, and whether it found the plan ended.
    private readonly List<Wait> _asked = [];
    private bool _acted;
    private bool _ended;

    /// <summary>
    /// What a plan was found to have to start, and what that stands on. <c>From</c> is the commit of the
    /// repository's branch, or null where nothing that branch comes to hold can change it.
    /// </summary>
    private sealed record Reading(long Seq, string Tip, string? From, IReadOnlyList<Wait> Waits, IReadOnlyList<StepToStart> Ready, string? Gate);

    private sealed record Wait(string Commit, After After, bool Held);

    /// <summary>Gives the machine's queue for memory and processors, which a check with a claim waits in.</summary>
    public Func<IResourceQueue?>? Resources { get; set; } = resources;

    internal ICommandRunner? Commands { get; set; }

    /// <summary><see cref="PlanBranches.Kept"/>: how many merges this scheduler's looks have asked git for and kept.</summary>
    internal int Kept => _branches?.Kept ?? 0;

    /// <summary><see cref="PlanStates.Folds"/>: those the owners' news asked for count too, where it shares them.</summary>
    internal int Folds => states.Folds;

    /// <summary>The states this reads plans from.</summary>
    internal PlanStates States => states;

    /// <summary>How many times its looks have read a plan anew, not answered from a kept reading, for the tests.</summary>
    internal int Readings { get; private set; }

    /// <summary><see cref="PlanBranches.DataFolder"/>.</summary>
    public string? DataFolder { get; set; } = dataFolder;

    /// <summary><see cref="PlanBranches.HoldsGates"/>.</summary>
    public bool HoldsGates { get; set; }

    /// <summary>Whether a pause holds a plan, asked for its ready steps and its checks; null where nothing is paused.</summary>
    public Func<Address, bool>? Paused { get; set; }

    /// <summary>Whether a pause or a fork holds a task, asked of one whose merge's checks are held; null where nothing holds one.</summary>
    public Func<string, bool>? TaskHeld { get; set; }

    /// <summary>Reads once, at a look that has something to start, what a fork holds; null where there are no conversations.</summary>
    public Func<ForkLook>? Forks { get; set; }

    /// <summary>What counts what a plan has used of its budget, made at the first plan counted.</summary>
    public SpendingLimit? Spending { get; set; }

    /// <summary>
    /// The steps to start, those of the plan approved first before the rest and no more than the limit on running
    /// tasks leaves room for. Empty when the repository or its settings cannot be read.
    /// </summary>
    public IReadOnlyList<StepToStart> Next(DateTimeOffset now)
    {
        try
        {
            if (forgets)
            {
                reader.Forget();
            }

            Unclaiming();
            var room = new Lazy<int>(() =>
            {
                var root = _repository!.MainRootFolder;
                var others = (_running ??= running.For(root)).Others("");
                return Math.Max(0, ConfigLoader.Load(root).RunningOrDefault - others.Running - others.Waiting.Count);
            });
            var ready = Ready(now, room);
            if (ready.Count == 0)
            {
                return ready;
            }

            // Left out before the room is shared, so that what is paused or held takes no other step's place.
            var forks = Forks?.Invoke();
            var left = room.Value;

            // The head's mend waits for no running limit: every plan and task behind it waits for it.
            return [.. ready.Where(step => Paused?.Invoke(step.Plan) != true && forks?.Holds(step.Step) != true)
                .Where(step => step.Mend && _heads.Contains(step.Plan) || left-- > 0)];
        }
        catch (Exception e) when (e is SalonSetupException or SourceControlException or IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    /// <summary>Whether a pause keeps a plan's checks from being asked for.</summary>
    public bool ChecksPaused(Address plan) => Paused?.Invoke(plan) == true && !_approvedHeads.Contains(plan);

    /// <summary>
    /// Takes over, where they stand, the places of the repository's work whose process has gone: each plan's, and
    /// each of a task <paramref name="resumed"/> says is about to be resumed. A server does this once, before anything
    /// else asks for a queue, which would drop them and lose their order.
    /// </summary>
    public void Claim(Func<string, bool> resumed)
    {
        if (queues is null)
        {
            return;
        }

        try
        {
            _repository ??= SourceRepositories.Open(sourceControl, folder);
            using var self = Process.GetCurrentProcess();
            queues.Name(
                _repository,
                place => !ProcessIdentity.IsAlive(place.ProcessId, place.ProcessStartedAt)
                    && (Addresses.Parse(place.Holder) is { Kind: Addresses.Plan } || resumed(place.Holder)),
                self.Id,
                ProcessIdentity.StartOf(self));
        }
        catch (Exception e) when (e is MergeQueueUnavailableException or SalonSetupException or SourceControlException or IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>
    /// Gives up the places <see cref="Claim"/> took over for a task that is not resumed after all. One that a drive
    /// of the task has since named stays. One that cannot be given up now is tried again at each look.
    /// </summary>
    public void Unclaim(string task)
    {
        _unclaimed.Add(task);
        Unclaiming();
    }

    private void Unclaiming()
    {
        if (queues is null || _unclaimed.Count == 0)
        {
            return;
        }

        try
        {
            _repository ??= SourceRepositories.Open(sourceControl, folder);
            foreach (var queue in queues.Read(_repository))
            {
                foreach (var place in queue.Places.Where(place => place.ProcessId == Environment.ProcessId && _unclaimed.Contains(place.Holder)))
                {
                    queues.Leave(_repository, queue.Branch, place.Holder);
                }
            }

            _unclaimed.Clear();
        }
        catch (Exception e) when (e is MergeQueueUnavailableException or SalonSetupException or SourceControlException or IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>
    /// A step's start failed: it is left for a while, so that a start that cannot succeed is not made over and over.
    /// A mend's is recorded in the plan's log too, as its conflict must then not wait in silence.
    /// </summary>
    public void Failed(StepToStart step, DateTimeOffset now, string why)
    {
        _failed[step.Step] = now;
        if (!step.Mend || _repository is null)
        {
            return;
        }

        try
        {
            new PlanLog(_repository.MainRootFolder, step.Plan).Append(time, state =>
                state is { Conflict: { NotStarted: null } conflict, MendDue: true }
                    ? new MendNotStarted { From = conflict.From, Why = why.Length > WhyLimit ? why[..WhyLimit] : why }
                    : null);
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            // The mend is tried again, and a failure then is recorded.
        }
    }

    private const int WhyLimit = 500;

    /// <summary>
    /// The plans whose branch took the repository's branch in and has not had its checks, or is at a gate and
    /// has not had its landing's, as the last <see cref="Next"/> found them, without those whose checks could
    /// not be run a short while ago.
    /// </summary>
    public IReadOnlyList<Address> Owed(DateTimeOffset now) =>
        [.. _owed.Where(plan => !_failed.TryGetValue(ChecksOf(plan), out var at) || now - at >= Patience)];

    /// <summary>
    /// The tasks' merges whose checks a pause held and that no living process is at, as the last <see cref="Next"/>
    /// found them. Whether a pause holds them still is for the caller to ask.
    /// </summary>
    public IReadOnlyList<(Address Plan, TaskChecksHeld Checks)> Held => _held;

    /// <summary>
    /// Runs the checks a plan's branch is owed, or those of the landing it is at, and records what they said.
    /// Returns why they could not be run, and then they are left for a while; null when they were run, were
    /// stopped as the branch moved past them, or none were owed.
    /// </summary>
    public async Task<string?> CheckAsync(Address plan, CancellationToken cancellationToken = default)
    {
        try
        {
            var repository = _repository ?? SourceRepositories.Open(sourceControl, folder);
            var branches = planBranches.For(repository, Resources?.Invoke(), DataFolder, HoldsGates);
            if (Commands is not null)
            {
                branches.Commands = Commands;
            }

            var log = new PlanLog(repository.MainRootFolder, plan);
            // Read before the pause is asked about, so that an abort that comes between the two is not missed.
            var aborts = branches.AbortStamp(plan);
            // An approved landing at the head is asked about under a pause too: it runs nothing then, and records
            // the result where nothing is left to run.
            if (ChecksPaused(plan))
            {
                return null;
            }

            var ran = await branches.CheckAsync(log, aborts, cancellationToken);
            aborts = branches.AbortStamp(plan);
            if (ran && _landings.TryGetValue(plan, out var landing) && !ChecksPaused(plan))
            {
                ran = await branches.CheckLandingAsync(log, landing.Gate, landing.Commit, aborts, cancellationToken);
            }

            if (!ran && Paused?.Invoke(plan) == true)
            {
                _needsResume[plan] = true;
            }

            return null;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _failed[ChecksOf(plan)] = time.GetUtcNow();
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

        _repository ??= SourceRepositories.Open(sourceControl, folder);
        // Opened at each look, so that it is the repository the rest of the round reads.
        _reading = SourceRepositories.Open(reader, folder);
        var root = _repository.MainRootFolder;

        // A task of a plan is started only in the main checkout, where the plans' logs are.
        if (!string.Equals(Path.GetFullPath(_repository.RootFolder), Path.GetFullPath(root), StringComparison.OrdinalIgnoreCase) || !Directory.Exists(runs))
        {
            return [];
        }

        var plans = new List<(DateTimeOffset Approved, Address Plan, IReadOnlyList<StepToStart> Ready)>();
        var owed = new List<Address>();
        var held = new List<(Address Plan, TaskChecksHeld Checks)>();
        var landings = new Dictionary<Address, (string Gate, string Commit)>();
        var heads = new HashSet<Address>();
        var approvedHeads = new HashSet<Address>();
        var stays = new HashSet<(string Into, string Holder)>();
        // How far each plan's log went when the plan was judged.
        var judged = new Dictionary<Address, long>();
        var forks = new Lazy<ForkLook?>(() => Forks?.Invoke());

        // Read before the plans are: a place in it was taken for what each plan's log already says.
        IReadOnlyList<MergeQueue> places = [];
        try
        {
            places = queues?.Read(_repository) ?? [];
        }
        catch (MergeQueueUnavailableException)
        {
        }

        foreach (var name in Directory.GetDirectories(runs).Select(Path.GetFileName))
        {
            if (Addresses.Parse(name!) is not { Kind: Addresses.Plan } plan)
            {
                continue;
            }

            try
            {
                var log = new PlanLog(root, plan);
                var state = states.Of(log);
                if (state is not { Approved: true, Declined: null })
                {
                    continue;
                }

                // A start cut off after the plan's log had it would hold its steps for good.
                planTasks.DropCutOff(log, state, Path.Combine(root, "docs", "salon", "tasks"));
                state = states.Of(log);
                var tip = _reading.ResolveBranch(state.Branch!);

                // A plan whose repository's branch is gone has nothing to take in, and its steps go on.
                var from = _reading.BranchExists(state.Into!) ? _reading.ResolveBranch(state.Into!) : tip;

                // A plan that has used its budget starts nothing; what it has used moves with no branch or log moving.
                // Where the weights it is counted with cannot be read, a budget stops nothing. It is counted only
                // where a step could start.
                var spentOut = new Lazy<bool>(() => (Spending ??= counting(root)).TryPlan(plan, state) is { Out: true });
                judged[plan] = state.LastSeq;
                // The one place where a plan's place is decided, at every look: being at the head is in no log.
                var paused = Paused?.Invoke(plan) == true;
                if (!paused)
                {
                    _needsResume.TryRemove(plan, out _);
                }

                var (wanted, offHead) = queues is null ? NoPlace : Wanted(log, state, tip, from, now, paused, spentOut, forks);
                var head = queues is null;
                if (wanted is not null)
                {
                    head = queues!.AtHeadAsLogged(_repository, state.Into!, log, wanted.Gate);

                    // A paused head holds no queue up for what Resume has to come before.
                    if (head && paused && (!wanted.Approved || state.Conflict is not null && !Branches().HoldsAllOf(tip, from)))
                    {
                        _needsResume[plan] = true;
                        (wanted, head) = (null, false);
                    }
                    else
                    {
                        stays.Add((state.Into!, plan.ToString()));
                        if (head)
                        {
                            heads.Add(plan);
                        }
                    }
                }

                if (head && state.Approving is not null)
                {
                    approvedHeads.Add(plan);
                }

                // A plan in a queue is read anew at each look, so that it is never kept as settled behind the head. One
                // checked off the head is too: a reading made behind the head would leave its gate out.
                if (wanted is not null || offHead || !_read.TryGetValue(plan, out var read) || read.Seq != state.LastSeq || read.Tip != tip
                    || read.From is not null && (read.From != from || read.Waits.Any(Changed)))
                {
                    (_unmetPlan, _acted, _ended) = (false, false, false);
                    _asked.Clear();
                    Readings++;
                    var (ready, settled, gate) = Read(log, state, tip, from, now, room, spentOut, head, offHead);
                    read = new(state.LastSeq, tip, _ended ? null : from, _unmetPlan ? [.. _asked] : [], ready, gate);

                    // What git was asked to move may be refused for what no log or branch shows, so where the plan
                    // also waits on another it is tried again at the next look.
                    if (settled && !offHead && !(_unmetPlan && _acted))
                    {
                        _read[plan] = read;
                    }
                    else
                    {
                        _read.Remove(plan);
                    }

                    // The read may have moved the log.
                    state = states.Of(log);
                }

                // A reading kept from when the plan had the head may hold a gate: its checks are the head's to run.
                if (read.Gate is not null && (head || offHead))
                {
                    landings[plan] = (read.Gate, tip);
                }

                if (read.Gate is not null || state.Owed is not null || state.HeldChecks.Count > 0)
                {
                    owed.Add(plan);
                }

                // Those a living process is at are not to be started again.
                held.AddRange(state.HeldChecks.Where(checks => !BeingRun(state, checks)).Select(checks => (plan, checks)));

                plans.Add((state.ApprovedAt!.Value, plan, read.Ready.Count == 0 || spentOut.Value ? [] : [.. read.Ready.Where(step => !Waits(step.Step, now))]));
            }
            catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException)
            {
            }
        }

        // Every other plan's place goes: one that waits for the person, is over or could not be read holds no queue up.
        foreach (var queue in places)
        {
            foreach (var place in queue.Places)
            {
                if (Addresses.Parse(place.Holder) is not { Kind: Addresses.Plan } holder || stays.Contains((queue.Branch, holder.ToString())))
                {
                    continue;
                }

                if (judged.TryGetValue(holder, out var seq))
                {
                    queues.GiveUpUnlessApprovedSince(_repository, queue.Branch, new PlanLog(root, holder), seq);
                }
                else
                {
                    queues.GiveUp(_repository, queue.Branch, holder);
                }
            }
        }

        (_heads, _approvedHeads) = (heads, approvedHeads);
        _landings = landings;
        _owed = owed;
        _held = held;
        return [.. plans.OrderBy(p => p.Approved).ThenBy(p => p.Plan.Number).SelectMany(p => p.Ready)];
    }

    /// <summary>
    /// The gate a plan takes a place for at this look, or null where it takes none: it is at no gate and has no
    /// landing approved, or what it waits for is not salon at work. A run of checks under way, or a lock on one, is,
    /// save where nothing left of it can fail the landing. Nor does a gate held for its owner take a place.
    /// <c>OffHead</c> is true where the one reason to take none is that only advisory checks are left of a landing
    /// due (<see cref="OnlyAdvisoryLeft"/>): then, and then alone, its checks are run off the head.
    /// </summary>
    private (MergeGate? Gate, bool OffHead) Wanted(PlanLog log, PlanState state, string tip, string from, DateTimeOffset now, bool paused, Lazy<bool> spentOut, Lazy<ForkLook?> forks)
    {
        var plan = log.Plan;
        // A branch that has left the landing shown waits for the person: Read does nothing with it.
        if (paused && (_needsResume.ContainsKey(plan) || state.HeldGate is not null)
            || state.Rejected is not null || _reading!.ReadFileAt(tip, state.Document!) is not { } text
            || state.Landing is { } shown && !_reading.IsAncestor(shown.Commit, tip))
        {
            return NoPlace;
        }

        var document = Plans.Read(plan, state.WithAdded(text));
        var conflict = state.Conflict;
        string letter;
        if (state.Approving is { } approved)
        {
            // A merge refused or held takes no place for as long as it would be refused or held again: for
            // uncommitted files until they go, with the plan's branch checked out until it is not.
            if (state.Refusal is { Paths.Count: > 0 } refusal && _repository!.UncommittedPaths().Intersect(refusal.Paths).Any()
                || HeldBack(plan, tip, from, now)
                || conflict is null && _repository!.CheckedOutBranch() == state.Branch)
            {
                return NoPlace;
            }

            letter = approved.Gate;
        }
        else if (state.Revising is null
            && PlanSchedule.Reached(state with { Conflict = null, TookInEscalation = null }, document, after => Holds(tip, after) || Holds(from, after)) is { } reached
            && state.Landing != new PlanLanding(reached.Letter, tip)
            && !state.Tasks.Any(task => !task.Dropped && task.Merged is null && (conflict is null || task.Mend != conflict.From)))
        {
            letter = reached.Letter;
        }
        else
        {
            return NoPlace;
        }

        if (forks.Value is { } holds && (holds.Holds(plan.ToString()) || holds.Holds(new StepAddress(plan, letter).ToString()))
            || AwaitsPerson(state, letter, task => TaskHeld?.Invoke(task) == true))
        {
            return NoPlace;
        }

        // What failed or was refused is tried again once the repository's branch has moved, and only from a place.
        // A checked-out branch behind has nothing taken in, and checks that could not be run are left for a while:
        // only a mend at work keeps the place for either. A failure to run them outlasts a later run, so it counts
        // only while checks are left to run.
        var behind = !Branches().HoldsAllOf(tip, from);
        var failed = state.LandingEscalation?.Commit == tip || state.Owed is null && (state.TookInEscalation ?? state.TaskEscalation) is not null;
        var atWork = state.Mending is { Merged: null };
        if (failed && !behind || behind && Waits(TakingInOf(plan), now)
            || !atWork && behind && _repository!.CheckedOutBranch() == state.Branch
            || !atWork && (state.Owed is not null || state.LandingDue(letter, tip)) && Waits(ChecksOf(plan), now))
        {
            return NoPlace;
        }

        if (conflict is not null && behind)
        {
            if (MendOf(state) is { Merged: null } mend)
            {
                // A dropped mend holds back only what it was for, and any approval it carried, which Read now
                // withdraws. A mend whose own merge is held waits for the person, though it ended approved.
                if (mend.Dropped ? state.Approving is not null || conflict.From == from : MendTask(mend) is var mending
                    && (mending.Outcome is not (TaskOutcome.Running or TaskOutcome.Approved) || mending.Merge is { Done: false }))
                {
                    return NoPlace;
                }
            }
            // A conflict recorded again after its mend merged gets no other.
            else if (conflict.From == from && conflict.Tip == tip && (Mend(state).Count == 0 || spentOut.Value || Waits(plan.ToString(), now)))
            {
                return NoPlace;
            }
        }

        // Asked last, so that every other reason to take no place starts no run either.
        if (state.Approving is null)
        {
            if (state.HeldGate == new PlanLanding(letter, tip))
            {
                return NoPlace;
            }

            // Where the repository's branch has moved and no check of the landing has begun, it is taken in first.
            if (state.LandingDue(letter, tip) && (!behind || BegunAt(log, tip)) && OnlyAdvisoryLeft(log, state, tip))
            {
                return (null, true);
            }
        }

        return (new MergeGate(letter, state.Approving is not null), false);
    }

    private static bool BegunAt(PlanLog log, string commit) =>
        log.Read().Any(e => e is ChecksBegun { Rechecked: false, Why: BranchFailure.ForLanding } begun && begun.Commit == commit);

    /// <summary>
    /// Whether every check of the landing at <paramref name="tip"/> that is not advisory has passed there in the run
    /// under way, or is kept, carried or skipped, so that nothing left to run can fail the landing. It is found anew
    /// only where the plan's log, its branch, the settings or whether a run stands have moved, as finding it may ask git.
    /// </summary>
    private bool OnlyAdvisoryLeft(PlanLog log, PlanState state, string tip)
    {
        SalonConfig config;
        try
        {
            config = ConfigLoader.Load(_repository!.MainRootFolder);
        }
        catch (SalonSetupException)
        {
            return false;
        }

        List<string> holding = [.. config.LandingChecks.Where(name => !config.Advisory.ContainsKey(name))];
        var asked = (tip, state.LastSeq, RunningChecks.Standing(state).Checking is not null,
            JsonSerializer.Serialize(new object[] { holding, config.OrdinaryChecks, config.CheckIgnores, PlanBranches.Marks(config, holding) }));
        if (!_advisoryLeft.TryGetValue(log.Plan, out var found) || found.For != asked)
        {
            var begun = new ChecksBegun { Commit = tip, Checks = [], Why = BranchFailure.ForLanding };
            found = (asked, PlanBranches.ChecksLeft(_reading!, log, true, config, holding, begun).Unpassed.Count == 0);
            _advisoryLeft[log.Plan] = found;
        }

        return found.Only;
    }

    /// <summary>
    /// Whether a gate's landing cannot be checked until the person acts: a change that alters the gate waits on them,
    /// or a task's merge has checks held that no run is at, of a task that <paramref name="taskHeld"/> says is held.
    /// </summary>
    internal static bool AwaitsPerson(PlanState state, string gate, Func<string, bool> taskHeld) =>
        state.Change?.Touches.Contains(gate) == true
        || state.HeldChecks.Any(checks => !BeingRun(state, checks) && taskHeld(checks.TaskId));

    private static bool BeingRun(PlanState state, TaskChecksHeld checks) =>
        state.Checking is { } begun && begun.Commit == checks.Commit && RunningChecks.Lives(begun);

    private static string TakingInOf(Address plan) => $"taking in of {plan}";

    /// <summary>The task that mends the conflict the plan's log holds, dropped or not.</summary>
    private static PlanTask? MendOf(PlanState state) =>
        state.Conflict is { } conflict ? state.Tasks.LastOrDefault(task => task.Mend == conflict.From && !task.NeverBegan) : null;

    /// <summary>What the mend's own log says of it; a task just dispatched has none yet and is running.</summary>
    private TaskState MendTask(PlanTask mend) =>
        TaskState.Fold(new TaskArchive(_repository!.MainRootFolder, sourceControl).Events(mend.TaskId).ReadFrom(0).Events);

    /// <summary>
    /// The steps of a plan to start, and whether that holds until the plan's log or a branch moves. Where a step
    /// would start, the repository's branch has moved and <see cref="PlanSchedule.StartsAsItIs"/> does not hold, the
    /// plan's branch takes it in first and nothing starts until the next look.
    /// A branch whose checks failed after it took the repository's branch in takes it in again once that has moved,
    /// though not while checks are owed: their run is what can end the failure.
    /// Where the two conflict, what starts is one mend, and nothing more until its merge is in the plan's branch.
    /// Nothing is taken in while <see cref="PlanBranches.WaitsOnLanding"/>, nor while only advisory checks are left of
    /// a landing begun and not approved, nor while a task has a place in the queue of the plan's branch, and then
    /// nothing that waits for the taking in starts.
    /// <c>Gate</c> is the gate whose landing's checks are to be run on the plan's branch as it stands, by the
    /// <paramref name="head"/> or, as <see cref="Wanted"/> says, <paramref name="offHead"/>.
    /// </summary>
    private (IReadOnlyList<StepToStart> Ready, bool Settled, string? Gate) Read(PlanLog log, PlanState state, string tip, string from, DateTimeOffset now, Lazy<int> room, Lazy<bool> spentOut, bool head, bool offHead)
    {
        var plan = log.Plan;
        using var timing = SlowTiming.Reading(DataFolder, time, _repository!.MainRootFolder, plan);
        // A squashed landing cut off before it was recorded leaves the branch behind the approved commit or at the
        // join, neither of which is a move by hand: it is finished before anything is read of the plan.
        if (PlanSquashes.CutOff(_reading!, state))
        {
            return ([], !Land(log, state) && !SettingUnresolved(), null);
        }

        if (state.Rejected is not null || _reading!.ReadFileAt(tip, state.Document!) is not { } text)
        {
            return ([], true, null);
        }

        // A branch that has left the landing shown was set back by a rejection cut off before it was recorded.
        if (state.Landing is { } left && !_reading.IsAncestor(left.Commit, tip))
        {
            return ([], true, null);
        }

        var document = Plans.Read(plan, state.WithAdded(text));
        bool Met(After after) => Holds(tip, after) || Holds(from, after);

        // A plan whose last gate has landed, with nothing cut off and no step to start, takes nothing in: asking
        // whether it is behind makes git merge it with the repository's branch. New steps or a landing cut off end this.
        if (HumanSteps.HasLanded(document, state) && state.Landing is null && state.Approving is null && state.Squashing is null
            && state.Conflict is null && state.Mending is null && state.TookInEscalation is null
            && PlanSchedule.Ready(state, HumanSteps.Ticked(document, state), Met).Count == 0)
        {
            // The repository's branch is asked only of what the plan's does not hold. Where all that was asked is
            // held and nothing is owed, nothing that branch comes to hold starts a step here.
            _ended = state.Owed is null && _asked.All(wait => wait.Held);
            return ([], true, null);
        }

        // A mend that escalated or was declined ends the approval it carried. Before anything else is asked of the
        // conflict: a merge of it by hand would leave the approval standing with nothing to read it again.
        if (state.Approving is { } carried && MendOf(state) is { Merged: null } lost
            && (lost.Dropped || MendTask(lost) is { } task && (task.Outcome == TaskOutcome.Escalated || task.EndedUnmerged)))
        {
            var why = $"The mend of the conflict with {state.Into}, {lost.TaskId}, {(lost.Dropped ? "was given up" : "did not end in a merge")}.";
            Act(() => log.Append(time, s => s.Approving == carried ? new LandingWithdrawn { Gate = carried.Gate, Reason = why, Why = why } : null));
            return ([], false, null);
        }

        // The mend's merge would carry the approval over a commit made by hand, which would then land with no gate shown.
        if (state.Approving is { } under && MendOf(state) is { Merged: null } unmerged && tip != under.Commit
            && PlanBranches.MovedUnderMend(_repository!, state, MendTask(unmerged).Head) is { } moved)
        {
            Act(() => log.Append(time, s => s.Approving == under ? moved : null));
            return ([], false, null);
        }

        // What the repository's branch holds, the plan's branch holds once it has taken that in.
        var behind = !Branches().HoldsAllOf(tip, from);
        if (state.Conflict is not null && !behind)
        {
            TakingIn(plan, () => planBranches.For(_repository!, resources: null, dataFolder: null).TakeIn(log, queues));
            return ([], false, null);
        }

        // Never kept while an approval rides on the mend: its escalation moves no branch and nothing in the plan's log.
        if (state.Mending is { Merged: null })
        {
            return ([], state.Approving is null, null);
        }

        var asked = !behind ? state : state with { TookInEscalation = state.Owed is null ? null : state.TookInEscalation, Conflict = null };

        // A landing's merge cut off before it was recorded left the gate ticked; a branch moved by hand ends the approval.
        if (state.Approving is { } approved && (approved.Commit != tip || document.Find(approved.Gate) is { Ticked: true }))
        {
            return ([], Landed(log, state, tip, from, now), null);
        }

        // Only whether the plan's branch is checked out can change with no branch or log moving.
        (IReadOnlyList<StepToStart>, bool, string?) TakeIn()
        {
            var taken = TakingIn(plan, () => Branches().TakeIn(log, true, queues));
            // Put off for a task in the branch's queue. It leaves with no log or branch moving, so this is never settled.
            if (taken is { PutOff: true })
            {
                return ([], false, null);
            }

            var stuck = taken is { Held: not null } && _repository!.CheckedOutBranch() != state.Branch;

            // A head that salon cannot take in to lets its place go for a while.
            if (queues is not null && stuck && taken!.Conflicts.Count == 0)
            {
                _failed[TakingInOf(plan)] = now;
            }

            // Asked of both: the setting may be mended since it held the merge, and may hold a landing to be finished first.
            // A fetch into a library moves no branch either.
            var after = states.Of(log);
            return (Mend(after), stuck && !taken!.ForSetting && !SettingUnresolved() && after.Conflict?.AwaitsFetch != true, null);
        }

        if (PlanSchedule.Reached(asked, document, Met) is { } gate)
        {
            // A landing is of a branch no task is still to be merged into, and one sent back waits on a mend.
            if (state.Tasks.Any(task => !task.Dropped && task.Merged is null) || state.Revising is not null)
            {
                return ([], true, null);
            }

            // Nothing is taken in under a gate held for the owner, so that it is shown for the commit that passed.
            if (state.HeldGate == new PlanLanding(gate.Letter, tip))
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

                // Off the head nothing is merged: a fork's hold keeps the plan from it, which the merge itself does not ask.
                return !behind ? ([], !head || Landed(log, state, tip, from, now), null) : head ? TakeIn() : ([], false, null);
            }

            var underAdvisory = behind && state.Approving is null && state.LandingDue(gate.Letter, tip)
                && BegunAt(log, tip) && OnlyAdvisoryLeft(log, state, tip);

            // A runner that dies moves no log and no branch, so a taking in that waits on one is never settled.
            return behind && !underAdvisory && !Branches().WaitsOnLanding(state, tip, from)
                ? head ? TakeIn() : ([], false, null)
                : ([], !behind, (head || offHead) && state.LandingDue(gate.Letter, tip) ? gate.Letter : null);
        }

        var ready = PlanSchedule.Ready(asked, document, Met);
        var asItIs = false;
        if (ready.Count > 0 && behind)
        {
            // Nothing is taken in for a step that would not start now.
            if (spentOut.Value || ready.All(step => Waits(new StepAddress(plan, step.Letter).ToString(), now)) || room.Value == 0)
            {
                return ([], false, null);
            }

            var interval = ConfigLoader.Load(_repository!.MainRootFolder).TakeInInterval;
            asItIs = PlanSchedule.StartsAsItIs(state, document, ready, after => Holds(tip, after), interval, now);
            if (!asItIs)
            {
                return TakeIn();
            }
        }

        // What starts as it is takes the repository's branch in once the interval has passed, with nothing moving.
        return ([.. ready.Select(step =>
        {
            var address = new StepAddress(plan, step.Letter).ToString();
            var choices = Choices(state, document, text, tip, step);
            if (step.Of is { } of && document.Find(of) is { } whole)
            {
                return new StepToStart(plan, address, Workflow, $"{step.Text}\n\nThis is part {address} of step {new StepAddress(plan, of)} of the plan in {state.Document}. The step's line, as the user approved it: {whole.Text}{choices}") { Text = step.Text, Of = whole.Text };
            }

            return new StepToStart(plan, address, Workflow, $"{step.Text}\n\nThis is step {address} of the plan in {state.Document}.{choices}") { Text = step.Text };
        })], !asItIs, null);
    }

    /// <summary>
    /// What a step's task is told of the plan's choices: the question and answer of each it waits on, and of no
    /// other. Empty where neither its plan has a choice nor it waits on one of another.
    /// </summary>
    private string Choices(PlanState state, PlanDocument document, string text, string tip, PlanStep step)
    {
        var texts = new Dictionary<Address, string> { [document.Address] = text };
        var before = document.ChoicesBefore(step, plan =>
        {
            if (OutsideMet.TextAt(_reading!, tip, plan) is not { } other)
            {
                return null;
            }

            texts[plan] = other;
            return Plans.Read(plan, other);
        });
        if (before.Count == 0 && !document.Steps.Any(s => s.Choice))
        {
            return "";
        }

        // The log has an answer before any landing writes it; the document has it where the log no longer fits, and
        // another plan's is waited on only once landed, so written.
        var told = before
            .Select(one => (one.Plan.Address, one.Choice,
                Answer: (one.Plan.Address == document.Address ? state.AnswerTo(GateChoice.Of(one.Choice))?.Said() : null)
                    ?? PlanQuestions.AnswerIn(texts[one.Plan.Address], one.Plan.Address, one.Choice.Letter)))
            .Where(one => one.Answer is not null)
            .Select(one => $"- {one.Address}{one.Choice.Letter}: {one.Choice.Text}\n  Answer: {one.Answer}")
            .ToList();
        var given = told.Count == 0 ? "" : $"\n\n{Texts.Fill("step-choices", new Dictionary<string, string> { ["choices"] = string.Join('\n', told) }).TrimEnd()}";
        return $"{given}\n\n{Texts.Fill("step-no-guess", new Dictionary<string, string>()).TrimEnd()}";
    }

    // Mending the setting moves no branch and no log, so what it may hold is never settled.
    private bool SettingUnresolved() => _repository!.GivenLibraries()?.Unresolved is not null;

    // Kept from look to look for what it has read of the repository.
    private PlanBranches Branches() => _branches ??= planBranches.For(_repository!, resources: null, dataFolder: null);

    /// <summary>
    /// Merges the landing the person approved, where it can be, and whether the read stands until a branch or the
    /// log moves. It does not while the folder holds changes that refused the merge: they go with no branch or log
    /// moving, so each look sees whether they have, and the merge is not tried while they stand. A merge held back
    /// for what names no file is tried again only once a branch moves or a while has passed.
    /// </summary>
    private bool Landed(PlanLog log, PlanState state, string tip, string from, DateTimeOffset now)
    {
        bool Standing(PlanState s) => s.Refusal is { Paths.Count: > 0 } refusal && _repository!.UncommittedPaths().Intersect(refusal.Paths).Any();
        if (Standing(state))
        {
            return false;
        }

        if (HeldBack(log.Plan, tip, from, now))
        {
            return true;
        }

        var (moved, held) = TryLand(log, state);
        var after = states.Of(log);

        // A checked-out branch is let go with no branch or log moving, so it is asked of again at each look.
        if (held && _repository!.CheckedOutBranch() == state.Branch)
        {
            return false;
        }

        if (held && after.Refusal is not { Paths.Count: > 0 })
        {
            _heldBack[log.Plan] = (tip, from, now);
            return true;
        }

        return !moved && !Standing(after);
    }

    private bool HeldBack(Address plan, string tip, string from, DateTimeOffset now) =>
        _heldBack.TryGetValue(plan, out var back) && back.Tip == tip && back.From == from && now - back.At < Patience;

    /// <summary>
    /// Merges the landing the person approved, where it can be. Whether the plan's log moved.
    /// </summary>
    private bool Land(PlanLog log, PlanState state) => TryLand(log, state).Moved;

    /// <summary><see cref="Land"/>, and whether the landing is held back from a merge that could be tried as things stand.</summary>
    private (bool Moved, bool Held) TryLand(PlanLog log, PlanState state)
    {
        var held = false;
        try
        {
            held = Act(() => landings.Land(_repository!, log, Spending ??= counting(_repository!.MainRootFolder), queues, DataFolder)) is { Commit: null, Held: not null };
        }
        catch (SourceControlException)
        {
        }

        return (states.Of(log).LastSeq != state.LastSeq, held);
    }

    private T TakingIn<T>(Address plan, Func<T> takeIn)
    {
        using var timing = SlowTiming.TakingIn(DataFolder, time, _repository!.MainRootFolder, plan);
        return Act(takeIn);
    }

    /// <summary>
    /// Does what may move a branch or a tasks folder, and forgets after it, also where it fails: the look goes on to
    /// what is left, the next plan too, and judges that from what the act left.
    /// </summary>
    private T Act<T>(Func<T> act)
    {
        _acted = true;
        try
        {
            return act();
        }
        finally
        {
            reader.Forget();
            TaskListing.Drop();
        }
    }

    /// <summary>
    /// The mend to start for a plan's branch in conflict, once for each commit of the repository's branch that
    /// conflicts. None where the conflict is not <see cref="PlanState.Mendable"/>: that merge is a person's.
    /// </summary>
    private static IReadOnlyList<StepToStart> Mend(PlanState state) =>
        state is { Conflict: { } conflict, MendDue: true } && Addresses.Parse(state.Plan) is { } plan
            ? [new StepToStart(plan, plan.ToString(), Workflow, MendText(state, plan, conflict)) { Mend = true }]
            : [];

    /// <summary>What the task that mends a conflict is told.</summary>
    public static string MendText(PlanState state, Address plan, BranchConflict conflict) => Texts.Fill("mend-conflict", new Dictionary<string, string>
    {
        ["into"] = state.Into ?? "",
        ["branch"] = state.Branch ?? "",
        ["plan"] = plan.ToString(),
        ["paths"] = string.Join(", ", conflict.Paths),
    });

    /// <summary>What the task that mends a check failing on a plan's branch is told.</summary>
    public static string FixText(PlanState state, Address plan, BranchEscalation failing) => Texts.Fill("mend-check", new Dictionary<string, string>
    {
        ["plan"] = plan.ToString(),
        ["branch"] = state.Branch ?? "",
        ["check"] = failing.Check,
        ["commit"] = failing.Commit.Length > 12 ? failing.Commit[..12] : failing.Commit,
        ["failure"] = FailedCheckText.ForMend(failing),
    });

    /// <summary>What the task that mends a landing the person sent back is told.</summary>
    public static string ReviseText(PlanState state, Address plan, LandingRevision revising) => Texts.Fill("mend-landing", new Dictionary<string, string>
    {
        ["plan"] = plan.ToString(),
        ["branch"] = state.Branch ?? "",
        ["gate"] = new StepAddress(plan, revising.Gate).ToString(),
        ["note"] = revising.Note,
    });

    /// <summary>What the task that mends the plan's branch for a merged task the person sent back is told.</summary>
    public static string SentBackText(PlanState state, Address plan, TaskNote note) => Texts.Fill("mend-sent-back", new Dictionary<string, string>
    {
        ["plan"] = plan.ToString(),
        ["branch"] = state.Branch ?? "",
        ["task"] = state.Tasks.LastOrDefault(task => task.TaskId == note.TaskId) is { Address.Length: > 0 } sent ? sent.Address : note.TaskId,
        ["note"] = note.Note,
    });

    /// <summary>
    /// Whether a commit holds what a step comes after outside its plan: a task once its merge is in it, a step
    /// of another plan once the landing that carries it is, and a whole plan once its last landing is.
    /// </summary>
    private bool Holds(string tip, After after)
    {
        var held = outside.Holds(_reading!, tip, after, ref _unmetPlan, states.Of);
        _asked.Add(new(tip, after, held));
        return held;
    }

    // Records nothing: a kept reading is judged at each look, with no reading under way.
    private bool Changed(Wait wait)
    {
        var unmet = false;
        return outside.Holds(_reading!, wait.Commit, wait.After, ref unmet, states.Of) != wait.Held;
    }
}
