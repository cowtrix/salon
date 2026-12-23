namespace Salon.Core;

/// <summary>The neutral reasoning efforts a model entry or a task's stepModels may name. Each adapter maps them to its own.</summary>
public static class Effort
{
    public static IReadOnlyList<string> All { get; } = ["low", "medium", "high", "xhigh", "max"];

    public static bool IsKnown(string? effort) => effort is not null && All.Contains(effort);

    /// <summary>The values joined for a message: "low, medium, high, xhigh or max".</summary>
    public static string Listed => string.Join(", ", All.Take(All.Count - 1)) + " or " + All[^1];

    /// <summary>Splits a stepModels value at its last ':' into a model name and an effort, null where it has none.</summary>
    public static (string Name, string? Effort) Split(string value)
    {
        var colon = value.LastIndexOf(':');
        return colon < 0 ? (value, null) : (value[..colon], value[(colon + 1)..]);
    }
}
