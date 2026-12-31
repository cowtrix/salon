using Salon.Core;

namespace Salon.UI;

/// <summary>The offers a Desk made of the toolbar's Approve and Complete step, as items of its conversation.</summary>
public static class OfferWidgets
{
    /// <summary>
    /// The items of a repository's Desk for its offers. All of each is read from what the Desk's conversation recorded and
    /// from its plan as it stands, so that an ended offer is still ended after a restart.
    /// </summary>
    public static IReadOnlyList<ConversationItem> Items(string repository, IEnumerable<RepositoryPlan> plans, ConversationState desk)
    {
        var listed = plans.Where(p => p.Repository == repository).ToList();
        var items = new List<ConversationItem>();
        foreach (var (key, passed) in desk.PassedAt.OrderBy(p => p.Value.Seq))
        {
            if (PassedOffer.Read(key) is not { } offer)
            {
                continue;
            }

            var note = desk.PassedWith.GetValueOrDefault(key);
            var address = $"{offer.Plan}{offer.Letter}";
            var widget = new OfferWidget(
                "Desk",
                passed.At,
                note?.Title is { Length: > 0 } title ? title : offer.Commit is null ? $"Complete step {address}" : $"Approve the landing at {address}",
                desk.Passed.GetValueOrDefault(key) ?? "",
                repository,
                offer,
                note?.Suggestion,
                Became(listed.FirstOrDefault(p => p.Plan.Address == offer.Plan)?.Plan, offer));
            var row = passed.Turn is { } turn ? desk.RowOf(turn) : null;
            items.Add(new ConversationItem(key, Widget: widget)
            {
                Row = row is null ? null : $"m{row.Seq}",
                Belongs = row is null ? $"Offer on {address}" : null,
            });
        }

        return items;
    }

    /// <summary>What an offer's ended line says; null while its matter stands.</summary>
    private static string? Became(PlanView? plan, PassedOffer offer) => plan is null ? "Plan not listed" : Escalations.Offered(plan, offer) switch
    {
        OfferState.Stands => null,
        OfferState.Landed => "Landed",
        OfferState.AnotherLandingWaits => "Another landing waits",
        OfferState.SentBack => "Landing sent back",
        OfferState.StepDone => "Step completed",
        OfferState.StepFailed => "Step failed since",
        OfferState.StepDropped => "Step dropped",
        OfferState.PlanDeclined => "Plan declined",
        _ => "No longer waiting",
    };
}
