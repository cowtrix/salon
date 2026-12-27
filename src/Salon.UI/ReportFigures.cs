using Salon.Core;

namespace Salon.UI;

/// <summary>
/// The figures a drawn report shows, from salon's own data: of one attempt, or of a whole task.
/// <c>Exact</c> is a figure in full, where its value is shortened.
/// </summary>
public static class ReportFigures
{
    public static IReadOnlyList<(string Name, string Value, string? Exact)> Of(CommandReport? tests, TimeSpan? time, int files, (long Input, long Output)? tokens)
    {
        var figures = new List<(string, string, string?)>();
        if (tests is not null)
        {
            figures.Add(("Tests", ReportWords.Line(tests), null));
        }

        if (time is { } taken)
        {
            figures.Add(("Time", Format.Duration(taken), null));
        }

        if (files > 0)
        {
            figures.Add(("Files changed", $"{files}", null));
        }

        if (tokens is var (input, output))
        {
            figures.Add(("Tokens", $"{Format.ShortTokens(input)} in · {Format.ShortTokens(output)} out",
                Format.Shortened(input) || Format.Shortened(output) ? $"{Format.Tokens(input)} in · {Format.Tokens(output)} out" : null));
        }

        return figures;
    }

    /// <summary>A task's: the latest tests a step or a check ran, the time and tokens of its attempts, and the files they changed.</summary>
    public static IReadOnlyList<(string Name, string Value, string? Exact)> Of(TaskView task)
    {
        var attempts = task.Steps.Where(s => s.Step.Kind != StepKind.HumanGate).SelectMany(s => s.Attempts).ToList();
        return Of(
            task.LatestTests,
            attempts.Aggregate(TimeSpan.Zero, (total, a) => total + (a.FinishedAt - a.StartedAt ?? TimeSpan.Zero)),
            attempts.SelectMany(a => a.Files).Distinct(StringComparer.Ordinal).Count(),
            attempts.Any(a => a.HasUsage) ? (task.Steps.Sum(s => s.InputTokens), task.Steps.Sum(s => s.OutputTokens)) : null);
    }
}
