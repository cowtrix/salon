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
    public static IReadOnlyList<ConversationItem> Items(string repository, IEnumerable<RepositoryPlan> plans, Dictionary<string, EscalationWidget> seen, DateTimeOffset now)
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

            return [.. seen.Where(s => s.Value.Repository == repository).OrderBy(s => s.Value.At).ThenBy(s => s.Key, StringComparer.Ordinal).Select(s => new ConversationItem(s.Key, Widget: s.Value))];
        }
    }
}
