using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;

namespace Salon.Cli;

/// <summary><c>salon plan check</c>: reads every addressed plan of a repository and says what it is refused for.</summary>
public static class PlanCheck
{
    public static int Run(string repository, TextWriter output)
    {
        var plans = PlanFiles.Read(repository);
        var together = Plans.CheckTogether(plans);
        var problems = plans.SelectMany(Plans.Check).Concat(together.Problems).ToList();
        foreach (var problem in problems)
        {
            output.WriteLine($"{problem.Plan}: {problem.Message}");
        }

        foreach (var edges in together.Edges)
        {
            output.WriteLine($"{edges.One} and {edges.Other}: {edges.Count} of their steps come after one another's.");
        }

        output.WriteLine(problems.Count == 0
            ? $"{plans.Count} {(plans.Count == 1 ? "plan" : "plans")} read, nothing refused."
            : $"{plans.Count} {(plans.Count == 1 ? "plan" : "plans")} read, {problems.Count} refused.");
        return problems.Count == 0 ? Program.Ok : Program.Invalid;
    }

    /// <summary><c>salon plan approve</c>: the person approves a plan, with its budget and its territory.</summary>
    public static int Approve(string folder, string address, IReadOnlyList<string> flags, TextWriter output, ISourceControl? sourceControl = null, TimeProvider? time = null)
    {
        var given = new Dictionary<string, string>();
        for (var i = 0; i + 1 < flags.Count; i += 2)
        {
            given.TryAdd(flags[i], flags[i + 1]);
        }

        if (Addresses.Parse(address) is not { Kind: Addresses.Plan } plan
            || flags.Count != 4 || given.Count != 2
            || !given.TryGetValue("--budget", out var tokens) || !given.TryGetValue("--territory", out var paths)
            || !long.TryParse(tokens, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var budget))
        {
            output.WriteLine("A plan is approved by its address, with a budget in tokens and a territory: salon plan approve SAL-PL-1 --budget 2000000 --territory src/**,tests/**");
            return Program.Invalid;
        }

        var approved = PlanApprovals.Approve(folder, sourceControl, plan, budget, paths.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries), time ?? TimeProvider.System);
        var steps = approved.Steps.Count(s => !s.Dropped);
        output.WriteLine($"{approved.Plan} approved: {steps} {(steps == 1 ? "step" : "steps")}, {approved.Budget} tokens, on branch {approved.Branch} from {approved.Into}.");
        return Program.Ok;
    }
}
