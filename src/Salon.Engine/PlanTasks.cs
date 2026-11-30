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
}

/// <summary>A task of a plan: what it is started from, and what the plan's log says of it.</summary>
public static class PlanTasks
{
    /// <summary>How much of a failed check's output a plan's log keeps, from its end.</summary>
    public const int OutputKept = 4000;

    /// <summary>
    /// Reads the steps a task is started for against their plan as approved and as its document stands on the
    /// plan's branch. Throws <see cref="SalonSetupException"/> when the task may not be started for them.
    /// </summary>
    public static PlanStart ForStart(IRepository repository, IReadOnlyList<string> given, string prefix)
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
            throw Refused($"The landing of plan {address} at gate {rejected.Gate} was rejected, and the plan starts nothing while that stands.");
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

        var (steps, refusal) = Plans.ForTask(given, prefix, [Plans.Read(address, text)]);
        if (refusal is not null)
        {
            throw Refused(refusal);
        }

        if (steps.Select(s => Addresses.ParseStep(s)!.Value).FirstOrDefault(s => state.Steps.All(a => a.Letter != s.Letter || a.Dropped)) is { Letter: not null } unapproved)
        {
            throw Refused($"{unapproved} is not a step {address} was approved with.");
        }

        return new PlanStart(log, state, tip, steps);
    }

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
            throw Refused($"The landing of plan {address} at gate {rejected.Gate} was rejected, and the plan starts nothing while that stands.");
        }

        if (state.Conflict is not { } conflict)
        {
            if (state.Failing is null && state.Revising is null)
            {
                throw Refused($"The branch of plan {address}, {branch}, is in no conflict with {state.Into}, no check has failed on it and no landing of it was sent back, so there is nothing to mend.");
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
            if (repository.Conflicts(at, conflict.From) is not { Count: > 0 } paths
                || repository.MergeMarked(at, conflict.From, $"{Git.CommitPrefix}begin the merge of {state.Into}") is not { } marked)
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

    /// <summary>The record of a task taking its steps, decided as nothing else can write to the plan; throws when another task has one of them.</summary>
    public static TaskDispatched Dispatch(PlanState state, PlanStart start, string taskId, Address address)
    {
        if (state.Declined is not null)
        {
            throw Refused($"Plan {state.Plan} was declined, and a declined plan starts nothing.");
        }

        if (state.Rejected is { } rejected)
        {
            throw Refused($"The landing of plan {state.Plan} at gate {rejected.Gate} was rejected, and the plan starts nothing while that stands.");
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
            if (state.Failing is null && state.Revising is null)
            {
                throw Refused($"No check fails on the branch of plan {state.Plan} any longer and no landing of it is sent back, so there is nothing to mend.");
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
            if (state.Change is { } change && change.Touches.Contains(letter))
            {
                throw Refused($"{state.Plan}{letter} is altered by change {change.Number} to the plan, which waits on the user.");
            }

            if (state.TaskOf(letter) is { } other)
            {
                throw Refused(other.Merged is null
                    ? $"{state.Plan}{letter} is being done by {other.Address}."
                    : $"{state.Plan}{letter} was done by {other.Address}.");
            }
        }

        return new TaskDispatched { TaskId = taskId, Address = address.ToString(), Steps = letters };
    }

    /// <summary>
    /// Gives back the steps of every task whose start was cut off after the plan's log had it: one with no log
    /// of its own that no process is starting.
    /// </summary>
    public static void DropCutOff(PlanLog log, TimeProvider time, string tasksDirectory)
    {
        foreach (var task in log.State().Tasks.Where(t => t is { Dropped: false, Merged: null }))
        {
            var folder = Path.Combine(tasksDirectory, task.TaskId);
            if (!File.Exists(Path.Combine(folder, "events.jsonl")) && TaskLock.Driver(folder) is null)
            {
                Drop(log, time, task.TaskId, "Its start was cut off.", neverBegan: true);
            }
        }
    }

    /// <summary>
    /// Gives back the steps of every task whose own log says it ended with nothing merged, where the plan's
    /// log was not told.
    /// </summary>
    public static void DropEnded(PlanLog log, TimeProvider time, string tasksDirectory)
    {
        foreach (var task in log.State().Tasks.Where(t => t is { Dropped: false, Merged: null }))
        {
            try
            {
                var events = Path.Combine(tasksDirectory, task.TaskId, "events.jsonl");
                if (File.Exists(events) && TaskState.Fold(new EventStore(events).ReadFrom(0).Events) is { Finished: true } ended
                    && (ended.GivenUp || ended.Outcome != TaskOutcome.Approved))
                {
                    Drop(log, time, task.TaskId, ended.GivenUp ? "It was declined." : $"It ended {ended.Outcome}.");
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
            }
        }
    }

    /// <summary>Whether a path is the document of a plan: no task of the plan may write it, since salon ticks its steps there.</summary>
    public static bool IsDocumentOf(Address plan, string path) =>
        path.StartsWith($"{Plans.Folder}/", StringComparison.Ordinal) && Plans.AddressOf(path[(Plans.Folder.Length + 1)..]) == plan;

    /// <summary>Gives a task's steps back to the plan, where it holds any. A log that cannot be written is left: the task's own log says how it ended.</summary>
    public static void Drop(PlanLog? log, TimeProvider time, string taskId, string reason, bool neverBegan = false)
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
