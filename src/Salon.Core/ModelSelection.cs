namespace Salon.Core;

public sealed record ModelChoice(string Name, string Provider, string Id, double Weight);

/// <summary>The model a lasting agent runs on. <paramref name="ByDefault"/> says the repository set none for its role.</summary>
public sealed record AgentModel(string Id, bool ByDefault);

/// <summary>A model id that <paramref name="Provider"/> is unfit to run, and the provider whose registration claims its prefix.</summary>
public sealed record UnfitModel(string Id, string Provider, string ClaimedBy)
{
    public string Message => $"The model '{Id}' would run on the provider '{Provider}', which does not run it. The provider '{ClaimedBy}' claims its prefix.";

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
            if ((step.Assignment ?? Find(run, Chosen(workflow, step, run).Name)) is { } choice)
            {
                chosen.Add(choice);
            }
        }

        return Fit(config, run.SelectedModels.Values.Select(id => (provider, id)).Concat(chosen.Select(c => (c.Provider, c.Id))));
    }

    /// <summary>The same for the model a Desk, owner or Specialist turn runs on, by its role.</summary>
    public static IReadOnlyList<UnfitModel> UnfitForRole(SalonConfig config, string provider, string role)
    {
        var run = config with { Provider = provider };
        if (run.RoleModels.TryGetValue(role, out var named))
        {
            return Find(run, named) is { } choice ? Fit(config, [(choice.Provider, choice.Id)]) : [];
        }

        return ConversationModel(run, role) is { } model ? Fit(config, [(provider, model.Id)]) : [];
    }

    /// <summary>The same for model ids given by hand, each to run on <paramref name="provider"/>.</summary>
    public static IReadOnlyList<UnfitModel> UnfitIds(SalonConfig config, string provider, IEnumerable<string> ids) =>
        Fit(config, ids.Select(id => (provider, id)));

    private static IReadOnlyList<UnfitModel> Fit(SalonConfig config, IEnumerable<(string Provider, string Id)> used) =>
        [.. used.Distinct().Select(u => config.Registered.ClaimedAgainst(u.Provider, u.Id) is { } claims ? new UnfitModel(u.Id, u.Provider, claims.Name) : null).OfType<UnfitModel>()];

    public static ModelChoice? Find(SalonConfig config, string name)
    {
        if (config.Provider is { } named && config.SelectedModels.TryGetValue(name, out var local))
        {
            return new(name, named, local, config.WeightOf(local));
        }

        var slash = name.IndexOf('/');
        if (slash < 1)
        {
            return null;
        }

        var provider = name[..slash];
        var models = provider == config.Provider ? config.SelectedModels : config.Providers.GetValueOrDefault(provider)?.Models;
        return models?.GetValueOrDefault(name[(slash + 1)..]) is { } id
            ? new(name, provider, id, config.WeightOf(id))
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
            return Find(config, chosen) is { } named ? new(named.Id, ByDefault: false) : null;
        }

        return config.SelectedModels.Values.OrderByDescending(config.WeightOf).FirstOrDefault() is { } heaviest
            ? new(heaviest, ByDefault: true)
            : null;
    }

    /// <summary>Resolve again at launch so a proposal cannot supply its own concrete ids or prices.</summary>
    public static Workflow Bind(Workflow workflow, SalonConfig config, out string? refusal, bool preview = false)
    {
        refusal = null;
        if (!preview && workflow.StepModels is null && config.RoleModels.Count == 0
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

            var (name, origin) = Chosen(workflow, step, config);
            var choice = Find(config, name);
            if (choice is null && origin != ModelOrigin.Step)
            {
                refusal = $"Step '{step.Id}' names '{name}', which salon.json does not map.";
                return workflow;
            }

            if (step.Assignment is not null && step.Assignment != choice)
            {
                refusal = $"The model or weight for '{step.Id}' changed. Have the task proposed again.";
                return workflow;
            }

            steps.Add(step with { Assignment = choice });
        }

        return workflow with { Steps = steps };
    }

    /// <summary>The configured name an agent step is to run on, and where it was chosen.</summary>
    internal static (string Name, ModelOrigin Origin) Chosen(Workflow workflow, Step step, SalonConfig config)
    {
        if (workflow.StepModels?.GetValueOrDefault(step.Id) is { } chosen)
        {
            return (chosen, ModelOrigin.StepModels);
        }

        return step.Library is { } library && (step.ModelFallback || step.Model.Length == 0)
            && config.RoleModels.GetValueOrDefault(library) is { } role
                ? (role, ModelOrigin.RoleDefault)
                : (step.Model, ModelOrigin.Step);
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
