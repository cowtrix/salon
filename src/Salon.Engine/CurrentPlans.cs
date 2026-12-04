using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>A plan's document where it is current.</summary>
/// <param name="Path">From the top of the repository, with forward slashes.</param>
/// <param name="State">The plan's state, where it is approved, has not ended and its document is its branch's; null where the document is the checkout's.</param>
public sealed record CurrentPlan(string Path, string Text, PlanDocument Document, PlanState? State);

/// <summary>A plan whose log, branch or document there could not be read, so that whether the checkout's copy is current is not known.</summary>
public sealed record UnreadPlan(Address Plan, string Why);

/// <summary>The plans of a repository that have an address, in the order of their numbers.</summary>
/// <param name="Unread">Each of these stands in <paramref name="Plans"/> as the checkout has it, where the checkout has it.</param>
public sealed record CurrentPlansRead(IReadOnlyList<CurrentPlan> Plans, IReadOnlyList<UnreadPlan> Unread)
{
    public IReadOnlyList<PlanDocument> Documents => [.. Plans.Select(p => p.Document)];

    /// <summary>The approved plans that have not ended, each as its branch has it.</summary>
    public IReadOnlyList<PlanOnBranch> OnBranches => [.. Plans.Where(p => p.State is not null).Select(p => new PlanOnBranch(p.Document, p.State!))];

    /// <summary>What a judgement of <paramref name="plan"/> is refused for since a plan it needs is among those unread.</summary>
    /// <param name="plans">The documents the plan is judged among.</param>
    public IEnumerable<string> Refusals(Address plan, IReadOnlyList<PlanDocument> plans)
    {
        var needed = PlanRuns.Needed(plan, plans);
        return Unread.Where(unread => unread.Plan != plan && needed.Contains(unread.Plan))
            .Select(unread => $"{unread.Plan}, which this plan needs, cannot be read as its branch has it: {unread.Why}");
    }
}

/// <summary>
/// The one reader of plans where they are current: an approved plan that has not ended from its branch, and every
/// other from a checkout.
/// </summary>
public static class CurrentPlans
{
    /// <param name="checkout">The folder whose plans' documents and logs are read.</param>
    /// <param name="repository">Asked for only where a log there is of an approved plan that has not ended.</param>
    public static CurrentPlansRead Read(string checkout, Func<IRepository> repository)
    {
        var plans = PlanFiles.Texts(checkout)
            .Select(file => Of($"{Plans.Folder}/{file.Name}", Plans.AddressOf(file.Name)!.Value, file.Text, null))
            .ToList();
        var unread = new List<UnreadPlan>();
        var runs = Path.Combine(checkout, PlanRuns.Folder);
        foreach (var name in Directory.Exists(runs) ? Directory.GetDirectories(runs).Select(Path.GetFileName).Order(StringComparer.Ordinal) : Enumerable.Empty<string?>())
        {
            if (Addresses.Parse(name!) is not { Kind: Addresses.Plan } plan)
            {
                continue;
            }

            try
            {
                var state = new PlanLog(checkout, plan).State();
                if (state is not { Approved: true, Branch: { } branch, Document: { } document } || PlanSideBySide.Ended(state))
                {
                    continue;
                }

                var opened = repository();
                if (opened.ReadFileAt(opened.ResolveBranch(branch), document) is not { } text)
                {
                    unread.Add(new(plan, $"{document} is not on {branch}."));
                    continue;
                }

                plans.RemoveAll(other => other.Document.Address == plan);
                plans.Add(Of(document, plan, text.TrimStart('﻿'), state));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or SourceControlException or GitException)
            {
                unread.Add(new(plan, e.Message));
            }
        }

        return new(
            [.. plans.OrderBy(p => p.Document.Address.Prefix, StringComparer.Ordinal).ThenBy(p => p.Document.Address.Number).ThenBy(p => p.Path, StringComparer.Ordinal)],
            unread);
    }

    private static CurrentPlan Of(string path, Address plan, string text, PlanState? state) => new(path, text, Plans.Read(plan, text), state);
}
