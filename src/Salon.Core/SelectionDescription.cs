using System.Collections;

namespace Salon.Core;

/// <summary>A list equal to another of equal items in the same order, so that a record holding it compares by value.</summary>
public sealed class ValueList<T>(IEnumerable<T> items) : IReadOnlyList<T>, IEquatable<ValueList<T>>
{
    private readonly T[] _items = [.. items];

    public int Count => _items.Length;

    public T this[int index] => _items[index];

    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)_items).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Equals(ValueList<T>? other) => other is not null && _items.SequenceEqual(other._items);

    public override bool Equals(object? obj) => Equals(obj as ValueList<T>);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var item in _items)
        {
            hash.Add(item);
        }

        return hash.ToHashCode();
    }

    public override string ToString() => $"[{string.Join(", ", _items)}]";
}

/// <summary>Where the model of an agent step was chosen.</summary>
public enum ModelOrigin
{
    /// <summary>The step's entry in <see cref="Workflow.StepModels"/>.</summary>
    StepModels,

    /// <summary>The repository's default for the step's role, in <see cref="SalonConfig.RoleModels"/>.</summary>
    RoleDefault,

    /// <summary><see cref="Step.Model"/>, also where a built-in gives it only as a fallback.</summary>
    Step,
}

/// <param name="Name">The configured name that was chosen.</param>
/// <param name="Choice">The provider, id and weight the name has; null where the configuration does not map it.</param>
public sealed record DescribedModel(string Name, ModelOrigin Origin, ModelChoice? Choice);

public sealed record DescribedRight(string Name, bool Any, ValueList<string> Hosts);

/// <param name="Judges">The steps a review judges.</param>
/// <param name="GoesTo">Who a gate goes to; a gate that names no one goes to <see cref="GateTo.User"/>.</param>
/// <param name="Model">Null for a step that runs on no model.</param>
public sealed record DescribedStep(
    string Id,
    StepKind Kind,
    ValueList<string> Judges,
    ValueList<string> Inputs,
    ValueList<string> WriteScope,
    ValueList<string> Checks,
    ValueList<DescribedRight> Rights,
    string? GoesTo,
    DescribedModel? Model);

/// <param name="Kind">The name of the kind of error a start gives.</param>
public sealed record SelectionRefusal(string Kind, string Message, ValueList<Violation> Violations);

/// <summary>What selection gives for one workflow and one configuration. Two are compared by value.</summary>
/// <param name="Source">The built-in's name or the file's path, which <paramref name="Id"/> does not show.</param>
/// <param name="Refusal">Why a start would be refused; null where the selection is valid.</param>
public sealed record SelectionDescription(
    string Source,
    string Id,
    bool Assembled,
    ValueList<DescribedStep> Steps,
    ValueList<Loop> Loops,
    SelectionRefusal? Refusal)
{
    /// <param name="workflow">The workflow as selection was given it.</param>
    /// <param name="config">The configuration, its <see cref="SalonConfig.Provider"/> the one a start would use.</param>
    /// <param name="refusal">What validation said of the two.</param>
    public static SelectionDescription Of(string source, Workflow workflow, SalonConfig config, SelectionRefusal? refusal) =>
        new(
            source,
            workflow.Id,
            workflow.Assembled,
            new(workflow.Steps.Select(step => Describe(workflow, step, config))),
            new(workflow.Loops),
            refusal);

    private static DescribedStep Describe(Workflow workflow, Step step, SalonConfig config)
    {
        DescribedModel? model = null;
        if (step.RunsOnProvider)
        {
            var (name, origin, effort) = ModelSelection.Chosen(workflow, step, config);
            model = new(name, origin, ModelSelection.Find(config, name) is { } found ? found with { Effort = effort ?? found.Effort } : null);
        }

        return new(
            step.Id,
            step.Kind,
            new(step.Verifies),
            new(step.Inputs),
            new(step.WriteScope),
            new(step.Checks),
            new((step.Rights ?? []).Select(r => new DescribedRight(r.Name, r.Any, new(r.Hosts ?? [])))),
            step.Kind == StepKind.HumanGate ? step.GoesTo ?? GateTo.User : step.GoesTo,
            model);
    }
}
