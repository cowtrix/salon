using Salon.Core;
using Salon.Engine;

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
    /// <exception cref="IOException">A conversation cannot be read, or <see cref="UnauthorizedAccessException"/>.</exception>
    public static IReadOnlyList<WorldNode> Marked(
        IReadOnlyList<WorldNode> nodes, string dataFolder, string key, IEnumerable<RepositoryPlan> plans)
    {
        var desks = new Dictionary<string, ConversationState> { [key] = ConversationHost.Read(DeskRoom.Folder(dataFolder, key)) };
        var owners = plans
            .Where(p => Owned(p.Plan))
            .Select(p => KeyValuePair.Create(WorldView.PlanNodeId(key, p.Plan.Address), ConversationHost.Read(OwnerRoom.Folder(dataFolder, key, p.Plan.Address))))
            .ToList();
        // A Specialist's node is not among the tasks' world, and its turn counts only where it is.
        var specialists = SpecialistRoom.Folders(dataFolder, key)
            .Where(folder => ConversationHost.Read(folder).OpenTurn is not null)
            .Select(folder => WorldView.SpecialistNode(key, new SpecialistPicture(Path.GetFileName(folder), SpecialistPhase.Active) { Turning = true }))
            .ToList();
        return WorldView.PausingOverTurns([.. nodes, .. specialists], Of(desks, owners, specialists.Select(s => s.Id)));
    }
}
