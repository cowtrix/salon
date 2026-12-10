using System.Globalization;
using Salon.Core;

namespace Salon.UI;

/// <summary>The tips of a node: its address or name, with a row for each fact the page knows of it.</summary>
public static class NodeTips
{
    /// <summary>
    /// Null where nothing but the name is known. <paramref name="after"/> names what the node comes after and is not
    /// done, <paramref name="joined"/> what a proxy's other end is, and <paramref name="tasks"/> counts the tasks beneath it.
    /// </summary>
    public static Tip? Of(WorldNode node, string? after = null, string? joined = null, int tasks = 0)
    {
        var title = node.Address is { Length: > 0 } address ? address : node.Label;
        if (title.Length == 0)
        {
            return null;
        }

        var rows = new List<TipRow>(Tip.MostRows);
        if (node.Kind != NodeKind.Repository && !WorldSession.Idle(node))
        {
            var state = WorldSession.StateName(node);
            rows.Add(new TipRow("State", node.WaitsInside ? $"{state}, {WorldSession.WaitingInside}" : state));
        }

        if (tasks > 0)
        {
            rows.Add(new TipRow("Tasks", tasks.ToString(CultureInfo.InvariantCulture)));
        }

        if (node.Tokens is > 0 and var tokens)
        {
            rows.Add(new TipRow("Tokens", Format.Tokens(tokens)));
        }

        var waits = string.Join("; ", new[] { node.WaitingFor, after }.Where(w => !string.IsNullOrEmpty(w)));
        if (waits.Length > 0)
        {
            rows.Add(new TipRow("Waits on", waits));
        }

        if (!string.IsNullOrEmpty(joined))
        {
            rows.Add(new TipRow("Joined to", joined));
        }

        return rows.Count == 0 ? null : Tip.Titled(title, [.. rows]);
    }

    /// <summary>The names of what the node comes after and is not done, or null where it comes after nothing of the kind.</summary>
    public static string? After(WorldView world, WorldNode node) =>
        world.NotDoneBefore(node.Id) is { Count: > 0 } before ? string.Join(", ", before.Select(Name).Distinct()) : null;

    /// <summary>The address of a node, else its label.</summary>
    public static string Name(WorldNode node) => node.Address is { Length: > 0 } address ? address : node.Label;
}
