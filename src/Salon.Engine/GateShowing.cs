using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>What a plan's owner adds to a gate held for it: quotations, findings and choices.</summary>
public sealed class GateShowing(TimeProvider time, GateQuoting quoting)
{
    private const int LineLimit = 1000;

    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    private sealed record Option(string? Label, string? LeadsTo, string? CostToUndo);

    private sealed record Choice(
        string? Question, Option[]? Options, string? Recommended, string? Why, string[]? Does, string[]? Waits, bool Unawaited);

    /// <returns>Why the call is refused, or null where the gate now holds what was given.</returns>
    public string? Add(IRepository repository, PlanLog log, string quotes, string findings, string choices)
    {
        var plan = log.Plan;
        var state = log.State();
        if (state is not { HeldGate: { } held, Branch: { } branch, Document: { } path })
        {
            return "No gate of the plan is held for you. A gate is added to in the turn salon tells you of its passed checks.";
        }

        if (repository.ReadFileAt(repository.ResolveBranch(branch), path) is not { } text)
        {
            return $"The plan's document, {path}, is not on {branch}.";
        }

        var reads = new List<string>();
        foreach (var line in Lines(quotes))
        {
            var bare = line.StartsWith("- ", StringComparison.Ordinal) ? line[2..].Trim() : line;
            var read = bare.StartsWith("Read:", StringComparison.Ordinal) ? bare : $"Read: {bare}";
            if (read.Length > LineLimit || GateLines.Parse(read) is null)
            {
                return $"'{Cut(line)}' is not a reference a `Read:` line writes.";
            }

            reads.Add(read);
        }

        List<string> said = [.. Lines(findings)];
        if (said.Any(finding => finding.Length > LineLimit))
        {
            return $"A finding is at most {LineLimit} characters.";
        }

        Choice[] asked;
        try
        {
            asked = choices.Length == 0 ? [] : JsonSerializer.Deserialize<Choice[]>(choices, Json) ?? [];
        }
        catch (JsonException e)
        {
            return $"`choices` is not an array of choices: {e.Message}";
        }

        var standing = state.WithAdded(text);
        var added = new List<AddedChoice>();
        var addedText = standing;
        foreach (var choice in asked)
        {
            if (string.IsNullOrWhiteSpace(choice?.Question) || (choice.Options ?? (choice.Does is { Length: > 0 } ? [] : null)) is not { } options)
            {
                return "Every choice has a `question`, and its `options` or, for a choice of ticks, its `does`.";
            }

            var recommendation = choice.Recommended?.Trim() ?? "";
            if (recommendation.Length > 0 && !(recommendation.Length == 1 && recommendation[0] >= 'a' && recommendation[0] < 'a' + options.Length))
            {
                return $"'{Cut(recommendation)}' is the letter of no option. In `recommended`, give an option's letter: `a` for the first.";
            }

            var waits = new List<string>();
            foreach (var given in choice.Waits ?? [])
            {
                var letter = (given ?? "").Trim();
                if (letter.StartsWith(plan.ToString(), StringComparison.Ordinal))
                {
                    letter = letter[plan.ToString().Length..];
                }

                if (letter.Length == 0 || Plans.Read(plan, addedText).Find(letter) is not { } step)
                {
                    return $"'{Cut(given ?? "")}' is not a step of {plan}.";
                }

                if (step.Ticked)
                {
                    return $"Step {plan}{letter} is done, so it cannot wait on a choice.";
                }

                if (state.Tasks.Any(task => !task.NeverBegan && !task.Discarded && task.Steps.Contains(letter)))
                {
                    return $"A task has already begun on step {plan}{letter}, so it cannot wait on a choice.";
                }

                waits.Add(letter);
            }

            if (waits.Count == 0 && !choice.Unawaited)
            {
                return "With each choice, name the steps that wait on it in `waits`, or set `unawaited` to true.";
            }

            var beneath = options
                .Select((option, i) =>
                {
                    var id = (char)('a' + i);
                    var recommended = recommendation == id.ToString() ? "(recommended) " : "";
                    return $"{id}) {recommended}{Cell(option?.Label)} | {Cell(option?.LeadsTo)} | {Cell(option?.CostToUndo)}";
                })
                .ToList();
            if (!string.IsNullOrWhiteSpace(choice.Why))
            {
                beneath.Add($"Why: {Line(choice.Why)}");
            }

            beneath.AddRange((choice.Does ?? []).Select(does => $"Does: {Line(does ?? "")}"));
            var next = new AddedChoice(Plans.FreeLetter(Plans.Read(plan, addedText)), Line(choice.Question), beneath, waits, choice.Unawaited);
            added.Add(next);
            addedText = Plans.WithAdded(plan, addedText, [new GateAdded { Gate = held.Gate, Choices = [next] }]);
        }

        if (added.Count > 0 && Refusals(repository, plan, state, standing, addedText) is { Count: > 0 } refusals)
        {
            return string.Join(" ", refusals.Take(5));
        }

        if (reads.Count + said.Count + added.Count == 0)
        {
            return "Nothing was given to add.";
        }

        if (log.Append(time, now => now.HeldGate == held ? new GateAdded { Gate = held.Gate, Reads = reads, Findings = said, Choices = added } : null) is null)
        {
            return "The gate is no longer held: it is shown to the user.";
        }

        quoting.Record(repository, log, held.Gate, held.Commit);
        return null;
    }

    private static List<string> Refusals(IRepository repository, Address plan, PlanState state, string standing, string addedText)
    {
        var was = Plans.Read(plan, standing) with { Approved = true };
        var root = repository.MainRootFolder;
        var after = PlanFiles.WithNamed(root, Plans.Read(plan, addedText) with { Approved = true });
        var current = CurrentPlans.Read(root, () => repository);
        IReadOnlyList<PlanDocument> plans = [.. current.Documents.Where(other => other.Address != plan), after];
        return
        [
            .. Plans.Oversize(was, after),
            .. Plans.Brought(was, after).Select(p => p.Message),
            .. Plans.DoesAdded(was, after, [.. plans.Where(other => other.Address != plan)]).Select(p => p.Message),
            .. Plans.TogetherAdded(was, after, [.. plans.Where(other => other.Address != plan)]).Select(p => p.Message),
            .. PlanRuns.Refusals(plan, plans, state.Budget, state.Territory, Policy.ProtectedPaths(ConfigLoader.Load(root)), DraftedPlans.Read(repository)),
            .. current.Refusals(plan, plans),
        ];
    }

    private static IEnumerable<string> Lines(string given) =>
        given.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    private static string Line(string given) => string.Join(' ', Lines(given));

    private static string Cell(string? given) => Line(given ?? "").Replace('|', '/');

    private static string Cut(string given) => given.Length <= 80 ? given : given[..80];
}
