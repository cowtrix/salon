namespace Salon.Core;

/// <summary>What a task's <c>task.json</c> says of it.</summary>
public sealed record TaskInfo
{
    public IReadOnlyList<string> OtherProviders { get; init; } = [];
    public required string TaskId { get; init; }
    public required string WorkflowId { get; init; }
    public required string TaskBranch { get; init; }
    public string ProviderName { get; init; } = "";
    public IReadOnlyDictionary<string, string> ProviderOptions { get; init; } = new Dictionary<string, string>();

    /// <summary>The build of salon that started the task; null in tasks from before this was recorded.</summary>
    public string? Version { get; init; }

    /// <summary>The task's address; null in tasks from before addresses were given.</summary>
    public string? Address { get; init; }

    /// <summary>The address of the plan the task writes; null for a task not of the <c>plan</c> workflow.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? WritesPlan { get; init; }
}
