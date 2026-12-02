using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// Claims in salon.json that the machine's budget could never grant. Only a warning: the task still starts, and
/// what a call does when it is refused is the queue's to decide.
/// </summary>
public static class ClaimWarnings
{
    /// <summary>
    /// The warnings for a repository's configuration against the machine's budget in <paramref name="dataFolder"/>.
    /// None where no data folder is given, or where the configuration or the budget cannot be read: a warning is
    /// never worth stopping a task for, and those faults are reported where they matter.
    /// </summary>
    public static IReadOnlyList<string> For(string repositoryRoot, string? dataFolder)
    {
        if (string.IsNullOrEmpty(dataFolder))
        {
            return [];
        }

        try
        {
            return Of(ConfigLoader.Load(repositoryRoot), MachineBudget.Read(dataFolder));
        }
        catch (Exception e) when (e is ResourceQueueException or SalonSetupException)
        {
            return [];
        }
    }

    /// <summary>One warning for each claim of a check, or of a tool of its own, that is larger than the budget.</summary>
    public static IReadOnlyList<string> Of(SalonConfig config, ResourceBudget budget)
    {
        var warnings = new List<string>();
        foreach (var (name, claim) in config.CheckClaims.OrderBy(c => c.Key, StringComparer.Ordinal))
        {
            Add(warnings, $"The check '{name}'", claim, budget);
        }

        foreach (var tool in new[] { ToolCommands.Build, ToolCommands.Test })
        {
            var own = tool == ToolCommands.Build ? config.Tools.Build.Claims : config.Tools.Test.Claims;
            if (own is not null)
            {
                Add(warnings, $"The tool '{tool}'", own, budget);
            }
        }

        if (config.Tools.Look?.Claims is { } look)
        {
            Add(warnings, $"The tool '{ToolCommands.Look}'", look, budget);
        }

        return warnings;
    }

    private static void Add(List<string> warnings, string subject, IReadOnlyDictionary<string, int> claim, ResourceBudget budget)
    {
        foreach (var (resource, amount) in claim.OrderBy(c => c.Key, StringComparer.Ordinal))
        {
            if (budget.Refusal(new Dictionary<string, int> { [resource] = amount }) is { } refusal)
            {
                warnings.Add($"{subject}: {refusal}");
            }
        }
    }
}
