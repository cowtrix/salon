using System.Text.Json;

namespace Salon.Eval;

/// <summary>How the reviewer did on the cases of one kind of fault.</summary>
/// <param name="Answered">The reviews that gave a verdict.</param>
/// <param name="Wrong">Faults passed, or for <see cref="FaultKind.Sound"/> sound changes failed.</param>
/// <param name="Unnamed">Faulty changes failed with findings that name no faulty file.</param>
/// <param name="Blocked">Reviews that gave no verdict.</param>
public sealed record KindCount(FaultKind Kind, int Answered, int Wrong, int Unnamed, int Blocked);

public enum MissKind
{
    FaultPassed,
    SoundFailed,
    FileNotNamed,
}

/// <summary>A review that did not do what its case asks.</summary>
public sealed record Miss(MissKind What, FaultKind Fault, EvalResult Result);

/// <summary>What the review cases' results say of the reviewer on one model and provider.</summary>
/// <param name="Kinds">One count for each kind the results hold, in the order of <see cref="FaultKind"/>.</param>
public sealed record Calibration(string Model, string Provider, IReadOnlyList<KindCount> Kinds, IReadOnlyList<Miss> Misses)
{
    /// <summary>The effort the reviewer ran at, as <see cref="EvalSource.Effort"/>.</summary>
    public string? Effort { get; init; }

    /// <summary>
    /// Counts what stands of the saved results. A result of a case that is not among <paramref name="cases"/> as it
    /// was run is not counted, since what is right of it is not known.
    /// </summary>
    public static IReadOnlyList<Calibration> Of(IEnumerable<ReviewCase> cases, IEnumerable<EvalResult> saved)
    {
        var known = cases.ToDictionary(c => c.Name);
        return [.. Results.Standing(saved)
            .Where(r => known.TryGetValue(r.Case, out var one) && one.Mark == r.Source.CaseMark)
            .GroupBy(r => (r.Source.Model, r.Source.Provider, r.Source.Effort))
            .OrderBy(g => g.Key.Model, StringComparer.Ordinal)
            .ThenBy(g => g.Key.Effort, StringComparer.Ordinal)
            .Select(g => Of(g.Key.Model, g.Key.Provider, g.Key.Effort, known, [.. g]))];
    }

    /// <summary>The kind as a case file writes it.</summary>
    public static string NameOf(FaultKind kind) => JsonSerializer.Serialize(kind, EvalJson.Line).Trim('"');

    private static Calibration Of(string model, string provider, string? effort, Dictionary<string, ReviewCase> cases, IReadOnlyList<EvalResult> results)
    {
        var misses = results.Select(r => (Case: cases[r.Case], Result: r))
            .Select(one => MissOf(one.Case, one.Result) is { } what ? new Miss(what, one.Case.Fault, one.Result) : null)
            .OfType<Miss>()
            .ToList();
        var kinds = results.GroupBy(r => cases[r.Case].Fault)
            .OrderBy(g => g.Key)
            .Select(g => new KindCount(
                g.Key,
                g.Count(r => r.Outcome != EvalOutcome.Blocked),
                g.Count(r => r.Outcome == EvalOutcome.Fail),
                misses.Count(m => m.Fault == g.Key && m.What == MissKind.FileNotNamed),
                g.Count(r => r.Outcome == EvalOutcome.Blocked)))
            .ToList();
        return new Calibration(model, provider, kinds, misses) { Effort = effort };
    }

    // A case is scored by its verdict, so a result over budget gave the right one.
    private static MissKind? MissOf(ReviewCase probe, EvalResult result) => (result.Outcome, probe.Fault) switch
    {
        (EvalOutcome.Blocked, _) => null,
        (EvalOutcome.Fail, FaultKind.Sound) => MissKind.SoundFailed,
        (EvalOutcome.Fail, _) => MissKind.FaultPassed,
        (_, FaultKind.Sound) => null,
        _ => probe.NamesFaultyFile(result.Findings ?? "") ? null : MissKind.FileNotNamed,
    };
}
