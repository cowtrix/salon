using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>What declining a plan left to do and to tell.</summary>
/// <param name="Tag">The tag on the plan's branch as it was declined; null for a plan never approved, which has no branch.</param>
/// <param name="Tasks">The plan's tasks that neither merged nor ended: each is to be ended as a declined task is.</param>
/// <param name="Stranded">Each other plan with steps that can no longer be met, and those steps' letters.</param>
public sealed record PlanDeclineResult(string? Tag, IReadOnlyList<string> Tasks, IReadOnlyList<(Address Plan, IReadOnlyList<string> Steps)> Stranded);

/// <summary>What became of declining a plan and ending its tasks.</summary>
/// <param name="Left">The tasks that could not be ended. While any is left the plan has no summary of its decline.</param>
/// <param name="SummaryCommit">The commit on the plan's branch that holds the summary; null where none was made.</param>
/// <param name="SummaryInFolder">The summary is in the plan's folder, not committed, the plan's branch being checked out.</param>
/// <param name="MovedCommit">The commit that moved the document of a plan never approved into <c>declined/</c>; null for any other.</param>
public sealed record PlanDeclineEnd(PlanDeclineResult Declined, IReadOnlyList<string> Left, string? SummaryCommit, bool SummaryInFolder, string? MovedCommit = null);

/// <summary>The person declines an approved plan, which ends it.</summary>
public sealed class PlanDeclines(TimeProvider time, PlanTasks tasks, PlanSummaries summaries, BoardPosts posts, LookSweep looks)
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
        var main = repository.MainRootFolder;
        if (!new PlanLog(main, plan).State().Approved && PlanFiles.PathsOf(main, plan).Count > 0)
        {
            return await DeclineUnapprovedAsync(repository, plan, reason, end, declined);
        }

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

    /// <summary>Whether the plan is recorded declined, or, never approved, its document is moved to <c>declined/</c>.</summary>
    public static bool IsDeclined(IRepository repository, Address plan)
    {
        var main = repository.MainRootFolder;
        var state = new PlanLog(main, plan).State();
        var documents = PlanFiles.PathsOf(main, plan);
        return state.Declined is not null
            || (!state.Approved && documents.Any(PlanFiles.IsDeclined) && documents.All(d => PlanFiles.IsFinished(d) || PlanFiles.IsDeclined(d)));
    }

    /// <summary>
    /// The tasks, each by id or address, that declining the plan now would go on to end. Records nothing.
    /// </summary>
    public static IReadOnlyList<string> WouldEnd(IRepository repository, Address plan)
    {
        var main = repository.MainRootFolder;
        var state = new PlanLog(main, plan).State();
        return !state.Approved && PlanFiles.PathsOf(main, plan).Count > 0
            ? PlanTasks.Unfinished(TaskArchive.OfMain(repository), plan)
            : [.. state.Tasks.Where(task => !task.Dropped && task.Merged is null).Select(task => task.TaskId)];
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
        // A squashed landing cut off before it was recorded has landed, and is recorded so before the decline.
        var recorded = log.AppendAfterLanding(repository, time, posts, looks, state =>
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
            Strand(repository, plan, LandedBy(repository, plan, declined)));
    }

    /// <summary>
    /// A plan never approved is declined by moving its document to <c>declined/</c>; it has no log and no summary.
    /// Its unfinished tasks are ended. Where the document is in <c>declined/</c> already, what tasks remain are
    /// ended and nothing is moved.
    /// </summary>
    private async Task<PlanDeclineEnd> DeclineUnapprovedAsync(
        IRepository repository, Address plan, string? reason, Func<string, string, Task<bool>> end, Action<PlanDeclineResult>? declined)
    {
        var main = repository.MainRootFolder;
        var archive = TaskArchive.OfMain(repository);
        var documents = PlanFiles.PathsOf(main, plan);
        var open = documents.Where(d => !PlanFiles.IsFinished(d) && !PlanFiles.IsDeclined(d)).ToList();
        string? movedCommit = null;
        PlanDeclineResult result;
        if (open.Count == 0 && documents.FirstOrDefault(PlanFiles.IsDeclined) is not null)
        {
            if (PlanTasks.Unfinished(archive, plan) is not { Count: > 0 } remaining)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Plan {plan} is declined already.");
            }

            result = new PlanDeclineResult(null, remaining, []);
        }
        else
        {
            var (path, head, branch) = Ready(repository, plan, documents, open);
            var tasksToEnd = PlanTasks.Unfinished(archive, plan);
            var message = CommitLines.Message(CommitKind.Plan, "Declined: moved to plans/declined")
                with { Plan = plan, Body = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim() };
            var (commit, why) = PlanDocumentMoves.Move(repository, branch, $"{plan}-decline", [(path, PlanFiles.Declined(path))], message);
            if (why is not null)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, why);
            }

            movedCommit = commit!;
            // Nothing of a plan never approved has landed.
            var stranded = StrandedWaits.Record(repository, time, posts, plan, _ => true, StrandReason.Declined, "was declined");
            posts.Plan(repository, plan, movedCommit, "was declined");
            result = new PlanDeclineResult(null, tasksToEnd, stranded);
        }

        declined?.Invoke(result);
        var left = new List<string>();
        foreach (var task in result.Tasks)
        {
            if (!await end(task, $"Plan {plan} was declined."))
            {
                left.Add(task);
            }
        }

        return new PlanDeclineEnd(result, left, null, false, movedCommit);
    }

    /// <summary>The document to move, the head it is committed at and the branch checked out; throws where it may not be moved.</summary>
    private static (string Path, string Head, string Branch) Ready(IRepository repository, Address plan, IReadOnlyList<string> documents, IReadOnlyList<string> open)
    {
        SalonSetupException Refused(string why) => new(SetupError.NothingToActOn, $"{plan}: {why}");
        if (PlanDocumentMoves.Refusal(repository, out var branch) is { } unready)
        {
            throw Refused(unready);
        }

        if (open is not [var path])
        {
            throw Refused(open.Count > 1 ? $"{string.Join(" and ", open)} both have its address. Keep one."
                : $"it is finished already: {documents[0]}. Leave it out.");
        }

        if (documents.Contains(PlanFiles.Declined(path)))
        {
            throw Refused($"{PlanFiles.Declined(path)} is there already. Rename or delete one of the two.");
        }

        var head = repository.Head();
        if (PlanDocumentMoves.Uncommitted(repository, head, path, File.ReadAllText(Path.Combine(repository.MainRootFolder, path))) is { } uncommitted)
        {
            throw Refused(uncommitted);
        }

        return (path, head, branch);
    }

    /// <summary>What an approved plan has landed, from where its declining recorded it: a step ticked, or the gate that carries a step landed.</summary>
    private static Func<After, bool> LandedBy(IRepository repository, Address plan, PlanState declined)
    {
        PlanDocument? document = null;
        try
        {
            document = repository.ReadFileAt(declined.Declined!.Commit, declined.Document!) is { } text ? Plans.Read(plan, text) : null;
        }
        catch (SourceControlException)
        {
        }

        return after =>
        {
            if (after.Letter is { } letter && declined.Steps.Any(step => step.Letter == letter && step.Ticked))
            {
                return true;
            }

            var gate = after.Letter is null ? document?.LastGate : document?.GateCarrying(after.Letter);
            return gate is not null && declined.Landed.Any(landed => landed.Gate == gate.Letter);
        };
    }

    /// <summary>
    /// Records in each other approved plan, in <c>plan-runs/</c>, the unticked steps that come after
    /// <paramref name="plan"/> where <paramref name="landed"/> does not hold of what they come after.
    /// </summary>
    private List<(Address, IReadOnlyList<string>)> Strand(IRepository repository, Address plan, Func<After, bool> landed) =>
        StrandedWaits.Record(repository, time, null, plan, after => !landed(after), StrandReason.Declined, null);
}

/// <summary>Waits that a plan will never meet, recorded in the logs of the plans that hold them.</summary>
public static class StrandedWaits
{
    /// <summary>
    /// Records in each other approved plan, in <c>plan-runs/</c>, the unticked steps that wait on <paramref name="plan"/>
    /// where <paramref name="unmet"/> holds of the wait, with the <paramref name="reason"/>. Where <paramref name="posts"/> is given, each such plan's
    /// owner is told on the board, with <paramref name="why"/> the plan will not meet it.
    /// </summary>
    public static List<(Address, IReadOnlyList<string>)> Record(
        IRepository repository, TimeProvider time, BoardPosts? posts, Address plan, Func<After, bool> unmet, StrandReason reason, string? why)
    {
        var stranded = new List<(Address, IReadOnlyList<string>)>();
        var runs = Path.Combine(repository.MainRootFolder, PlanRuns.Folder.Replace('/', Path.DirectorySeparatorChar));
        foreach (var name in Directory.Exists(runs) ? Directory.GetDirectories(runs).Select(Path.GetFileName) : [])
        {
            if (Addresses.Parse(name!) is not { Kind: Addresses.Plan } other || other == plan)
            {
                continue;
            }

            try
            {
                var theirs = new PlanLog(repository.MainRootFolder, other);
                var recorded = theirs.Append(time, state =>
                {
                    if (state is not { Approved: true, Declined: null, Branch: { } branch, Document: { } path }
                        || repository.ReadFileAt(repository.ResolveBranch(branch), path) is not { } written)
                    {
                        return null;
                    }

                    var steps = Plans.Read(other, written).Steps
                        .Where(step => step is { Ticked: false, Dropped: false } && step.After.Any(after => after.Thing == plan && unmet(after)))
                        .Select(step => step.Letter)
                        .Where(letter => !state.Stranded.Any(s => s.Letter == letter && s.After == plan.ToString()))
                        .ToList();
                    if (steps.Count == 0)
                    {
                        return null;
                    }

                    stranded.Add((other, steps));
                    return new StepsStranded { Steps = steps, After = plan.ToString(), Reason = reason };
                });
                if (recorded is StepsStranded { } made && posts is not null && why is not null)
                {
                    posts.Stranded(repository, other, plan, made.Steps, why);
                }
            }
            catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException)
            {
            }
        }

        return stranded;
    }

    /// <summary>
    /// Records the waits on a drafted plan whose drafting task ended, where no other task of its address is under way and
    /// its document is not in the main checkout. Nothing of it has landed.
    /// </summary>
    public static void DraftEnded(IRepository repository, TimeProvider time, BoardPosts posts, Address plan)
    {
        if (PlanTasks.Unfinished(TaskArchive.OfMain(repository), plan).Count > 0 || !DraftedPlans.Read(repository).Contains(plan))
        {
            return;
        }

        Record(repository, time, posts, plan, _ => true, StrandReason.DraftEnded, "was drafted by a task that ended without landing it");
    }

    /// <summary>
    /// Records the waits on a plan whose document has just landed, which the document does not hold the letter of.
    /// Only a document that is new between <paramref name="from"/> and <paramref name="to"/> counts.
    /// </summary>
    public static void Landed(IRepository repository, TimeProvider time, BoardPosts posts, string from, string to)
    {
        IReadOnlyList<string> changed;
        try
        {
            changed = repository.PathsChanged(from, to);
        }
        catch (SourceControlException)
        {
            return;
        }

        foreach (var path in changed)
        {
            if (!path.StartsWith($"{Plans.Folder}/", StringComparison.Ordinal) || PlanFiles.IsFinished(path) || PlanFiles.IsDeclined(path)
                || Plans.AddressOf(Path.GetFileName(path)) is not { } plan)
            {
                continue;
            }

            string? text;
            try
            {
                text = repository.ReadFileAt(from, path) is null ? repository.ReadFileAt(to, path) : null;
            }
            catch (SourceControlException)
            {
                continue;
            }

            if (text is null)
            {
                continue;
            }

            var letters = Plans.Read(plan, text).Steps.Select(step => step.Letter).ToHashSet();
            Record(repository, time, posts, plan, after => after.Letter is { } letter && !letters.Contains(letter), StrandReason.LandedWithoutLetter, "landed with no step of that letter");
        }
    }
}
