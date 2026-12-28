using Salon.Core;
using Salon.Engine;
using Salon.UI;

namespace Salon.Cli;

/// <summary>A Desk's proposal as a terminal shows it: what the page's preview shows of it, and what it reshapes.</summary>
internal static class ProposalText
{
    /// <summary>Whether it is one the person has to answer, as <see cref="WaitRule.OpenItems"/> counts them.</summary>
    public static bool WaitsOnPerson(Proposal proposal) => proposal.Open || proposal is { Waiting: true, Held: true };

    /// <param name="forks">The forks that hold it, as <see cref="ForkHoldWords"/> names them; empty where none does.</param>
    public static string State(Proposal proposal, string forks) => proposal switch
    {
        { Withdrawn: true } => "Withdrawn by the Desk",
        { Dropped: true } => "Wait dropped",
        { Waiting: true, HeldFor: { } held } => $"Held: {held.Why}{(forks.Length > 0 ? $"; also waiting on {forks}" : "")}",
        { Waiting: true } => $"Waiting on {string.Join(", ", (proposal.Asked.After ?? []).Append(forks).Where(on => on.Length > 0))}",
        { Decided.Approved: true } => "Approved",
        { Decided: not null } => "Declined",
        _ => $"Waiting on you{(forks.Length > 0 ? $"; held by {forks}" : "")}",
    };

    public static string Line(Proposal proposal, string forks) => $"{proposal.Asked.Id}  {proposal.Asked.Name}: {State(proposal, forks)}";

    /// <summary>The whole proposal. <paramref name="task"/> is how its task is referred to, where it has one.</summary>
    public static IEnumerable<string> Whole(Proposal proposal, string? task, string forks)
    {
        var asked = proposal.Asked;
        yield return Line(proposal, forks);
        if (task is not null)
        {
            yield return $"Task: {task}";
        }

        if (proposal.Decided?.Note is { Length: > 0 } note)
        {
            yield return $"Note: {note}";
        }

        yield return $"Workflow: {asked.Workflow}";
        if (asked.Assembled is { } assembled)
        {
            foreach (var step in assembled.Steps)
            {
                yield return $"  {Step(step)}";
            }

            foreach (var loop in assembled.Loops)
            {
                yield return $"  When {loop.From} fails, back to {loop.BackTo}, at most {loop.Limit} times";
            }
        }
        else
        {
            foreach (var step in asked.Named?.Steps ?? [])
            {
                if (Model(step) is { } model)
                {
                    yield return $"  {step.Id}: {model}";
                }
            }
        }

        foreach (var line in Changes(asked))
        {
            yield return line;
        }

        if (asked.After is { Count: > 0 } after)
        {
            yield return $"After: {string.Join(", ", after)}";
        }

        yield return Budget(asked);

        var steps = (asked.Assembled ?? asked.Named)?.Steps ?? [];
        foreach (var step in steps.Where(s => s.Rights is { Count: > 0 }))
        {
            yield return $"Rights of {step.Id}: {string.Join("; ", step.Rights!.Select(Format.Right))}";
        }

        if (steps.Any(s => s.Rights?.Any(r => r.Any) == true))
        {
            yield return "Approving grants unrestricted web access.";
        }

        if (asked.Why.Length > 0)
        {
            yield return $"Why here: {asked.Why}";
        }

        yield return "";
        yield return proposal.Decided?.Description ?? asked.Description;
    }

    /// <summary>What an approval or a start says of what was approved. <paramref name="task"/> is null where the approval waits.</summary>
    public static IEnumerable<string> Account(TaskProposed asked, string? task) =>
        [$"{asked.Id}  {asked.Name}", .. task is null ? [] : new[] { $"Task: {task}" }, $"Workflow: {asked.Workflow}", Budget(asked), .. Changes(asked)];

    private static string Budget(TaskProposed asked) => $"Budget: {(asked.Budget > 0 ? $"{Format.Tokens(asked.Budget)} tokens" : "Default")}";

    private static IEnumerable<string> Changes(TaskProposed asked)
    {
        if (asked.Mends is { } mends)
        {
            yield return $"Mends: {mends.Step}";
        }

        if (asked.Builds is { Count: > 0 } builds)
        {
            yield return $"Builds: {string.Join(", ", builds)}";
        }

        if (asked.Rewrites is { Length: > 0 } rewrites)
        {
            yield return $"Rewrites: {rewrites}";
        }

        if (asked.Reshapes is { Count: > 0 } reshapes)
        {
            yield return $"Reshapes: {string.Join(", ", reshapes)}";
        }
    }

    private static string? Model(Step step) =>
        step.Assignment is { } choice ? $"{choice.Provider} / {choice.Id} ×{choice.Weight}{(choice.Effort is null ? "" : $" {choice.Effort}")}"
        : step.Model.Length > 0 ? step.Model
        : null;

    private static string Step(Step step)
    {
        List<string> parts = [];
        if (Format.Called(step) != step.Id)
        {
            parts.Add(Format.Called(step));
        }

        if (Model(step) is { } model)
        {
            parts.Add(model);
        }

        var writes = step.Territories ?? step.WriteScope;
        if (writes.Count > 0)
        {
            parts.Add($"writes {string.Join(", ", writes)}{(step.Territories is not null && step.WriteScope.Count > 0 ? $" ({string.Join(", ", step.WriteScope)})" : "")}");
        }

        if (step.Checks.Count > 0)
        {
            parts.Add($"checks {string.Join(", ", step.Checks)}");
        }

        if (step.Verifies.Count > 0)
        {
            parts.Add($"reviews {string.Join(", ", step.Verifies)}");
        }

        if (step.Inputs.Count > 0)
        {
            parts.Add($"from {string.Join(", ", step.Inputs)}");
        }

        if (step.GoesToDesk)
        {
            parts.Add("Desk");
        }

        return parts.Count == 0 ? step.Id : $"{step.Id}: {string.Join("; ", parts)}";
    }
}
