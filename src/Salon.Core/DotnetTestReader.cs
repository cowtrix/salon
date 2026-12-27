using System.Text.RegularExpressions;

namespace Salon.Core;

/// <summary>
/// Reads the text of <c>dotnet test</c> (the VSTest console logger): projects, failed tests, projects that did not
/// build, and a run broken off.
/// </summary>
public sealed partial class DotnetTestReader : ICommandReader, IFailureDetailReader
{
    public const string ReaderName = "dotnet-test";

    /// <summary>The reason of a run that never began, since it could not be built.</summary>
    internal const string BuildFailed = "the build failed, so no tests ran";

    public string Name => ReaderName;

    [GeneratedRegex(@"^(?<end>Passed|Failed)!\s+-\s+Failed:\s*(?<failed>[\d,.]+),\s*Passed:\s*(?<passed>[\d,.]+),\s*Skipped:\s*(?<skipped>[\d,.]+),\s*Total:\s*[\d,.]+,\s*Duration:\s*(?<duration>.*?)\s+-\s+(?<name>\S+?)(?:\s+\((?<framework>[^)]*)\))?\s*$")]
    private static partial Regex SummaryLine();

    [GeneratedRegex(@"^\s+Failed\s+(?<name>\S.*?)\s+\[[^\]]*\]\s*$")]
    private static partial Regex FailedHeader();

    // What follows one, as far as the next failed test or summary, is what a test wrote.
    [GeneratedRegex(@"^\s+(?:Standard (?:Output|Error)|Debug Traces|Additional Information) Messages:")]
    private static partial Regex WrittenBanner();

    [GeneratedRegex(@"^\s*at (?<method>.+?) in (?<file>.+?):line (?<line>\d+)\s*$")]
    private static partial Regex FrameWithFile();

    [GeneratedRegex(@"The active test run was aborted\. Reason:\s*(?<reason>.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex AbortedReason();

    [GeneratedRegex(@"(?:running when (?:the )?(?:crash|hang)[^:]{0,40}|while executing following test\(s\)|while running tests?\(?s?\)?)\s*:\s*(?<test>.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex RunningTestLine();

    // Anchored at the line's start, so that a failed test quoting the words is not taken for a hang.
    [GeneratedRegex(@"^\s*(?:Data collector 'Blame' message:\s*)?(?:The )?(?:specified )?inactivity time(?:out)?(?: of (?<time>.{1,40}?))? has elapsed", RegexOptions.IgnoreCase)]
    private static partial Regex HangLine();

    /// <summary>A fully qualified test name, with a theory's arguments where it has them.</summary>
    [GeneratedRegex(@"^[\p{L}_][\w+`<>]*(?:\.[\w+`<>]+)+(?:\(.*\))?$")]
    private static partial Regex TestName();

    [GeneratedRegex(@"(?<n>\d+)\s*(?<unit>ms|h|m|s)\b")]
    private static partial Regex DurationPart();

    public CommandReport? Read(string? output)
    {
        try
        {
            return ReadText(output);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public FailedTestDetail? ReadFailure(string? output, string name)
    {
        try
        {
            return ReadDetail(output, name);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>The first failed test of that name, its message, its whole trace and what it wrote to output.</summary>
    private static FailedTestDetail? ReadDetail(string? output, string name)
    {
        if (string.IsNullOrWhiteSpace(output))
        {
            return null;
        }

        var lines = (CheckOutput.StopOf(output)?.Before ?? output).Split('\n').Select(l => l.TrimEnd('\r')).ToArray();
        for (var i = 0; i < lines.Length; i++)
        {
            var header = FailedHeader().Match(lines[i]);
            if (!header.Success || header.Groups["name"].Value != name)
            {
                continue;
            }

            var message = new List<string>();
            var trace = new List<string>();
            var written = new List<string>();
            var mode = 0; // 0 before, 1 message, 2 trace, 3 output
            for (var j = i + 1; j < lines.Length; j++)
            {
                var next = lines[j];
                var trimmed = next.Trim();
                if (FailedHeader().IsMatch(next) || SummaryLine().IsMatch(next) || IsBlame(next)
                    || trimmed.StartsWith("The active test run was aborted", StringComparison.OrdinalIgnoreCase)
                    || trimmed.StartsWith("Test Run Aborted", StringComparison.OrdinalIgnoreCase)
                    || trimmed.StartsWith("The test running when the crash occurred", StringComparison.OrdinalIgnoreCase)
                    || trimmed.StartsWith("Passed ", StringComparison.Ordinal) && next.StartsWith(' ')
                    || trimmed.StartsWith("Skipped ", StringComparison.Ordinal) && next.StartsWith(' '))
                {
                    break;
                }

                if (trimmed == "Error Message:")
                {
                    mode = 1;
                }
                else if (trimmed == "Stack Trace:")
                {
                    mode = 2;
                }
                else if (trimmed.StartsWith("Standard Output", StringComparison.Ordinal))
                {
                    mode = 3;
                }
                else if (mode == 0 && trimmed.Length == 0)
                {
                    break;
                }
                else
                {
                    var text = next.StartsWith("   ", StringComparison.Ordinal) ? next[3..] : next;
                    (mode switch { 1 => message, 2 => trace, 3 => written, _ => message }).Add(text);
                }
            }

            return new FailedTestDetail(name, Joined(message), Joined(trace), Joined(written));
        }

        return null;
    }

    private static string Joined(List<string> lines) => string.Join('\n', lines).Trim();

    private static CommandReport? ReadText(string? output)
    {
        if (string.IsNullOrWhiteSpace(output))
        {
            return null;
        }

        var stopped = CheckOutput.StopOf(output);
        var lines = (stopped?.Before ?? output).Split('\n').Select(l => l.TrimEnd('\r')).ToArray();
        var projects = new List<TestProjectReport>();
        var failures = new List<FailedTest>();
        var aborted = false;
        string? reason = null;
        string? running = null;
        string? hang = null;
        var buildFailed = false;
        var anyDiagnostic = false;
        List<string> buildErrors = [];
        List<string> quoted = [];
        var written = false;

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var summary = SummaryLine().Match(line);
            if (summary.Success)
            {
                projects.Add(new TestProjectReport(
                    summary.Groups["name"].Value,
                    summary.Groups["framework"].Success ? summary.Groups["framework"].Value : null,
                    Count(summary.Groups["passed"].Value),
                    Count(summary.Groups["failed"].Value),
                    Count(summary.Groups["skipped"].Value),
                    Duration(summary.Groups["duration"].Value)));
                written = false;
                continue;
            }

            var header = FailedHeader().Match(line);
            if (header.Success)
            {
                i = ReadFailure(lines, i, header.Groups["name"].Value, failures, buildErrors, quoted);
                written = false;
                continue;
            }

            written |= WrittenBanner().IsMatch(line);
            if (DotnetBuildReader.IsBuildError(line, out _))
            {
                (written ? quoted : buildErrors).Add(line);
            }

            if (line.Trim() == "Test Run Aborted." || line.Contains("The active test run was aborted", StringComparison.OrdinalIgnoreCase))
            {
                aborted = true;
            }

            var why = AbortedReason().Match(line);
            if (why.Success)
            {
                reason ??= why.Groups["reason"].Value.Trim().TrimEnd('.');
            }

            var test = RunningTestLine().Match(line);
            if (test.Success && running is null)
            {
                var name = test.Groups["test"].Value.Trim();
                if (name.Length == 0)
                {
                    name = lines.Skip(i + 1).Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0) ?? "";
                }

                running = name.Length > 0 ? name : null;
            }

            if (hang is null && HangLine().Match(line) is { Success: true } elapsed)
            {
                hang = elapsed.Groups["time"].Success
                    ? $"a test hung: no activity for {elapsed.Groups["time"].Value}"
                    : "a test hung: no activity within the hang timeout";
            }

            if (line.Trim().StartsWith("Build FAILED", StringComparison.Ordinal))
            {
                buildFailed = true;
            }
            else if (line.Contains(": error ", StringComparison.Ordinal))
            {
                anyDiagnostic = true;
            }
        }

        IReadOnlyList<string> alsoRunning = [];
        if (hang is not null)
        {
            // A hung run is killed, so it did not finish even where the lines saying it was aborted are gone.
            aborted = true;
            reason = hang;
            var names = HungTests(lines);
            running = names.FirstOrDefault();
            alsoRunning = [.. names.Skip(1)];
        }

        // Whatever finished, the run did not: projects that passed say nothing of the rest.
        if (stopped is not null)
        {
            // Salon's lists were made from the whole output; what is read here may have lost some to a cut.
            var (finished, projectsBeyond) = Finished(stopped, projects);
            var (failedTests, unnamed) = Failures(stopped, failures);
            var gave = finished.Select(p => p.Name).Distinct().ToList();
            var more = projectsBeyond > 0 ? $" and {projectsBeyond} more" : "";
            return new CommandReport
            {
                Reader = ReaderName,
                End = ReportEnd.BrokenOff,
                Projects = finished,
                UnlistedProjects = projectsBeyond,
                FailedTests = failedTests,
                UnnamedFailures = unnamed,
                Reason = $"{(hang is null ? "" : $"{hang}; ")}{stopped.Reason}; {(gave.Count == 0 ? "no test project gave a result" : $"results from {string.Join(", ", gave)}{more}")}",
                RunningTest = running,
                AlsoRunning = alsoRunning,
                PossibleErrorsLeftOut = LeftOut(quoted, []),
            };
        }

        // Nothing of a test run: a build that failed first is a run that never began. It may not say that it failed,
        // so an error of it is enough.
        var nothingRan = !aborted && projects.Count == 0 && failures.Count == 0;
        if (nothingRan && buildErrors.Count == 0 && !(buildFailed && anyDiagnostic))
        {
            return null;
        }

        if (aborted)
        {
            return new CommandReport
            {
                Reader = ReaderName,
                End = ReportEnd.BrokenOff,
                Projects = projects,
                FailedTests = failures,
                Reason = string.IsNullOrEmpty(reason) ? "the test run was aborted" : reason,
                RunningTest = running,
                AlsoRunning = alsoRunning,
                PossibleErrorsLeftOut = LeftOut(quoted, []),
            };
        }

        // The other projects run where one does not build, so their passing is not the run's.
        var failed = nothingRan || failures.Count > 0 || projects.Any(p => p.Failed > 0) || buildErrors.Count > 0;
        var errors = Diagnosed(buildErrors);
        return new CommandReport
        {
            Reader = ReaderName,
            End = failed ? ReportEnd.Failed : ReportEnd.Passed,
            Projects = projects,
            FailedTests = failures,
            UnbuiltProjects = [.. buildErrors
                .Select(line => DotnetBuildReader.IsBuildError(line, out var project) ? project : null)
                .OfType<string>()
                .Distinct(StringComparer.Ordinal)],
            Errors = errors,
            PossibleErrorsLeftOut = LeftOut(quoted, errors),
            Reason = nothingRan ? BuildFailed : null,
        };
    }

    private static IReadOnlyList<BuildDiagnostic> Diagnosed(List<string> lines) =>
        new DotnetBuildReader().Read(string.Join('\n', lines))?.Errors ?? [];

    /// <summary>How many errors stand in what tests said and are not among <paramref name="errors"/>.</summary>
    private static int LeftOut(List<string> quoted, IReadOnlyList<BuildDiagnostic> errors) => Diagnosed(quoted).Except(errors).Count();

    /// <summary>
    /// Each project salon listed or the output still holds, once, and how many more salon counted. The output's own
    /// summary is preferred, which says how long the project took.
    /// </summary>
    private static (List<TestProjectReport> Projects, int Beyond) Finished(StoppedRun stopped, List<TestProjectReport> read)
    {
        var unlisted = read.ToList();
        var projects = new List<TestProjectReport>();
        foreach (var said in stopped.Projects)
        {
            var at = unlisted.FindIndex(p => p with { Duration = null } == said);
            projects.Add(at < 0 ? said : unlisted[at]);
            if (at >= 0)
            {
                unlisted.RemoveAt(at);
            }
        }

        projects.AddRange(unlisted);
        return (projects, Math.Max(0, stopped.ProjectsLeftOut - unlisted.Count));
    }

    /// <summary>
    /// Each failed test salon named or the output still holds, once, and how many more salon counted. One whose block
    /// was cut away has its name alone.
    /// </summary>
    private static (List<FailedTest> Failures, int Unnamed) Failures(StoppedRun stopped, List<FailedTest> read)
    {
        var byName = read.ToLookup(f => f.Name, StringComparer.Ordinal);
        var named = stopped.FailedTests.ToHashSet(StringComparer.Ordinal);
        List<FailedTest> failures =
        [
            .. stopped.FailedTests.SelectMany(name => byName.Contains(name) ? byName[name] : [new FailedTest(name, "", null)]),
            .. read.Where(f => !named.Contains(f.Name)),
        ];
        var beyond = byName.Count(test => !named.Contains(test.Key));
        return (failures, Math.Max(0, stopped.FailedLeftOut - beyond));
    }

    /// <summary>
    /// Each test a hung run lists as running, once. Only what has the shape of a test's name is taken, so that a
    /// heading with nothing under it gives none.
    /// </summary>
    private static List<string> HungTests(string[] lines)
    {
        var names = new List<string>();
        for (var i = 0; i < lines.Length; i++)
        {
            if (RunningTestLine().Match(lines[i]) is not { Success: true } heading)
            {
                continue;
            }

            var found = Add(heading.Groups["test"].Value.Trim());
            for (var j = i + 1; j < lines.Length; j++)
            {
                var next = lines[j].Trim();
                if (next.Length == 0 && !found)
                {
                    continue;
                }

                if (!Add(next))
                {
                    break;
                }

                found = true;
            }
        }

        return names;

        bool Add(string name)
        {
            if (!TestName().IsMatch(name))
            {
                return false;
            }

            if (!names.Contains(name))
            {
                names.Add(name);
            }

            return true;
        }
    }

    private static bool IsBlame(string line) =>
        line.TrimStart().StartsWith("Data collector 'Blame'", StringComparison.Ordinal) || HangLine().IsMatch(line);

    /// <summary>
    /// Reads one failed test's block, adds it unless it repeats one, and returns the index of its last line. A build
    /// prints while the tests run, so an error of one after the trace has ended is added to
    /// <paramref name="buildErrors"/>. One before that may only be quoted by the test, and is added to
    /// <paramref name="quoted"/>.
    /// </summary>
    private static int ReadFailure(
        string[] lines, int start, string name, List<FailedTest> failures, List<string> buildErrors, List<string> quoted)
    {
        var message = new List<string>();
        SourceFrame? frame = null;
        var mode = 0; // 0 before, 1 message, 2 trace, 3 after the trace
        var i = start;
        for (; i + 1 < lines.Length; i++)
        {
            var next = lines[i + 1];
            var trimmed = next.Trim();
            if (FailedHeader().IsMatch(next) || SummaryLine().IsMatch(next) || IsBlame(next)
                || WrittenBanner().IsMatch(next)
                || trimmed.StartsWith("The active test run was aborted", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("Test Run Aborted", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("The test running when the crash occurred", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("Passed ", StringComparison.Ordinal) && next.StartsWith(' ')
                || trimmed.StartsWith("Skipped ", StringComparison.Ordinal) && next.StartsWith(' '))
            {
                break;
            }

            if (DotnetBuildReader.IsBuildError(next, out _))
            {
                (mode == 3 ? buildErrors : quoted).Add(next);
            }

            if (trimmed == "Error Message:")
            {
                mode = 1;
            }
            else if (trimmed == "Stack Trace:")
            {
                mode = 2;
            }
            else if (mode == 1)
            {
                message.Add(next.StartsWith("   ", StringComparison.Ordinal) ? next[3..] : next);
            }
            else if (mode == 2)
            {
                if (trimmed.Length == 0)
                {
                    mode = 3;
                }
                else if (frame is null && FrameWithFile().Match(next) is { Success: true } m && IsRepositoryFile(m.Groups["file"].Value))
                {
                    frame = new SourceFrame(m.Groups["method"].Value, m.Groups["file"].Value, int.Parse(m.Groups["line"].Value));
                }
            }
            else if (mode == 0 && trimmed.Length == 0)
            {
                break;
            }
        }

        var text = string.Join('\n', message).Trim();
        var failure = new FailedTest(name, text, frame);
        if (!failures.Contains(failure))
        {
            failures.Add(failure);
        }

        return i;
    }

    private static bool IsRepositoryFile(string path)
    {
        var p = path.Replace('\\', '/');
        return !(p.StartsWith("/_/", StringComparison.Ordinal)
            || p.Contains("/.nuget/", StringComparison.OrdinalIgnoreCase)
            || p.Contains("/dotnet/sdk/", StringComparison.OrdinalIgnoreCase)
            || p.Contains("/dotnet/shared/", StringComparison.OrdinalIgnoreCase)
            || p.Contains("/Program Files/dotnet/", StringComparison.OrdinalIgnoreCase)
            || p.Contains("/usr/share/dotnet/", StringComparison.Ordinal)
            || p.Contains("/usr/lib/dotnet/", StringComparison.Ordinal));
    }

    /// <summary>A count as the console writes it, with a thousands separator of either kind.</summary>
    private static int Count(string text) =>
        int.Parse(text.Replace(",", "").Replace(".", ""), System.Globalization.CultureInfo.InvariantCulture);

    private static TimeSpan? Duration(string text)
    {
        var parts = DurationPart().Matches(text);
        if (parts.Count == 0)
        {
            return null;
        }

        var total = TimeSpan.Zero;
        foreach (Match part in parts)
        {
            var n = double.Parse(part.Groups["n"].Value);
            total += part.Groups["unit"].Value switch
            {
                "h" => TimeSpan.FromHours(n),
                "m" => TimeSpan.FromMinutes(n),
                "s" => TimeSpan.FromSeconds(n),
                _ => TimeSpan.FromMilliseconds(n),
            };
        }

        return total;
    }
}
