using System.Text.Json;
using System.Text.Json.Serialization;

namespace Salon.Core;

/// <summary>
/// Reflection-based on purpose: the source generator assigns every init-only property,
/// so a property missing from the document would lose its default value.
/// </summary>
public static class SalonJson
{
    private static readonly JsonSerializerOptions Indented = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        NewLine = "\n",
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly JsonSerializerOptions Line = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public static Workflow ParseWorkflow(string json)
    {
        var workflow = JsonSerializer.Deserialize<Workflow>(json, Indented) ?? throw new JsonException("The workflow document is empty.");
        object?[] values =
        [
            workflow.Id, workflow.Steps, workflow.Loops,
            .. workflow.Steps?.SelectMany(s => s is null
                ? [null]
                : new object?[] { s.Id, s.Role, s.Model, s.Inputs, s.WriteScope, s.Verifies, s.Checks }) ?? [],
            .. workflow.Loops?.SelectMany(l => l is null ? [null] : new object?[] { l.From, l.BackTo }) ?? [],
        ];
        if (values.Contains(null)
            || workflow.Steps!.Any(s => s.Inputs.Concat(s.WriteScope).Concat(s.Verifies).Concat(s.Checks).Contains(null)))
        {
            throw new JsonException("The workflow document contains a null where a value is required.");
        }

        return workflow;
    }

    public static string Serialize(Workflow workflow) => JsonSerializer.Serialize(workflow, Indented);

    public static SalonConfig ParseConfig(string json)
    {
        var config = JsonSerializer.Deserialize<SalonConfig>(json, Indented) ?? throw new JsonException("The configuration document is empty.");
        if (config.Models is null || config.Checks is null || config.ProtectedPaths is null || config.ContextFiles is null
            || config.Models.Values.Concat(config.Checks.Values).Concat(config.ProtectedPaths).Concat(config.ContextFiles).Any(string.IsNullOrWhiteSpace))
        {
            throw new JsonException("The configuration contains an empty or null value where a name, command or path is required.");
        }

        if (config.StepTimeoutMinutes is <= 0 or > SalonConfig.LongestStepTimeoutMinutes || config.CompressAt <= 0)
        {
            throw new JsonException($"stepTimeoutMinutes must be from 1 to {SalonConfig.LongestStepTimeoutMinutes}, and compressAt greater than zero.");
        }

        if (config.ToolTimeoutMinutes is <= 0 or > SalonConfig.LongestStepTimeoutMinutes)
        {
            throw new JsonException($"toolTimeoutMinutes must be from 1 to {SalonConfig.LongestStepTimeoutMinutes}.");
        }

        if (string.IsNullOrWhiteSpace(config.Provider) || config.ProviderOptions is null
            || config.ProviderOptions.Any(o => o.Value is null || !o.Key.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') || o.Key.Length == 0 || o.Key.StartsWith('-')))
        {
            throw new JsonException("provider must be named, and each of providerOptions must have a name of letters, digits and hyphens and a value.");
        }

        if (config.Prefix is not null && !Addresses.IsPrefix(config.Prefix))
        {
            throw new JsonException($"prefix must be three capital letters or digits, and is '{config.Prefix}'.");
        }

        if (config.ProviderOptions.Keys.FirstOrDefault(SalonConfig.ReservedOptions.Contains) is { } reserved)
        {
            throw new JsonException($"providerOptions names '{reserved}', which salon sets itself.");
        }

        if (config.Tools is null || ToolCommands.Problem(config) is not null)
        {
            throw new JsonException(config.Tools is null ? "tools is null." : ToolCommands.Problem(config));
        }

        var outside = config.ContextFiles.FirstOrDefault(LeavesRepository);
        if (outside is not null)
        {
            throw new JsonException($"contextFiles names '{outside}', which is not a path inside the repository.");
        }

        return config;
    }

    private static bool LeavesRepository(string path) =>
        path[0] is '/' or '\\' || path.Contains(':') || path.Split('/', '\\').Contains("..");

    public static string Serialize(SalonConfig config) => JsonSerializer.Serialize(config, Indented);

    /// <summary>One line, no trailing newline.</summary>
    public static string SerializeEvent(TaskEvent e) => JsonSerializer.Serialize(e, Line);

    public static TaskEvent ParseEvent(string line) =>
        JsonSerializer.Deserialize<TaskEvent>(line, Line) ?? throw new JsonException("The event line is empty.");
}
