using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>What declining a plan left to do and to tell.</summary>
/// <param name="Tag">The tag on the plan's branch as it was declined.</param>
/// <param name="Tasks">The plan's tasks that neither merged nor ended: each is to be ended as a declined task is.</param>
/// <param name="Stranded">Each other plan with steps that can no longer be met, and those steps' letters.</param>
public sealed record PlanDeclineResult(string Tag, IReadOnlyList<string> Tasks, IReadOnlyList<(Address Plan, IReadOnlyList<string> Steps)> Stranded);

/// <summary>The person declines an approved plan, which ends it.</summary>
public static class PlanDeclines
{
    /// <summary>
    /// Records the plan as declined and tags its branch where it stands, then records in every other plan of the
    /// repository the steps that waited on what this one will now never land. A task of the plan whose start was
    /// cut off, or that ended with the plan's log not told, is given up there. Declining a plan already declined
    /// records nothing of the plan again and answers the same. Throws <see cref="SalonSetupException"/> when the
    /// plan is not approved.
    /// </summary>
    public static PlanDeclineResult Decline(IRepository repository, Address plan, string? reason, TimeProvider time)
    {
        var log = new PlanLog(repository.MainRootFolder, plan);
        log.Append(time, state =>
        {
            if (state is not { Approved: true, Branch: { } branch })
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Plan {plan} is not approved, and only an approved plan is declined.");
            }

            if (state.Declined is not null)
            {
                return null;
            }

            var tip = repository.ResolveBranch(branch);
            return new PlanDeclined
            {
                By = repository.UserName(),
                Reason = (reason ?? "").Trim(),
                Commit = tip,
                Tag = repository.Tag($"{BranchTagged.Declined}{branch}", tip),
            };
        });

        var tasks = Path.Combine(repository.MainRootFolder, "docs", "salon", "tasks");
        PlanTasks.DropCutOff(log, time, tasks);
        PlanTasks.DropEnded(log, time, tasks);
        var declined = log.State();
        return new PlanDeclineResult(
            declined.Declined!.Tag,
            [.. declined.Tasks.Where(task => !task.Dropped && task.Merged is null).Select(task => task.TaskId)],
            Strand(repository, plan, declined, time));
    }

    private static List<(Address, IReadOnlyList<string>)> Strand(IRepository repository, Address plan, PlanState declined, TimeProvider time)
    {
        var stranded = new List<(Address, IReadOnlyList<string>)>();
        var runs = Path.Combine(repository.MainRootFolder, PlanRuns.Folder.Replace('/', Path.DirectorySeparatorChar));
        PlanDocument? document = null;
        try
        {
            document = repository.ReadFileAt(declined.Declined!.Commit, declined.Document!) is { } text ? Plans.Read(plan, text) : null;
        }
        catch (SourceControlException)
        {
        }

        bool Landed(After after)
        {
            if (after.Letter is { } letter && declined.Steps.Any(step => step.Letter == letter && step.Ticked))
            {
                return true;
            }

            var gate = after.Letter is null ? document?.LastGate : document?.GateCarrying(after.Letter);
            return gate is not null && declined.Landed.Any(landed => landed.Gate == gate.Letter);
        }

        foreach (var name in Directory.Exists(runs) ? Directory.GetDirectories(runs).Select(Path.GetFileName) : [])
        {
            if (Addresses.Parse(name!) is not { Kind: Addresses.Plan } other || other == plan)
            {
                continue;
            }

            try
            {
                var theirs = new PlanLog(repository.MainRootFolder, other);
                theirs.Append(time, state =>
                {
                    if (state is not { Approved: true, Declined: null, Branch: { } branch, Document: { } path }
                        || repository.ReadFileAt(repository.ResolveBranch(branch), path) is not { } written)
                    {
                        return null;
                    }

                    var steps = Plans.Read(other, written).Steps
                        .Where(step => step is { Ticked: false, Dropped: false } && step.After.Any(after => after.Thing == plan && !Landed(after)))
                        .Select(step => step.Letter)
                        .Where(letter => !state.Stranded.Any(s => s.Letter == letter && s.After == plan.ToString()))
                        .ToList();
                    if (steps.Count == 0)
                    {
                        return null;
                    }

                    stranded.Add((other, steps));
                    return new StepsStranded { Steps = steps, After = plan.ToString() };
                });
            }
            catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException)
            {
            }
        }

        return stranded;
    }
}
