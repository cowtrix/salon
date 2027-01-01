namespace Salon.Core;

/// <summary>A group of the list of a plan's steps.</summary>
/// <param name="Gate">The gate's letter; null for the steps that no gate lands and that wait on none.</param>
/// <param name="After">No gate lands the rows: they wait on <see cref="Gate"/>.</param>
/// <param name="Rows">The steps, in order of work.</param>
public sealed record PlanStepGroup(string? Gate, bool After, IReadOnlyList<PlanStepView> Rows)
{
    /// <summary>
    /// The steps under the gates that land them, in order of work. No row stands above a row of its group that it
    /// waits on, and no group above one it waits on; otherwise both keep the order written. Those that no gate lands
    /// stand below the last gate they wait on, or last where they wait on none.
    /// </summary>
    public static IReadOnlyList<PlanStepGroup> Of(IReadOnlyList<PlanStepView> steps)
    {
        // A draft may give a letter twice, which its refusals say: the first of it is listed.
        steps = [.. steps.DistinctBy(step => step.Letter)];

        // A part has no row, so a wait on one is a wait on its step.
        var whole = steps.SelectMany(step => step.Parts.Prepend(step).Select(one => (one.Letter, Step: step.Letter)))
            .DistinctBy(pair => pair.Letter)
            .ToDictionary(pair => pair.Letter, pair => pair.Step);
        IEnumerable<string> Waits(PlanStepView step) => step.Parts.Prepend(step)
            .SelectMany(one => one.After.Concat(one.AfterThroughChoices))
            .Select(letter => whole.GetValueOrDefault(letter))
            .OfType<string>()
            .Where(letter => letter != step.Letter);

        // The gates that land a step or that a step no gate lands stands below, in the order written.
        var gates = steps.Select(step => step.Letter)
            .Where(gate => steps.Any(step => (step.LandsAt ?? step.Follows) == gate))
            .ToList();
        IEnumerable<string> GatesBefore(string gate) => steps
            .Where(step => step.LandsAt == gate)
            .SelectMany(Waits)
            .Select(on => steps.First(step => step.Letter == on).LandsAt)
            .OfType<string>()
            .Where(before => before != gate);

        var groups = new List<PlanStepGroup>();
        foreach (var gate in InOrder(gates, GatesBefore))
        {
            Add(gate, false, steps.Where(step => step.LandsAt == gate));
            Add(gate, true, steps.Where(step => step.LandsAt is null && step.Follows == gate));
        }

        Add(null, false, steps.Where(step => step.LandsAt is null && step.Follows is null));
        return groups;

        void Add(string? gate, bool after, IEnumerable<PlanStepView> these)
        {
            var rows = these.ToList();
            if (rows.Count > 0)
            {
                // The gate waits on every step it lands, so it stands last, whether or not that is written.
                groups.Add(new(gate, after, InOrder(rows, step => !after && step.Letter == gate
                    ? rows.Where(other => other.Letter != gate)
                    : Waits(step).Select(on => rows.Find(other => other.Letter == on)).OfType<PlanStepView>())));
            }
        }
    }

    /// <summary>
    /// <paramref name="items"/> with none above one it waits on, otherwise in the order given. Where what is left waits
    /// in a circle, as two split steps may through their parts, the first of it is taken.
    /// </summary>
    private static List<T> InOrder<T>(IReadOnlyList<T> items, Func<T, IEnumerable<T>> waitsOn) where T : class
    {
        var left = items.ToList();
        var ordered = new List<T>();
        while (left.Count > 0)
        {
            var next = left.Find(item => !waitsOn(item).Any(left.Contains)) ?? left[0];
            left.Remove(next);
            ordered.Add(next);
        }

        return ordered;
    }
}
