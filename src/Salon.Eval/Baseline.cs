using System.Text.Json;

namespace Salon.Eval;

/// <summary>
/// The results pinned to be compared with, <c>evals/baseline.json</c> in the repository, a tracked file. Each case in
/// it has, for each model and provider, at least <see cref="FewestRepeats"/> answered repeats; blocked ones do not count.
/// </summary>
public sealed record Baseline
{
    public const string RelativePath = "evals/baseline.json";

    public const int FewestRepeats = 3;

    public int SchemaVersion { get; init; } = 1;

    public required IReadOnlyList<EvalResult> Results { get; init; }

    /// <summary>The repository's pinned baseline, or null when none is pinned.</summary>
    public static Baseline? Read(string repositoryRoot)
    {
        var path = Path.Combine(repositoryRoot, RelativePath);
        if (!File.Exists(path))
        {
            return null;
        }

        var baseline = JsonSerializer.Deserialize<Baseline>(File.ReadAllText(path), EvalJson.Indented)
            ?? throw new JsonException($"{RelativePath} is empty.");
        return TooFew(baseline.Results) is { } few ? throw new JsonException($"{RelativePath} cannot be used. {few}") : baseline;
    }

    /// <summary>
    /// Pins what stands of a run's saved results. A case pinned before, for the same model and provider, is replaced;
    /// the others stay. Where any case of the run has too few answered repeats, nothing is pinned.
    /// </summary>
    /// <exception cref="InvalidOperationException">The run holds nothing, or a case has too few answered repeats.</exception>
    public static Baseline Pin(string repositoryRoot, IEnumerable<EvalResult> saved)
    {
        var pinned = Eval.Results.Standing(saved);
        if ((pinned.Count == 0 ? "The run holds no results." : TooFew(pinned)) is { } refusal)
        {
            throw new InvalidOperationException($"Nothing was pinned. {refusal}");
        }

        var replaced = pinned.Select(Eval.Results.Of).ToHashSet();
        var kept = Read(repositoryRoot)?.Results.Where(r => !replaced.Contains(Eval.Results.Of(r))) ?? [];
        var baseline = new Baseline { Results = Eval.Results.Standing(kept.Concat(pinned)) };

        var path = Path.Combine(repositoryRoot, RelativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(baseline, EvalJson.Indented) + "\n");
        File.Move(path + ".tmp", path, overwrite: true);
        return baseline;
    }

    private static string? TooFew(IReadOnlyList<EvalResult> results)
    {
        var few = results.GroupBy(Eval.Results.Of)
            .Select(g => (g.Key, Answered: g.Count(r => r.Outcome != EvalOutcome.Blocked)))
            .Where(g => g.Answered < FewestRepeats)
            .Select(g => $"{g.Key.Case} on {g.Key.Model}{(g.Key.Effort is null ? "" : $" at {g.Key.Effort}")} has {g.Answered}")
            .ToList();
        return few.Count == 0 ? null
            : $"A baseline needs at least {FewestRepeats} answered repeats of each case: {string.Join(", ", few)}.";
    }
}
