using Salon.Core;

namespace Salon.UI;

/// <summary>A command of the bar: its name without the stroke, how it is written, and what it does.</summary>
public sealed record BarCommand(string Name, string Usage, string About);

/// <summary>What a line typed in the bar is: a command with what follows it, or else a message.</summary>
public sealed record BarLine(bool IsCommand, BarCommand? Command, string Name, string Argument);

/// <summary>
/// Something <see cref="Bar.Find"/> matched: a node of the world by its id, or an archived task, which is in
/// no world, by its repository and task id.
/// </summary>
public sealed record Found(string Label, string Kind, string Where, string? NodeId, string? Repository = null, string? TaskId = null)
{
    public bool Archived => NodeId is null;
}

/// <summary>What the text typed in the bar means. It touches no page and no feed.</summary>
public static class Bar
{
    public static class Names
    {
        public const string Find = "find";
        public const string Archive = "archive";
        public const string Unarchive = "unarchive";
        public const string View = "view";
        public const string Close = "close";
        public const string Handover = "handover";
        public const string Help = "help";
    }

    public static IReadOnlyList<BarCommand> Commands { get; } =
    [
        new(Names.Find, "/find <words>", "Find by name or address, archived too"),
        new(Names.Archive, "/archive", "Archive the selected task"),
        new(Names.Unarchive, "/unarchive <words>", "Unarchive a task"),
        new(Names.View, "/view <name>", "See salon another way: " + string.Join(", ", Skins.All.Select(s => s.Label.ToLowerInvariant()))),
        new(Names.Close, "/close", "Select nothing"),
        new(Names.Handover, "/handover <words>", "Hand over to a new session; the words say what to keep"),
        new(Names.Help, "/help", "List these commands"),
    ];

    /// <summary>
    /// The commands to list. <c>/handover</c> is one only where it can act on who is listening; typed elsewhere it is
    /// still known, and says why it cannot.
    /// </summary>
    public static IReadOnlyList<BarCommand> Listed(bool handover = false) =>
        [.. Commands.Where(c => handover || c.Name != Names.Handover)];

    /// <summary>The commands that can do something now, for offering unasked. The list of commands is not one of them.</summary>
    public static IReadOnlyList<BarCommand> Offered(bool task, bool selection, bool handover = false) =>
        [.. Listed(handover).Where(c => c.Name switch
        {
            Names.Archive => task,
            Names.Close => selection,
            Names.Help => false,
            _ => true,
        })];

    /// <summary>
    /// Text that begins with a stroke is a command, known or not: its name is what follows the stroke up to the
    /// first space, and its argument the rest. Anything else is a message, given back trimmed as the argument.
    /// </summary>
    public static BarLine Parse(string? text)
    {
        var line = (text ?? "").Trim();
        if (!line.StartsWith('/'))
        {
            return new BarLine(false, null, "", line);
        }

        var space = line.IndexOf(' ', StringComparison.Ordinal);
        var name = (space < 0 ? line[1..] : line[1..space]).ToLowerInvariant();
        var argument = space < 0 ? "" : line[(space + 1)..].Trim();
        return new BarLine(true, Commands.FirstOrDefault(c => c.Name == name), name, argument);
    }

    /// <summary>The commands whose names begin with what has been typed of one. None for a message.</summary>
    public static IReadOnlyList<BarCommand> Matching(string? text, bool handover = false) =>
        Parse(text) is { IsCommand: true, Name: var name } ? [.. Listed(handover).Where(c => c.Name.StartsWith(name, StringComparison.Ordinal))] : [];

    /// <summary>
    /// The nodes of the world, then the archived tasks, whose label, address, id or, for a task, what was asked
    /// for holds every word, whatever its case. No words find nothing.
    /// </summary>
    public static IReadOnlyList<Found> Find(WorldView world, IEnumerable<TaskView> archived, string words, int limit = 12)
    {
        if (Wanted(words).Length == 0)
        {
            return [];
        }

        var nodes = Nodes(world.Nodes, words)
            .Select(n => new Found(n.Label.Length > 0 ? n.Label : n.Id, WorldSession.KindName(n.Kind), n.Repository ?? "", n.Id));
        // A common word must not fill the list with nodes and hide every archived task that matches.
        var shelved = Archived(archived, words).Take(limit).ToList();
        return [.. nodes.Take(limit - Math.Min(shelved.Count, limit / 4)).Concat(shelved).Take(limit)];
    }

    /// <summary>The nodes whose label, address, id, heading or what was asked holds every word. No words give them all.</summary>
    public static IEnumerable<WorldNode> Nodes(IEnumerable<WorldNode> nodes, string words)
    {
        var wanted = Wanted(words);
        return nodes.Where(n => Holds(wanted, n.Label, n.Address, n.Id, n.Asked, n.Heading));
    }

    /// <summary>
    /// The archived tasks whose name, description, id or address holds every word. No words give them all. An ended
    /// task's description is searched only as far as its list view keeps it.
    /// </summary>
    public static IEnumerable<Found> Archived(IEnumerable<TaskView> archived, string words)
    {
        var wanted = Wanted(words);
        return archived
            .Where(t => Holds(wanted, t.Name, t.Description, t.TaskId, t.Address))
            .Select(t => new Found(Format.Cut(Format.Title(t), 80), "Archived task", t.Repository, null, t.Repository, t.TaskId));
    }

    /// <summary>The words looked for. An address is looked for as it is written, whatever zeroes it was typed with.</summary>
    private static string[] Wanted(string words) =>
        [.. words.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(word => Addresses.Parse(word.ToUpperInvariant()) is { } address ? address.ToString() : word)];

    private static bool Holds(string[] words, params string?[] texts) =>
        words.All(word => texts.Any(text => text is not null && text.Contains(word, StringComparison.OrdinalIgnoreCase)));
}
