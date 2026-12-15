using System.Text;
using System.Text.RegularExpressions;

namespace Salon.Core;

/// <summary>A run that salon stopped at its limit, as the lines salon added to its end say.</summary>
/// <param name="Before">The output without those lines.</param>
/// <param name="Recent">How long the check's recent completed runs took; null where none was said.</param>
/// <param name="Projects">The test projects that had given a result, as counted before any of the output was cut.</param>
/// <param name="ProjectsLeftOut">How many more had given a result than are listed.</param>
/// <param name="FailedTests">The names of the failed tests, each once, as read before any of the output was cut.</param>
/// <param name="FailedLeftOut">How many more failed tests there were than are named.</param>
public sealed record StoppedRun(
    string Before,
    string Minutes,
    string? Recent,
    IReadOnlyList<TestProjectReport> Projects,
    int ProjectsLeftOut,
    IReadOnlyList<string> FailedTests,
    int FailedLeftOut)
{
    /// <summary>Why the run broke off. The limit comes first, so that a clipped reason still says it.</summary>
    public string Reason => $"stopped at its limit of {Minutes} minutes{(Recent is null ? "" : $"; recent completed runs took {Recent}")}";
}

/// <summary>The text a check leaves: what is kept of a failed one's, and what salon adds to a run it stopped at its limit.</summary>
public static partial class CheckOutput
{
    public const int HeadKept = 4_000;
    public const int TailKept = 8_000;

    // Where the lines of projects, and then of failed tests, stop being added. All that salon adds stays under 4,000
    // characters, so it is whole in the tail that Kept keeps and in the end of the log that an agent is shown.
    private const int ProjectsLimit = 1_800;
    private const int FinishedLimit = 3_500;

    // Without this line above them, lines like salon's are something the command printed.
    private const string FinishedOpening = "[Finished before the stop:]";

    [GeneratedRegex(@"^\[The (?:check|call) was stopped after (?<said>[\d.,]+) minutes\.\]$")]
    private static partial Regex StopLine();

    [GeneratedRegex(@"^\[Test project (?<name>\S+)(?: \((?<framework>[^)]*)\))?: (?<passed>\d+) passed, (?<failed>\d+) failed, (?<skipped>\d+) skipped\.\]$")]
    private static partial Regex ProjectLine();

    [GeneratedRegex(@"^\[Failed test: (?<said>.+)\]$")]
    private static partial Regex FailedLine();

    [GeneratedRegex(@"^\[Test projects not listed here: (?<said>\d+)\.\]$")]
    private static partial Regex ProjectsLeftOutLine();

    [GeneratedRegex(@"^\[Failed tests not named here: (?<said>\d+)\.\]$")]
    private static partial Regex FailedLeftOutLine();

    [GeneratedRegex(@"^\[Recent completed runs of the check took (?<said>.+)\.\]$")]
    private static partial Regex RecentLine();

    /// <summary>The start and the end of a failed check's output, with how much was removed between them said there.</summary>
    public static string Kept(string output) =>
        output.Length <= HeadKept + TailKept
            ? output
            : $"{output[..HeadKept]}\n[{output.Length - HeadKept - TailKept} characters removed]\n{output[^TailKept..]}";

    /// <summary>
    /// The output of a check stopped at its limit. A report is read from this text alone, so what it is to say is
    /// written at the end, where <see cref="Kept"/> leaves it.
    /// </summary>
    /// <param name="finished">The report of the whole output, before any of it was cut.</param>
    public static string Stopped(string output, TimeSpan limit, IReadOnlyList<TimeSpan> recent, CommandReport? finished)
    {
        var took = recent.Count == 0 ? "" : $"\n[Recent completed runs of the check took {string.Join(", ", recent.Select(ReportText.Duration))}.]";
        return $"{output}{took}{Finished(finished)}\n{CheckStop.Note(limit)}";
    }

    /// <summary>As <see cref="Stopped"/>, of an agent's call to build or test.</summary>
    public static string StoppedCall(string output, TimeSpan limit, CommandReport? finished) =>
        $"{output}{Finished(finished)}\n{CheckStop.CallNote(limit)}";

    /// <summary>
    /// What salon said of a run it stopped at its limit; null where the output does not end with its line. The same
    /// words anywhere else are something the command printed.
    /// </summary>
    public static StoppedRun? StopOf(string output)
    {
        var rest = output.TrimEnd();
        if (TakeLast(ref rest, StopLine()) is not { } stop)
        {
            return null;
        }

        var projects = new List<TestProjectReport>();
        var failed = new List<string>();
        var projectsLeftOut = 0;
        var failedLeftOut = 0;
        var above = rest;
        while (TakeLast(ref above, ProjectLine(), FailedLine(), ProjectsLeftOutLine(), FailedLeftOutLine()) is { } line)
        {
            if (line.Groups["name"].Success)
            {
                projects.Insert(0, new TestProjectReport(
                    line.Groups["name"].Value,
                    line.Groups["framework"].Success ? line.Groups["framework"].Value : null,
                    Count(line, "passed"),
                    Count(line, "failed"),
                    Count(line, "skipped"),
                    null));
            }
            else if (FailedLine().IsMatch(line.Value))
            {
                failed.Insert(0, line.Groups["said"].Value);
            }
            else if (ProjectsLeftOutLine().IsMatch(line.Value))
            {
                projectsLeftOut = Count(line, "said");
            }
            else
            {
                failedLeftOut = Count(line, "said");
            }
        }

        if (above.EndsWith(FinishedOpening, StringComparison.Ordinal))
        {
            rest = above[..^FinishedOpening.Length].TrimEnd('\r', '\n');
        }
        else
        {
            (projects, failed, projectsLeftOut, failedLeftOut) = ([], [], 0, 0);
        }

        var recent = TakeLast(ref rest, RecentLine())?.Groups["said"].Value;
        return new StoppedRun(rest, stop.Groups["said"].Value, recent, projects, projectsLeftOut, failed, failedLeftOut);
    }

    private static int Count(Match line, string group) =>
        int.TryParse(line.Groups[group].Value, out var count) ? count : 0;

    /// <summary>The lines saying which test projects had given a result and which tests had failed; empty where neither.</summary>
    private static string Finished(CommandReport? finished)
    {
        if (finished is null || finished.Projects.Count == 0 && finished.FailedTests.Count == 0)
        {
            return "";
        }

        var block = new StringBuilder($"\n{FinishedOpening}");
        var projects = Add(block, finished.Projects.Select(p =>
            $"[Test project {p.Name}{(string.IsNullOrEmpty(p.Framework) ? "" : $" ({p.Framework})")}: {p.Passed} passed, {p.Failed} failed, {p.Skipped} skipped.]"), ProjectsLimit);
        var failed = Add(block, finished.FailedTests.Select(t => t.Name).Distinct(StringComparer.Ordinal).Select(name => $"[Failed test: {name}]"), FinishedLimit);
        if (projects > 0)
        {
            block.Append($"\n[Test projects not listed here: {projects}.]");
        }

        if (failed > 0)
        {
            block.Append($"\n[Failed tests not named here: {failed}.]");
        }

        return block.ToString();
    }

    /// <summary>Adds each line that leaves the block within the limit, and returns how many did not.</summary>
    private static int Add(StringBuilder block, IEnumerable<string> lines, int limit)
    {
        var leftOut = 0;
        foreach (var line in lines)
        {
            if (block.Length + 1 + line.Length <= limit)
            {
                block.Append('\n').Append(line);
            }
            else
            {
                leftOut++;
            }
        }

        return leftOut;
    }

    /// <summary>What the last line says, taken off the text, where it is one of those kinds of line.</summary>
    private static Match? TakeLast(ref string text, params Regex[] kinds)
    {
        var at = text.LastIndexOf('\n');
        var last = text[(at + 1)..].TrimEnd('\r');
        if (kinds.Select(kind => kind.Match(last)).FirstOrDefault(m => m.Success) is not { } match)
        {
            return null;
        }

        text = at < 0 ? "" : text[..at].TrimEnd('\r');
        return match;
    }
}
