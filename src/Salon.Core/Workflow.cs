using System.Text.Json.Serialization;

namespace Salon.Core;

public enum StepKind
{
    Author,
    Verify,
    Check,
    HumanGate,
}

public sealed record Step
{
    public required string Id { get; init; }
    public required StepKind Kind { get; init; }
    public string Role { get; init; } = "";

    /// <summary>A role level resolved through <see cref="SalonConfig.Models"/>, never a concrete model name.</summary>
    public string Model { get; init; } = "";

    public IReadOnlyList<string> Inputs { get; init; } = [];

    /// <summary>Glob patterns relative to the repository root. Empty means read-only.</summary>
    public IReadOnlyList<string> WriteScope { get; init; } = [];

    public IReadOnlyList<string> Verifies { get; init; } = [];

    /// <summary>Names of commands in <see cref="SalonConfig.Checks"/>. Used by Check steps.</summary>
    public IReadOnlyList<string> Checks { get; init; } = [];

    [JsonIgnore]
    public bool RunsOnProvider => Kind is StepKind.Author or StepKind.Verify;
}

/// <summary>When <see cref="From"/> fails, return to <see cref="BackTo"/>, at most <see cref="Limit"/> times per task.</summary>
public sealed record Loop(string From, string BackTo, int Limit);

public sealed record Workflow
{
    public required string Id { get; init; }
    public IReadOnlyList<Step> Steps { get; init; } = [];
    public IReadOnlyList<Loop> Loops { get; init; } = [];

    public Step? FindStep(string id) => Steps.FirstOrDefault(s => s.Id == id);

    public int IndexOf(string id)
    {
        for (var i = 0; i < Steps.Count; i++)
        {
            if (Steps[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }
}
