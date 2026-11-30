using System.Globalization;
using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// What a repository has spent in the period now, counted from its tasks' logs, its Desk's and those of its
/// plans' owners, against the limit its configuration sets and whatever more the person has allowed for the
/// period. And what one of its plans has used of the plan's own budget, which no period bounds.
/// </summary>
/// <param name="deskFolder">Where the repository's Desk keeps its conversation. Without it only tasks are counted.</param>
/// <param name="allowedFile">The machine's record of what was allowed beyond limits. Without it nothing can be.</param>
/// <param name="sourceControl">How the repository is reached; git when none is given.</param>
/// <param name="plansFolder">Where the owners of the repository's plans keep their conversations, a folder for each plan. Without it no owner is counted.</param>
public sealed class SpendingLimit(string repositoryRoot, TimeProvider? time = null, string? deskFolder = null, string? allowedFile = null, Salon.SourceControl.ISourceControl? sourceControl = null, string? plansFolder = null)
{
    /// <summary>The source control this limit was given, or git.</summary>
    internal Salon.SourceControl.ISourceControl SourceControl { get; } = sourceControl ?? SourceRepositories.Default();

    public const string AllowedFileName = "allowed.json";

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };

    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private readonly string _root = Path.GetFullPath(repositoryRoot);

    public string Root => _root;

    private sealed record Allowance(string Repository, DateTimeOffset From, long Tokens);

    /// <summary>The limit of the repository a folder is in, on this machine: its Desk is counted when it is on the machine's list.</summary>
    public static SpendingLimit Of(string folder, string? dataFolder, TimeProvider? time = null, Salon.SourceControl.ISourceControl? sourceControl = null)
    {
        sourceControl ??= SourceRepositories.Default();
        var repositoryRoot = SourceRepositories.OpenOrThrow(sourceControl, folder).RootFolder;
        if (dataFolder is null)
        {
            return new SpendingLimit(repositoryRoot, time, sourceControl: sourceControl);
        }

        string? key = null;
        try
        {
            var root = Path.GetFullPath(repositoryRoot);
            key = new RepositoryList(dataFolder, sourceControl).Read().FirstOrDefault(r => string.Equals(Path.GetFullPath(r.Path), root, StringComparison.OrdinalIgnoreCase))?.Key;
        }
        catch (RepositoryListException)
        {
        }

        return key is null
            ? new SpendingLimit(repositoryRoot, time, allowedFile: Path.Combine(dataFolder, AllowedFileName), sourceControl: sourceControl)
            : Listed(dataFolder, key, repositoryRoot, time, sourceControl);
    }

    /// <summary>The limit of a repository on the machine's list, by its key there.</summary>
    public static SpendingLimit Listed(string dataFolder, string key, string repositoryRoot, TimeProvider? time = null, Salon.SourceControl.ISourceControl? sourceControl = null) =>
        new(repositoryRoot, time, DeskRoom.Folder(dataFolder, key), Path.Combine(dataFolder, AllowedFileName), sourceControl, PlanNoteFile.Folder(dataFolder, key));

    /// <summary>
    /// What a plan has used of its budget: every token its tasks reported, whenever and however each ended, and
    /// every token of its owner's turns. A log that cannot be read counts as nothing.
    /// </summary>
    public PlanSpent Plan(Address plan, PlanState state)
    {
        var tasks = Driver.TasksDirectory(_root);
        return new PlanSpent(
            state.Tasks.Select(task => task.TaskId).Distinct().Sum(id => Used(Path.Combine(tasks, id, "events.jsonl"))),
            plansFolder is null ? 0 : Used(Path.Combine(plansFolder, plan.ToString(), ConversationHost.LogFile)),
            state.Budget);
    }

    private static long Used(string log) => File.Exists(log) ? Spent(log).Sum(s => s.Tokens) : 0;

    /// <summary>How the repository stands against its limit now. Null when its configuration sets none.</summary>
    public LimitState? Read(SalonConfig config)
    {
        if (config.Limit is not { } limit)
        {
            return null;
        }

        var period = Period.Of(_time.GetUtcNow(), limit.Hours, _time.LocalTimeZone);
        var spent = Logs(period).SelectMany(Spent).Where(s => period.Holds(s.At)).Sum(s => s.Tokens * config.WeightOf(s.Model));
        return new LimitState(period, spent, limit.Tokens, Allowed(period));
    }

    /// <summary>Why nothing may be spent now, or null when it may.</summary>
    public string? Refusal(SalonConfig config) => Read(config) is { Reached: true } state
        ? Describe(state) + " Nothing more is spent until then, unless more is allowed with 'salon allow <tokens>'."
        : null;

    public string Describe(LimitState state) =>
        $"This repository has spent {Number(state.Spent)} weighted tokens of the {Number(state.Limit + state.Allowed)} it may in the period to {TimeZoneInfo.ConvertTime(state.Period.To, _time.LocalTimeZone):HH:mm}.";

    /// <summary>What was allowed beyond the limit for the period now.</summary>
    public long Allowed(SalonConfig config) =>
        config.Limit is { } limit ? Allowed(Period.Of(_time.GetUtcNow(), limit.Hours, _time.LocalTimeZone)) : 0;

    /// <summary>Allows the repository more for the period now. Throws when the machine keeps no record, or no limit is set.</summary>
    public LimitState Allow(SalonConfig config, long tokens)
    {
        if (allowedFile is null || config.Limit is not { } limit)
        {
            throw new SalonSetupException(SetupError.NothingToActOn, allowedFile is null
                ? "This machine keeps no record of what is allowed beyond a limit."
                : $"{SalonConfig.RelativePath} sets no limit, so there is nothing to allow beyond.");
        }

        if (tokens <= 0)
        {
            throw new SalonSetupException(SetupError.NothingToActOn, "Allow a number of tokens greater than zero.");
        }

        var period = Period.Of(_time.GetUtcNow(), limit.Hours, _time.LocalTimeZone);
        Directory.CreateDirectory(Path.GetDirectoryName(allowedFile)!);
        using (HoldRecord())
        {
            // What was allowed for periods long past is dropped as the record is written.
            var kept = ReadAllowed().Where(a => a.From > period.From.AddDays(-2)).ToList();
            kept.Add(new Allowance(_root, period.From, tokens));
            var temporary = $"{allowedFile}.{Environment.ProcessId}.new";
            File.WriteAllText(temporary, JsonSerializer.Serialize(kept, Json));
            File.Move(temporary, allowedFile, overwrite: true);
        }

        return Read(config)!;
    }

    /// <summary>Held while the record is read and written again, so that two who allow at once both count.</summary>
    private FileStream HoldRecord()
    {
        var since = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            try
            {
                return new FileStream(allowedFile + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (since.Elapsed < TimeSpan.FromSeconds(5))
            {
                Thread.Sleep(20);
            }
            catch (IOException)
            {
                throw new SalonSetupException(SetupError.TaskBusy, "The record of what is allowed is held by another process and could not be written to.");
            }
        }
    }

    private long Allowed(Period period) =>
        ReadAllowed().Where(a => a.From == period.From && string.Equals(a.Repository, _root, StringComparison.OrdinalIgnoreCase)).Sum(a => a.Tokens);

    private List<Allowance> ReadAllowed()
    {
        // The record is replaced as it is written, which a read may meet: it is tried again before it counts as none.
        for (var tries = 0; ; tries++)
        {
            try
            {
                return allowedFile is not null && File.Exists(allowedFile)
                    ? JsonSerializer.Deserialize<List<Allowance>>(File.ReadAllText(allowedFile), Json) ?? []
                    : [];
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException && tries < 5)
            {
                Thread.Sleep(20);
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
            {
                return [];
            }
        }
    }

    /// <summary>The logs written to since the period began: no other can hold spending in it.</summary>
    private IEnumerable<string> Logs(Period period)
    {
        var logs = new List<string>();
        var tasks = Driver.TasksDirectory(_root);
        if (Directory.Exists(tasks))
        {
            logs.AddRange(Directory.EnumerateDirectories(tasks).Select(d => Path.Combine(d, "events.jsonl")));
        }

        if (deskFolder is not null)
        {
            logs.Add(Path.Combine(deskFolder, ConversationHost.LogFile));
        }

        if (plansFolder is not null && Directory.Exists(plansFolder))
        {
            logs.AddRange(Directory.EnumerateDirectories(plansFolder).Select(d => Path.Combine(d, ConversationHost.LogFile)));
        }

        return logs.Where(log => File.Exists(log) && File.GetLastWriteTimeUtc(log) >= period.From.UtcDateTime);
    }

    private static IReadOnlyList<Spent> Spent(string log)
    {
        try
        {
            return Spending.Of(new EventStore(log).ReadFrom(0).Events);
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static string Number(double tokens) => ((long)Math.Round(tokens)).ToString("N0", CultureInfo.InvariantCulture);
}
