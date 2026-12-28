using System.Collections.Concurrent;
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
/// </summary>
public sealed class PlanScheduler(
    string folder, ISourceControl sourceControl, RepositoryReader reader, bool forgets, PlanStates states, TimeProvider time,
    RunningTasksFactory running, PlanBranchesFactory planBranches,
    PlanTasks planTasks, PlanLandings landings, OutsideMet outside,
    Func<IResourceQueue?>? resources, string? dataFolder, Func<string, SpendingLimit> counting)
{
    /// <summary>The workflow a step's task runs, which has a review of its own.</summary>
    public const string Workflow = "reviewed";

    /// <summary>How long a step whose start failed is left before it is tried again.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromMinutes(5);

    private readonly Dictionary<Address, Reading> _read = [];
    private readonly ConcurrentDictionary<string, DateTimeOffset> _failed = [];
    private IReadOnlyList<Address> _owed = [];
    private IReadOnlyList<(Address Plan, TaskChecksHeld Checks)> _held = [];
    private IReadOnlyDictionary<Address, (string Gate, string Commit)> _landings = new Dictionary<Address, (string, string)>();
    // Asks git, for what writes and for CheckAsync, which runs after the round and so must never touch the reader.
    private IRepository? _repository;
    private IRepository? _reading;
    private PlanBranches? _branches;
    private RunningTasks? _running;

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
            return [.. ready.Where(step => Paused?.Invoke(step.Plan) != true && forks?.Holds(step.Step) != true).Take(room.Value)];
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
            if (Paused?.Invoke(plan) == true)
            {
                return null;
            }

            await branches.CheckAsync(log, aborts, cancellationToken);
            aborts = branches.AbortStamp(plan);
            if (_landings.TryGetValue(plan, out var landing) && Paused?.Invoke(plan) != true)
            {
                await branches.CheckLandingAsync(log, landing.Gate, landing.Commit, aborts, cancellationToken);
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
                if (!_read.TryGetValue(plan, out var read) || read.Seq != state.LastSeq || read.Tip != tip
                    || read.From is not null && (read.From != from || read.Waits.Any(Changed)))
                {
                    (_unmetPlan, _acted, _ended) = (false, false, false);
                    _asked.Clear();
                    Readings++;
                    var (ready, settled, gate) = Read(log, state, tip, from, now, room, spentOut);
                    read = new(state.LastSeq, tip, _ended ? null : from, _unmetPlan ? [.. _asked] : [], ready, gate);

                    // What git was asked to move may be refused for what no log or branch shows, so where the plan
                    // also waits on another it is tried again at the next look.
                    if (settled && !(_unmetPlan && _acted))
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

                if (read.Gate is not null)
                {
                    landings[plan] = (read.Gate, tip);
                }

                if (read.Gate is not null || state.Owed is not null || state.HeldChecks.Count > 0)
                {
                    owed.Add(plan);
                }

                // Those a living process is at are not to be started again.
                held.AddRange(state.HeldChecks
                    .Where(checks => !(state.Checking is { } begun && begun.Commit == checks.Commit && RunningChecks.Lives(begun)))
                    .Select(checks => (plan, checks)));

                plans.Add((state.ApprovedAt!.Value, plan, read.Ready.Count == 0 || spentOut.Value ? [] : [.. read.Ready.Where(step => !Waits(step.Step, now))]));
            }
            catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException)
            {
            }
        }

        _landings = landings;
        _owed = owed;
        _held = held;
        return [.. plans.OrderBy(p => p.Approved).ThenBy(p => p.Plan.Number).SelectMany(p => p.Ready)];
    }

    /// <summary>
    /// The steps of a plan to start, and whether that holds until the plan's log or a branch moves. Where a step
    /// would start, the repository's branch has moved and <see cref="PlanSchedule.StartsAsItIs"/> does not hold, the
    /// plan's branch takes it in first and nothing starts until the next look.
    /// A branch whose checks failed after it took the repository's branch in takes it in again once that has moved,
    /// though not while checks are owed: their run is what can end the failure.
    /// Where the two conflict, what starts is one mend, and nothing more until its merge is in the plan's branch.
    /// Nothing is taken in while <see cref="PlanBranches.WaitsOnLanding"/>.
    /// <c>Gate</c> is the gate whose landing's checks are to be run on the plan's branch as it stands.
    /// </summary>
    private (IReadOnlyList<StepToStart> Ready, bool Settled, string? Gate) Read(PlanLog log, PlanState state, string tip, string from, DateTimeOffset now, Lazy<int> room, Lazy<bool> spentOut)
    {
        var plan = log.Plan;
        // A squashed landing cut off before it was recorded leaves the branch behind the approved commit or at the
        // join, neither of which is a move by hand: it is finished before anything is read of the plan.
        if (PlanSquashes.CutOff(_reading!, state))
        {
            return ([], !Land(log, state), null);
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

        // What the repository's branch holds, the plan's branch holds once it has taken that in.
        var behind = !Branches().HoldsAllOf(tip, from);
        if (state.Conflict is not null && !behind)
        {
            Act(() => planBranches.For(_repository!, resources: null, dataFolder: null).TakeIn(log));
            return ([], false, null);
        }

        if (state.Mending is { Merged: null })
        {
            return ([], true, null);
        }

        var asked = !behind ? state : state with { TookInEscalation = state.Owed is null ? null : state.TookInEscalation, Conflict = null };

        // A landing's merge cut off before it was recorded left the gate ticked; a branch moved by hand ends the approval.
        if (state.Approving is { } approved && (approved.Commit != tip || document.Find(approved.Gate) is { Ticked: true }))
        {
            return ([], Landed(log, state), null);
        }

        // Only whether the plan's branch is checked out can change with no branch or log moving.
        (IReadOnlyList<StepToStart>, bool, string?) TakeIn()
        {
            var settled = Act(() => Branches().TakeIn(log, true)) is { Held: not null } && _repository!.CheckedOutBranch() != state.Branch;
            return (Mend(states.Of(log)), settled, null);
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

                return behind ? TakeIn() : ([], Landed(log, state), null);
            }

            // A runner that dies moves no log and no branch, so a taking in that waits on one is never settled.
            return behind && !Branches().WaitsOnLanding(state, tip, from)
                ? TakeIn()
                : ([], !behind, state.LandingDue(gate.Letter, tip) ? gate.Letter : null);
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

    // Kept from look to look for what it has read of the repository.
    private PlanBranches Branches() => _branches ??= planBranches.For(_repository!, resources: null, dataFolder: null);

    /// <summary>
    /// Merges the landing the person approved, where it can be, and whether the read stands until a branch or the
    /// log moves. It does not while the folder holds changes that refused the merge: they go with no branch or log
    /// moving, so each look sees whether they have, and the merge is not tried while they stand.
    /// </summary>
    private bool Landed(PlanLog log, PlanState state)
    {
        bool Standing(PlanState s) => s.Refusal is { Paths.Count: > 0 } refusal && _repository!.UncommittedPaths().Intersect(refusal.Paths).Any();
        return !Standing(state) && !Land(log, state) && !Standing(states.Of(log));
    }

    /// <summary>
    /// Merges the landing the person approved, where it can be. Whether the plan's log moved: where it did not,
    /// nothing more is tried until a branch or the log moves, or the person approves again.
    /// </summary>
    private bool Land(PlanLog log, PlanState state)
    {
        try
        {
            Act(() => landings.Land(_repository!, log, Spending ??= counting(_repository!.MainRootFolder)));
        }
        catch (SourceControlException)
        {
        }

        return states.Of(log).LastSeq != state.LastSeq;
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
    /// conflicts. None where the conflict is not <see cref="Mendable"/>: that merge is a person's.
    /// </summary>
    private static IReadOnlyList<StepToStart> Mend(PlanState state)
    {
        if (state.Conflict is not { } conflict
            || Addresses.Parse(state.Plan) is not { } plan
            || state.Tasks.Any(task => task.Mend == conflict.From && !task.NeverBegan)
            || !Mendable(state, plan, conflict))
        {
            return [];
        }

        return [new StepToStart(plan, plan.ToString(), Workflow, MendText(state, plan, conflict)) { Mend = true }];
    }

    /// <summary>
    /// Whether a conflict is one a task of the plan may mend: every file in it is in the plan's territory, none is the
    /// plan's document and none a submodule's pointer.
    /// </summary>
    public static bool Mendable(PlanState state, Address plan, BranchConflict conflict) =>
        conflict.Pointers.Count == 0
        && conflict.Paths.All(path => Globs.MatchesAny(state.Territory, path) && !PlanTasks.IsDocumentOf(plan, path));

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
