using System.Globalization;
using Salon.Core;

namespace Salon.UI;

/// <summary>The words and signs the page uses for a command report. Knows the report and no tool's output.</summary>
internal static class ReportWords
{
    /// <summary>How many failures or errors are listed before "and N more".</summary>
    public const int Listed = 12;

    /// <summary>The longest message shown, in characters. A longer one is cut; the log has all of it.</summary>
    public const int MessageLimit = 2_000;

    /// <summary>True for a report of tests, by the reader that made it. Otherwise it is read as a build.</summary>
    public static bool IsTests(CommandReport report) => report.IsTests;

    /// <summary>The verdict word to show before the line, or empty where the line already says it.</summary>
    public static string VerdictWord(CommandReport report) =>
        report.End == ReportEnd.BrokenOff || IsTests(report) ? "" : Word(report.End);

    /// <summary>The css class that gives the report's colour. Broken off is its own colour, apart from failed.</summary>
    public static string Css(ReportEnd end) => end switch
    {
        ReportEnd.Passed => "passed",
        ReportEnd.Failed => "failed",
        _ => "escalated broken-off",
    };

    /// <summary>A sign that says the same as the word, for those who do not see colour.</summary>
    public static string Sign(ReportEnd end) => end switch
    {
        ReportEnd.Passed => "✓",
        ReportEnd.Failed => "✗",
        _ => "⚠",
    };

    public static string Word(ReportEnd end) => end switch
    {
        ReportEnd.Passed => "passed",
        ReportEnd.Failed => "failed",
        _ => "broken off",
    };

    /// <summary>One line: "1 failed of 3,960 · 7m", "3 errors, 12 warnings", "broken off: reason".</summary>
    public static string Line(CommandReport report)
    {
        if (report.End == ReportEnd.BrokenOff)
        {
            return string.IsNullOrWhiteSpace(report.Reason) ? "broken off" : $"broken off: {Format.FirstLine(report.Reason, 160)}";
        }

        if (report.NoTestsRan)
        {
            return ReportText.Line(report);
        }

        if (!IsTests(report))
        {
            return $"{Plural(report.Errors.Count, "error")}, {Plural(report.Warnings.Count, "warning")}";
        }

        var passed = report.Projects.Sum(p => p.Passed);
        var failed = Math.Max(report.Projects.Sum(p => p.Failed), report.FailedTests.Count);
        var skipped = report.Projects.Sum(p => p.Skipped);
        var total = passed + failed + skipped;
        var text = failed > 0
            ? $"{failed.ToString("N0", CultureInfo.InvariantCulture)} failed of {total.ToString("N0", CultureInfo.InvariantCulture)}"
            : $"{passed.ToString("N0", CultureInfo.InvariantCulture)} passed";
        if (skipped > 0)
        {
            text += $", {skipped.ToString("N0", CultureInfo.InvariantCulture)} skipped";
        }

        if (report.UnbuiltProjects.Count > 0 || report.Errors.Count > 0)
        {
            var unbuilt = report.UnbuiltProjects.Count > 0 ? $"{Plural(report.UnbuiltProjects.Count, "project")} did not build" : "build failed";
            text = $"{unbuilt}, {text}";
        }

        var known = report.Projects.Where(p => p.Duration is not null).ToList();
        return known.Count == 0 ? text : $"{text} · {Short(TimeSpan.FromTicks(known.Sum(p => p.Duration!.Value.Ticks)))}";
    }

    /// <summary>"7m", "12s", "950ms".</summary>
    public static string Short(TimeSpan span) => span switch
    {
        { TotalSeconds: < 1 } => $"{(int)span.TotalMilliseconds}ms",
        { TotalMinutes: < 1 } => $"{(int)span.TotalSeconds}s",
        { TotalHours: < 1 } => span.Seconds == 0 ? $"{(int)span.TotalMinutes}m" : $"{(int)span.TotalMinutes}m {span.Seconds}s",
        _ => $"{(int)span.TotalHours}h {span.Minutes}m",
    };

    public static string Plural(int count, string noun) =>
        $"{count.ToString("N0", CultureInfo.InvariantCulture)} {noun}{(count == 1 ? "" : "s")}";

    public static string Where(SourceFrame frame) => $"{frame.File}:{frame.Line}";

    public static string Where(BuildDiagnostic diagnostic) =>
        diagnostic.Line is { } line ? $"{diagnostic.File}:{line}" : diagnostic.File;
}
