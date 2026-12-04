namespace Salon.Core;

/// <summary>An approved plan, its document as it stands on the plan's branch.</summary>
public sealed record PlanOnBranch(PlanDocument Document, PlanState State);

/// <summary>
/// Which steps may run at the same time: two that a task does, unticked and not dropped, where neither comes after
/// the other, directly or through others.
/// </summary>
public static class PlanSideBySide
{
    /// <summary>The plan was declined, or its last gate has landed.</summary>
    public static bool Ended(PlanState state) =>
        state.Declined is not null
        || (state.Steps.LastOrDefault(s => s.Gate && !s.Dropped) is { } last && state.Landed.Any(landed => landed.Gate == last.Letter));

    /// <summary>
    /// A line for each step and part of <paramref name="plan"/> that may run beside another, naming those: its own by
    /// their letters, then those of other approved plans by their addresses. <paramref name="plans"/> is every plan of
    /// the checkout. A plan in <paramref name="approved"/> is read as its branch has it, and one that has ended, or is
    /// <paramref name="plan"/> itself, has no step named.
    /// </summary>
    public static IReadOnlyList<string> Lines(PlanDocument plan, IReadOnlyList<PlanDocument> plans, IReadOnlyList<PlanOnBranch> approved)
    {
        var branches = approved.Where(a => a.Document.Address != plan.Address).ToDictionary(a => a.Document.Address);
        var documents = plans.DistinctBy(p => p.Address).ToDictionary(p => p.Address);
        foreach (var (address, other) in branches)
        {
            documents[address] = other.Document;
        }

        documents[plan.Address] = plan;

        var before = new Dictionary<StepAddress, HashSet<StepAddress>>();
        var own = ToDo(plan).ToList();
        var others = branches.Values
            .Where(other => !Ended(other.State))
            .OrderBy(other => other.Document.Address.Prefix, StringComparer.Ordinal).ThenBy(other => other.Document.Address.Number)
            .SelectMany(other => ToDo(other.Document))
            .ToList();

        var lines = new List<string>();
        foreach (var step in own)
        {
            var beside = own.Where(other => other != step && Apart(step, other)).Select(other => other.Letter)
                .Concat(others.Where(other => Apart(step, other)).Select(other => other.ToString()))
                .ToList();
            if (beside.Count > 0)
            {
                lines.Add($"{step.Letter}: {string.Join(", ", beside)}");
            }
        }

        return lines;

        bool Apart(StepAddress one, StepAddress other) => !Before(one).Contains(other) && !Before(other).Contains(one);

        // Everything a step comes after. Waiting on a split step is waiting on its parts.
        HashSet<StepAddress> Before(StepAddress step)
        {
            if (before.TryGetValue(step, out var found))
            {
                return found;
            }

            found = before[step] = [];
            var left = new Stack<StepAddress>(WaitsOn(step));
            while (left.TryPop(out var next))
            {
                if (!found.Add(next))
                {
                    continue;
                }

                foreach (var further in WaitsOn(next).Concat(documents[next.Plan].PartsOf(next.Letter).Select(part => new StepAddress(next.Plan, part.Letter))))
                {
                    left.Push(further);
                }
            }

            return found;
        }

        IEnumerable<StepAddress> WaitsOn(StepAddress at)
        {
            var document = documents[at.Plan];
            if (document.Find(at.Letter) is not { Dropped: false } step)
            {
                yield break;
            }

            // A part comes after what its step does as well as its own.
            foreach (var waiting in new[] { step, step.Of is null ? null : document.Find(step.Of) }.OfType<PlanStep>())
            {
                foreach (var letter in document.WaitsOn(waiting))
                {
                    yield return new StepAddress(at.Plan, letter);
                }

                foreach (var after in waiting.After.Where(a => a.Thing != at.Plan && documents.ContainsKey(a.Thing)))
                {
                    var other = documents[after.Thing];
                    if (after.Letter is not { } letter)
                    {
                        foreach (var held in other.Steps.Where(s => !s.Dropped))
                        {
                            yield return new StepAddress(after.Thing, held.Letter);
                        }

                        continue;
                    }

                    yield return new StepAddress(after.Thing, letter);

                    // A step of another plan is had once the gate that carries it lands, unless it was done before that plan was approved.
                    var done = branches.TryGetValue(after.Thing, out var running)
                        ? running.State.Steps.Any(s => s.Letter == letter && s.Ticked)
                        : other.Find(letter) is { Ticked: true };
                    if (!done && other.GateCarrying(letter) is { } gate)
                    {
                        yield return new StepAddress(after.Thing, gate.Letter);
                    }
                }
            }
        }
    }

    /// <summary>The steps and parts of a plan that a task has still to do. A split step is done through its parts.</summary>
    private static IEnumerable<StepAddress> ToDo(PlanDocument plan) =>
        plan.Steps
            .Where(step => step is { Runs: true, Ticked: false, Gate: false, Planning: false }
                && plan.PartsOf(step.Letter).Count == 0
                && (step.Of is null || plan.Find(step.Of) is { Runs: true }))
            .DistinctBy(step => step.Letter)
            .Select(step => new StepAddress(plan.Address, step.Letter));
}
