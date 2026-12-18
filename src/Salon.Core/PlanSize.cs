namespace Salon.Core;

public static partial class Plans
{
    /// <summary>The most steps and choices a plan has, parts not counted: one for each single letter salon gives.</summary>
    public static int MostSteps => StepLetters.Alphabet.Length;

    /// <summary>
    /// Why a new plan, or <paramref name="was"/> as changed, is more than one plan holds. Only what is added is
    /// refused, so a plan already past the limit is kept. <see cref="Check"/> leaves this out for that reason.
    /// </summary>
    public static IReadOnlyList<string> Oversize(PlanDocument? was, PlanDocument now)
    {
        var letters = Lettered(now);
        var stood = was is null ? [] : Lettered(was);
        if (letters.Count > MostSteps && letters.Count > stood.Count)
        {
            return [$"The plan has {letters.Count} steps and choices, and the most is {MostSteps}. Work of this size is more than one plan: propose several plans, each with its own address."];
        }

        static bool Single(string letter) => letter.Length == 1 && StepLetters.IsLetter(letter);
        return stood.All(Single)
            ? [.. letters.Where(l => !Single(l) && !stood.Contains(l)).Select(l => $"'{l}' is not a letter a new step or choice takes: it takes one letter from a to z, but not i, l or o.")]
            : [];
    }

    /// <summary>
    /// Why the letters of a plan that is not approved are out of order. Nothing where a letter cannot move: a step is
    /// ticked, another plan waits on a step, or the plan is past the limit.
    /// </summary>
    private static IReadOnlyList<string> OutOfOrder(PlanDocument plan, IReadOnlyList<PlanDocument> plans)
    {
        var letters = Lettered(plan);
        if (letters.Count > MostSteps || plan.Steps.Any(s => s.Ticked)
            || plans.Any(other => other.Address != plan.Address && other.Steps.Any(s => s.After.Any(a => a.Thing == plan.Address && a.Letter is not null))))
        {
            return [];
        }

        var at = letters.Select((letter, i) => (letter, due: StepLetters.At(i + 1))).FirstOrDefault(one => one.letter != one.due);
        return at.letter is null
            ? []
            : [$"Step {at.letter} is written where step {at.due} belongs. Steps and choices are lettered a, b, c in the order written, and `after` and `at` follow."];
    }

    private static List<string> Lettered(PlanDocument plan) => [.. plan.Steps.Where(s => s.Of is null).Select(s => s.Letter).Distinct()];
}
