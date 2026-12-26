using System.Text.Json.Serialization;

namespace Salon.Core;

public enum StepKind
{
    Author,
    Verify,
    Check,
    HumanGate,
}

/// <summary>The values of a gate's <c>goesTo</c>.</summary>
public static class GateTo
{
    public const string User = "user";
    public const string Desk = "desk";
}

/// <summary>A right granted to a step. <c>web-read</c> takes <see cref="Hosts"/>, or <see cref="Any"/> for every host; <c>search</c> takes none.</summary>
public sealed record StepRight
{
    public required string Name { get; init; }

    /// <summary>The hosts the right reaches. Null where it has none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Hosts { get; init; }

    /// <summary>Every host, not a list. Written only when true.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Any { get; init; }
}

public sealed record Step
{
    public required string Id { get; init; }
    public required StepKind Kind { get; init; }

    /// <summary>The step of <see cref="StepLibrary"/> this one was taken from, when it was. Its kind and role are kept beside it as they were then.</summary>
    [JsonPropertyName("step")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Library { get; init; }

    public string Role { get; init; } = "";

    /// <summary>One word the page shows in place of <see cref="Role"/>. No agent is told it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Title { get; init; }

    /// <summary>A configured name. Built-in steps use it only when the project has no default for the role.</summary>
    public string Model { get; init; } = "";

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ModelFallback { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ModelChoice? Assignment { get; init; }

    [JsonIgnore]
    public string SelectedModel => Assignment?.Name ?? Model;

    public IReadOnlyList<string> Inputs { get; init; } = [];

    /// <summary>Glob patterns relative to the repository root. Empty means read-only.</summary>
    public IReadOnlyList<string> WriteScope { get; init; } = [];

    public IReadOnlyList<string> Verifies { get; init; } = [];

    /// <summary>Names of commands in <see cref="SalonConfig.Checks"/>. Used by Check steps.</summary>
    public IReadOnlyList<string> Checks { get; init; } = [];

    /// <summary>
    /// Who a HumanGate goes to: <see cref="GateTo.User"/> (what an absent value means) or <see cref="GateTo.Desk"/>,
    /// which gives the Desk that dispatched the task a turn when the task arrives. Kept as given, and only gates may name it.
    /// The Desk decides nothing: the gate waits on the user either way, and the last gate of a workflow is always the user's.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? GoesTo { get; init; }

    /// <summary>The named territories of <see cref="SalonConfig.Scopes"/> an assembled step's write scope was made from. Null where the scope was written as patterns.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Territories { get; init; }

    /// <summary>The rights the step is granted beyond its baseline, each with its parameters. Written only when set, so older files read as before.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<StepRight>? Rights { get; init; }

    /// <summary>Whether this is a gate that goes to the Desk.</summary>
    [JsonIgnore]
    public bool GoesToDesk => Kind == StepKind.HumanGate && GoesTo == GateTo.Desk;

    [JsonIgnore]
    public bool RunsOnProvider => Kind is StepKind.Author or StepKind.Verify;

    /// <summary>
    /// The step as a task with this territory runs it: one that may write anything may write the whole territory,
    /// in place of its own write scope. One that may write nothing still may not.
    /// </summary>
    /// <param name="territory">What the task's plan lets its tasks write; null for a task that has no plan.</param>
    public Step WithinTerritory(IReadOnlyList<string>? territory) =>
        territory is not null && WriteScope.Count > 0 ? this with { WriteScope = territory } : this;
}

/// <summary>When <see cref="From"/> fails, return to <see cref="BackTo"/>, at most <see cref="Limit"/> times per task.</summary>
public sealed record Loop(string From, string BackTo, int Limit);

public sealed record Workflow
{
    public required string Id { get; init; }
    public IReadOnlyList<Step> Steps { get; init; } = [];
    public IReadOnlyList<Loop> Loops { get; init; } = [];

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, string>? StepModels { get; init; }

    /// <summary>
    /// Set by <see cref="Assembly.Build"/>: the workflow was put together by the Desk and is held to <see cref="Assembly.Hold"/>
    /// again when a task starts from it. Written only when true, so older builds read the file as they always did.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Assembled { get; init; }

    /// <summary>
    /// The name a Specialist's grant names the workflow by: a built-in's name, or the file name of one of the repository's
    /// own. Set by what loaded it and never read from the document, so a file cannot claim another's. Null for a workflow
    /// from anywhere else, and for a saved copy: a started task keeps it in <see cref="TaskStarted.WorkflowGrantName"/>.
    /// </summary>
    [JsonIgnore]
    public string? GrantName { get; init; }

    public Step? FindStep(string id) => Steps.FirstOrDefault(s => s.Id == id);

    /// <summary>The workflow as a task of a plan runs it: without the user's gate at its end, where it has one.</summary>
    public Workflow WithoutLastUsersGate() =>
        Steps is [.., { Kind: StepKind.HumanGate, GoesToDesk: false }] ? this with { Steps = [.. Steps.Take(Steps.Count - 1)] } : this;

    /// <summary>
    /// The workflow with each step as <see cref="Step.WithinTerritory"/> has it. It is how a task runs, not what is
    /// kept or validated: the territory need not be what the workflow's own scopes were made from.
    /// </summary>
    public Workflow WithinTerritory(IReadOnlyList<string>? territory) =>
        territory is null ? this : this with { Steps = [.. Steps.Select(s => s.WithinTerritory(territory))] };

    /// <summary>The last step that works on the task: a gate after it only asks about what it left.</summary>
    public string LastOfTheWork() => (Steps.LastOrDefault(s => s.Kind != StepKind.HumanGate) ?? Steps[^1]).Id;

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
