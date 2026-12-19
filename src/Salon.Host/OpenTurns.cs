using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;

namespace Salon.Host;

/// <summary>
/// Which agents have a turn open, as the page and <c>salon status</c> both tell it: a turn their conversation has
/// started and not finished, whether or not a process still gives it.
/// </summary>
public static class OpenTurns
{
    /// <summary>Whether a plan has an owner, which may be taking a turn.</summary>
    public static bool Owned(PlanView plan) => !(plan.Landed || plan.Declined || plan.Unapproved);

    /// <summary>The node ids of the agents taking a turn, a plan's owner by its plan's: what <see cref="WorldView.PausingOverTurns"/> takes.</summary>
    /// <param name="desks">Each Desk's conversation, by its repository's key.</param>
    /// <param name="owners">Each owner's conversation, by its plan's node id.</param>
    /// <param name="specialists">The node ids of the Specialists with a turn open.</param>
    public static IReadOnlySet<string> Of(
        IEnumerable<KeyValuePair<string, ConversationState>> desks, IEnumerable<KeyValuePair<string, ConversationState>> owners,
        IEnumerable<string> specialists) =>
        desks.Where(d => d.Value.OpenTurn is not null).Select(d => WorldView.DeskNodeId(d.Key))
            .Concat(owners.Where(o => o.Value.OpenTurn is not null).Select(o => o.Key))
            .Concat(specialists)
            .ToHashSet(StringComparer.Ordinal);

    /// <summary>One repository's world with its open turns read now, for a reader that keeps no conversations. Writes nothing.</summary>
    /// <exception cref="Exception">A conversation or the list of Specialists cannot be read.</exception>
    public static IReadOnlyList<WorldNode> Marked(
        IReadOnlyList<WorldNode> nodes, string dataFolder, string key, IRepository repository, IEnumerable<RepositoryPlan> plans)
    {
        var desks = new Dictionary<string, ConversationState> { [key] = ConversationHost.Read(DeskRoom.Folder(dataFolder, key)) };
        var owners = plans
            .Where(p => Owned(p.Plan))
            .Select(p => KeyValuePair.Create(WorldView.PlanNodeId(key, p.Plan.Address), ConversationHost.Read(OwnerRoom.Folder(dataFolder, key, p.Plan.Address))))
            .ToList();
        // A Specialist's node is not among the tasks' world, and its turn counts only where it is.
        var specialists = new SpecialistActivations(dataFolder).Look(repository)
            .Where(s => ConversationHost.Read(SpecialistRoom.Folder(dataFolder, key, s.Name)).OpenTurn is not null)
            .Select(s => WorldView.SpecialistNode(key, new SpecialistPicture(s.Name, SpecialistPhase.Active) { Turning = true }))
            .ToList();
        return WorldView.PausingOverTurns([.. nodes, .. specialists], Of(desks, owners, specialists.Select(s => s.Id)));
    }
}
