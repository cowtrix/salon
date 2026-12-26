namespace Salon.Core;

/// <summary>
/// What a task a Specialist delegated may do: only what every bound on it allows together. SAL-CN-2. A plan's
/// territory, which takes the place of a step's scope in any other task, is here one more bound on it. The parent's
/// bound, the repository's Desk, is the repository less its protected paths and the rights it offers. No I/O.
/// </summary>
/// <param name="Grant">The Specialist's effective grant as it stands now.</param>
/// <param name="Territory">What the task's plan lets its tasks write; null for a task of no plan.</param>
public sealed record DelegatedAuthority(Specialist Grant, IReadOnlyList<string>? Territory, IReadOnlyList<string> Protected)
{
    public string Name => Grant.Definition.Name;

    /// <summary>Whether a step may write a path: its own scope and every other bound allow it.</summary>
    public bool Writes(Step step, string path) =>
        Globs.MatchesAny(step.WriteScope, path) && Within(path) && !Globs.MatchesAny(Protected, path, ignoreCase: true);

    /// <summary>Whether a path is within the bounds that are the same for every step: the grant's territory and the plan's.</summary>
    public bool Within(string path) =>
        Globs.MatchesAny(Grant.Writes, path) && (Territory is null || Globs.MatchesAny(Territory, path));

    /// <summary>Why the task may not run the workflow under the grant; empty when it may.</summary>
    /// <param name="grantName">
    /// What a grant would name the workflow by, as <see cref="Workflow.GrantName"/> or <see cref="TaskState.WorkflowGrantName"/>
    /// gives it; null where no grant can name it. The id inside the workflow is never compared with the grant.
    /// </param>
    public IReadOnlyList<string> Refusals(Workflow workflow, string? grantName)
    {
        var problems = new List<string>();
        if (grantName is null)
        {
            problems.Add($"Specialist {Name} may not run the workflow '{workflow.Id}': it is neither built in nor a file of "
                + "docs/salon/workflows/, so no grant names it.");
        }
        else if (!Grant.Definition.Workflows.Contains(grantName, StringComparer.Ordinal))
        {
            problems.Add($"Specialist {Name} may not run the workflow '{grantName}': its grant permits {Listed(Grant.Definition.Workflows)}.");
        }

        foreach (var step in workflow.Steps.Where(step => step.Kind == StepKind.Author))
        {
            foreach (var right in Rights.HeldBy(step).Where(right => !Covers(right)))
            {
                problems.Add($"Step '{step.Id}' is granted '{right.Name}'"
                    + (right.Any ? " for any host" : right.Hosts is { Count: > 0 } hosts ? $" for {string.Join(", ", hosts)}" : "")
                    + $", which the grant of Specialist {Name} does not reach.");
            }

            if (step.WriteScope.Count > 0 && !CanWriteSomething(step))
            {
                problems.Add($"Step '{step.Id}' could write nothing: no path is within its scope ({Listed(step.WriteScope)}), "
                    + $"the territory of Specialist {Name} ({Listed(Grant.Writes)})"
                    + (Territory is null ? "" : $", the plan's territory ({Listed(Territory)})")
                    + " and outside the protected paths, all at once.");
            }
        }

        return problems;
    }

    /// <summary>What an agent of the task is told besides its step's own scope.</summary>
    public string Told() =>
        $"## What else bounds this task's writing\nThe Specialist {Name} delegated this task. A path may be written only where the step's scope allows it and it is also within "
        + $"the Specialist's territory: {Listed(Grant.Writes)}"
        + (Territory is null ? "" : $"; and within the plan's territory: {Listed(Territory)}")
        + ". Protected paths may not be written. A change outside any of these is refused.";

    private static string Listed(IReadOnlyList<string> items) => items.Count == 0 ? "nothing" : string.Join(", ", items);

    private bool Covers(StepRight right)
    {
        if (Grant.Definition.Rights.FirstOrDefault(r => r.Name == right.Name) is not { } granted)
        {
            return false;
        }

        if (right.Name != Rights.WebRead || granted.Any)
        {
            return true;
        }

        return !right.Any && (right.Hosts ?? []).All(h => (granted.Hosts ?? []).Contains(h, StringComparer.OrdinalIgnoreCase));
    }

    private bool CanWriteSomething(Step step)
    {
        IReadOnlyList<IReadOnlyList<string>> bounds = Territory is null
            ? [step.WriteScope, Grant.Writes]
            : [step.WriteScope, Grant.Writes, Territory];
        return GlobIntersection.Any(bounds, Protected);
    }
}

/// <summary>
/// Whether some path is matched by a pattern of every set and by none of those left out, as <see cref="Globs.Matches"/>
/// reads patterns. The patterns are run together over paths built a character at a time.
/// </summary>
internal static class GlobIntersection
{
    /// <summary>Beyond this many states the answer is yes: each path written is still checked by itself.</summary>
    private const int Most = 20_000;

    private enum Kind { Literal, One, Star, Deep, DeepFolder }

    private readonly record struct Token(Kind Kind, char Literal);

    /// <param name="without">Matched ignoring case, as protected paths are, unless <paramref name="withoutIgnoresCase"/> is false, as for a write scope.</param>
    /// <param name="alsoIgnoringCase">One more set a pattern of which must match, ignoring case.</param>
    public static bool Any(IReadOnlyList<IReadOnlyList<string>> every, IReadOnlyList<string> without, bool withoutIgnoresCase = true, IReadOnlyList<string>? alsoIgnoringCase = null)
    {
        IReadOnlyList<IReadOnlyList<string>> required = alsoIgnoringCase is null ? every : [.. every, alsoIgnoringCase];
        Token[][][] sets = [.. required.Append(without).Select(set => set.Select(Parse).ToArray())];
        bool IgnoresCase(int set) => set == sets.Length - 1 ? withoutIgnoresCase : set >= every.Count;
        var literals = sets.SelectMany(s => s).SelectMany(p => p).Where(t => t.Kind == Kind.Literal).Select(t => t.Literal).ToHashSet();
        // One character no pattern names stands for all of them.
        var other = Enumerable.Range('a', 2000).Select(i => (char)i).First(c => !literals.Contains(c) && !literals.Contains(char.ToUpperInvariant(c)));
        char[] alphabet = [.. literals.Append('/').Append(other).Distinct()];

        var start = sets.Select(set => Closed(set, set.Select((_, p) => (p, 0)))).ToArray();
        var seen = new HashSet<string>();
        var open = new Queue<(HashSet<(int, int)>[] States, bool SegmentStart)>();
        open.Enqueue((start, true));
        while (open.TryDequeue(out var at))
        {
            foreach (var c in alphabet)
            {
                if (c == '/' && at.SegmentStart)
                {
                    continue;
                }

                var next = new HashSet<(int, int)>[sets.Length];
                for (var i = 0; i < sets.Length; i++)
                {
                    next[i] = Step(sets[i], at.States[i], c, IgnoresCase(i));
                }

                if (next.Take(sets.Length - 1).Any(states => states.Count == 0))
                {
                    continue;
                }

                if (c != '/' && next.Select((states, i) => Accepts(sets[i], states) == (i < sets.Length - 1)).All(ok => ok))
                {
                    return true;
                }

                var key = (c == '/' ? "/" : "") + string.Join('|', next.Select(states => string.Join(',', states.Order())));
                if (seen.Add(key))
                {
                    if (seen.Count > Most)
                    {
                        return true;
                    }

                    open.Enqueue((next, c == '/'));
                }
            }
        }

        return false;
    }

    private static Token[] Parse(string pattern)
    {
        var p = Globs.Normalize(pattern);
        var tokens = new List<Token>();
        for (var i = 0; i < p.Length; i++)
        {
            if (p[i] == '*' && i + 1 < p.Length && p[i + 1] == '*')
            {
                var folder = i + 2 < p.Length && p[i + 2] == '/';
                tokens.Add(new(folder ? Kind.DeepFolder : Kind.Deep, default));
                i += folder ? 2 : 1;
            }
            else
            {
                tokens.Add(p[i] switch { '*' => new(Kind.Star, default), '?' => new(Kind.One, default), var c => new(Kind.Literal, c) });
            }
        }

        return [.. tokens];
    }

    // A state is a pattern and twice the place in it, one more while inside a "**/".
    private static HashSet<(int, int)> Closed(Token[][] set, IEnumerable<(int, int)> states)
    {
        var closed = new HashSet<(int, int)>();
        foreach (var (p, state) in states)
        {
            var at = state;
            while (closed.Add((p, at)) && at % 2 == 0 && at / 2 < set[p].Length && set[p][at / 2].Kind is Kind.Star or Kind.Deep or Kind.DeepFolder)
            {
                at += 2;
            }
        }

        return closed;
    }

    private static HashSet<(int, int)> Step(Token[][] set, HashSet<(int, int)> states, char c, bool ignoreCase)
    {
        var next = new List<(int, int)>();
        foreach (var (p, state) in states)
        {
            var i = state / 2;
            if (i >= set[p].Length)
            {
                continue;
            }

            var token = set[p][i];
            if (state % 2 == 1 || token.Kind == Kind.DeepFolder)
            {
                next.Add((p, (2 * i) + 1));
                if (c == '/')
                {
                    next.Add((p, state - (state % 2) + 2));
                }
            }
            else if (token.Kind == Kind.Deep || (token.Kind == Kind.Star && c != '/'))
            {
                next.Add((p, state));
            }
            else if ((token.Kind == Kind.One && c != '/')
                || (token.Kind == Kind.Literal && (c == token.Literal || (ignoreCase && char.ToUpperInvariant(c) == char.ToUpperInvariant(token.Literal)))))
            {
                next.Add((p, state + 2));
            }
        }

        return Closed(set, next);
    }

    private static bool Accepts(Token[][] set, HashSet<(int, int)> states) =>
        states.Any(s => s.Item2 == 2 * set[s.Item1].Length);
}
