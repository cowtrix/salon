using System.Reflection;
using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

public enum SetupError
{
    ConfigMissing,
    ConfigInvalid,
    WorkflowInvalid,
    UnmappedModel,
    UndefinedCheck,
    VerifierSharesModel,
    TaskNotFound,
    TaskExists,
    InvalidTaskId,
    TaskBranchCheckedOut,
    NoOpenGate,
    NothingToActOn,
    TaskBusy,
    LimitReached,
}

/// <summary>Raised before a task starts, when something about the request or the project rules it out.</summary>
public sealed class SalonSetupException(SetupError error, string message, IReadOnlyList<Violation>? violations = null)
    : Exception(message)
{
    public SetupError Error { get; } = error;

    public IReadOnlyList<Violation> Violations { get; } = violations ?? [];
}

public static class ConfigLoader
{
    public static SalonConfig Load(string repositoryRoot)
    {
        var path = Path.Combine(repositoryRoot, SalonConfig.RelativePath);
        if (!File.Exists(path))
        {
            throw new SalonSetupException(SetupError.ConfigMissing, $"{SalonConfig.RelativePath} was not found in {repositoryRoot}.");
        }

        try
        {
            return SalonJson.ParseConfig(File.ReadAllText(path));
        }
        catch (JsonException e)
        {
            throw new SalonSetupException(SetupError.ConfigInvalid, $"{SalonConfig.RelativePath} is not valid: {e.Message}");
        }
    }

    /// <summary>Throws unless the workflow passes the validator and fits the configuration.</summary>
    public static void Require(Workflow workflow, SalonConfig config)
    {
        var violations = Validator.Validate(workflow, Policy.ProtectedPaths(config));
        if (violations.Count > 0)
        {
            throw new SalonSetupException(
                SetupError.WorkflowInvalid,
                $"Workflow '{workflow.Id}' breaks {violations.Count} rule(s): {string.Join("; ", violations.Select(v => $"{v.Code} {v.Message}"))}",
                violations);
        }

        var errors = Preflight.Check(workflow, config);
        if (errors.Count > 0)
        {
            var kind = errors[0].Code switch
            {
                PreflightCode.UnmappedModel => SetupError.UnmappedModel,
                PreflightCode.UndefinedCheck => SetupError.UndefinedCheck,
                _ => SetupError.VerifierSharesModel,
            };
            throw new SalonSetupException(kind, string.Join(" ", errors.Select(e => e.Message)));
        }
    }
}

public static class Templates
{
    public static IReadOnlyList<string> Names { get; } = ["direct", "light", "reviewed", "docs"];

    public static Workflow Load(string name)
    {
        var assembly = typeof(Templates).Assembly;
        var resource = assembly.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith($".Templates.{name}.json", StringComparison.Ordinal))
            ?? throw new ArgumentException($"There is no built-in workflow named '{name}'.", nameof(name));
        using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!);
        return SalonJson.ParseWorkflow(reader.ReadToEnd());
    }

    /// <summary>A built-in name, or a path to a workflow file.</summary>
    public static Workflow Resolve(string nameOrPath) =>
        Names.Contains(nameOrPath) ? Load(nameOrPath) : SalonJson.ParseWorkflow(File.ReadAllText(nameOrPath));
}
