using System.Text.RegularExpressions;

namespace Salon.Core;

/// <summary>
/// What a failed check may be run again for. A fault is a run that says nothing of the code: stopped at its limit,
/// broken off, or a build that crashed. Nothing else is guessed: a few failed tests are a fault only once they pass
/// unchanged.
/// </summary>
public static partial class CheckFaults
{
    /// <summary>The most failed tests that are run again alone.</summary>
    public const int MostTestsRunAgain = 5;

    /// <summary>The longest a crash line is kept as the reason of a fault.</summary>
    public const int CrashLineLimit = 300;

    /// <summary>The tool whose selected command runs named tests again.</summary>
    public const string Tool = "test";

    // A node of the build that exited early is said as a coded error.
    private const string NodeExited = "MSB4166";

    // The crash lines. They are matched where a line, or an error with no code, begins with one: a compiler's or a
    // test's message that only quotes one is not a crash.
    [GeneratedRegex(@"^(?:Unhandled [Ee]xception[.:]|Process terminated\.|Out of memory\.)")]
    private static partial Regex CrashStart();

    [GeneratedRegex(@"^\s*\S.*?\s*: error (?<code>[A-Za-z]+\d+)?\s*: (?<msg>.*)$")]
    private static partial Regex ErrorLine();

    /// <summary>Why a run of a check that failed is a fault; null where it is a failure of the code, as far as is known.</summary>
    public static string? Of(SalonConfig config, string check, string output)
    {
        if (CheckOutput.StopOf(output) is { } stopped)
        {
            return stopped.Reason;
        }

        var report = ReportText.Of(config, check, output);
        var neverBegan = report is { Reader: DotnetTestReader.ReaderName, Reason: DotnetTestReader.BuildFailed };
        // A build that crashed may have printed nothing its reader can make a report of.
        if ((config.ReaderOf(check) is DotnetBuildReader || neverBegan) && CrashLine(output) is { } crash)
        {
            return $"the build crashed: {crash}";
        }

        return report?.End == ReportEnd.BrokenOff && !neverBegan ? report.Reason ?? "the run broke off" : null;
    }

    /// <summary>The first line of a build's output that says something crashed; null where none does.</summary>
    public static string? CrashLine(string output)
    {
        foreach (var raw in output.Split('\n'))
        {
            var line = raw.Trim();
            if (ErrorLine().Match(line) is { Success: true } error)
            {
                if (error.Groups["code"].Value == NodeExited || (error.Groups["code"].Value.Length == 0 && CrashStart().IsMatch(error.Groups["msg"].Value)))
                {
                    return Cut(line);
                }
            }
            else if (CrashStart().IsMatch(line))
            {
                return Cut(line);
            }
        }

        return null;
    }

    private static string Cut(string line) => line.Length > CrashLineLimit ? line[..CrashLineLimit] + "…" : line;

    /// <summary>
    /// The failed tests of a run that may be run again alone, a theory named without its arguments. Null where they may
    /// not be: the run broke off, not every failure it counted is named, more than <see cref="MostTestsRunAgain"/>
    /// failed, or a failed test's class is named after a changed file, or cannot be told from its name. A file the
    /// check ignores names no test.
    /// </summary>
    /// <param name="changed">The files changed up to the commit checked.</param>
    public static IReadOnlyList<string>? TestsToRunAgain(SalonConfig config, string check, string output, IReadOnlyList<string> changed)
    {
        if (ReportText.Of(config, check, output) is not { Reader: DotnetTestReader.ReaderName, End: ReportEnd.Failed } report)
        {
            return null;
        }

        var counted = report.Projects.Sum(project => project.Failed);
        if (report.Projects.Count == 0 || report.FailedTests.Count == 0 || counted > report.FailedTests.Count
            || report.FailedTests.Count > MostTestsRunAgain)
        {
            return null;
        }

        // A project that did not build has tests that never ran, which running the named ones would not show.
        if (new DotnetBuildReader().Read(output)?.Errors.Any(error => error.Code.Length > 0) == true)
        {
            return null;
        }

        var ignored = config.CheckIgnores.GetValueOrDefault(check) ?? [];
        var stems = changed.Where(path => !Globs.MatchesAny(ignored, path)).Select(Stem).Where(stem => stem.Length > 0).ToList();
        List<string> names = [];
        foreach (var failed in report.FailedTests)
        {
            var name = Unargued(failed.Name);
            var parts = name.Split('.');
            if (parts.Length < 2)
            {
                return null;
            }

            var tested = parts[^2];
            if (stems.Any(stem => tested.Equals(stem, StringComparison.OrdinalIgnoreCase)
                || tested.Equals(stem + "Tests", StringComparison.OrdinalIgnoreCase)
                || tested.Equals(stem + "Test", StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }

            if (!names.Contains(name))
            {
                names.Add(name);
            }
        }

        return names;
    }

    /// <summary>The tests a run names as failed, each once, a theory named without its arguments. Empty where it names none.</summary>
    public static IReadOnlyList<string> NamedFailures(SalonConfig config, string check, string output) =>
        [.. (ReportText.Of(config, check, output)?.FailedTests ?? [])
            .Select(failed => Unargued(failed.Name))
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.Ordinal)];

    private static string Unargued(string name)
    {
        var arguments = name.IndexOf('(');
        return (arguments < 0 ? name : name[..arguments]).Trim();
    }

    // `Foo.Part.cs` and `Foo.razor.cs` are files of Foo.
    private static string Stem(string path)
    {
        var name = path[(path.LastIndexOfAny(['/', '\\']) + 1)..];
        var dot = name.IndexOf('.');
        return dot < 0 ? name : name[..dot];
    }

    /// <summary>
    /// Whether a run of selected tests shows they passed. A filter that matches nothing exits as a pass does, so the
    /// output must show at least as many tests passed as were named, and none failed.
    /// </summary>
    public static bool SelectedPassed(SalonConfig config, string check, int exitCode, string output, int names) =>
        exitCode == 0
        && ReportText.Of(config, check, output) is { Reader: DotnetTestReader.ReaderName, End: ReportEnd.Passed } report
        && report.FailedTests.Count == 0
        && report.Projects.Sum(project => project.Passed) >= names;
}
