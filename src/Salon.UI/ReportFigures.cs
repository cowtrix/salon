using Salon.Core;

namespace Salon.UI;

/// <summary>The figures a drawn report shows, from salon's own data: of one attempt, or of a whole task.</summary>
public static class ReportFigures
{
    public static IReadOnlyList<(string Name, string Value)> Of(CommandReport? tests, TimeSpan? time, int files, (long Input, long Output)? tokens)
    {
        var figures = new List<(string, string)>();
        if (tests is not null)
        {
            figures.Add(("Tests", ReportWords.Line(tests)));
        }

        if (time is { } taken)
        {
            figures.Add(("Time", Format.Duration(taken)));
        }

        if (files > 0)
        {
            figures.Add(("Files changed", $"{files}"));
        }

        if (tokens is var (input, output))
        {
            figures.Add(("Tokens", $"{Format.Tokens(input)} in · {Format.Tokens(output)} out"));
        }

        return figures;
    }

    /// <summary>A task's: the latest tests a step or a check ran, the time and tokens of its attempts, and the files they changed.</summary>
    public static IReadOnlyList<(string Name, string Value)> Of(TaskView task)
    {
        var attempts = task.Steps.Where(s => s.Step.Kind != StepKind.HumanGate).SelectMany(s => s.Attempts).ToList();
        var tests = attempts
            .SelectMany(a => a.Transcript.Where(t => t.Call?.Report is not null).Select(t => (t.At, Report: t.Call!.Report!))
                .Concat(a.CheckReports.Where(c => c.Report is not null).Select(c => (c.Result.At, Report: c.Report!))))
            .Where(run => ReportWords.IsTests(run.Report))
            .OrderBy(run => run.At)
            .LastOrDefault().Report;

        return Of(
            tests,
            attempts.Aggregate(TimeSpan.Zero, (total, a) => total + (a.FinishedAt - a.StartedAt ?? TimeSpan.Zero)),
            attempts.SelectMany(a => a.Files).Distinct(StringComparer.Ordinal).Count(),
            attempts.Any(a => a.HasUsage) ? (task.Steps.Sum(s => s.InputTokens), task.Steps.Sum(s => s.OutputTokens)) : null);
    }
}
