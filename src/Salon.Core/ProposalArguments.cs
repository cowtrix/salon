using System.Text.Json;
using System.Text.Json.Serialization;

namespace Salon.Core;

/// <summary>
/// What a proposer gave <c>propose_task</c>: a property for each argument of the tool, null where it was left out. It
/// reaches the room as one JSON value.
/// </summary>
public sealed record ProposalArguments
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };

    // A log of calls shows the values in the order of these properties.
    public string? Name { get; init; }
    public string? Description { get; init; }
    public string? Workflow { get; init; }
    public string? Budget { get; init; }
    public string? Why { get; init; }

    /// <summary>The paths and patterns the task must change, a line each.</summary>
    public string? Writes { get; init; }

    public string? Steps { get; init; }
    public string? Loops { get; init; }
    public string? Builds { get; init; }
    public string? Rewrites { get; init; }
    public string? StepModels { get; init; }
    public string? Reshapes { get; init; }
    public string? After { get; init; }
    public string? Rights { get; init; }
    public string? Mends { get; init; }

    public string ToJson() => JsonSerializer.Serialize(this, Options);

    /// <summary>The record that a call holds; null where the call is not one such record.</summary>
    public static ProposalArguments? Read(IReadOnlyList<string> select)
    {
        if (select is not [{ } given])
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<ProposalArguments>(given, Options);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// A call's arguments as values alone, for a log of calls and an eval's evidence: those of <c>propose_task</c> out of
    /// their record, and those of any other call as given.
    /// </summary>
    public static IReadOnlyList<string> Values(string tool, IReadOnlyList<string> select)
    {
        if (tool != Desk.ProposeTask || Read(select) is not { } given)
        {
            return select;
        }

        var values = JsonSerializer.SerializeToElement(given with { Budget = given.Budget ?? "0" }, Options)
            .EnumerateObject()
            .Select(p => p.Value.GetString() is { } value && !string.IsNullOrWhiteSpace(value) ? value : "")
            .ToList();
        return values[..(values.FindLastIndex(v => v.Length > 0) + 1)];
    }
}
