using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>What a start for steps of a plan found: the plan as approved, where its branch stands, and the steps written one way.</summary>
public sealed record PlanStart(PlanLog Log, PlanState State, string Tip, IReadOnlyList<string> Steps);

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

    /// <summary>The record of a task taking its steps, decided as nothing else can write to the plan; throws when another task has one of them.</summary>
    public static TaskDispatched Dispatch(PlanState state, PlanStart start, string taskId, Address address)
    {
        var letters = start.Steps.Select(s => Addresses.ParseStep(s)!.Value.Letter).ToList();
        foreach (var letter in letters)
        {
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
