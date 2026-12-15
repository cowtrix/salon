using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

/// <summary>A test project's time in one run of a check.</summary>
internal sealed record ProjectTime(string Name, string? Framework, long DurationMs);

/// <summary>One passed whole run of a check, and the share of the processors that other work took while it ran.</summary>
internal sealed record CheckTime(long DurationMs, double OtherShare, IReadOnlyList<ProjectTime> Projects);

/// <summary>
/// How long the recent passed runs of each check in each repository took, kept for the machine in salon's data folder
/// and changed under the queue's lock. It is a record beside the checks: no failure to read or write it reaches them.
/// A file that cannot be understood is left as it is.
/// </summary>
internal sealed class CheckTimes(string dataFolder)
{
    public const string FileName = "check-times.json";

    /// <summary>The most of the check's time other work may have taken of the processors for a run to be counted.</summary>
    public const double MostOtherShare = 0.25;

    private const int Weighed = 10;
    private const int Needed = 5;
    private const long MarginMs = 30_000;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public string FilePath { get; } = Path.Combine(dataFolder, FileName);

    /// <summary>
    /// Keeps a run, and says how it was slower than the earlier counted runs of the same command line; null where it
    /// was not, was not counted, or the store cannot be read or written.
    /// </summary>
    public SlowCheck? Add(string repositoryRoot, string check, string command, CheckTime run)
    {
        try
        {
            Directory.CreateDirectory(dataFolder);
            using var held = QueueFiles.Hold(dataFolder, $"Another salon is changing {FilePath}.");
            var document = Read();
            var key = Driver.RepositoryKey(repositoryRoot);
            var repository = document.TryGetValue(key, out var kept) ? kept : document[key] = [];
            var history = repository.TryGetValue(check, out var known) && known.Command == command ? known : repository[check] = new History(command, []);
            var slower = Counted(run) ? Compare(history.Runs, run) : null;
            history.Runs.Add(run);
            // Busy runs are bounded apart, so that they never push out the runs that are compared with.
            foreach (var old in history.Runs.Where(r => Counted(r) == Counted(run)).SkipLast(Weighed).ToList())
            {
                history.Runs.Remove(old);
            }

            QueueFiles.Replace(FilePath, JsonSerializer.Serialize(document, Json) + "\n");
            return slower;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or ResourceQueueException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    private static bool Counted(CheckTime run) => run.OtherShare <= MostOtherShare;

    private static SlowCheck? Compare(IReadOnlyList<CheckTime> runs, CheckTime run)
    {
        var earlier = runs.Where(Counted).TakeLast(Weighed).ToList();
        if (Usual(run.DurationMs, earlier.Select(r => r.DurationMs)) is not { } usual)
        {
            return null;
        }

        var projects = run.Projects
            .Select(p => Usual(p.DurationMs, earlier.SelectMany(r => r.Projects).Where(x => x.Name == p.Name && x.Framework == p.Framework).Select(x => x.DurationMs)) is { } before
                ? new SlowProject(p.Name, p.Framework, p.DurationMs, before)
                : null)
            .OfType<SlowProject>()
            .ToList();
        return new SlowCheck(run.DurationMs, usual, projects);
    }

    /// <summary>The median of the earlier times, where there are enough of them and this one is slower than it by the margin.</summary>
    private static long? Usual(long taken, IEnumerable<long> earlier)
    {
        var sorted = earlier.Order().ToList();
        if (sorted.Count < Needed)
        {
            return null;
        }

        var usual = (sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2]) / 2;
        return taken * 2 > usual * 3 && taken - usual >= MarginMs ? usual : null;
    }

    private Dictionary<string, Dictionary<string, History>> Read()
    {
        string text;
        try
        {
            // Another process may be replacing the file at this moment.
            using var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            text = reader.ReadToEnd();
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return [];
        }

        var document = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, History>>>(text, Json);
        return document is null || document.Values.Any(checks => checks is null || checks.Values.Any(h => h is not { Command: not null, Runs: not null } || h.Runs.Any(r => r is not { Projects: not null })))
            ? throw new JsonException($"{FilePath} cannot be understood.")
            : document;
    }

    private sealed record History(string Command, List<CheckTime> Runs);
}

/// <summary>Times the whole runs of one check against what <see cref="CheckTimes"/> keeps of it.</summary>
internal sealed class CheckTiming(CheckTimes times, IMachineReadings readings)
{
    /// <summary>Null where salon has no data folder, and no time is kept.</summary>
    public static CheckTiming? In(string? dataFolder, IMachineReadings readings) =>
        dataFolder is null ? null : new(new CheckTimes(dataFolder), readings);

    /// <summary>How the last passed run was slower than usual; null where it was not.</summary>
    public SlowCheck? Slower { get; private set; }

    /// <summary>The machine's processor time as a run begins.</summary>
    public CpuReading? Begin() => readings.Cpu();

    /// <summary>
    /// Keeps a whole run of a check, where it passed and what other work took can be told: the machine's busy time
    /// over the run, less the command's own.
    /// </summary>
    public void Ran(SalonConfig config, string check, string repositoryRoot, CpuReading? begun, ToolProcessResult result)
    {
        Slower = null;
        if (result is not { End: ToolProcessEnd.Completed, ExitCode: 0, Usage: { } usage }
            || begun is null || readings.Cpu() is not { } ended || ended.AllMs <= begun.AllMs)
        {
            return;
        }

        var other = Math.Max(0, ended.BusyMs - begun.BusyMs - usage.ProcessorMs) / (double)(ended.AllMs - begun.AllMs);
        var projects = (ReportText.Of(config, check, result.Output)?.Projects ?? [])
            .Where(p => p.Duration is not null)
            .Select(p => new ProjectTime(p.Name, p.Framework, (long)p.Duration!.Value.TotalMilliseconds))
            .ToList();
        Slower = times.Add(repositoryRoot, check, config.Checks[check], new CheckTime((long)result.Duration.TotalMilliseconds, other, projects));
    }
}
