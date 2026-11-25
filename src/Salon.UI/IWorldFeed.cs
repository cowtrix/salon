using Salon.Core;

namespace Salon.UI;

/// <summary>One thing said. <see cref="Mine"/> marks what the person at the page said.</summary>
public sealed record WorldMessage(string From, string Text, DateTimeOffset At, bool Mine = false);

/// <summary>Everything said between the person and one node, or between the two ends of a link, oldest first.</summary>
public sealed record Conversation(IReadOnlyList<WorldMessage> Messages);

public sealed record DeskDetail(string Doing);

public sealed record BoardDetail(IReadOnlyList<WorldMessage> Messages);

/// <summary>
/// The picture of salon's state, and the detail of the things in it that are no part of a task. A task and its
/// parts are found in <see cref="ITaskFeed"/> by the repository, task and step their nodes name.
/// </summary>
public interface IWorldFeed
{
    /// <summary>A snapshot: it is replaced, never changed.</summary>
    WorldView World { get; }

    /// <summary>Set when what is shown is made up, saying so; the page shows it.</summary>
    string? Notice { get; }

    DeskDetail? Desk(string nodeId);

    BoardDetail? Board(string nodeId);

    /// <summary>By the id of a node that may be talked to, or of a link between two that talk. Null when there is none.</summary>
    Conversation? Conversation(string id);

    /// <summary>Raised on any thread after the world or a conversation changed.</summary>
    event Action? Changed;
}
