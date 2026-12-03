using System.Globalization;
using System.Text;

namespace Salon.Core;

/// <summary>
/// The words for a <see cref="CommandReport"/>, in one place: in full for an agent to read, and in a single line.
/// Both are pure and bounded, so that no report can make text of more than a few thousand characters.
/// </summary>
public static class ReportText
{
    /// <summary>The most characters one message, reason or name is given in the full rendering.</summary>
    public const int MessageLimit = 600;

    public const int ProjectsShown = 15;
    public const int FailedTestsShown = 15;
    public const int ErrorsShown = 20;
    public const int WarningsShown = 10;

    /// <summary>No full rendering is longer than this, whatever the report holds.</summary>
    public const int FullLimit = 8_000;

    /// <summary>The longest a name may be in the one-line form.</summary>
    public const int NameLimit = 60;

    /// <summary>The longest the one-line form is.</summary>
    public const int LineLimit = 200;

    /// <summary>The report of a check's output, by the reader the configuration names; null with no configuration, no reader, or text the reader does not know.</summary>
    public static CommandReport? Of(SalonConfig? config, string check, string? output)
    {
        try
        {
            return config?.ReaderOf(check)?.Read(output);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public const int FirstErrorsKept = 5;
    public const int FirstErrorLimit = 300;

    /// <summary>
    /// The first errors the check's reader finds in all it printed, a line each: why the run broke off, then the failed
    /// tests or errors. Null with no reader, or where it finds none.
    /// </summary>
    public static string? FirstErrors(SalonConfig? config, string check, string? output)
    {
        if (Of(config, check, output) is not { } report)
        {
            return null;
        }

        List<string> lines = [];
        if (report.End == ReportEnd.BrokenOff)
        {
            lines.Add(Short(BrokenOff(report), FirstErrorLimit));
        }

        var found = report.FailedTests
            .Select(test => $"{test.Name}: {test.Message.Trim().ReplaceLineEndings("\n").Split('\n')[0]}")
            .Concat(report.Errors.Select(error =>
                $"{(error.Line is { } line ? $"{error.File}({line})" : error.File)}: {(error.Code.Length == 0 ? "" : $"{error.Code}: ")}{error.Message}"));
        lines.AddRange(found.Take(FirstErrorsKept).Select(line => Short(line, FirstErrorLimit)));
        return lines.Count == 0 ? null : string.Join("\n", lines);
    }

    /// <summary>The most characters of each of one test's message, trace and output in <see cref="Detail"/>.</summary>
    public const int DetailPartLimit = 6_000;

    /// <summary>One failed test's detail, by the reader the configuration names; null when that reader cannot give one or the output has no such test.</summary>
    public static FailedTestDetail? DetailOf(SalonConfig? config, string check, string? output, string name)
    {
        try
        {
            return (config?.ReaderOf(check) as IFailureDetailReader)?.ReadFailure(output, name);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>One failed test's whole message, trace and output, each cut to <see cref="DetailPartLimit"/> from the end it matters least.</summary>
    public static string Detail(FailedTestDetail detail)
    {
        var sb = new StringBuilder();
        sb.Append($"Failed test: {detail.Name}\n");
        Part(sb, "Message", detail.Message, head: true);
        Part(sb, "Stack trace", detail.Trace, head: true);
        Part(sb, "Output", detail.Output, head: false);
        return sb.ToString().TrimEnd('\n');
    }

    private static void Part(StringBuilder sb, string title, string text, bool head)
    {
        sb.Append($"\n{title}:\n");
        if (text.Length == 0)
        {
            sb.Append("(none)\n");
            return;
        }

        var shown = text.Length <= DetailPartLimit
            ? text
            : head
                ? $"{text[..DetailPartLimit]}\n[{text.Length - DetailPartLimit} more characters left out]"
                : Clip.Tail(text, DetailPartLimit);
        sb.Append(shown).Append('\n');
    }

    /// <summary>The report in full: how it ended, each project, each failure and each diagnostic, clipped with "and N more".</summary>
    public static string Full(CommandReport report)
    {
        var sb = new StringBuilder();
        sb.Append(Heading(report)).Append('\n');

        if (report.End == ReportEnd.BrokenOff)
        {
            sb.Append($"Reason: {Clipped(report.Reason ?? "not given", MessageLimit)}\n");
            if (!string.IsNullOrWhiteSpace(report.RunningTest))
            {
                sb.Append($"The test running at the time: {Clipped(report.RunningTest, MessageLimit)}\n");
                foreach (var other in report.AlsoRunning.Take(FailedTestsShown))
                {
                    sb.Append($"Also running: {Clipped(other, MessageLimit)}\n");
                }

                More(sb, report.AlsoRunning.Count, FailedTestsShown, "running tests");
            }
        }

        if (report.Projects.Count > 0)
        {
            sb.Append("\nProjects:\n");
            foreach (var p in report.Projects.Take(ProjectsShown))
            {
                var framework = string.IsNullOrEmpty(p.Framework) ? "" : $" ({p.Framework})";
                var took = p.Duration is { } d ? $", {Duration(d)}" : "";
                sb.Append($"- {Clipped(p.Name, MessageLimit)}{framework}: {p.Passed} passed, {p.Failed} failed, {p.Skipped} skipped{took}\n");
            }

            More(sb, report.Projects.Count, ProjectsShown, "projects");
        }

        if (report.FailedTests.Count > 0)
        {
            sb.Append("\nFailed tests:\n");
            foreach (var t in report.FailedTests.Take(FailedTestsShown))
            {
                sb.Append($"- {Clipped(t.Name, MessageLimit)}\n");
                var message = Clipped(t.Message, MessageLimit);
                if (message.Length > 0)
                {
                    foreach (var line in message.ReplaceLineEndings("\n").Split('\n'))
                    {
                        sb.Append("    ").Append(line.TrimEnd()).Append('\n');
                    }
                }

                if (t.Frame is { } f)
                {
                    sb.Append($"    at {Clipped(f.Method, MessageLimit)} in {f.File}:{f.Line}\n");
                }
            }

            More(sb, report.FailedTests.Count, FailedTestsShown, "failed tests");
        }

        Diagnostics(sb, "Errors", report.Errors, ErrorsShown);
        Diagnostics(sb, "Warnings", report.Warnings, WarningsShown);

        var text = sb.ToString().TrimEnd('\n');
        return text.Length <= FullLimit ? text : text[..(FullLimit - 40)].TrimEnd() + "\n[the rest of the report is left out]";
    }

    /// <summary>The report in one line, such as "1 test failed: `MachineFeedTests.A_folder…`" or "build failed: 3 errors".</summary>
    public static string Line(CommandReport report)
    {
        var line = report.End switch
        {
            ReportEnd.BrokenOff => BrokenOff(report),
            ReportEnd.Passed => Passed(report),
            _ => Failed(report),
        };
        return Short(line, LineLimit);
    }

    private static string Heading(CommandReport report) => report.End switch
    {
        ReportEnd.BrokenOff => $"The run was broken off before it finished ({report.Reader}).",
        ReportEnd.Passed => $"The run passed ({report.Reader}).",
        _ => $"The run failed ({report.Reader}).",
    };

    private static string BrokenOff(CommandReport report)
    {
        var line = $"run broken off: {(string.IsNullOrWhiteSpace(report.Reason) ? "no reason given" : Short(report.Reason, 100))}";
        var more = report.AlsoRunning.Count > 0 ? $" and {report.AlsoRunning.Count} more" : "";
        return string.IsNullOrWhiteSpace(report.RunningTest) ? line : $"{line} (running: `{ShortTest(report.RunningTest, NameLimit)}`{more})";
    }

    /// <summary>A test's name cut to a size from its start, keeping the method, which tells it from its neighbours, and then its arguments.</summary>
    private static string ShortTest(string name, int limit)
    {
        var t = name.ReplaceLineEndings(" ").Trim();
        if (t.Length <= limit)
        {
            return t;
        }

        var arguments = t.IndexOf('(');
        if (arguments <= 0)
        {
            return "…" + t[^(limit - 1)..];
        }

        var method = t.LastIndexOf('.', arguments) + 1;
        var spare = Math.Max(0, limit - 1 - (t.Length - method));
        return Short("…" + t[Math.Max(0, method - spare)..], limit);
    }

    private static string Passed(CommandReport report)
    {
        if (report.Projects.Count > 0)
        {
            var passed = report.Projects.Sum(p => p.Passed);
            return $"{passed.ToString("N0", CultureInfo.InvariantCulture)} {(passed == 1 ? "test" : "tests")} passed";
        }

        return report.Warnings.Count > 0 ? $"build passed: {Count(report.Warnings.Count, "warning")}" : "passed";
    }

    private static string Failed(CommandReport report)
    {
        if (report.Errors.Count > 0)
        {
            return $"build failed: {Count(report.Errors.Count, "error")}";
        }

        var failed = Math.Max(report.FailedTests.Count, report.Projects.Sum(p => p.Failed));
        if (failed == 0)
        {
            return report.Reader == DotnetBuildReader.ReaderName ? "build failed" : "failed";
        }

        var first = report.FailedTests.Count > 0 ? $": `{Short(report.FailedTests[0].Name, NameLimit)}`" : "";
        var more = report.FailedTests.Count > 1 ? $" and {report.FailedTests.Count - 1} more" : "";
        return $"{Count(failed, "test")} failed{first}{(first.Length > 0 ? more : "")}";
    }

    private static void Diagnostics(StringBuilder sb, string title, IReadOnlyList<BuildDiagnostic> items, int shown)
    {
        if (items.Count == 0)
        {
            return;
        }

        sb.Append($"\n{title}:\n");
        foreach (var d in items.Take(shown))
        {
            var where = d.Line is { } line ? $"{d.File}({line})" : d.File;
            var code = d.Code.Length == 0 ? "" : $"{d.Code}: ";
            sb.Append($"- {where}: {code}{Clipped(d.Message, MessageLimit).ReplaceLineEndings(" ")}\n");
        }

        More(sb, items.Count, shown, title.ToLowerInvariant());
    }

    private static void More(StringBuilder sb, int count, int shown, string what)
    {
        if (count > shown)
        {
            sb.Append($"and {count - shown} more {what}\n");
        }
    }

    private static string Count(int n, string noun) => $"{n.ToString("N0", CultureInfo.InvariantCulture)} {noun}{(n == 1 ? "" : "s")}";

    private static string Clipped(string text, int limit)
    {
        var t = text.Trim();
        return t.Length <= limit ? t : $"{t[..limit]}… and {t.Length - limit} more characters";
    }

    /// <summary>One line cut to a size with an ellipsis.</summary>
    private static string Short(string text, int limit)
    {
        var t = text.ReplaceLineEndings(" ").Trim();
        return t.Length <= limit ? t : t[..(limit - 1)] + "…";
    }

    internal static string Duration(TimeSpan d) =>
        d.TotalMinutes >= 1 ? $"{(int)d.TotalMinutes}m {d.Seconds}s" : d.TotalSeconds >= 1 ? $"{d.TotalSeconds:0.#}s".Replace(',', '.') : $"{(int)d.TotalMilliseconds}ms";
}
