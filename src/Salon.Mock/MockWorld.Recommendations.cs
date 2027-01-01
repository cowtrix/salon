using Salon.Core;
using Salon.UI;

namespace Salon.Mock;

public sealed partial class MockWorld
{
    private const string RecommendingCheckout = "made-up";
    private readonly List<(string Repository, string? Specialist, RecommendationMade Made)> _recommended = [];

    /// <summary>The Desk, or the Specialist of that name, recommended approving a thing when it held for <paramref name="holdsFor"/>.</summary>
    internal void Recommends(string repository, string? specialist, string target, string holdsFor, string reason)
    {
        var at = _repositories.FindIndex(r => r.Key == repository);
        _repositories[at] = _repositories[at] with { Checkout = RecommendingCheckout };
        _recommended.Add((repository, specialist, new RecommendationMade { Target = target, HoldsFor = holdsFor, Reason = reason, Checkout = RecommendingCheckout }));
        Changed?.Invoke();
    }

    public IReadOnlyList<ShownRecommendation> Recommendations(string repository, string target)
    {
        lock (_gate)
        {
            var open = _said.Where(c => c.Key.StartsWith($"{repository}/", StringComparison.Ordinal))
                .SelectMany(c => c.Value)
                .Select(item => item.Widget)
                .OfType<ProposalWidget>()
                .Where(p => p is { State: Salon.UI.ProposalState.Open, Address: not null })
                .Select(p => new Salon.Core.Proposal(new TaskProposed { Id = p.Address!, Name = p.Name, Description = p.Description, Workflow = p.Workflow }, null));
            List<(string? Specialist, ConversationState Log)> logs =
            [
                .. _recommended.Where(r => r.Repository == repository)
                    .GroupBy(r => r.Specialist)
                    .Select(g => (g.Key, ConversationState.Initial with { Recommendations = [.. g.Select(r => r.Made)] })),
                (null, ConversationState.Initial with { Proposals = [.. open] }),
            ];
            // The mock's live views carry no address, as a server's do, so a toolbar asks by the task's id.
            var codes = _tasks.Where(t => t.Repository == repository).ToDictionary(t => t.TaskId, t => t.Shortcode);
            var tasks = _shown.Tasks.Where(t => t.Repository == repository).Select(t => t with { Address = codes.GetValueOrDefault(t.TaskId) }).ToList();
            var plans = _shown.Plans.Where(p => p.Repository == repository).Select(p => p.Plan);
            return ShownRecommendations.Of(
                tasks.FirstOrDefault(t => t.TaskId == target)?.Address ?? target,
                _repositories.FirstOrDefault(r => r.Key == repository)?.Checkout,
                logs,
                tasks,
                plans,
                _ => true);
        }
    }
}
