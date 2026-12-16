using Salon.Core;

namespace Salon.UI;

/// <summary>What waits on the human with agents other than the one the bar is pointed at: the first of them, and how many items in all.</summary>
public sealed record OthersWaiting(WorldNode First, int Total)
{
    /// <summary>Null where no other agent has an open item. Items stay in the conversation of the agent that put them.</summary>
    public static OthersWaiting? Of(IWorldFeed feed, string? listener)
    {
        WorldNode? first = null;
        var total = 0;
        foreach (var node in feed.World.Nodes.Where(n => n.MayBeTalkedTo && n.Id != listener))
        {
            var open = feed.Conversation(node.Id)?.OpenWidgets.Count() ?? 0;
            if (open > 0)
            {
                first ??= node;
                total += open;
            }
        }

        return first is null ? null : new OthersWaiting(first, total);
    }
}
