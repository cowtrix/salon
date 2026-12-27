namespace Salon.Core;

public static partial class Plans
{
    /// <summary>The most steps and choices a plan that is not approved has, parts not counted: one for each single letter salon gives.</summary>
    public static int MostSteps => StepLetters.Alphabet.Length;

    /// <summary>How many past <see cref="MostSteps"/> a change may take an approved plan: <c>aa</c> to <c>ah</c>.</summary>
    public const int MostStepsPast = 8;

    /// <summary>
    /// Why a new plan, or <paramref name="was"/> as changed, is more than one plan holds. An approved
    /// <paramref name="now"/> may hold <see cref="MostStepsPast"/> more. Only what is added is refused, so a plan
    /// already past the limit is kept. <see cref="Check"/> leaves this out for that reason.
    /// </summary>
    public static IReadOnlyList<string> Oversize(PlanDocument? was, PlanDocument now)
    {
        var letters = Lettered(now);
        var stood = was is null ? [] : Lettered(was);
        var most = now.Approved ? MostSteps + MostStepsPast : MostSteps;
        if (letters.Count > most && letters.Count > stood.Count)
        {
            return [now.Approved
                ? $"The plan has {letters.Count} steps and choices, and the most for an approved plan is {most}. Further work is a new plan."
                : $"The plan has {letters.Count} steps and choices, and the most is {most}. Work of this size is more than one plan: propose several plans, each with its own address."];
        }

        // A plan that holds a label salon does not give, such as f2c, is not held to salon's letters.
        if (!stood.All(StepLetters.IsLetter))
        {
            return [];
        }

        // Past the single letters, one is taken only where the plan uses every letter before it.
        bool Takes(string letter) => StepLetters.Index(letter) is var at and > 0
            && (at <= MostSteps || (now.Approved && Enumerable.Range(1, at - 1).All(i => letters.Contains(StepLetters.At(i)))));
        var past = now.Approved ? ", or where all those are used aa, ab and on in order" : "";
        return [.. letters.Where(l => !stood.Contains(l) && !Takes(l)).Select(l => $"'{l}' is not a letter a new step or choice takes: it takes one letter from a to z, but not i, l or o{past}.")];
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
