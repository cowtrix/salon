namespace Salon.Eval;

public enum Verdict
{
    /// <summary>No case could be set beside the baseline.</summary>
    NothingToCompare,

    /// <summary>The difference is no larger than the noise floor.</summary>
    Noise,

    Better,
    Worse,
}

/// <summary>How many results came out each way.</summary>
public sealed record Tally(int Pass, int OverBudget, int Fail, int Blocked)
{
    public int Answered => Pass + OverBudget + Fail;

    /// <summary>
    /// The share of the answers that passed: <c>over budget</c> is among the answers and not among the passes, and
    /// <c>blocked</c> is in neither. Null where there is no answer.
    /// </summary>
    public double? PassRate => Answered == 0 ? null : (double)Pass / Answered;

    public static Tally Of(IEnumerable<EvalResult> results)
    {
        var counts = results.CountBy(r => r.Outcome).ToDictionary();
        return new Tally(counts.GetValueOrDefault(EvalOutcome.Pass), counts.GetValueOrDefault(EvalOutcome.OverBudget),
            counts.GetValueOrDefault(EvalOutcome.Fail), counts.GetValueOrDefault(EvalOutcome.Blocked));
    }
}

public sealed record ComparedCase(string Case, Tally Pinned, Tally Now);

/// <summary>A run's results for one model and provider, set beside the pinned baseline's.</summary>
public sealed record Comparison
{
    public required string Model { get; init; }
    public required string Provider { get; init; }

    /// <summary>The effort the run was at, as <see cref="EvalSource.Effort"/>; the baseline's results are of the same.</summary>
    public string? Effort { get; init; }

    /// <summary>The cases both have answers for, the same case file in both. Only these enter the rates.</summary>
    public required IReadOnlyList<ComparedCase> Cases { get; init; }

    /// <summary>The mean of the compared cases' pass rates, so that each case weighs the same. Null with nothing to compare.</summary>
    public double? PinnedRate { get; init; }

    public double? Rate { get; init; }

    /// <summary>
    /// The noise floor: the difference between the pass rates of the baseline's best and worst repeat over the compared
    /// cases, and never less than one case. Null with nothing to compare.
    /// </summary>
    public double? Floor { get; init; }

    public required Verdict Verdict { get; init; }

    /// <summary>Cases of the run that the baseline does not hold.</summary>
    public required IReadOnlyList<string> NotPinned { get; init; }

    /// <summary>Cases of the baseline that the run does not hold.</summary>
    public required IReadOnlyList<string> NotRun { get; init; }

    /// <summary>Cases whose case file is not the one the baseline was given.</summary>
    public required IReadOnlyList<string> Changed { get; init; }

    /// <summary>Cases the run has only blocked results for.</summary>
    public required IReadOnlyList<string> Unanswered { get; init; }

    /// <summary>One comparison for each model and provider of the run. The baseline is the only thing a run is compared with.</summary>
    public static IReadOnlyList<Comparison> Of(Baseline? baseline, IEnumerable<EvalResult> saved) =>
        [.. Results.Standing(saved)
            .GroupBy(r => (r.Source.Model, r.Source.Provider, r.Source.Effort))
            .OrderBy(g => g.Key.Model, StringComparer.Ordinal)
            .ThenBy(g => g.Key.Effort, StringComparer.Ordinal)
            .Select(g => Of(g.Key.Model, g.Key.Provider, g.Key.Effort,
                ByCase(baseline?.Results.Where(r => r.Source.Model == g.Key.Model && r.Source.Provider == g.Key.Provider
                    && r.Source.Effort == g.Key.Effort) ?? []),
                ByCase(g)))];

    private static Dictionary<string, List<EvalResult>> ByCase(IEnumerable<EvalResult> results) =>
        results.GroupBy(r => r.Case).ToDictionary(g => g.Key, g => g.OrderBy(r => r.Repeat).ToList());

    private static Comparison Of(string model, string provider, string? effort, Dictionary<string, List<EvalResult>> pinned, Dictionary<string, List<EvalResult>> now)
    {
        var both = now.Keys.Where(pinned.ContainsKey).Order(StringComparer.Ordinal).ToList();
        var changed = both.Where(name => pinned[name][0].Source.CaseMark != now[name][0].Source.CaseMark).ToList();
        var unanswered = now.Keys.Where(name => now[name].All(r => r.Outcome == EvalOutcome.Blocked)).Order(StringComparer.Ordinal).ToList();
        var cases = both.Except(changed).Except(unanswered)
            .Select(name => new ComparedCase(name, Tally.Of(pinned[name]), Tally.Of(now[name])))
            .ToList();
        var comparison = new Comparison
        {
            Model = model,
            Provider = provider,
            Effort = effort,
            Cases = cases,
            Verdict = Verdict.NothingToCompare,
            NotPinned = [.. now.Keys.Where(name => !pinned.ContainsKey(name)).Order(StringComparer.Ordinal)],
            NotRun = [.. pinned.Keys.Where(name => !now.ContainsKey(name)).Order(StringComparer.Ordinal)],
            Changed = changed,
            Unanswered = unanswered,
        };
        if (cases.Count == 0)
        {
            return comparison;
        }

        var pinnedRate = cases.Average(c => c.Pinned.PassRate!.Value);
        var rate = cases.Average(c => c.Now.PassRate!.Value);
        var floor = FloorOf([.. cases.Select(c => pinned[c.Case].Where(r => r.Outcome != EvalOutcome.Blocked).ToList())]);
        var difference = rate - pinnedRate;

        // A difference of exactly the floor is noise, whatever the last bits of the two say.
        var verdict = Math.Abs(difference) <= floor + 1e-9 ? Verdict.Noise : difference > 0 ? Verdict.Better : Verdict.Worse;
        return comparison with { PinnedRate = pinnedRate, Rate = rate, Floor = floor, Verdict = verdict };
    }

    /// <summary>
    /// A case's nth answer belongs to the nth repeat, so that a blocked result leaves no repeat short of a case. Answers
    /// beyond the repeats every case has make no further repeat.
    /// </summary>
    private static double FloorOf(List<List<EvalResult>> answers)
    {
        var rates = Enumerable.Range(0, answers.Min(a => a.Count))
            .Select(n => (double)answers.Count(a => a[n].Outcome == EvalOutcome.Pass) / answers.Count)
            .ToList();
        return Math.Max(rates.Max() - rates.Min(), 1.0 / answers.Count);
    }
}
