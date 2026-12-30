using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>What a start for steps of a plan found: the plan as approved, where its branch stands, and the steps written one way.</summary>
/// <param name="Tip">The commit the task's branch is cut at.</param>
public sealed record PlanStart(PlanLog Log, PlanState State, string Tip, IReadOnlyList<string> Steps)
{
    /// <summary>For a mend: the commit of the repository's branch it takes in, and the paths left with marks.</summary>
    public (string From, IReadOnlyList<string> Marked)? Mend { get; init; }

    /// <summary>The task mends a check that fails on the plan's branch, or a landing sent back, and is for no step.</summary>
    public bool Fix { get; init; }

    /// <summary><see cref="TaskDispatched.TookInAt"/>.</summary>
    public DateTimeOffset? TookInAt { get; init; }

    /// <summary><see cref="TaskDispatched.HeldSince"/>.</summary>
    public DateTimeOffset? HeldSince { get; init; }
}

/// <summary>
/// What is asked of a task that has not finished: the plan it is of, the plans it writes or rewrites and the steps it
/// is started for.
/// </summary>
public sealed record OpenTask(
    string? Address, string? Plan, string? WritesPlan, IReadOnlyList<RewrittenPlanStart> RewrittenPlans, IReadOnlyList<string> PlanSteps)
{
    /// <summary>
    /// Null for a task that has finished, and for one whose log cannot be read. An ended task is taken from its record,
    /// which is only read here; a given-up one has not finished.
    /// </summary>
    internal static OpenTask? Of(TaskArchive archive, string id) => Of(archive, id, out _);

    /// <param name="before">As <see cref="TaskListing.Record"/> gives it.</param>
    internal static OpenTask? Of(TaskArchive archive, string id, out (long Length, DateTime Written)? before)
    {
        if (new TaskRecords(archive, mayWrite: false).Kept(id, out before) is { } record)
        {
            return record.Finished
                ? null
                : new(record.View.Address, record.View.Plan, record.WritesPlan, record.RewrittenPlans, record.View.PlanSteps);
        }

        return PlanTasks.Fold(archive, id) is { Finished: false } state
            ? new(state.Address, state.Plan, state.WritesPlan, state.RewrittenPlans, state.PlanSteps)
            : null;
    }
}

/// <summary>
/// The tasks of a repository that have not finished, read again cheaply: a task is read again only when the length or
/// last write time of its log has changed. A finished task's log is asked about too, since a reopened merge unfinishes it.
/// </summary>
public sealed class UnfinishedTasks
{
    private readonly Dictionary<string, (long Length, DateTime Written, OpenTask? Task)> _read = [];

    /// <summary>The tasks that have not finished, each by its address or else its id.</summary>
    /// <param name="finished">Whether to ask about the logs of tasks last found finished.</param>
    public IReadOnlyList<(string Name, OpenTask Task)> Read(TaskArchive archive, bool finished = true)
    {
        var unfinished = new List<(string Name, OpenTask Task)>();
        foreach (var id in archive.TaskIds())
        {
            if (!finished && _read.TryGetValue(id, out var last) && last.Task is null)
            {
                continue;
            }

            // Both are taken before reading, so that a line written meanwhile is seen at the next read.
            var file = new FileInfo(archive.Events(id).Path);
            var length = file.Exists ? file.Length : -1;
            var written = file.Exists ? file.LastWriteTimeUtc : default;
            if (!_read.TryGetValue(id, out var known) || known.Length != length || known.Written != written)
            {
                var open = OpenTask.Of(archive, id, out var before);
                (length, written) = before ?? (length, written);
                known = (length, written, open);
                _read[id] = known;
            }

            if (known.Task is { } task)
            {
                unfinished.Add((task.Address ?? id, task));
            }
        }

        return unfinished;
    }
}

/// <summary>A task of a plan: what it is started from, and what the plan's log says of it.</summary>
public sealed class PlanTasks(OutsideMet outside, TimeProvider time, TaskArchiveFactory archives, PlanBranchesFactory branches)
{
    /// <summary>
    /// Reads the steps a task is started for against their plan as approved and as its document stands on the
    /// plan's branch. Throws <see cref="SalonSetupException"/> when the task may not be started for them.
    /// </summary>
    public PlanStart ForStart(IRepository repository, IReadOnlyList<string> given, string prefix)
    {
        if (given.Select(Addresses.ParseStep).FirstOrDefault(s => s is not null) is not { } first)
        {
            throw Refused(Plans.ForTask(given, prefix, []).Refusal ?? "A task is started for steps of a plan, such as SAL-PL-1a.");
        }

        // A plan's log is in the main checkout and names its tasks by id, and a task's folder is in the checkout it was started in.
        if (!string.Equals(Path.GetFullPath(repository.RootFolder), Path.GetFullPath(repository.MainRootFolder), StringComparison.OrdinalIgnoreCase))
        {
            throw Refused("A task of a plan is started in the repository's main checkout, not in a working copy apart from it.");
        }

        var address = first.Plan;
        var log = new PlanLog(repository.MainRootFolder, address);
        PlanState state;
        try
        {
            state = log.State();
        }
        catch (JsonException e)
        {
            throw Refused($"The log of plan {address} cannot be read: {e.Message}");
        }

        if (state is not { Approved: true, Branch: { } branch, Document: { } document })
        {
            throw Refused($"Plan {address} is not approved, and a plan that is not approved starts nothing. `salon plan approve {address}` approves it.");
        }

        if (state.Declined is not null)
        {
            throw Refused($"Plan {address} was declined, and a declined plan starts nothing.");
        }

        if (state.Rejected is { } rejected)
        {
            throw Refused($"The landing of plan {address} at gate {rejected.Gate} was reverted, and the plan starts nothing while that stands.");
        }

        string tip;
        try
        {
            tip = repository.ResolveBranch(branch);
        }
        catch (SourceControlException)
        {
            throw Refused($"Plan {address} is approved and its branch, {branch}, is gone.");
        }

        if (repository.ReadFileAt(tip, document) is not { } text)
        {
            throw Refused($"The document of plan {address}, {document}, is not on its branch, {branch}.");
        }

        var onBranch = Plans.Read(address, state.WithAdded(text));
        var unmet = false;
        var (steps, refusal) = Plans.ForTask(given, prefix, [onBranch],
            choice => PlanSchedule.Done(state, onBranch, choice, after => outside.Holds(repository, tip, after, ref unmet)),
            OtherAt(repository, tip));
        if (refusal is not null)
        {
            throw Refused(refusal);
        }

        // A part is approved with its step.
        if (steps.Select(s => Addresses.ParseStep(s)!.Value).FirstOrDefault(s => state.Steps.All(a => a.Letter != (StepLetters.StepOf(s.Letter) ?? s.Letter) || a.Dropped)) is { Letter: not null } unapproved)
        {
            throw Refused($"{unapproved} is not a step {address} was approved with.");
        }

        var lacks = state.Into is { } into && repository.BranchExists(into)
            && !branches.For(repository, resources: null, dataFolder: null).HoldsAllOf(tip, repository.ResolveBranch(into));
        return new PlanStart(log, state, tip, steps) { TookInAt = lacks ? state.TookInAt : null, HeldSince = lacks ? state.HeldSince : null };
    }

    /// <summary>
    /// Reads the steps a task builds of a plan that is not approved, against the plan's document as committed at
    /// <paramref name="head"/>, and gives them written one way. Throws <see cref="SalonSetupException"/> when the task
    /// may not be started for them.
    /// </summary>
    /// <param name="archive">The repository's tasks: a step one of them builds and has not finished is refused.</param>
    public static IReadOnlyList<string> ForBuilding(IRepository repository, IReadOnlyList<string> given, string prefix, string head, TaskArchive archive)
    {
        if (given.Select(Addresses.ParseStep).FirstOrDefault(s => s is not null) is not { } first)
        {
            throw Refused(Plans.ForTask(given, prefix, []).Refusal ?? "A task builds steps of a plan, such as SAL-PL-1a.");
        }

        var address = first.Plan;
        if (IsApproved(repository, address))
        {
            throw Refused($"Plan {address} is approved. A task of it is started for its steps, and merged into the plan's branch.");
        }

        var (_, text) = Committed(repository, address, head);
        var (steps, refusal) = Plans.ForTask(given, prefix, [Plans.Read(address, text)], other: OtherAt(repository, head));
        if (refusal is not null)
        {
            throw Refused(refusal);
        }

        return Building(archive, steps) is { } held ? throw Refused(held) : steps;
    }

    /// <summary>
    /// Reads the plans a task is to rewrite in place, and gives each one's address and its document as committed at
    /// <paramref name="head"/>, in the order given. Throws <see cref="SalonSetupException"/> when the task may not be
    /// started to rewrite them: the first plan that fails refuses the whole batch.
    /// </summary>
    /// <param name="given">The plans' addresses as a comma-separated list, as <see cref="Plans.Named"/> reads it. It is read here, not by the caller, so that a refusal quotes the text as it was given.</param>
    /// <param name="workflow">The id of the workflow the task is to run.</param>
    /// <param name="archive">The repository's tasks: a plan one of them writes or builds and has not finished is refused.</param>
    public static IReadOnlyList<(Address Plan, string Document)> ForRewriting(IRepository repository, string given, string workflow, string prefix, string head, TaskArchive archive)
    {
        if (workflow != Plans.Workflow)
        {
            throw Refused($"A plan is rewritten by a task of the `{Plans.Workflow}` workflow, and this one runs `{workflow}`.");
        }

        var named = Plans.Named(given);
        if (named.Count == 0)
        {
            throw Refused($"'{Desk.Brief(given)}' is not the address of a plan. A plan's address is like SAL-PL-1.");
        }

        var plans = new List<(Address Plan, string Document)>();
        foreach (var text in named)
        {
            if (Addresses.Parse(text) is not { Kind: Addresses.Plan } address)
            {
                var asked = given.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                    .FirstOrDefault(g => string.Equals(g, text, StringComparison.OrdinalIgnoreCase)) ?? text;
                throw Refused($"'{Desk.Brief(asked)}' is not the address of a plan. A plan's address is like SAL-PL-1.");
            }

            if (address.Prefix != prefix)
            {
                throw Refused($"This repository has no plan {address}.");
            }

            if (IsApproved(repository, address))
            {
                throw Refused($"Plan {address} is approved, and an approved plan is not rewritten.");
            }

            var (document, _) = Committed(repository, address, head);
            foreach (var (name, task) in Unfinished(archive))
            {
                if (Addresses.Parse(task.WritesPlan) == address || task.RewrittenPlans.Any(p => Addresses.Parse(p.Plan) == address))
                {
                    var rewrites = task.RewrittenPlans.Count > 0;
                    throw Refused($"Plan {address} is being {(rewrites ? "rewritten" : "written")} by {name}.");
                }

                if (task.Plan is null && task.PlanSteps.FirstOrDefault(s => Addresses.ParseStep(s)?.Plan == address) is { } held)
                {
                    throw Refused($"{held} is being built by {name}.");
                }
            }

            plans.Add((address, document));
        }

        return plans;
    }

    /// <summary>
    /// The plans a task is to split or rewrite, each once. A plan may be in any state, but the repository must have
    /// it: approved, or with a document committed at <paramref name="head"/>.
    /// </summary>
    public static IReadOnlyList<string> ForReshaping(IRepository repository, IEnumerable<string> given, string prefix, string head)
    {
        var plans = new List<string>();
        foreach (var named in given)
        {
            if (Addresses.Parse(named.Trim().ToUpperInvariant()) is not { Kind: Addresses.Plan } address)
            {
                throw Refused($"'{Desk.Brief(named)}' is not the address of a plan. A plan's address is like SAL-PL-1.");
            }

            if (address.Prefix != prefix
                || (!IsApproved(repository, address) && !PlanFiles.PathsOf(repository.RootFolder, address).Any(path => repository.ReadFileAt(head, path) is not null)))
            {
                throw Refused($"This repository has no plan {address}.");
            }

            if (PlanFiles.PathsOf(repository.RootFolder, address).Any(path => PlanFiles.IsDeclined(path) && repository.ReadFileAt(head, path) is not null))
            {
                throw Refused($"Plan {address} was declined, and no task builds or rewrites a declined plan.");
            }

            if (!plans.Contains(address.ToString()))
            {
                plans.Add(address.ToString());
            }
        }

        return plans;
    }

    /// <summary>
    /// Why a step may not be built: a task of no plan that has not finished builds it, a part of it, or the step it
    /// is a part of. Null where none does.
    /// </summary>
    public static string? Building(TaskArchive archive, IReadOnlyCollection<string> steps)
    {
        foreach (var (name, task) in Unfinished(archive))
        {
            if (task.Plan is null && task.PlanSteps.FirstOrDefault(held => steps.Any(step => Overlaps(held, step))) is { } held)
            {
                return $"{held} is being built by {name}.";
            }
        }

        return null;
    }

    /// <summary>
    /// The unfinished tasks that write <paramref name="plan"/>, rewrite it, or build a step of it, each by its
    /// address or else its id.
    /// </summary>
    public static IReadOnlyList<string> Unfinished(TaskArchive archive, Address plan) => Unfinished(Unfinished(archive), plan);

    /// <summary><see cref="Unfinished(TaskArchive, Address)"/> over tasks already read, as <see cref="UnfinishedTasks"/> reads them.</summary>
    public static IReadOnlyList<string> Unfinished(IEnumerable<(string Name, OpenTask Task)> unfinished, Address plan) =>
    [
        .. unfinished
            .Where(open => Addresses.Parse(open.Task.WritesPlan) == plan
                || open.Task.RewrittenPlans.Any(p => Addresses.Parse(p.Plan) == plan)
                || (open.Task.Plan is null && open.Task.PlanSteps.Any(s => Addresses.ParseStep(s)?.Plan == plan)))
            .Select(open => open.Name)
    ];

    /// <summary>The tasks of a repository that have not finished, each by its address or else its id. A log that cannot be read is passed over.</summary>
    private static IEnumerable<(string Name, OpenTask Task)> Unfinished(TaskArchive archive)
    {
        foreach (var id in archive.TaskIds())
        {
            if (OpenTask.Of(archive, id) is { } task)
            {
                yield return (task.Address ?? id, task);
            }
        }
    }

    internal static TaskState? Fold(TaskArchive archive, string id)
    {
        try
        {
            var read = archive.Events(id).ReadFrom(0);
            if (read.Problem is null)
            {
                return TaskState.Fold(read.Events);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
        }

        return null;
    }

    private static Func<Address, PlanDocument?> OtherAt(IRepository repository, string commit) =>
        plan => OutsideMet.TextAt(repository, commit, plan) is { } text ? Plans.Read(plan, text) : null;

    private static bool IsApproved(IRepository repository, Address plan)
    {
        try
        {
            return new PlanLog(repository.MainRootFolder, plan).State().Approved;
        }
        catch (JsonException e)
        {
            throw Refused($"The log of plan {plan} cannot be read: {e.Message}");
        }
    }

    /// <summary>A plan's one document as committed at <paramref name="head"/>; throws where there is not one.</summary>
    private static (string Path, string Text) Committed(IRepository repository, Address plan, string head)
    {
        var documents = PlanFiles.PathsOf(repository.RootFolder, plan)
            .Select(path => (path, text: repository.ReadFileAt(head, path)))
            .Where(d => d.text is not null)
            .ToList();
        if (documents is not [var (path, text)])
        {
            throw Refused($"There is not one document of plan {plan} in {Plans.Folder} as committed.");
        }

        return PlanFiles.IsFinished(path)
            ? throw Refused($"Plan {plan} is finished, and no task builds or rewrites a finished plan.")
            : PlanFiles.IsDeclined(path)
                ? throw Refused($"Plan {plan} was declined, and no task builds or rewrites a declined plan.")
                : (path, text!);
    }

    /// <summary>Whether two steps, each as <c>SAL-PL-3b</c> or <c>SAL-PL-3b.2</c>, are one, or one is a part of the other.</summary>
    public static bool Overlaps(string one, string other) =>
        one == other || one.StartsWith($"{other}.", StringComparison.Ordinal) || other.StartsWith($"{one}.", StringComparison.Ordinal);

    /// <summary>
    /// Reads the plan a mend is started for, and makes the commit its branch is cut at: the repository's branch
    /// merged into the plan's with the marks left in the files that conflict. No branch moves. Throws
    /// <see cref="SalonSetupException"/> when the plan's branch is in no conflict or is being mended.
    /// </summary>
    public static PlanStart ForMend(IRepository repository, string given)
    {
        if (Addresses.Parse(given) is not { Kind: Addresses.Plan } address)
        {
            throw Refused("A mend is started for a plan, such as SAL-PL-1.");
        }

        if (!string.Equals(Path.GetFullPath(repository.RootFolder), Path.GetFullPath(repository.MainRootFolder), StringComparison.OrdinalIgnoreCase))
        {
            throw Refused("A task of a plan is started in the repository's main checkout, not in a working copy apart from it.");
        }

        var log = new PlanLog(repository.MainRootFolder, address);
        PlanState state;
        try
        {
            state = log.State();
        }
        catch (JsonException e)
        {
            throw Refused($"The log of plan {address} cannot be read: {e.Message}");
        }

        if (state is not { Approved: true, Branch: { } branch })
        {
            throw Refused($"Plan {address} is not approved, and a plan that is not approved starts nothing. `salon plan approve {address}` approves it.");
        }

        if (state.Declined is not null)
        {
            throw Refused($"Plan {address} was declined, and a declined plan starts nothing.");
        }

        if (state.Rejected is { } rejected)
        {
            throw Refused($"The landing of plan {address} at gate {rejected.Gate} was reverted, and the plan starts nothing while that stands.");
        }

        if (state.Conflict is not { } conflict)
        {
            if (state is { Failing: null, Revising: null, SentBack.Count: 0 })
            {
                throw Refused($"The branch of plan {address}, {branch}, is in no conflict with {state.Into}, no check has failed on it and no landing or task of it was sent back, so there is nothing to mend.");
            }

            if (state.Fixing is { } fixing)
            {
                throw Refused($"{branch} is being mended by {fixing.Address}.");
            }

            try
            {
                return new PlanStart(log, state, repository.ResolveBranch(branch), []) { Fix = true };
            }
            catch (SourceControlException)
            {
                throw Refused($"Plan {address} is approved and its branch, {branch}, is gone.");
            }
        }

        if (state.Mending is { } other)
        {
            throw Refused($"The conflict of {branch} with {state.Into} {(other.Merged is null ? "is being" : "was")} mended by {other.Address}.");
        }

        try
        {
            var at = repository.ResolveBranch(branch);
            var paths = repository.Conflicts(at, conflict.From);
            // The branch may have moved since the record, so both are asked.
            var pointers = paths is { Count: > 0 } ? PlanBranches.PointersAmong(repository, at, conflict.From, paths) : [];
            if (pointers.Count == 0)
            {
                pointers = conflict.Pointers;
            }

            if (pointers.Count > 0)
            {
                throw Refused(PointerConflict.ToldOfPlan(pointers, branch, state.Into ?? ""));
            }

            if (paths is not { Count: > 0 }
                || repository.MergeMarked(at, conflict.From, CommitLines.Message(CommitKind.BeginMerge, $"of {state.Into}") with { Plan = address }) is not { } marked)
            {
                throw Refused($"{branch} as it now stands does not conflict with {state.Into} as it was, so there is nothing to mend.");
            }

            return new PlanStart(log, state, marked, []) { Mend = (conflict.From, paths) };
        }
        catch (SourceControlException e)
        {
            throw Refused($"The merge of {state.Into} into {branch} could not be begun: {e.Message}");
        }
    }

    /// <summary>
    /// Records that the person sends back a task merged into its plan's branch, with a note. Nothing is unmerged
    /// and nothing of the plan waits. Null where the task is of no plan or is not merged into one. Throws
    /// <see cref="SalonSetupException"/> where the plan has ended or holds, or the note is empty or too long.
    /// </summary>
    public (Address Plan, TaskNote Note)? SendBack(IRepository repository, string taskId, string note)
    {
        // Whatever is not plainly a task merged into a plan is left to the task's own command.
        Address plan;
        PlanLog log;
        try
        {
            var named = TaskState.Fold(archives.For(repository.MainRootFolder).Events(taskId).ReadFrom(0).Events).Plan;
            if (Addresses.Parse(named) is not { Kind: Addresses.Plan } of)
            {
                return null;
            }

            plan = of;
            log = new PlanLog(repository.MainRootFolder, plan);
            if (log.State().Tasks.LastOrDefault(t => t.TaskId == taskId) is not { Merged: not null })
            {
                return null;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return null;
        }

        note = note.ReplaceLineEndings("\n").Trim();
        var made = log.Append(time, state =>
        {
            if (state.Tasks.LastOrDefault(t => t.TaskId == taskId) is not { Merged: not null } task)
            {
                return null;
            }

            var name = task.Address.Length > 0 ? task.Address : taskId;
            if (state is not { Approved: true, Branch: { } branch, Document: { } document })
            {
                throw Refused($"Plan {plan} is not approved.");
            }

            if (state.Rejected is { } rejected)
            {
                throw Refused(task.Discarded
                    ? $"The work of {name} was discarded when the landing of {plan} at gate {rejected.Gate} was reverted."
                    : $"The landing of {plan} at gate {rejected.Gate} was reverted, and the plan starts nothing while that stands.");
            }

            if (task.Discarded)
            {
                throw Refused($"The work of {name} was discarded with a landing of {plan} that was reverted.");
            }

            var text = repository.BranchExists(branch) ? repository.ReadFileAt(repository.ResolveBranch(branch), document) : null;
            if (Owner.Ended(plan, state, text is null ? null : Plans.Read(plan, text)) is { } ended)
            {
                throw Refused($"{name} is merged into {plan}, which no longer runs, so no mend of it can be started. {ended}");
            }

            if (note.Length == 0)
            {
                throw Refused("A merged task is sent back with a note saying what is to change.");
            }

            if (note.Length > PlanLandings.NoteLimit)
            {
                throw Refused($"The note is {note.Length} characters, and may be at most {PlanLandings.NoteLimit}.");
            }

            return new TaskSentBack { TaskId = taskId, Note = note, By = repository.UserName() };
        });
        return made is TaskSentBack ? (plan, log.State().SentBack[^1]) : null;
    }

    /// <summary>The record of a task taking its steps, decided as nothing else can write to the plan; throws when another task has one of them.</summary>
    public static TaskDispatched Dispatch(PlanState state, PlanStart start, string taskId, Address address)
    {
        if (state.Declined is not null)
        {
            throw Refused($"Plan {state.Plan} was declined, and a declined plan starts nothing.");
        }

        if (state.Rejected is { } rejected)
        {
            throw Refused($"The landing of plan {state.Plan} at gate {rejected.Gate} was reverted, and the plan starts nothing while that stands.");
        }

        if (start.Mend is { } mend)
        {
            if (state.Conflict?.From != mend.From)
            {
                throw Refused($"The branch of plan {state.Plan} is no longer in the conflict this mend was begun for.");
            }

            if (state.Mending is { } other)
            {
                throw Refused($"The conflict is being mended by {other.Address}.");
            }

            return new TaskDispatched { TaskId = taskId, Address = address.ToString(), Steps = [], Mend = mend.From, Marked = mend.Marked };
        }

        if (start.Fix)
        {
            if (state is { Failing: null, Revising: null, SentBack.Count: 0 })
            {
                throw Refused($"No check fails on the branch of plan {state.Plan} any longer and no landing or task of it is sent back, so there is nothing to mend.");
            }

            if (state.Fixing is { } other)
            {
                throw Refused($"The plan's branch is being mended by {other.Address}.");
            }

            return new TaskDispatched { TaskId = taskId, Address = address.ToString(), Steps = [] };
        }

        var letters = start.Steps.Select(s => Addresses.ParseStep(s)!.Value.Letter).ToList();
        foreach (var letter in letters)
        {
            var whole = StepLetters.StepOf(letter) ?? letter;
            if (state.Change is { } change && change.Holds(whole))
            {
                throw Refused(change.Touches.Contains(whole)
                    ? $"{state.Plan}{letter} is altered by change {change.Number} to the plan, which waits on the user."
                    : $"{state.Plan}{letter} needs the territory that change {change.Number} to the plan adds, which waits on the user.");
            }

            if (state.TaskOf(letter) is { } other)
            {
                throw Refused(other.Merged is null
                    ? $"{state.Plan}{letter} is being done by {other.Address}."
                    : $"{state.Plan}{letter} was done by {other.Address}.");
            }

            if (whole != letter && state.TaskOf(whole) is { Merged: null } doing)
            {
                throw Refused($"{state.Plan}{letter} is a part of step {whole}, which is being done by {doing.Address}.");
            }
        }

        return new TaskDispatched { TaskId = taskId, Address = address.ToString(), Steps = letters, TookInAt = start.TookInAt, HeldSince = start.HeldSince };
    }

    /// <summary>
    /// Gives back the steps of every task whose start was cut off after the plan's log had it: one with no log
    /// of its own that no process is starting.
    /// </summary>
    public void DropCutOff(PlanLog log, string tasksDirectory) => DropCutOff(log, log.State(), tasksDirectory);

    /// <summary>
    /// The same, for one who has the plan's state folded: the log is read again only before a write, under its lock.
    /// </summary>
    public void DropCutOff(PlanLog log, PlanState state, string tasksDirectory)
    {
        foreach (var task in state.Tasks.Where(t => t is { Dropped: false, Merged: null }))
        {
            var folder = Path.Combine(tasksDirectory, task.TaskId);
            if (!File.Exists(Path.Combine(folder, "events.jsonl")) && TaskLock.Driver(folder) is null)
            {
                Drop(log, task.TaskId, "Its start was cut off.", neverBegan: true);
            }
        }
    }

    /// <summary>
    /// Gives back the steps of every task whose own log says it ended with nothing merged, where the plan's
    /// log was not told.
    /// </summary>
    public void DropEnded(PlanLog log, string tasksDirectory)
    {
        foreach (var task in log.State().Tasks.Where(t => t is { Dropped: false, Merged: null }))
        {
            try
            {
                var events = Path.Combine(tasksDirectory, task.TaskId, "events.jsonl");
                if (File.Exists(events) && TaskState.Fold(new EventStore(events).ReadFrom(0).Events) is { Finished: true } ended
                    && (ended.GivenUp || ended.Outcome != TaskOutcome.Approved))
                {
                    Drop(log, task.TaskId, ended.GivenUp || ended.Outcome == TaskOutcome.Rejected ? "It was declined." : $"It ended {ended.Outcome}.");
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
            }
        }
    }

    /// <summary>Whether a path is the document of a plan.</summary>
    public static bool IsDocumentOf(Address plan, string path) =>
        path.StartsWith($"{Plans.Folder}/", StringComparison.Ordinal) && Plans.AddressOf(path[(Plans.Folder.Length + 1)..]) == plan;

    /// <summary>Gives a task's steps back to the plan, where it holds any. A log that cannot be written is left: the task's own log says how it ended.</summary>
    public void Drop(PlanLog? log, string taskId, string reason, bool neverBegan = false)
    {
        try
        {
            log?.Append(time, state => state.Tasks.Any(t => t.TaskId == taskId && t is { Dropped: false, Merged: null })
                ? new TaskDropped { TaskId = taskId, Reason = reason, NeverBegan = neverBegan }
                : null);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
        }
    }

    private static SalonSetupException Refused(string why) => new(SetupError.NothingToActOn, why);
}
