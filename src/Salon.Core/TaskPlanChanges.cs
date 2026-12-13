namespace Salon.Core;

/// <summary>
/// What a task may change of its plan's document: the boxes of its own steps and parts, ticked with <c>by</c> naming
/// it, and parts written beneath its own steps. Nothing else of the document moves.
/// </summary>
public static class TaskPlanChanges
{
    /// <summary>
    /// The parts, as the document after the task's work writes them, of each step the task split: one with a part
    /// that is new or written anew. Empty where it split none.
    /// </summary>
    public static IReadOnlyList<string> Split(Address plan, string? before, string after)
    {
        var was = before is null ? [] : Plans.Read(plan, before).Steps.Where(s => s.Of is not null).Select(s => (s.Letter, s.Text)).ToHashSet();
        var now = Plans.Read(plan, after);
        var split = now.Steps.Where(s => s.Of is not null && !was.Contains((s.Letter, s.Text))).Select(s => s.Of!).ToHashSet();
        return [.. now.Steps.Where(s => s.Of is { } of && split.Contains(of)).Select(s => Plans.Render(plan, s))];
    }

    /// <summary>
    /// Whether the task and <paramref name="theirs"/> each wrote a part under one number since
    /// <paramref name="before"/>. A merge by lines may take both with no conflict.
    /// </summary>
    public static bool NumberedTwice(Address plan, string before, string after, string theirs)
    {
        var was = Plans.Read(plan, before);
        var there = Plans.Read(plan, theirs);
        return Plans.Read(plan, after).Steps.Any(s => s.Of is not null && was.Find(s.Letter) is null && there.Find(s.Letter) is not null);
    }

    /// <summary>
    /// The document as <paramref name="theirs"/> has it, with what the task did between <paramref name="before"/>
    /// and <paramref name="after"/> to its steps and parts made again. A part the task added under a number that is
    /// another part's there is written under the next free one. No document, and why, where the other side
    /// changed the same step or part, or what comes of it is not a change the task may keep.
    /// </summary>
    public static (string? Text, string? Why) Redo(Address plan, string before, string after, string theirs, IReadOnlyCollection<string> steps, Address? task)
    {
        // A task with no steps of the plan ticks and splits nothing.
        if (steps.Count == 0)
        {
            return (theirs, null);
        }

        var was = Plans.Read(plan, before);
        var now = Plans.Read(plan, after);
        var eol = theirs.Contains("\r\n", StringComparison.Ordinal) ? "\r" : "";
        var lines = theirs.Split('\n').ToList();
        PlanDocument There() => Plans.Read(plan, string.Join('\n', lines));
        var groups = steps.Select(letter => StepLetters.StepOf(letter) ?? letter).Distinct().ToList();

        // Settled before any line is written: a part may come after one that is written later.
        var numbered = Renumbered(was, now, Plans.Read(plan, theirs), groups);
        string Numbered(string letter) => numbered.GetValueOrDefault(letter, letter);
        List<string> Written(PlanStep step)
        {
            var renamed = step with
            {
                Letter = Numbered(step.Letter),
                After = [.. step.After.Select(a => a.Thing == plan && a.Letter is { } letter ? new After(plan, Numbered(letter)) : a)],
                At = step.At is { } at ? Numbered(at) : null,
            };
            return Same(step, renamed)
                ? [.. after.Split('\n')[(step.Line - 1)..step.Last].Select(line => line.TrimEnd('\r') + eol)]
                : [.. Plans.Render(plan, renamed).Split('\n').Select(line => line + eol)];
        }

        void Replace(PlanStep old, IEnumerable<string> by)
        {
            lines.RemoveRange(old.Line - 1, old.Last - old.Line + 1);
            lines.InsertRange(old.Line - 1, by);
        }

        foreach (var group in groups)
        {
            if (was.Find(group) is not { } step || now.Find(group) is not { } done)
            {
                return (null, $"Step {group} is missing from the plan's document.");
            }

            var partsWere = was.PartsOf(group);
            var partsNow = now.PartsOf(group);
            if (partsWere.Count == 0 && partsNow.Count == 0)
            {
                if (Same(step, done))
                {
                    continue;
                }

                if (There().Find(group) is not { } there || There().PartsOf(group).Count > 0 || !(Same(there, step) || Same(there, done)))
                {
                    return (null, $"Step {group} was changed on both sides.");
                }

                Replace(there, Written(done));
                continue;
            }

            if (There().Find(group) is null)
            {
                return (null, $"Step {group} is not in the branch's document.");
            }

            // A step split here and ticked whole there has no place for the parts.
            if (partsWere.Count == 0 && There().Find(group) is { Ticked: true } && There().PartsOf(group).Count == 0)
            {
                return (null, $"Step {group} was changed on both sides.");
            }

            foreach (var part in partsWere)
            {
                var kept = partsNow.FirstOrDefault(p => p.Letter == part.Letter);
                if (kept is not null && Same(part, kept))
                {
                    continue;
                }

                var there = There().Find(part.Letter);
                if (there is null ? kept is not null : !(Same(there, part) || (kept is not null && Same(there, kept))))
                {
                    return (null, $"Part {part.Letter} was changed on both sides.");
                }

                if (there is not null)
                {
                    Replace(there, kept is null ? [] : Written(kept));
                }
            }

            var previous = group;
            foreach (var part in partsNow)
            {
                var letter = Numbered(part.Letter);

                // One there already says the same: a different one has had its number passed over.
                if (partsWere.All(p => p.Letter != part.Letter) && There().Find(letter) is null)
                {
                    lines.InsertRange(There().Find(previous)!.Last, Written(part));
                }

                if (There().Find(letter) is not null)
                {
                    previous = letter;
                }
            }
        }

        // The box of a step that has parts follows them.
        var result = Plans.Tick(plan, string.Join('\n', lines), []);
        return Refusals(plan, theirs, result, steps, task) is { Count: > 0 } refusals ? (null, string.Join(' ', refusals)) : (result, null);
    }

    /// <summary>
    /// The numbers to write the task's new parts under, for those whose own is another part's in the branch's
    /// document: each the next that neither that document nor the task gives.
    /// </summary>
    private static Dictionary<string, string> Renumbered(PlanDocument was, PlanDocument now, PlanDocument there, IReadOnlyList<string> groups)
    {
        var numbered = new Dictionary<string, string>();
        foreach (var group in groups)
        {
            var parts = now.PartsOf(group);
            var next = there.PartsOf(group).Concat(parts)
                .Select(p => int.Parse(p.Letter[(group.Length + 1)..], System.Globalization.CultureInfo.InvariantCulture))
                .DefaultIfEmpty()
                .Max();
            foreach (var part in parts.Where(p => was.Find(p.Letter) is null))
            {
                if (there.Find(part.Letter) is { } taken && !Same(taken, part))
                {
                    numbered[part.Letter] = $"{group}.{++next}";
                }
            }
        }

        return numbered;
    }

    /// <summary>
    /// Why a plan, read before and after it was rewritten, may not be kept as rewritten: each step and part ticked
    /// before that is not there after as it was, under its letter. Whatever was not ticked may be changed.
    /// </summary>
    public static IReadOnlyList<string> Unkept(PlanDocument was, PlanDocument now)
    {
        var refusals = new List<string>();
        foreach (var step in was.Steps.Where(s => s.Ticked))
        {
            var kept = now.Find(step.Letter);
            if (kept is not null && Same(step, kept))
            {
                continue;
            }

            var moved = now.Steps.FirstOrDefault(n => n.Letter != step.Letter && Same(step with { Letter = n.Letter, Of = n.Of }, n) && !was.Steps.Any(w => Same(w, n)));
            var done = moved is not null ? $"re-lettered {moved.Letter}" : kept is null ? "removed" : "changed";
            refusals.Add($"Ticked {(step.Of is null ? "step" : "part")} {step.Letter} is {done}. A rewrite keeps what is ticked as it is, with its letter.");
        }

        return refusals;
    }

    /// <summary>
    /// Why the document, read before and after the task's work, holds a change the task may not keep; empty where
    /// it may. <paramref name="steps"/> are the letters of the task's steps and parts in this plan.
    /// </summary>
    public static IReadOnlyList<string> Refusals(Address plan, string before, string after, IReadOnlyCollection<string> steps, Address? task)
    {
        if (before == after)
        {
            return [];
        }

        if (task is null || steps.Count == 0)
        {
            return [$"This task builds no step of {plan}, so it leaves the plan's document as it is."];
        }

        var was = Plans.Read(plan, before);
        var now = Plans.Read(plan, after);
        var refusals = Plans.Brought(was, now).Select(p => p.Message).ToList();
        if (refusals.Count > 0)
        {
            return refusals;
        }

        var groups = steps.Select(letter => StepLetters.StepOf(letter) ?? letter).Distinct().ToList();
        if (groups.FirstOrDefault(group => was.Find(group) is null || now.Find(group) is null) is { } missing)
        {
            return [$"Step {missing} is missing from the plan's document. A task leaves its steps in the document."];
        }

        if (!Outline(before, was, groups).SequenceEqual(Outline(after, now, groups)))
        {
            refusals.Add($"The plan's document is changed outside {And(groups.Select(g => $"step {g}"))}. A task ticks its own steps and parts, and writes parts beneath them; nothing else.");
        }

        foreach (var group in groups)
        {
            refusals.AddRange(Group(group, was, now, steps, task.Value));
        }

        return refusals;
    }

    /// <summary>
    /// The document's lines with the lines of each of these steps written as one mark, and those of its parts
    /// left out. Any other line, between the parts or not, stays.
    /// </summary>
    private static List<string> Outline(string text, PlanDocument plan, IReadOnlyList<string> groups)
    {
        var lines = text.Split('\n').Select(line => line.TrimEnd('\r')).ToList();
        var marks = groups.ToDictionary(group => plan.Find(group)!.Line - 1, group => $"\0{group}");
        var steps = plan.Steps
            .Where(s => groups.Contains(s.Of ?? s.Letter))
            .SelectMany(s => Enumerable.Range(s.Line - 1, s.Last - s.Line + 1))
            .ToHashSet();
        return [.. lines.Select((line, at) => marks.TryGetValue(at, out var mark) ? mark : steps.Contains(at) ? null : line).OfType<string>()];
    }

    private static IEnumerable<string> Group(string group, PlanDocument was, PlanDocument now, IReadOnlyCollection<string> steps, Address task)
    {
        var step = was.Find(group)!;
        var changed = now.Find(group)!;
        var partsWere = was.PartsOf(group);
        var partsNow = now.PartsOf(group);
        if (!Same(step with { Ticked = false, By = null }, changed with { Ticked = false, By = null }))
        {
            yield return $"Step {group}'s line is changed. A task ticks the box of its step, or writes parts beneath it, and leaves its line as it is.";
        }

        if (partsNow.Count == 0)
        {
            if (partsWere.Count > 0)
            {
                yield return $"Step {group}'s parts are taken away. A part, once written, stays.";
            }
            else if (step.Ticked && !changed.Ticked)
            {
                yield return $"Step {group} is unticked. A task ticks its steps and unticks none.";
            }
            else if (changed.Ticked && (!step.Ticked || changed.By != step.By) && changed.By != task)
            {
                yield return $"Step {group} is ticked without naming the task. It is written `[[{group}]] {{by {task}}}`.";
            }

            yield break;
        }

        if (changed.By != step.By)
        {
            yield return $"Step {group} is split, and its line is marked `by`. Its parts carry `by`, and its box follows them.";
        }

        var held = steps.Contains(group)
            ? partsWere.Where(p => !p.Ticked).Select(p => p.Letter).ToHashSet()
            : partsWere.Where(p => steps.Contains(p.Letter)).Select(p => p.Letter).ToHashSet();
        var kept = partsWere.Where(p => !held.Contains(p.Letter)).ToList();
        foreach (var part in kept.Where(p => !partsNow.Any(n => Same(p, n))))
        {
            yield return $"Part {part.Letter} is changed or taken away. It is not this task's, and stays as it is.";
        }

        var written = partsNow.Where(n => !kept.Any(p => Same(p, n))).ToList();
        foreach (var part in written)
        {
            if (partsWere.Any(p => p.Letter == part.Letter) && !held.Contains(part.Letter))
            {
                continue;
            }

            if ((part.Human && !step.Human) || (part.Spends && !step.Spends))
            {
                yield return $"Part {part.Letter} is marked human or spends, and step {group} is not. A part says what of its step's work it is, and what it comes after.";
            }

            if (part.Ticked && part.By != task)
            {
                yield return $"Part {part.Letter} is ticked without naming the task. It is written `[[{part.Letter}]] {{by {task}}}`.";
            }

            if (partsWere.FirstOrDefault(p => p.Letter == part.Letter) is { Ticked: true } && !part.Ticked)
            {
                yield return $"Part {part.Letter} is unticked. A task ticks its parts and unticks none.";
            }
        }

        var gone = held.Where(letter => !partsNow.Any(p => p.Letter == letter)).ToList();
        if (gone.Count > 0 && !written.Any(p => partsWere.All(w => w.Letter != p.Letter)))
        {
            yield return gone.Count == 1
                ? $"Part {gone[0]} is taken away with no part in its place. A part of the task's is ticked, or written again as parts."
                : $"Parts {And(gone)} are taken away with no part in their place. A part of the task's is ticked, or written again as parts.";
        }
    }

    /// <summary>Whether two steps say the same, wherever they are written.</summary>
    private static bool Same(PlanStep one, PlanStep other) =>
        one.Letter == other.Letter && one.Of == other.Of && one.Ticked == other.Ticked && one.By == other.By
        && one.After.SequenceEqual(other.After) && one.Human == other.Human && one.Spends == other.Spends
        && one.Gate == other.Gate && one.Planning == other.Planning && one.Dropped == other.Dropped
        && one.Small == other.Small && one.Large == other.Large && one.Text == other.Text
        && one.Choice == other.Choice && one.At == other.At && one.Unawaited == other.Unawaited && one.Beneath.SequenceEqual(other.Beneath);

    private static string And(IEnumerable<string> items)
    {
        var list = items.ToList();
        return list.Count <= 1 ? string.Concat(list) : $"{string.Join(", ", list[..^1])} and {list[^1]}";
    }
}
