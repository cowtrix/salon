using Salon.Core;

namespace Salon.UI;

/// <summary>A plan's escalation that waits on the person, as the widget of the conversation of the agent that passed it up.</summary>
public static class EscalationWidgets
{
    /// <summary>What the page calls an escalation that its passer gave no title.</summary>
    public static string NameOf(PlanEscalationView escalation) => escalation.Title.Length > 0 ? escalation.Title : escalation.About switch
    {
        Escalations.Budget => "Budget used up",
        Escalations.Branch => "Branch",
        Escalations.Conflict => "Conflict",
        _ when Escalations.FailureKeyed(escalation.Key) => $"Step {escalation.Step} failed",
        _ => $"{(escalation.TaskId is null ? "Step" : "Task")} {escalation.About}",
    };

    /// <summary>The id of its item in a conversation.</summary>
    public static string ItemId(Address plan, string key) => $"escalation {plan} {key}";

    /// <summary>Only the Desk passes an escalation to the person, so the widget is from it.</summary>
    public static EscalationWidget Of(string repository, Address plan, PlanEscalationView escalation, DateTimeOffset at, EscalationState state = EscalationState.Open) => new(
        "Desk",
        at,
        NameOf(escalation),
        escalation.Text,
        escalation.Passes.LastOrDefault() ?? "The Desk passed it up.",
        repository,
        plan,
        escalation.Key,
        escalation.TaskId,
        escalation.Step,
        escalation.Suggestion,
        state);

    /// <summary>
    /// The items of a repository's Desk for its plans' escalations that wait on the person. <paramref name="seen"/> holds
    /// each by item id as last drawn; one it holds that no longer waits is ended, and stays in the conversation.
    /// </summary>
    /// <remarks>
    /// Where <paramref name="desk"/> holds the Desk's pass-up of an escalation, its time is the pass-up's and its row is the last message of the
    /// turn that passed it up. Without one it keeps the time it was first seen and says what it belongs to, with
    /// <paramref name="referenceOf"/> naming a task by the reference the page shows.
    /// </remarks>
    public static IReadOnlyList<ConversationItem> Items(string repository, IEnumerable<RepositoryPlan> plans, Dictionary<string, EscalationWidget> seen, DateTimeOffset now,
        ConversationState? desk = null, Func<string, string>? referenceOf = null)
    {
        lock (seen)
        {
            var waiting = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (_, plan) in plans.Where(p => p.Repository == repository))
            {
                foreach (var escalation in plan.Escalations.Where(e => e.WaitsOnYou))
                {
                    var id = ItemId(plan.Address, escalation.Key);
                    waiting.Add(id);
                    seen[id] = Of(repository, plan.Address, escalation, seen.TryGetValue(id, out var before) ? before.At : now);
                }
            }

            foreach (var (id, widget) in seen.Where(s => s.Value.Open && !waiting.Contains(s.Key) && s.Value.Repository == repository).ToList())
            {
                seen[id] = widget with { State = EscalationState.Ended };
            }

            foreach (var (id, widget) in seen.Where(s => s.Value.Repository == repository).ToList())
            {
                if (desk?.PassedAt.GetValueOrDefault(Escalations.DeskKey(widget.Plan, widget.Key)) is { } passed)
                {
                    seen[id] = widget with { At = passed.At };
                }
            }

            return [.. seen.Where(s => s.Value.Repository == repository).OrderBy(s => s.Value.At).ThenBy(s => s.Key, StringComparer.Ordinal).Select(s => ItemOf(s.Key, s.Value, desk, referenceOf))];
        }
    }

    private static ConversationItem ItemOf(string id, EscalationWidget widget, ConversationState? desk, Func<string, string>? referenceOf)
    {
        var passed = desk?.PassedAt.GetValueOrDefault(Escalations.DeskKey(widget.Plan, widget.Key));
        if (passed?.Turn is { } turn && desk!.RowOf(turn) is { } row)
        {
            return new ConversationItem(id, Widget: widget) { Row = $"m{row.Seq}" };
        }

        if (desk is null)
        {
            return new ConversationItem(id, Widget: widget);
        }

        var of = widget.TaskId is { } task ? (referenceOf?.Invoke(task) ?? task) : widget.Step is { } step ? $"{widget.Plan}{step}" : widget.Plan.ToString();
        return new ConversationItem(id, Widget: widget) { Belongs = $"Escalation of {of}" };
    }
}
