using Salon.Core;

namespace Salon.Engine;

/// <summary>What starting a task of no plan would select, found without starting one.</summary>
public static class OrdinarySelection
{
    /// <param name="workflow">As parsed, with any assignments it carries.</param>
    /// <param name="source">The built-in's name or the file's path it was parsed from.</param>
    /// <param name="config">The configuration already read, its <see cref="SalonConfig.Provider"/> the one the task would be started with.</param>
    public static SelectionDescription Describe(Workflow workflow, string source, SalonConfig config)
    {
        SelectionRefusal? refusal = null;
        try
        {
            ConfigLoader.RequireAtStart(ConfigLoader.Bind(workflow, config), config);
        }
        catch (SalonSetupException e)
        {
            refusal = new(e.Error.ToString(), e.Message, new(e.Violations));
        }

        return SelectionDescription.Of(source, workflow, config, refusal);
    }
}
