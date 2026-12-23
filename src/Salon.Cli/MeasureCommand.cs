using System.Globalization;
using Salon.Core;
using Salon.Engine;

namespace Salon.Cli;

/// <summary>
/// `salon measure`: what <see cref="CompressionMeasure"/> counts over this repository's task archive. It reads the
/// task folders and writes only to the terminal. It takes no provider.
/// </summary>
internal sealed class MeasureCommand(TaskArchive archive, TextWriter output)
{
    public sealed record Request(DateTimeOffset? Since, DateTimeOffset? Until, IReadOnlyList<string> Builds);

    private const string Usage = "measure takes --since <date>, --until <date> and --build <id>, which may be repeated.";

    /// <summary>What the options ask; null where they are not understood, which <paramref name="refusal"/> then says.</summary>
    public static Request? Options(string[] options, out string? refusal)
    {
        refusal = null;
        DateTimeOffset? since = null;
        DateTimeOffset? until = null;
        var builds = new List<string>();
        for (var i = 0; i < options.Length; i++)
        {
            var name = options[i];
            if (name is not ("--since" or "--until" or "--build"))
            {
                refusal = $"measure has no option '{name}'. {Usage}";
                return null;
            }

            if (i + 1 >= options.Length || options[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                refusal = $"{name} takes a value. {Usage}";
                return null;
            }

            var value = options[++i];
            if (name == "--build")
            {
                if (!builds.Contains(value, StringComparer.Ordinal))
                {
                    builds.Add(value);
                }

                continue;
            }

            if (!DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var date))
            {
                refusal = $"{name} takes a date such as 2026-12-18, not '{value}'.";
                return null;
            }

            if (name == "--since" ? since is not null : until is not null)
            {
                refusal = $"{name} is given twice.";
                return null;
            }

            if (name == "--since")
            {
                since = date;
            }
            else
            {
                until = date;
            }
        }

        if (since is { } from && until is { } to && to <= from)
        {
            refusal = "--until must be later than --since.";
            return null;
        }

        return new Request(since, until, builds);
    }

    public int Run(Request range)
    {
        var tasks = new List<MeasuredTask>();
        var unreadable = new List<string>();
        foreach (var id in archive.TaskIds())
        {
            try
            {
                tasks.Add(MeasuredTask.Of(archive.Saved(id)));
            }
            catch (SalonSetupException)
            {
                unreadable.Add(id);
            }
        }

        var whole = CompressionMeasure.Of(tasks);
        var report = new CompressionReport([.. whole.Attempts.Where(a => (range.Since is not { } s || a.Started >= s) && (range.Until is not { } u || a.Started < u))]);

        Line($"Measure of the first implement attempts of tasks of the 'reviewed' workflow, {report.Attempts.Count} in range.");
        Line("Time used for the dates: when the task's first implement attempt started, in UTC.");
        Line($"Dates: since {Date(range.Since, "the beginning")} (inclusive), until {Date(range.Until, "now")} (exclusive).");
        Line($"Builds: {(range.Builds.Count == 0 ? "every recorded build, each apart" : string.Join(", ", range.Builds))}");
        Line($"Overview consumption: {CompressionMeasure.OverviewConsumption}");

        Heading("Left out of every comparison");
        Tasks("Unfinished attempts (the log holds no finish)", report.Unfinished.Select(a => $"{a.TaskId} ({Build(a)})"));
        Tasks("Attempts of no single known build", report.Excluded.Select(a => $"{a.TaskId} ({Build(a)})"));
        Tasks("Tasks whose records could not be read", unreadable);

        Heading("Missing evidence");
        var missing = report.Attempts
            .Select(a => (a.TaskId, Gaps: Gaps(a)))
            .Where(m => m.Gaps.Count > 0)
            .Select(m => $"{m.TaskId}: {string.Join("; ", m.Gaps)}")
            .ToList();
        Tasks("Attempts with a gap in the log", missing);

        var byBuild = report.ByBuild;
        IReadOnlyList<string> shown = range.Builds.Count == 0 ? [.. byBuild.Keys] : range.Builds;
        foreach (var build in shown)
        {
            Heading($"Build {Printable(build)}");
            if (byBuild.TryGetValue(build, out var split))
            {
                Figures(split);
            }
            else
            {
                Line("No finished attempt of this build records it as its one build.");
            }
        }

        if (range.Builds.Count > 0)
        {
            Heading($"Combined: {Printable(string.Join(", ", range.Builds))}");
            Figures(report.Combined(range.Builds));
        }

        Definitions();
        return Program.Ok;
    }

    private static List<string> Gaps(MeasuredAttempt a)
    {
        var gaps = new List<string>();
        if (a.UnsizedReads > 0)
        {
            gaps.Add($"{a.UnsizedReads} of {a.Reads} reads have no recorded size");
        }

        if (a.CutReadPaths.Count > 0)
        {
            gaps.Add($"{a.CutReadPaths.Count} read paths were likely cut by the log and match no brief and no changed file");
        }

        return gaps;
    }

    private void Figures(CompressionSplit split)
    {
        Block("All attempts", split.All);
        Block("Compressed", split.Compressed);
        Block("Not compressed", split.NotCompressed);
        foreach (var (band, figures) in split.Bands)
        {
            Block($"Changed {Band(band)}", figures);
        }
    }

    private void Block(string label, CompressionFigures f)
    {
        var weak = f.Weak ? $" WEAK EVIDENCE: fewer than {CompressionFigures.Enough} attempts." : "";
        Line();
        Line($"{label}: {f.Attempts} attempts, {f.Compressed} compressed.{weak}");
        if (f.Attempts == 0)
        {
            return;
        }

        Line($"  Reads: {f.Reads} of {f.ReadFiles} read files, {f.WholeReads} whole-file reads, {f.UnsizedReads} with no recorded size.");
        Line($"  Whole-file share: {Share(f.WholeShare)} ({f.WholeChars} of {f.TextChars} characters, from the attempts' sized reads).");
        Line($"  Characters per attempt: {(f.CharsPerAttempt is { } per ? per.ToString("0", CultureInfo.InvariantCulture) : "n/a")} ({f.CompleteAttempts} attempts give every size).");
        Line($"  Rereading share: {Share(f.RereadShare)} ({f.RereadChars} of {f.AfterChars} characters read after compression; "
            + $"{f.RereadReads} of {f.AfterReads} reads, {f.UnsizedAfterReads} unsized).");
        Line($"  Read files named in the brief: {Share(f.NamedReadShare)} ({f.NamedReadFiles} of {f.ReadFiles}).");
        Line($"  Changed files named in the brief: {Share(f.NamedChangedShare)} ({f.NamedChangedFiles} of {f.ChangedFiles}).");
    }

    private void Definitions()
    {
        Heading("Definitions");
        Line("Sample: the first implement attempt of each task of the 'reviewed' workflow, counted once however often it restarted.");
        Line("Compressed: the attempt's log holds a session compression.");
        Line("Read file: a distinct path of a successful textual read. Whole-file read: a read by part or 'whole'. Shares divide sums, not averages.");
        Line("Rereading: after the first compression, characters read of a path read before it. Revisiting a path does not prove the same passage was read.");
        Line("Changed file: a distinct path the log says changed. Named in the brief: its path from the root appears in the task's description.");
        Line($"Size bands: by the number of changed files, none, 1 to 2, 3 to 5, 6 or more. Fewer than {CompressionFigures.Enough} attempts is weak evidence.");
        Line("Builds: the build recorded when the first attempt started. Shown apart: unfinished, no recorded build, unidentifiable and mixed builds.");
        Line("These figures show association. They do not show that one thing causes another.");
    }

    private static string Band(SizeBand band) => band switch
    {
        SizeBand.None => "no files",
        SizeBand.OneOrTwo => "1 to 2 files",
        SizeBand.ThreeToFive => "3 to 5 files",
        _ => "6 or more files",
    };

    private static string Build(MeasuredAttempt a) => a.BuildState switch
    {
        BuildState.Known => $"build {Printable(a.Build!)}",
        BuildState.Missing => "no recorded build",
        BuildState.Unidentifiable => "unidentifiable build",
        _ => "mixed builds",
    };

    private static string Share(double? share) => share is { } value ? $"{(value * 100).ToString("0.#", CultureInfo.InvariantCulture)}%" : "n/a";

    private static string Date(DateTimeOffset? date, string none) => date is { } value ? $"{value.ToUniversalTime():yyyy-MM-dd HH:mm}Z" : none;

    private static string Printable(string text) => FrictionCommand.Printable(text);

    private void Tasks(string what, IEnumerable<string> items)
    {
        var list = items.ToList();
        Line($"{what}: {(list.Count == 0 ? "none" : list.Count.ToString(CultureInfo.InvariantCulture))}");
        foreach (var item in list)
        {
            Line($"  {item}");
        }
    }

    private void Line(string text = "") => output.WriteLine(Printable(text));

    private void Heading(string text)
    {
        Line();
        Line($"== {text} ==");
    }
}
