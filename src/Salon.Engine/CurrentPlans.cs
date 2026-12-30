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
    public static CurrentPlansRead Read(string checkout, Func<IRepository> repository) => Read(checkout, checkout, repository, []);

    /// <summary>The same for a task's worktree, which has no logs and whose documents of the plans it writes are the current ones.</summary>
    /// <param name="checkout">The folder whose plans' documents are read.</param>
    /// <param name="records">The folder whose plans' logs are read.</param>
    /// <param name="own">The plans read from <paramref name="checkout"/> whatever their logs say, and never counted as unread.</param>
    public static CurrentPlansRead Read(string checkout, string records, Func<IRepository> repository, IReadOnlyList<Address> own)
    {
        var plans = PlanFiles.Texts(checkout)
            .Select(file => Of(file.Path, Plans.AddressOf(System.IO.Path.GetFileName(file.Path))!.Value, file.Text, null))
            .ToList();
        var unread = new List<UnreadPlan>();
        var runs = Path.Combine(records, PlanRuns.Folder);
        foreach (var name in Directory.Exists(runs) ? Directory.GetDirectories(runs).Select(Path.GetFileName).Order(StringComparer.Ordinal) : Enumerable.Empty<string?>())
        {
            if (Addresses.Parse(name!) is not { Kind: Addresses.Plan } plan)
            {
                continue;
            }

            try
            {
                var state = new PlanLog(records, plan).State();
                if (!state.Approved)
                {
                    continue;
                }

                // Said of the checkout's copy too, which stands where the plan has ended or its branch cannot be read.
                plans = [.. plans.Select(p => p.Document.Address == plan ? p with { Document = Logged(p.Document, state) } : p)];
                if (own.Contains(plan) || state is not { Branch: { } branch, Document: { } document } || PlanSideBySide.Ended(state))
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
                if (!own.Contains(plan))
                {
                    unread.Add(new(plan, e.Message));
                }
            }
        }

        // A file a Does: line names has no address, so it is the checkout's even for a plan read from its branch.
        plans = [.. plans.Select(p => p with { Document = PlanFiles.WithNamed(checkout, p.Document) })];
        return new(
            [.. plans.OrderBy(p => p.Document.Address.Prefix, StringComparer.Ordinal).ThenBy(p => p.Document.Address.Number).ThenBy(p => p.Path, StringComparer.Ordinal)],
            unread);
    }

    /// <summary>
    /// <see cref="PlanProgress"/> of the plans as they now are, or null. Where they cannot be read, that is told, so
    /// that the turn goes on.
    /// </summary>
    /// <param name="own">The plan not to tell of: an owner's own; null for every other agent.</param>
    internal static string? Progress(string checkout, Func<IRepository> repository, Address? own)
    {
        try
        {
            var read = Read(checkout, repository);
            return PlanProgress.Told(read.OnBranches, [.. read.Unread.Select(unread => (unread.Plan, unread.Why))], own);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or SourceControlException or GitException or SalonSetupException)
        {
            return PlanProgress.Unreadable(e.Message);
        }
    }

    /// <summary>
    /// Plans read from a folder, each marked approved, and declined, where the logs under <paramref name="root"/>
    /// record it. One whose log cannot be read is left unmarked.
    /// </summary>
    public static IReadOnlyList<PlanDocument> Marked(string root, IReadOnlyList<PlanDocument> plans) =>
        [.. plans.Select(plan => ApprovedState(root, plan.Address) is { } state ? Logged(plan, state) : plan)];

    private static PlanState? ApprovedState(string root, Address plan)
    {
        try
        {
            return new PlanLog(root, plan).State() is { Approved: true } state ? state : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    // A declined approved plan's document stays where it was, so the log alone tells of it.
    private static PlanDocument Logged(PlanDocument document, PlanState state) =>
        document with { Approved = true, Declined = document.Declined || state.Declined is not null, DeclinedRun = state.Declined is null ? null : state };

    private static CurrentPlan Of(string path, Address plan, string text, PlanState? state) =>
        new(path, text, Plans.Read(plan, text) with { Approved = state is not null, Finished = PlanFiles.IsFinished(path), Declined = PlanFiles.IsDeclined(path) }, state);
}
