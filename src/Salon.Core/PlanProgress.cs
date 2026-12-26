using System.Text;

namespace Salon.Core;

/// <summary>
/// What a turn of a lasting agent is told of the running plans. A plan's ticks are made on its branch, so a
/// checkout's copy of its document can lag.
/// </summary>
public static class PlanProgress
{
    /// <summary>The most characters of the notice before the line that names the plans left out.</summary>
    public const int Limit = 4_000;

    /// <param name="plans">The approved plans that have not ended, each as its branch has it.</param>
    /// <param name="unread">Those that could not be read as their branches have them, each with why.</param>
    /// <param name="own">The plan not to tell of: an owner's, whose branch is its checkout; null for every other agent.</param>
    /// <returns>The notice, or null where there is no plan to tell of.</returns>
    public static string? Told(IReadOnlyList<PlanOnBranch> plans, IReadOnlyList<(Address Plan, string Why)> unread, Address? own)
    {
        var entries = plans.Select(plan => (Plan: plan.Document.Address, Line: Running(plan)))
            .Concat(unread.Select(u => (u.Plan, Line: $"- {u.Plan}: its progress is unknown, and the checkout's copy must not be taken for it. Why: {u.Why.ReplaceLineEndings(" ")}\n")))
            .Where(entry => entry.Plan != own)
            .ToList();
        if (entries.Count == 0)
        {
            return null;
        }

        var told = new StringBuilder("## Running plans\n\n")
            .Append("Each approved plan that has not ended, as its branch has it now. The checkout's copy of a plan's document may lag. ")
            .Append($"`{BranchTools.Read}` with the plan's address reads the current one.\n\n");
        var left = new List<Address>();
        foreach (var (plan, line) in entries)
        {
            if (told.Length + line.Length <= Limit)
            {
                told.Append(line);
            }
            else
            {
                left.Add(plan);
            }
        }

        if (left.Count > 0)
        {
            told.Append($"\nLeft out for length: {string.Join(", ", left)}. Do not take the checkout's copy for their progress.\n");
        }

        return told.ToString().TrimEnd();
    }

    /// <summary>What is told in place of the notice where the plans cannot be read at all.</summary>
    public static string Unreadable(string why) =>
        $"The running plans could not be read, so do not take the checkout's copy of a plan's document for its progress: {why.ReplaceLineEndings(" ")}";

    private static string Running(PlanOnBranch plan)
    {
        var ticked = HumanSteps.Ticked(plan.Document, plan.State).Steps.Where(step => step.Ticked).Select(step => step.Letter);
        var underWay = plan.State.Tasks.Where(task => task is { Merged: null, Dropped: false, Discarded: false })
            .SelectMany(task => task.Steps).Distinct();
        return $"- {plan.Document.Address}, branch `{plan.State.Branch}`. Ticked: {Letters(ticked)}. Under way: {Letters(underWay)}.\n";
    }

    private static string Letters(IEnumerable<string> letters) =>
        string.Join(", ", letters) is { Length: > 0 } said ? said : "none";
}
