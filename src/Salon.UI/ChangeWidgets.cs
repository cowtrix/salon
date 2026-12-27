using Salon.Core;

namespace Salon.UI;

/// <summary>The items of a plan's changes in the conversation with its owner: the waiting one and every past one.</summary>
public static class ChangeWidgets
{
    public static string Id(int number) => $"change-{number}";

    /// <summary>
    /// <paramref name="rowOf"/> finds the message of the turn in which the owner asked; an item without one has a row of its own.
    /// </summary>
    public static IEnumerable<ConversationItem> Items(string repository, PlanView plan, Func<long, string?>? rowOf = null)
    {
        foreach (var past in plan.PastChanges)
        {
            var state = past.Outcome switch
            {
                ChangeOutcomeKind.Approved => ChangeState.Approved,
                ChangeOutcomeKind.Declined => ChangeState.Declined,
                ChangeOutcomeKind.TakenBack => ChangeState.TakenBack,
                _ => ChangeState.Replaced,
            };
            yield return Item(new ChangeWidget("Owner", past.Put, repository, plan.Address, past.Number, state)
            {
                Reason = past.Reason.Length > 0 ? past.Reason : null,
                ReplacedBy = past.ReplacedBy,
            }, past.Ask);
        }

        if (plan.Change is { } change)
        {
            yield return Item(new ChangeWidget("Owner", change.Put, repository, plan.Address, change.Number, ChangeState.Open)
            {
                Why = change.Why,
                Difference = change.Difference,
                Refusals = change.Refusals,
                Budget = change.Budget,
            }, change.Ask);
        }

        ConversationItem Item(ChangeWidget widget, long ask)
        {
            var row = ask > 0 ? rowOf?.Invoke(ask) : null;
            return new ConversationItem(Id(widget.Number), Widget: widget) { Row = row, Belongs = row is null ? $"Change {widget.Number} of {widget.Plan}" : null };
        }
    }
}
