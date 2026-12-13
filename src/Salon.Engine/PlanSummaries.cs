using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>A plan's summary, written when the plan finishes or is declined.</summary>
public static class PlanSummaries
{
    /// <summary>The summary of a plan as its log stands, with what is about to be recorded.</summary>
    /// <param name="text">The plan's document where the plan ends.</param>
    internal static string Text(IRepository repository, PlanLog log, PlanState state, string? text, SpendingLimit spending, params PlanEvent[] coming)
    {
        // A salon.json that cannot be read leaves what was used unsaid, and holds up no landing or decline.
        PlanSpent? spent = null;
        IReadOnlyDictionary<string, long> used = new Dictionary<string, long>();
        try
        {
            (spent, used) = (spending.Plan(log.Plan, state), spending.EachTask(state));
        }
        catch (SalonSetupException)
        {
        }

        return PlanSummary.Write(log.Plan, [.. log.Read(), .. coming], text is null ? null : Plans.Read(log.Plan, text), spent, used, EachFriction(repository, state));
    }

    /// <summary>The friction of each of the plan's tasks, by its id. A task whose log is not on this machine or cannot be read is not in it.</summary>
    private static Dictionary<string, IReadOnlyList<FrictionItem>> EachFriction(IRepository repository, PlanState state)
    {
        var each = new Dictionary<string, IReadOnlyList<FrictionItem>>();
        var archive = TaskArchive.OfMain(repository);
        IReadOnlyList<string> here;
        try
        {
            here = archive.TaskIds();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return each;
        }

        foreach (var id in state.Tasks.Select(task => task.TaskId).Distinct().Where(here.Contains))
        {
            if (FrictionReader.Of(archive, id).Items is { } items)
            {
                each[id] = [.. items.Select(listed => listed.Item)];
            }
        }

        return each;
    }

    /// <summary>
    /// Commits the summary of a declined plan on the plan's branch, which is kept; where that branch is checked out
    /// it is written into the plan's folder instead, which <c>InFolder</c> says. The commit is null where none
    /// was made: the plan is not declined, had finished before it was declined, or its branch is gone or checked
    /// out. Asked again, it commits only a summary that has changed.
    /// </summary>
    public static (string? Commit, bool InFolder) Declined(IRepository repository, Address plan, SpendingLimit? spending, TimeProvider time, ISourceControl? sourceControl = null)
    {
        var log = new PlanLog(repository.MainRootFolder, plan);
        string? commit = null;
        var inFolder = false;
        log.Append(time, state =>
        {
            if (state is not { Declined: not null, Branch: { } branch, Document: { } document } || !repository.BranchExists(branch))
            {
                return null;
            }

            var at = repository.ResolveBranch(branch);
            var written = repository.ReadFileAt(at, document);

            // A plan declined after its last gate landed has its summary already, in the repository's branch.
            if (written is not null && Plans.Read(plan, written).LastGate is { } last && state.Landed.Any(landed => landed.Gate == last.Letter))
            {
                return null;
            }

            var path = PlanSummary.PathOf(plan);
            var text = Text(repository, log, state, written, spending ?? new SpendingLimit(repository.MainRootFolder, time, sourceControl: sourceControl));
            if (repository.ReadFileAt(at, path) == text)
            {
                commit = at;
            }
            else if (repository.CheckedOutBranch() == branch)
            {
                File.WriteAllText(Path.Combine(log.Directory, PlanSummary.FileName), text);
                inFolder = true;
            }
            else
            {
                commit = PlanLandings.Written(repository, plan, at, path, text, Message(plan, written));
                repository.AdvanceBranch(branch, commit, at);
            }

            return null;
        });
        return (commit, inFolder);
    }

    /// <summary>The message of the commit of a plan's summary: its line is the first heading of the plan's document, where there is one.</summary>
    internal static CommitMessage Message(Address plan, string? document) =>
        CommitLines.Message(CommitKind.Summary, $"{PlanView.TitleOf(document ?? "")}\n{plan}") with { Plan = plan };
}
