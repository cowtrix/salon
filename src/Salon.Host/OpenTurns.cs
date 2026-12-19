using Salon.Core;
using Salon.Engine;

namespace Salon.Host;

/// <summary>
/// Which agents are taking a turn that a pause waits for, as the page and <c>salon status</c> both tell it: a turn
/// their conversation has started and not finished, and that a process still gives
/// (<see cref="ConversationHost.Abandoned"/>).
/// </summary>
public static class OpenTurns
{
    /// <summary>Whether a plan has an owner, which may be taking a turn.</summary>
    public static bool Owned(PlanView plan) => !(plan.Landed || plan.Declined || plan.Unapproved);

    /// <summary>The node ids of the agents taking a turn, a plan's owner by its plan's: what <see cref="WorldView.PausingOverTurns"/> takes.</summary>
    /// <param name="desks">Each Desk's conversation, by its repository's key.</param>
    /// <param name="owners">Each owner's conversation, by its plan's node id.</param>
    /// <param name="specialists">The node ids of the Specialists with a turn that a process gives.</param>
    /// <param name="abandoned">The node ids of the Desks and owners whose open turn no process gives.</param>
    public static IReadOnlySet<string> Of(
        IEnumerable<KeyValuePair<string, ConversationState>> desks, IEnumerable<KeyValuePair<string, ConversationState>> owners,
        IEnumerable<string> specialists, IReadOnlySet<string> abandoned) =>
        desks.Where(d => d.Value.OpenTurn is not null).Select(d => WorldView.DeskNodeId(d.Key))
            .Concat(owners.Where(o => o.Value.OpenTurn is not null).Select(o => o.Key))
            .Where(id => !abandoned.Contains(id))
            .Concat(specialists)
            .ToHashSet(StringComparer.Ordinal);

    /// <summary>One repository's world with its open turns read now, for a reader that keeps no conversations. Writes nothing.</summary>
    /// <exception cref="IOException">A conversation cannot be read, or <see cref="UnauthorizedAccessException"/>.</exception>
    public static IReadOnlyList<WorldNode> Marked(
        IReadOnlyList<WorldNode> nodes, string dataFolder, string key, IEnumerable<RepositoryPlan> plans)
    {
        var abandoned = new HashSet<string>(StringComparer.Ordinal);
        ConversationState Read(string id, string folder)
        {
            var state = ConversationHost.Read(folder);
            if (ConversationHost.Abandoned(folder, state))
            {
                abandoned.Add(id);
            }

            return state;
        }

        var desks = new Dictionary<string, ConversationState> { [key] = Read(WorldView.DeskNodeId(key), DeskRoom.Folder(dataFolder, key)) };
        var owners = plans
            .Where(p => Owned(p.Plan))
            .Select(p => (Id: WorldView.PlanNodeId(key, p.Plan.Address), Folder: OwnerRoom.Folder(dataFolder, key, p.Plan.Address)))
            .Select(p => KeyValuePair.Create(p.Id, Read(p.Id, p.Folder)))
            .ToList();
        // A Specialist's node is not among the tasks' world, and its turn counts only where it is.
        var specialists = SpecialistRoom.Folders(dataFolder, key)
            .Where(folder => ConversationHost.Read(folder) is { OpenTurn: not null } state && !ConversationHost.Abandoned(folder, state))
            .Select(folder => WorldView.SpecialistNode(key, new SpecialistPicture(Path.GetFileName(folder), SpecialistPhase.Active) { Turning = true }))
            .ToList();
        return WorldView.PausingOverTurns([.. nodes, .. specialists], Of(desks, owners, specialists.Select(s => s.Id), abandoned));
    }
}
