namespace Salon.Core;

public enum ComparisonSide
{
    Ordinary,
    Candidate,
}

public enum DifferenceKind
{
    /// <summary>The provider, model id or weight.</summary>
    Model,

    /// <summary>The same provider, id and weight under another configured name, origin or supplier.</summary>
    Source,

    /// <summary>Anything in the workflow but a step's model, which no choice may change.</summary>
    Definition,
}

/// <param name="Kind">The kind of the step named; null where the workflow has no such step.</param>
public sealed record RefusedChoice(SuppliedChoice Choice, StepKind? Kind);

/// <summary>A supplied review on the model of an author it judges, by configured name or by id.</summary>
public sealed record SharedModel(string Review, string Author, string Plugin);

/// <param name="Message">Holds no control character, whatever the trial's names hold.</param>
/// <param name="Choices">The choices that could not be applied; then there is no candidate.</param>
public sealed record ComparisonFailure(
    ComparisonSide Side,
    string Message,
    ValueList<Violation> Violations,
    ValueList<RefusedChoice> Choices,
    ValueList<SharedModel> Shared);

/// <summary>A step a review judges, and the model it runs on in the candidate.</summary>
public sealed record JudgedStep(string Step, DescribedModel? Model);

/// <param name="Step">Null for a difference in the workflow as a whole.</param>
/// <param name="Plugin">The id of the plugin that supplies the step's model; null where none does.</param>
public sealed record StepDifference(
    string? Step,
    DifferenceKind Kind,
    string? Plugin,
    ValueList<JudgedStep> Judges,
    DescribedModel? Old,
    DescribedModel? New);

/// <summary>One workflow as ordinary selection gives it, beside the same workflow under a resolved profile.</summary>
/// <param name="Candidate">Null where the ordinary side is refused or a choice could not be applied.</param>
/// <param name="Differences">
/// In workflow order, one for every supplied step, even one whose model stays the same. Empty without a candidate.
/// </param>
public sealed record ProfileComparison(
    ProfileResolution Resolution,
    SelectionDescription Ordinary,
    SelectionDescription? Candidate,
    ComparisonFailure? Failure,
    ValueList<StepDifference> Differences)
{
    public bool Agrees => Failure is null && Differences.Count == 0;

    /// <summary>The comparison that ends at the ordinary side, because it is refused or a choice does not fit the workflow.</summary>
    /// <returns>Null where there is a candidate to build.</returns>
    public static ProfileComparison? WithoutCandidate(ProfileResolution resolution, Workflow workflow, SelectionDescription ordinary)
    {
        if (ordinary.Refusal is { } refusal)
        {
            var printable = Printable(refusal);
            return new(resolution, ordinary, null, new(ComparisonSide.Ordinary, printable.Message, printable.Violations, new([]), new([])), new([]));
        }

        var unfit = resolution.Choices
            .Select(c => new RefusedChoice(c, workflow.FindStep(c.Step)?.Kind))
            .Where(c => c.Kind != StepKind.Verify)
            .ToList();
        if (unfit.Count == 0)
        {
            return null;
        }

        var message = string.Join(' ', unfit.Select(c =>
            $"Plugin '{c.Choice.Plugin}' supplies a model for step '{c.Choice.Step}', "
            + (c.Kind is null ? "which the workflow does not have." : "which is not a Verify step.")));
        return new(resolution, ordinary, null, new(ComparisonSide.Candidate, Printable(message), new([]), new(unfit), new([])), new([]));
    }

    /// <summary>
    /// A copy of the workflow with each choice in its step models. A supplied step loses its assignment, which was made
    /// for the model the choice replaces.
    /// </summary>
    public static Workflow Apply(Workflow workflow, IReadOnlyList<SuppliedChoice> choices)
    {
        if (choices.Count == 0)
        {
            return workflow;
        }

        var models = new Dictionary<string, string>(workflow.StepModels ?? new Dictionary<string, string>(), StringComparer.Ordinal);
        foreach (var choice in choices)
        {
            models[choice.Step] = choice.Model;
        }

        var supplied = choices.Select(c => c.Step).ToHashSet(StringComparer.Ordinal);
        return workflow with
        {
            StepModels = models,
            Steps = [.. workflow.Steps.Select(s => supplied.Contains(s.Id) ? s with { Assignment = null } : s)],
        };
    }

    /// <summary>Compares two sides of which the ordinary one is valid.</summary>
    public static ProfileComparison Of(
        ProfileResolution resolution,
        Workflow workflow,
        SelectionDescription ordinary,
        Workflow candidateWorkflow,
        SelectionDescription candidate)
    {
        var plugins = resolution.Choices.ToDictionary(c => c.Step, c => c.Plugin, StringComparer.Ordinal);
        ComparisonFailure? failure = null;
        if (candidate.Refusal is { } refusal)
        {
            // A refusal of binding quotes the configured name, which a supplied choice takes verbatim from the trial.
            var printable = Printable(refusal);
            candidate = candidate with { Refusal = printable };
            failure = new(ComparisonSide.Candidate, printable.Message, printable.Violations, new([]), new(Shared(candidate, plugins)));
        }

        return new(resolution, ordinary, candidate, failure, new(Compare(workflow, ordinary, candidateWorkflow, candidate, plugins)));
    }

    private static IEnumerable<SharedModel> Shared(SelectionDescription candidate, Dictionary<string, string> plugins) =>
        from review in candidate.Steps
        where plugins.ContainsKey(review.Id) && review.Model is not null
        from author in candidate.Steps
        where review.Judges.Contains(author.Id) && author.Model is not null
            && (string.Equals(author.Model.Name, review.Model!.Name, StringComparison.OrdinalIgnoreCase)
                || (author.Model.Choice is { } a && review.Model.Choice is { } r && string.Equals(a.Id, r.Id, StringComparison.OrdinalIgnoreCase)))
        select new SharedModel(review.Id, author.Id, plugins[review.Id]);

    private static IEnumerable<StepDifference> Compare(
        Workflow workflow,
        SelectionDescription ordinary,
        Workflow candidateWorkflow,
        SelectionDescription candidate,
        Dictionary<string, string> plugins)
    {
        // Step models are compared as the effective choices of the descriptions, not as they are written.
        static string Whole(Workflow w) => SalonJson.Serialize(w with { Steps = [], StepModels = null });
        static string Definition(Step s) => SalonJson.Serialize(new Workflow { Id = "", Steps = [s with { Assignment = null }] });

        if (Whole(workflow) != Whole(candidateWorkflow) || !workflow.Steps.Select(s => s.Id).SequenceEqual(candidateWorkflow.Steps.Select(s => s.Id)))
        {
            yield return new(null, DifferenceKind.Definition, null, new([]), null, null);
            yield break;
        }

        for (var i = 0; i < workflow.Steps.Count; i++)
        {
            var step = workflow.Steps[i];
            var (old, now) = (ordinary.Steps[i].Model, candidate.Steps[i].Model);
            var plugin = plugins.GetValueOrDefault(step.Id);
            var judges = new ValueList<JudgedStep>(candidate.Steps[i].Judges
                .Select(id => new JudgedStep(id, candidate.Steps.FirstOrDefault(s => s.Id == id)?.Model)));

            if (Definition(step) != Definition(candidateWorkflow.Steps[i]))
            {
                yield return new(step.Id, DifferenceKind.Definition, plugin, judges, old, now);
            }

            if (plugin is not null || old != now)
            {
                var same = (old?.Choice?.Provider, old?.Choice?.Id, old?.Choice?.Weight, old?.Choice?.Effort)
                    == (now?.Choice?.Provider, now?.Choice?.Id, now?.Choice?.Weight, now?.Choice?.Effort)
                    && now?.Choice is not null;
                yield return new(step.Id, same ? DifferenceKind.Source : DifferenceKind.Model, plugin, judges, old, now);
            }
        }
    }

    /// <summary>The text with each character that could end or rewrite a line of output written as its code.</summary>
    public static string Printable(string text) =>
        string.Concat(text.Select(c => char.IsControl(c) || c is '\u2028' or '\u2029' ? $"U+{(int)c:X4}" : c.ToString()));

    private static SelectionRefusal Printable(SelectionRefusal refusal) => new(
        refusal.Kind,
        Printable(refusal.Message),
        new(refusal.Violations.Select(v => v with { Message = Printable(v.Message) })));
}
