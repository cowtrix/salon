using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// Removes the pictures kept of a task's looks once they are no longer needed. A task of no plan has them until it
/// is approved and merged, or has finished with nothing to merge. A task of a plan has them until a landing that
/// holds its merge has landed. A task declined or given up has them for seven days more, as has a task of a plan
/// that was declined or set back. A task that has not ended keeps them, one whose merge is held among these.
/// </summary>
/// <remarks>
/// Only <c>looks/</c> goes, and under the task's lock: nothing is appended to a log and no record is written. Where
/// something is not known, the pictures stay until a later sweep. No failure is thrown.
/// </remarks>
public sealed class LookSweep(TimeProvider time, TaskArchiveFactory archives, RecordsWritable writable)
{
    private static readonly TimeSpan KeptAfterDeclined = TimeSpan.FromDays(7);

    /// <summary>Sweeps every task of a repository.</summary>
    public void Sweep(string repositoryRoot)
    {
        if (!writable())
        {
            return;
        }

        TaskArchive archive;
        IReadOnlyList<string> tasks;
        try
        {
            archive = archives.For(repositoryRoot);
            tasks = archive.TaskIds();
        }
        catch (Exception)
        {
            // Whatever it was, it fails nothing: the next sweep asks again.
            return;
        }

        foreach (var taskId in tasks)
        {
            Sweep(archive, taskId, held: false);
        }
    }

    /// <summary>Sweeps one task, whose lock the caller holds.</summary>
    internal void SweepHeld(string repositoryRoot, string taskId)
    {
        if (!writable())
        {
            return;
        }

        try
        {
            Sweep(archives.For(repositoryRoot), taskId, held: true);
        }
        catch (Exception)
        {
            // As above.
        }
    }

    private void Sweep(TaskArchive archive, string taskId, bool held)
    {
        try
        {
            // Before any log is opened: most tasks keep no pictures.
            if (archive.PlainFolder(taskId) is not { } folder || new LookStore(folder) is not { IsThere: true } looks || !IsDue(archive, taskId))
            {
                return;
            }

            if (held)
            {
                looks.Remove();
                return;
            }

            using var locked = TaskLock.TryTakeForRecord(folder);
            // Asked again with the lock held: the task may have been retried meanwhile.
            if (locked is not null && IsDue(archive, taskId))
            {
                looks.Remove();
            }
        }
        catch (Exception)
        {
            // One task's failure leaves the others to be swept.
        }
    }

    private bool IsDue(TaskArchive archive, string taskId)
    {
        var read = archive.Events(taskId).ReadFrom(0);
        if (read.Problem is not null)
        {
            return false;
        }

        var state = TaskState.Initial;
        // The time of the event since which the task has stayed ended: a retry or a reopening takes it back.
        DateTimeOffset? ended = null;
        foreach (var e in read.Events)
        {
            state = state.Apply(e);
            var over = state.GivenUp || state.Finished && !(state.Outcome == TaskOutcome.Approved && state.Merge is { Done: false });
            ended = over ? ended ?? e.At : null;
        }

        if (ended is not { } at)
        {
            return false;
        }

        if (state.EndedUnmerged)
        {
            return KeptLongEnough(at);
        }

        // Approved with no merge recorded is a finish that was cut off, which may yet be merged or held.
        return state.Plan is null ? state.IsMerged : Addresses.Parse(state.Plan) is { } plan && IsDueOfPlan(archive, plan, taskId);
    }

    private bool IsDueOfPlan(TaskArchive archive, Address plan, string taskId)
    {
        var state = PlanState.Initial;
        // What each landing is judged from: the commit of the plan's branch whose work it holds. A squash has not the
        // tasks' merges behind it.
        var landed = new List<string>();
        DateTimeOffset? setBack = null;
        foreach (var e in new PlanLog(archive.Root, plan).Read())
        {
            state = state.Apply(e);
            if (e is LandingMerged merged)
            {
                landed.Add(merged.Stretch ?? merged.Commit);
            }

            var back = state.Declined is not null || state.Tasks.Any(task => task.TaskId == taskId && task.Discarded);
            setBack = back ? setBack ?? e.At : null;
        }

        return state.Tasks.LastOrDefault(task => task.TaskId == taskId)?.Merged is { } work && landed.Any(commit => archive.Source.IsAncestor(work, commit))
            || setBack is { } at && KeptLongEnough(at);
    }

    private bool KeptLongEnough(DateTimeOffset since) => time.GetUtcNow() - since >= KeptAfterDeclined;
}
