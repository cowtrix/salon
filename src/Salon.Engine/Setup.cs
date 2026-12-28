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

    /// <summary>A file of the task holds what this build cannot read.</summary>
    TaskUnreadable,
}

/// <summary>Raised before a task starts, when something about the request or the project rules it out.</summary>
public sealed class SalonSetupException(SetupError error, string message, IReadOnlyList<Violation>? violations = null)
    : Exception(message)
{
    /// <inheritdoc cref="Refusals.WorkChanged"/>
    public const string WorkChanged = Refusals.WorkChanged;

    public SetupError Error { get; } = error;

    public IReadOnlyList<Violation> Violations { get; } = violations ?? [];
}

public static class ConfigLoader
{
    private static RegisteredProviders? _registered;

    /// <summary>The providers the program registered, which every configuration loaded carries.</summary>
    /// <exception cref="InvalidOperationException">The program has not registered them.</exception>
    public static RegisteredProviders Registered =>
        _registered ?? throw new InvalidOperationException("The registered providers were not given to ConfigLoader.Register.");

    /// <summary>Gives the loader the providers the program registers. The composition calls it once, before anything loads.</summary>
    public static void Register(RegisteredProviders registered) => _registered = registered;

    public static SalonConfig Load(string repositoryRoot)
    {
        var path = Path.Combine(repositoryRoot, SalonConfig.RelativePath);
        if (!File.Exists(path))
        {
            throw new SalonSetupException(SetupError.ConfigMissing, $"{SalonConfig.RelativePath} was not found in {repositoryRoot}.");
        }

        try
        {
            return SalonJson.ParseConfig(File.ReadAllText(path), Registered);
        }
        catch (JsonException e)
        {
            throw new SalonSetupException(SetupError.ConfigInvalid, $"{SalonConfig.RelativePath} is not valid: {e.Message}");
        }
    }

    /// <summary>
    /// The configuration of a repository's main checkout as it is now, whose weights what was used is counted with.
    /// Throws <see cref="SalonSetupException"/> when it cannot be read.
    /// </summary>
    public static SalonConfig Weights(string mainRoot)
    {
        try
        {
            return Load(mainRoot);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new SalonSetupException(SetupError.ConfigInvalid, $"{SalonConfig.RelativePath} could not be read: {e.Message}");
        }
    }

    /// <summary><see cref="Weights"/>, or null when it cannot be read, and nothing is counted in weighted tokens.</summary>
    public static SalonConfig? TryWeights(string mainRoot)
    {
        try
        {
            return Weights(mainRoot);
        }
        catch (SalonSetupException)
        {
            return null;
        }
    }

    /// <summary><see cref="ModelSelection.Bind"/> as a start does it: a refusal of it throws.</summary>
    public static Workflow Bind(Workflow workflow, SalonConfig config)
    {
        var bound = ModelSelection.Bind(workflow, config, out var refusal);
        return refusal is null ? bound : throw new SalonSetupException(SetupError.UnmappedModel, refusal);
    }

    /// <summary>
    /// <see cref="Require"/>, and for a workflow the Desk assembled, the rules that only such a workflow is held to, against the
    /// configuration as it is now. For starting a task only: a task that has started is pinned to what it started with.
    /// A task of a plan is given the workflow as it was written, and held to it as it will run: see
    /// <see cref="Workflow.WithoutLastUsersGate"/> and <see cref="Validator.ValidateWithinTerritory"/>.
    /// </summary>
    /// <param name="territory">What the task's plan lets its tasks write; null for a task that has no plan.</param>
    /// <param name="delegated">A Specialist delegated the task: the territory narrows its steps' scopes and does not replace them.</param>
    public static void RequireAtStart(Workflow workflow, SalonConfig config, IReadOnlyList<string>? territory = null, bool delegated = false)
    {
        if (workflow.Assembled)
        {
            var problems = Salon.Core.Assembly.Hold(workflow, config);
            if (problems.Count > 0)
            {
                throw new SalonSetupException(
                    SetupError.WorkflowInvalid,
                    $"Workflow '{workflow.Id}' was assembled, and breaks {problems.Count} rule(s) of assembled workflows now: {string.Join(" ", problems)}");
            }
        }

        var run = territory is null ? workflow : workflow.WithoutLastUsersGate();
        Require(run, config, inPlan: territory is not null);
        if (territory is not null && !delegated)
        {
            Refuse(run, Validator.ValidateWithinTerritory(run, territory));
        }
    }

    /// <summary>Throws unless the workflow passes the validator and fits the configuration.</summary>
    public static void Require(Workflow workflow, SalonConfig config, bool inPlan = false, IReadOnlyDictionary<string, string>? pinned = null)
    {
        Refuse(workflow, Validator.Validate(workflow, Policy.ProtectedPaths(config), inPlan));

        var errors = Preflight.Check(workflow, config, pinned);
        if (errors.Count > 0)
        {
            var kind = errors[0].Code switch
            {
                PreflightCode.UnmappedModel => SetupError.UnmappedModel,
                PreflightCode.UndefinedCheck => SetupError.UndefinedCheck,
                PreflightCode.RightNotOffered => SetupError.WorkflowInvalid,
                _ => SetupError.VerifierSharesModel,
            };
            throw new SalonSetupException(kind, string.Join(" ", errors.Select(e => e.Message)));
        }
    }

    private static void Refuse(Workflow workflow, IReadOnlyList<Violation> violations)
    {
        if (violations.Count > 0)
        {
            throw new SalonSetupException(
                SetupError.WorkflowInvalid,
                $"Workflow '{workflow.Id}' breaks {violations.Count} rule(s): {string.Join("; ", violations.Select(v => $"{v.Code} {v.Message}"))}",
                violations);
        }
    }
}

public static class Templates
{
    public static IReadOnlyList<string> Names { get; } = ["direct", "light", "reviewed", "docs", Plans.Workflow, SpecialistDrafting.Workflow];

    public static Workflow Load(string name)
    {
        var assembly = typeof(Templates).Assembly;
        var resource = assembly.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith($".Templates.{name}.json", StringComparison.Ordinal))
            ?? throw new ArgumentException($"There is no built-in workflow named '{name}'.", nameof(name));
        using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!);
        var workflow = SalonJson.ParseWorkflow(reader.ReadToEnd());
        return workflow with { GrantName = name, Steps = [.. workflow.Steps.Select(s => s.RunsOnProvider ? s with { ModelFallback = true } : s)] };
    }

    /// <summary>
    /// The workflow as a task of an approved plan starts with it: a built-in's check step of build and test is given the
    /// repository's ordinary checks in their place, so that none of them first fails on the plan's branch, where no author
    /// is sent back to mend it. Where the repository has none it is left as it is, and refused for what it names.
    /// </summary>
    public static Workflow WithOrdinaryChecks(Workflow workflow, SalonConfig config)
    {
        if (workflow.GrantName is not { } name || !Names.Contains(name) || config.OrdinaryChecks.Count == 0)
        {
            return workflow;
        }

        return workflow with
        {
            Steps = [.. workflow.Steps.Select(s => s.Kind == StepKind.Check && s.Checks.SequenceEqual(["build", "test"]) ? s with { Checks = config.OrdinaryChecks } : s)],
        };
    }

    /// <summary>A built-in name, or a path to a workflow file.</summary>
    public static Workflow Resolve(string nameOrPath) =>
        Names.Contains(nameOrPath) ? Load(nameOrPath) : SalonJson.ParseWorkflow(File.ReadAllText(nameOrPath));

    /// <summary>
    /// <see cref="Resolve(string)"/> for a task to start: a file lying directly in the repository's workflows folder is
    /// given its file name as <see cref="Workflow.GrantName"/>. No file is given a built-in's name.
    /// </summary>
    public static Workflow Resolve(string nameOrPath, string repositoryRoot)
    {
        var workflow = Resolve(nameOrPath);
        if (Names.Contains(nameOrPath))
        {
            return workflow;
        }

        var file = Path.GetFullPath(nameOrPath);
        var folder = Path.GetFullPath(Path.Combine(repositoryRoot, "docs", "salon", "workflows"));
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return string.Equals(Path.GetDirectoryName(file), folder, comparison) && !Names.Contains(Path.GetFileName(file))
            ? workflow with { GrantName = Path.GetFileName(file) }
            : workflow;
    }

    /// <summary>
    /// What a workflow id names now: this build's built-in of that name, and every file of the repository's workflows
    /// that gives itself that id. A file that cannot be read is left out, its id being unknown.
    /// </summary>
    public static IReadOnlyList<WorkflowToday> Today(string repositoryRoot, string workflowId, string stepId)
    {
        var found = new List<WorkflowToday>();
        if (Names.Contains(workflowId))
        {
            found.Add(new(workflowId, TodaysInput.Build, Load(workflowId).FindStep(stepId)));
        }

        var folder = Path.Combine(repositoryRoot, "docs", "salon", "workflows");
        if (!Directory.Exists(folder))
        {
            return found;
        }

        foreach (var file in Directory.GetFiles(folder, "*.json").Order(StringComparer.Ordinal))
        {
            try
            {
                var workflow = SalonJson.ParseWorkflow(File.ReadAllText(file));
                if (workflow.Id == workflowId)
                {
                    found.Add(new($"docs/salon/workflows/{Path.GetFileName(file)}", TodaysInput.Repository, workflow.FindStep(stepId)));
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or ArgumentException or InvalidOperationException)
            {
            }
        }

        return found;
    }
}
