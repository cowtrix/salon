using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// Whether a commit holds what a step comes after outside its plan: a task once its merge is in it, a step
/// of another plan once the landing that carries it is, and a whole plan once its last landing is. The scheduler
/// and the page read it the same way.
/// </summary>
public sealed class OutsideMet(TaskArchiveFactory archives, LandedWork landedWork)
{
    /// <summary>The text of another plan's document as a commit has it; null where the commit has none.</summary>
    public static string? TextAt(IRepository repository, string commit, Address plan) =>
        (new PlanLog(repository.MainRootFolder, plan).State().Document ?? PlanFiles.PathsOf(repository.MainRootFolder, plan).FirstOrDefault()) is { } path
            ? PlanFiles.ReadAt(repository, commit, path)
            : null;

    /// <summary>
    /// Whether <paramref name="tip"/> holds <paramref name="after"/>. <paramref name="unmetPlan"/> is set when the
    /// thing is a plan's and is not held, or could not be read.
    /// </summary>
    public bool Holds(IRepository repository, string tip, After after, ref bool unmetPlan) =>
        Holds(repository, tip, after, ref unmetPlan, log => log.State());

    /// <summary>The same, for one who keeps the plans' states: <paramref name="stateOf"/> gives that of an awaited plan.</summary>
    public bool Holds(IRepository repository, string tip, After after, ref bool unmetPlan, Func<PlanLog, PlanState> stateOf) =>
        Look(repository, tip, after, ref unmetPlan, stateOf) ?? false;

    /// <summary>The same, told apart from a thing that could not be read, which gives null.</summary>
    public bool? Look(IRepository repository, string tip, After after)
    {
        var unmetPlan = false;
        return Look(repository, tip, after, ref unmetPlan, log => log.State());
    }

    private bool? Look(IRepository repository, string tip, After after, ref bool unmetPlan, Func<PlanLog, PlanState> stateOf)
    {
        try
        {
            var isIn = landedWork.In(repository, out var logUnread);
            // A no is not sure where a log that was asked could not be opened.
            bool? Asked(bool held) => held || !logUnread() ? held : null;
            if (after.Thing.Kind == Addresses.Plan)
            {
                var other = stateOf(new PlanLog(repository.MainRootFolder, after.Thing));
                if (other is not { Approved: true, Document: { } path } || PlanFiles.ReadAt(repository, tip, path) is not { } text)
                {
                    unmetPlan = true;
                    return false;
                }

                // A step done before its plan was approved was never a landing's to carry.
                if (after.Letter is { } letter && other.Steps.Any(step => step.Letter == letter && step.Ticked))
                {
                    var done = other.Base is { } approvedAt && isIn(approvedAt, tip);
                    unmetPlan |= !done;
                    return Asked(done);
                }

                var document = Plans.Read(after.Thing, text);
                var gate = after.Letter is null ? document.LastGate : document.GateCarrying(after.Letter);

                // A human step no gate waits on is no landing's to carry: its tick or its drop, in a plan that has landed, is what holds it.
                if (gate is null && after.Letter is { } own && document.Find(own) is { } step
                    && ((step.Ticked && HumanSteps.IsHuman(document, step)) || HumanSteps.GivenUp(document, step))
                    && other.Landed.Any(landed => isIn(landed.Commit, tip)))
                {
                    return true;
                }

                var held = gate is not null && other.Landed.Any(landed => landed.Gate == gate.Letter && isIn(landed.Commit, tip));
                unmetPlan |= !held;
                return Asked(held);
            }

            var archive = archives.For(repository.MainRootFolder);
            if (archive.TaskIdOf(after.Thing, out var taskUnread) is not { } taskId)
            {
                return taskUnread ? null : false;
            }

            var kept = new TaskRecords(archive, mayWrite: false).Kept(taskId);
            var read = kept is null ? archive.Events(taskId).ReadFrom(0) : null;
            if (read?.Problem is not null)
            {
                return null;
            }

            var merge = kept is not null ? kept.Merge : TaskState.Fold(read!.Events).Merge;
            return merge?.Commit is { } commit ? Asked(isIn(commit, tip)) : false;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SourceControlException or JsonException)
        {
            unmetPlan |= after.Thing.Kind == Addresses.Plan;
            return null;
        }
    }
}
