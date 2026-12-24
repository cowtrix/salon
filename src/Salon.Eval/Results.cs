namespace Salon.Eval;

/// <summary>What saved results amount to.</summary>
public static class Results
{
    /// <summary>
    /// Whether two results were given by the same case, text, model and provider, and so may be counted as repeats of
    /// one another. The commit may differ.
    /// </summary>
    public static bool Alike(EvalSource a, EvalSource b) =>
        a.CaseMark == b.CaseMark && a.TextMark == b.TextMark && a.Model == b.Model && a.Provider == b.Provider
        && a.Effort == b.Effort;

    /// <summary>
    /// A resumed run skips a case only when this is true: each repeat from 1 to <paramref name="repeats"/> has a saved
    /// answer given as <paramref name="source"/> would give it. A blocked result is no answer, so its repeat is run again.
    /// </summary>
    public static bool Holds(IReadOnlyList<EvalResult> saved, string name, EvalSource source, int repeats) =>
        !Missing(saved, name, source, repeats).Any();

    /// <summary>The repeats from 1 to <paramref name="repeats"/> that have no such answer.</summary>
    public static IEnumerable<int> Missing(IReadOnlyList<EvalResult> saved, string name, EvalSource source, int repeats)
    {
        var answered = saved.Where(r => r.Case == name && r.Outcome != EvalOutcome.Blocked && Alike(r.Source, source))
            .Select(r => r.Repeat)
            .ToHashSet();
        return Enumerable.Range(1, repeats).Where(repeat => !answered.Contains(repeat));
    }

    /// <summary>
    /// The results that stand, for each case, model and provider: those given alike with the last saved, one for each
    /// repeat, which is its last answer, or its last result where it has none.
    /// </summary>
    public static IReadOnlyList<EvalResult> Standing(IEnumerable<EvalResult> saved) =>
        [.. saved.GroupBy(Of)
            .SelectMany(group =>
            {
                var last = group.Last().Source;
                return group.Where(r => Alike(r.Source, last))
                    .GroupBy(r => r.Repeat)
                    .Select(repeat => repeat.LastOrDefault(r => r.Outcome != EvalOutcome.Blocked) ?? repeat.Last());
            })
            .OrderBy(r => r.Case, StringComparer.Ordinal)
            .ThenBy(r => r.Source.Model, StringComparer.Ordinal)
            .ThenBy(r => r.Source.Effort, StringComparer.Ordinal)
            .ThenBy(r => r.Repeat)];

    internal static (string Case, string Model, string Provider, string? Effort) Of(EvalResult result) =>
        (result.Case, result.Source.Model, result.Source.Provider, result.Source.Effort);
}
