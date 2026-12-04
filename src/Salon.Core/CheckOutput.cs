using System.Globalization;
using System.Text.RegularExpressions;

namespace Salon.Core;

/// <summary>A run that salon stopped at its limit, as the lines salon added to its end say.</summary>
/// <param name="Before">The output without those lines.</param>
/// <param name="Recent">How long the check's recent completed runs took; null where none was said.</param>
/// <param name="Projects">The test projects that had given a result, as counted before any of the output was cut.</param>
public sealed record StoppedRun(string Before, string Minutes, string? Recent, IReadOnlyList<string> Projects)
{
    /// <summary>Why the run broke off. The limit comes first, so that a clipped reason still says it.</summary>
    public string Reason => $"stopped at its limit of {Minutes} minutes{(Recent is null ? "" : $"; recent completed runs took {Recent}")}";
}

/// <summary>The text a check leaves: what is kept of a failed one's, and what salon adds to one it stopped at its limit.</summary>
public static partial class CheckOutput
{
    public const int HeadKept = 4_000;
    public const int TailKept = 8_000;

    [GeneratedRegex(@"^\[The check was stopped after (?<said>[\d.,]+) minutes\.\]$")]
    private static partial Regex StopLine();

    [GeneratedRegex(@"^\[Test projects that gave a result: (?<said>.+)\.\]$")]
    private static partial Regex ProjectsLine();

    [GeneratedRegex(@"^\[Recent completed runs of the check took (?<said>.+)\.\]$")]
    private static partial Regex RecentLine();

    /// <summary>The start and the end of a failed check's output, with how much was removed between them said there.</summary>
    public static string Kept(string output) =>
        output.Length <= HeadKept + TailKept
            ? output
            : $"{output[..HeadKept]}\n[{output.Length - HeadKept - TailKept} characters removed]\n{output[^TailKept..]}";

    /// <summary>
    /// The output of a run stopped at its limit. A report is read from this text alone, so what it is to say is
    /// written at the end, where <see cref="Kept"/> leaves it.
    /// </summary>
    public static string Stopped(string output, TimeSpan limit, IReadOnlyList<TimeSpan> recent, IReadOnlyList<string> projects)
    {
        var took = recent.Count == 0 ? "" : $"\n[Recent completed runs of the check took {string.Join(", ", recent.Select(ReportText.Duration))}.]";
        var gave = projects.Count == 0 ? "" : $"\n[Test projects that gave a result: {string.Join(", ", projects)}.]";
        return $"{output}{took}{gave}\n[The check was stopped after {limit.TotalMinutes.ToString("0.##", CultureInfo.InvariantCulture)} minutes.]";
    }

    /// <summary>
    /// What salon said of a run it stopped at its limit; null where the output does not end with its line. The same
    /// words anywhere else are something the command printed.
    /// </summary>
    public static StoppedRun? StopOf(string output)
    {
        var rest = output.TrimEnd();
        if (TakeLast(ref rest, StopLine()) is not { } minutes)
        {
            return null;
        }

        var projects = TakeLast(ref rest, ProjectsLine());
        var recent = TakeLast(ref rest, RecentLine());
        return new StoppedRun(rest, minutes, recent, projects?.Split(", ") ?? []);
    }

    /// <summary>What the last line says, taken off the text, where it is that kind of line.</summary>
    private static string? TakeLast(ref string text, Regex kind)
    {
        var at = text.LastIndexOf('\n');
        var match = kind.Match(text[(at + 1)..].TrimEnd('\r'));
        if (!match.Success)
        {
            return null;
        }

        text = at < 0 ? "" : text[..at].TrimEnd('\r');
        return match.Groups["said"].Value;
    }
}
