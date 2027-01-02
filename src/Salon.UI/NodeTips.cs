using System.Globalization;
using Salon.Core;

namespace Salon.UI;

/// <summary>The tips of a node: its address or name, with a row for each fact the page knows of it.</summary>
public static class NodeTips
{
    /// <summary>
    /// Null where nothing but the name is known. <paramref name="after"/> names what the node comes after and is not
    /// done, <paramref name="joined"/> what a proxy's other end is, and <paramref name="tasks"/> counts the tasks beneath it.
    /// <paramref name="named"/> gives the name a row of its own, for where the page may not show it whole.
    /// </summary>
    public static Tip? Of(WorldNode node, string? after = null, string? joined = null, int tasks = 0, bool named = false)
    {
        var title = node.Address is { Length: > 0 } address ? address : node.Label;
        if (title.Length == 0)
        {
            return null;
        }

        var rows = new List<TipRow>(Tip.MostRows);
        // The name of a thing with an address may begin with it, and the title has said it already.
        var name = node.Label.StartsWith(title + " ", StringComparison.Ordinal) ? node.Label[(title.Length + 1)..] : node.Label;
        if (named && name.Length > 0 && name != title)
        {
            rows.Add(new TipRow("Name", name));
        }

        // What holds it shares the state's row where there is one: the other facts may fill the rest of the tip.
        var pause = node.PausedBy ?? (node.OwnerPausedBy is { } owner ? $"owner paused: {owner}" : null);
        if (node.Kind != NodeKind.Repository && !WorldSession.Idle(node))
        {
            // Where the "Waits on" row gives the node's own cause, the state is its word alone. The words of checks
            // that wait their turn do not say that they do.
            var told = node.State == NodeState.Quiet && node.Wait?.Tells is { } tells && tells == node.Cause && tells != WaitCause.ChecksTurn;
            var said = told ? WorldSession.StateName(node) : WorldSession.StateWithCause(node);
            said = pause is null ? said : $"{said}, {pause}";
            rows.Add(new TipRow("State", WorldSession.SaysWaitingInside(node) ? $"{said}, {WorldSession.WaitingInside}" : said));
        }
        else if (pause is not null)
        {
            rows.Add(new TipRow("Pause", pause));
        }

        if (tasks > 0)
        {
            rows.Add(new TipRow("Tasks", tasks.ToString(CultureInfo.InvariantCulture)));
        }

        if (node.Tokens is > 0 and var tokens)
        {
            rows.Add(new TipRow("Tokens", Format.Tokens(tokens)));
        }

        var waits = string.Join("; ", new[] { WorldSession.BesideState(node), node.Wait?.Cause, after }.Concat(node.WaitsOnTasks).Where(w => !string.IsNullOrEmpty(w)));
        if (waits.Length > 0)
        {
            rows.Add(new TipRow("Waits on", waits));
        }

        if (node.Wait?.Resumes is { } resumes)
        {
            rows.Add(new TipRow("Resets", Format.TimeOfDay(resumes)));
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
