using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>What declining a plan left to do and to tell.</summary>
/// <param name="Tag">The tag on the plan's branch as it was declined.</param>
/// <param name="Tasks">The plan's tasks that neither merged nor ended: each is to be ended as a declined task is.</param>
/// <param name="Stranded">Each other plan with steps that can no longer be met, and those steps' letters.</param>
public sealed record PlanDeclineResult(string Tag, IReadOnlyList<string> Tasks, IReadOnlyList<(Address Plan, IReadOnlyList<string> Steps)> Stranded);

/// <summary>What became of declining a plan and ending its tasks.</summary>
/// <param name="Left">The tasks that could not be ended. While any is left the plan has no summary of its decline.</param>
/// <param name="SummaryCommit">The commit on the plan's branch that holds the summary; null where none was made.</param>
/// <param name="SummaryInFolder">The summary is in the plan's folder, not committed, the plan's branch being checked out.</param>
public sealed record PlanDeclineEnd(PlanDeclineResult Declined, IReadOnlyList<string> Left, string? SummaryCommit, bool SummaryInFolder);

/// <summary>The person declines an approved plan, which ends it.</summary>
public sealed class PlanDeclines(TimeProvider time, PlanTasks tasks, PlanSummaries summaries, BoardPosts posts)
{
    /// <summary>
    /// All that declining a plan does: <see cref="Decline"/>, then each task still under way is ended by
    /// <paramref name="end"/>, given its id and the reason, which answers whether it was. Where every one was, the
    /// plan's ended tasks are dropped and its summary written.
    /// </summary>
    /// <param name="spending">What counts what the plan has used, for its summary.</param>
    /// <param name="declined">Told as soon as the plan is recorded declined, before any task is ended.</param>
    public async Task<PlanDeclineEnd> DeclineAndEndAsync(
        IRepository repository, Address plan, string? reason, Func<string, string, Task<bool>> end,
        SpendingLimit spending, Action<PlanDeclineResult>? declined = null)
    {
        var result = Decline(repository, plan, reason);
        declined?.Invoke(result);
        var left = new List<string>();
        foreach (var task in result.Tasks)
        {
            if (!await end(task, $"Plan {plan} was declined."))
            {
                left.Add(task);
            }
        }

        if (left.Count > 0)
        {
            return new PlanDeclineEnd(result, left, null, false);
        }

        tasks.DropEnded(new PlanLog(repository.MainRootFolder, plan), Path.Combine(repository.MainRootFolder, "docs", "salon", "tasks"));
        var (commit, inFolder) = summaries.Declined(repository, plan, spending);
        return new PlanDeclineEnd(result, left, commit, inFolder);
    }

    /// <summary>
    /// Records the plan as declined and tags its branch where it stands, then records in every other plan of the
    /// repository the steps that waited on what this one will now never land. A task of the plan whose start was
    /// cut off, or that ended with the plan's log not told, is given up there. Declining a plan already declined
    /// records nothing of the plan again and answers the same. Throws <see cref="SalonSetupException"/> when the
    /// plan is not approved, or a cut-off landing of it cannot be finished.
    /// </summary>
    public PlanDeclineResult Decline(IRepository repository, Address plan, string? reason)
    {
        var log = new PlanLog(repository.MainRootFolder, plan);
<<<<<<< ba2d571360938a3480450cb07250abcc859f91be
        var recorded = log.Append(time, state =>
=======
        // A squashed landing cut off before it was recorded has landed, and is recorded so before the decline.
        log.AppendAfterLanding(repository, time, state =>
>>>>>>> b52bb545622f128c3fcd79a68f83422fd9227e7c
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
        }, why => throw new SalonSetupException(SetupError.NothingToActOn, why));

        if (recorded is PlanDeclined now)
        {
            posts.Plan(repository, plan, now.Commit, "was declined");
        }

        var folder = Path.Combine(repository.MainRootFolder, "docs", "salon", "tasks");
        tasks.DropCutOff(log, folder);
        tasks.DropEnded(log, folder);
        var declined = log.State();
        return new PlanDeclineResult(
            declined.Declined!.Tag,
            [.. declined.Tasks.Where(task => !task.Dropped && task.Merged is null).Select(task => task.TaskId)],
            Strand(repository, plan, declined));
    }

    private List<(Address, IReadOnlyList<string>)> Strand(IRepository repository, Address plan, PlanState declined)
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
