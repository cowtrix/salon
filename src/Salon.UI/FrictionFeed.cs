using Salon.Core;

namespace Salon.UI;

/// <summary>A friction item, and what its task is called: its address, or its id where it has none.</summary>
public sealed record ShownFriction(FrictionItem Item, string Task);

/// <summary>A task whose friction is not known, its log or workflow not having been read, and why.</summary>
public sealed record UnreadTask(string TaskId, string Why);

/// <summary>Friction, newest first, and the tasks that are not in it.</summary>
public sealed record FrictionShown(IReadOnlyList<ShownFriction> Items, IReadOnlyList<UnreadTask> Unread);

/// <summary>The friction of the tasks on this machine. Where a host gives none, no friction is shown.</summary>
public interface IFrictionFeed
{
    /// <summary>The zone the items' times are shown in.</summary>
    TimeZoneInfo Zone { get; }

    /// <summary>The configuration that names the readers of checks and what each model weighs; null where it is not known.</summary>
    SalonConfig? Config(string repository);

    /// <summary>Raised on any thread once a configuration differs.</summary>
    event Action? Changed
    {
        add { }
        remove { }
    }

    /// <summary>The friction of every task of a repository; null where its tasks cannot be listed.</summary>
    FrictionShown? OfRepository(string repository);

    /// <summary>The friction of one task; null where it cannot be looked for.</summary>
    FrictionShown? OfTask(string repository, string taskId);
}

public static class FrictionPlace
{
    public const string Address = "friction";
}
