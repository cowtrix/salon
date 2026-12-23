namespace Salon.Core;

/// <summary>A configured model. <paramref name="Effort"/> is one of <see cref="Core.Effort.All"/>, or null for the provider's default.</summary>
public sealed record ModelChoice(string Name, string Provider, string Id, double Weight, string? Effort = null);

/// <summary>
/// The model a lasting agent runs on. <paramref name="ByDefault"/> says the repository set none for its role.
/// <paramref name="Effort"/> is that of its model entry, or null.
/// </summary>
public sealed record AgentModel(string Id, bool ByDefault, string? Effort = null);

/// <summary>
/// A model that <paramref name="Provider"/> is unfit to run: its id, where the provider <paramref name="ClaimedBy"/> claims the prefix,
/// or its <paramref name="Effort"/>, where the provider does not take it.
/// </summary>
public sealed record UnfitModel(string Id, string Provider, string? ClaimedBy, string? Effort = null)
{
    public string Message =>
        (ClaimedBy is null ? "" : $"The model '{Id}' would run on the provider '{Provider}', which does not run it. The provider '{ClaimedBy}' claims its prefix.")
        + (ClaimedBy is not null && Effort is not null ? " " : "")
        + (Effort is null ? "" : $"The model '{Id}' would run on the provider '{Provider}' at the effort '{Effort}', which it does not take.");

    /// <summary>The messages of all the unfit models joined, or null where there are none.</summary>
    public static string? Refusal(IReadOnlyList<UnfitModel> unfit) =>
        unfit.Count == 0 ? null : string.Join(" ", unfit.Select(u => u.Message));
}

public static class ModelSelection
{
    /// <summary>
    /// The model ids a run of <paramref name="workflow"/> could use that the provider that will run them is unfit for,
    /// by <see cref="RegisteredProviders.ClaimedAgainst"/>: every level of the run's provider and every agent step's. A step whose level names another configured provider is checked against that one.
    /// </summary>
    /// <param name="provider">The provider of the run.</param>
    public static IReadOnlyList<UnfitModel> Unfit(SalonConfig config, string provider, Workflow workflow)
    {
        var run = config with { Provider = provider };
        List<ModelChoice> chosen = [];
        foreach (var step in workflow.Steps.Where(s => s.RunsOnProvider))
        {
            var (name, _, effort) = Chosen(workflow, step, run);
            if ((step.Assignment ?? (Find(run, name) is { } found ? found with { Effort = effort ?? found.Effort } : null)) is { } choice)
            {
                chosen.Add(choice);
            }
        }

        var levels = run.SelectedModels.Select(m => (provider, m.Value, run.SelectedEfforts.GetValueOrDefault(m.Key)));
        return Fit(config, levels.Concat(chosen.Select(c => (c.Provider, c.Id, c.Effort))));
    }

    /// <summary>The same for the model a Desk, owner or Specialist turn runs on, by its role.</summary>
    public static IReadOnlyList<UnfitModel> UnfitForRole(SalonConfig config, string provider, string role)
    {
        var run = config with { Provider = provider };
        if (run.RoleModels.TryGetValue(role, out var named))
        {
            return Find(run, named) is { } choice ? Fit(config, [(choice.Provider, choice.Id, choice.Effort)]) : [];
        }

        return ConversationModel(run, role) is { } model ? Fit(config, [(provider, model.Id, model.Effort)]) : [];
    }

    /// <summary>The same for model choices given by hand, each to run on <paramref name="provider"/>. A bare id is a choice with no effort.</summary>
    public static IReadOnlyList<UnfitModel> UnfitChoices(SalonConfig config, string provider, IEnumerable<ModelChoice> choices) =>
        Fit(config, choices.Select(c => (provider, c.Id, c.Effort)));

    private static IReadOnlyList<UnfitModel> Fit(SalonConfig config, IEnumerable<(string Provider, string Id, string? Effort)> used) =>
        [.. used.Distinct().Select(u =>
        {
            var claimedBy = config.Registered.ClaimedAgainst(u.Provider, u.Id)?.Name;
            var effort = config.Registered.Takes(u.Provider, u.Effort) ? null : u.Effort;
            return claimedBy is null && effort is null ? null : new UnfitModel(u.Id, u.Provider, claimedBy, effort);
        }).OfType<UnfitModel>()];

    public static ModelChoice? Find(SalonConfig config, string name)
    {
        if (config.Provider is { } named && config.SelectedModels.TryGetValue(name, out var local))
        {
            return new(name, named, local, config.WeightOf(local), config.SelectedEfforts.GetValueOrDefault(name));
        }

        var slash = name.IndexOf('/');
        if (slash < 1)
        {
            return null;
        }

        var provider = name[..slash];
        var models = provider == config.Provider ? config.SelectedModels : config.Providers.GetValueOrDefault(provider)?.Models;
        var efforts = provider == config.Provider ? config.SelectedEfforts : config.Providers.GetValueOrDefault(provider)?.Efforts;
        var level = name[(slash + 1)..];
        return models?.GetValueOrDefault(level) is { } id
            ? new(name, provider, id, config.WeightOf(id), efforts?.GetValueOrDefault(level))
            : null;
    }

    /// <summary>
    /// The provider a Desk, a plan's owner or a Specialist turn runs on, by its role: that of the model its role names,
    /// else the repository's. Null where the repository names no provider, which refuses every turn.
    /// </summary>
    public static string? ConversationProvider(SalonConfig config, string role) =>
        config.Provider is null ? null
        : config.RoleModels.TryGetValue(role, out var chosen) && Find(config, chosen) is { } named ? named.Provider
        : config.Provider;

    /// <summary>
    /// The model a Desk, a plan's owner or a Specialist runs on, by its role. Where the role is not set it is the
    /// default provider's heaviest, the first listed of those that weigh the same.
    /// </summary>
    public static AgentModel? ConversationModel(SalonConfig config, string role)
    {
        if (config.RoleModels.TryGetValue(role, out var chosen))
        {
            return Find(config, chosen) is { } named ? new(named.Id, ByDefault: false, named.Effort) : null;
        }

        return config.SelectedModels.OrderByDescending(m => config.WeightOf(m.Value)).FirstOrDefault() is { Value: { } heaviest } entry
            ? new(heaviest, ByDefault: true, config.SelectedEfforts.GetValueOrDefault(entry.Key))
            : null;
    }

    /// <summary>Resolve again at launch so a proposal cannot supply its own concrete ids or prices.</summary>
    public static Workflow Bind(Workflow workflow, SalonConfig config, out string? refusal, bool preview = false)
    {
        refusal = null;
        if (!preview && workflow.StepModels is null && config.RoleModels.Count == 0 && config.SelectedEfforts.Count == 0
            && workflow.Steps.All(s => s.Assignment is null && !s.Model.Contains('/')))
        {
            return workflow;
        }

        foreach (var (step, name) in workflow.StepModels ?? new Dictionary<string, string>())
        {
            if (workflow.FindStep(step) is not { RunsOnProvider: true } || string.IsNullOrWhiteSpace(name))
            {
                refusal = $"Give a model for an agent step. '{step}' has no agent or no model was given.";
                return workflow;
            }

            var (_, given) = Effort.Split(name);
            if (given is not null && !Effort.IsKnown(given))
            {
                refusal = $"The effort '{given}' for '{step}' is not one of {Effort.Listed}.";
                return workflow;
            }
        }

        var steps = new List<Step>();
        foreach (var step in workflow.Steps)
        {
            if (!step.RunsOnProvider)
            {
                if (step.Assignment is not null || step.Model.Length > 0)
                {
                    refusal = $"Step '{step.Id}' has no agent to give a model to.";
                    return workflow;
                }

                steps.Add(step);
                continue;
            }

            var (name, origin, effort) = Chosen(workflow, step, config);
            var choice = Find(config, name) is { } found ? found with { Effort = effort ?? found.Effort } : null;
            if (choice is null && origin != ModelOrigin.Step)
            {
                refusal = $"Step '{step.Id}' names '{name}', which salon.json does not map.";
                return workflow;
            }

            if (step.Assignment is not null && step.Assignment != choice)
            {
                refusal = $"The model, weight or effort for '{step.Id}' changed. Have the task proposed again.";
                return workflow;
            }

            steps.Add(step with { Assignment = choice });
        }

        return workflow with { Steps = steps };
    }

    /// <summary>
    /// The configured name an agent step is to run on, where it was chosen, and the effort a stepModels value gave,
    /// null where it gave none and the model entry's effort stands.
    /// </summary>
    internal static (string Name, ModelOrigin Origin, string? Effort) Chosen(Workflow workflow, Step step, SalonConfig config)
    {
        if (workflow.StepModels?.GetValueOrDefault(step.Id) is { } chosen)
        {
            var (name, effort) = Effort.Split(chosen);
            return (name, ModelOrigin.StepModels, effort);
        }

        return step.Library is { } library && (step.ModelFallback || step.Model.Length == 0)
            && config.RoleModels.GetValueOrDefault(library) is { } role
                ? (role, ModelOrigin.RoleDefault, null)
                : (step.Model, ModelOrigin.Step, null);
    }

    public static IReadOnlyDictionary<string, string> Ids(Workflow workflow, SalonConfig config)
    {
        var ids = new Dictionary<string, string>(config.SelectedModels);
        foreach (var step in workflow.Steps)
        {
            if (step.Assignment is { } choice)
            {
                ids[choice.Name] = choice.Id;
            }
        }

        return ids;
    }
}
