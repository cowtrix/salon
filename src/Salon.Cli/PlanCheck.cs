using Salon.Core;
using Salon.Engine;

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
}
