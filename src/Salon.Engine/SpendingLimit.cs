using System.Globalization;
using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

/// <summary>Where salon keeps what a repository's Specialists have on this machine.</summary>
/// <param name="Repository">The repository's key on the machine's list. Null for one not on it, whose Specialists have no conversations.</param>
public sealed record SpecialistFolders(string DataFolder, string? Repository);

/// <summary>
/// What a repository has spent in the period now, counted from its tasks' logs, its Desk's, those of its
/// plans' owners and of its Specialists, against the limit its configuration sets and whatever more the person has
/// allowed for the period. What one Specialist and the tasks it delegated have spent of that, against its cap.
/// And what one of its plans has used of the plan's own budget, which no period bounds.
/// </summary>
/// <param name="deskFolder">Where the repository's Desk keeps its conversation. Without it only tasks are counted.</param>
/// <param name="allowedFile">The machine's record of what was allowed beyond limits. Without it nothing can be.</param>
/// <param name="sourceControl">How the repository is reached.</param>
/// <param name="plansFolder">Where the owners of the repository's plans keep their conversations, a folder for each plan. Without it no owner is counted.</param>
/// <param name="specialists">Where the machine keeps its Specialists. Without it none may spend, and no Specialist's conversation is counted.</param>
public sealed class SpendingLimit(string repositoryRoot, Salon.SourceControl.ISourceControl sourceControl, TimeProvider time, string? deskFolder, string? allowedFile, string? plansFolder, SpecialistFolders? specialists)
{
    /// <summary>The source control this limit was given.</summary>
    internal Salon.SourceControl.ISourceControl SourceControl { get; } = sourceControl;

    public const string AllowedFileName = "allowed.json";

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };

    private readonly TimeProvider _time = time;
    private readonly string _root = Path.GetFullPath(repositoryRoot);

    public string Root => _root;

    private readonly string? _mainRoot;

    /// <summary>
    /// The repository's main checkout, whose salon.json gives the weights a plan is counted with. The root the
    /// limit was given where none is said.
    /// </summary>
    public string MainRoot
    {
        get => _mainRoot ?? _root;
        init => _mainRoot = Path.GetFullPath(value);
    }

    /// <summary>The file that gives the weights a plan is counted with.</summary>
    public string WeightsFile => Path.Combine(MainRoot, SalonConfig.RelativePath);

    private sealed record Allowance(string Repository, DateTimeOffset From, long Tokens);

    /// <summary>Each log's size and last write, as one text: it differs once any of them has been written to.</summary>
    public static string Stamps(IReadOnlyList<string> logs) => string.Join('|', logs.Select(log =>
    {
        var info = new FileInfo(log);
        return info.Exists ? Stamp((info.Length, info.LastWriteTimeUtc)) : "-";
    }));

    /// <summary>
    /// <see cref="Stamps"/> to keep what is read in a look by: a task's log whose record the look already shares is
    /// stamped as it was before that record was read, so that a line written since is seen at the next look.
    /// </summary>
    internal static string StampsAsRead(IReadOnlyList<string> logs) => string.Join('|', logs.Select(log =>
        TaskListing.SharedBefore(Path.GetDirectoryName(log)!) is { } before ? Stamp(before) : Stamps([log])));

    /// <summary>One log's part of <see cref="Stamps"/>, from a size and last write taken already.</summary>
    internal static string Stamp((long Length, DateTime Written) log) => $"{log.Length}@{log.Written.Ticks}";

    /// <summary>
    /// What a plan has used of its budget, in weighted tokens: every token its tasks reported, whenever and
    /// however each ended, and every token of its owner's turns, weighted as <see cref="WeightsFile"/> says now. A
    /// log that cannot be read counts as nothing, unless <see cref="Remembers"/>. Throws
    /// <see cref="SalonSetupException"/> when that file cannot be read.
    /// </summary>
    public PlanSpent Plan(Address plan, PlanState state)
    {
        var config = ConfigLoader.Weights(MainRoot);
        var tasks = TaskLogs(state).SelectMany(log => Used(log, Recorded)).ToList();
        IEnumerable<KeyValuePair<string, long>> owner = OwnerLog(plan) is { } log ? Used(log, _ => default) : [];

        // What is used is rounded up once, from the whole; the owner's part is what that adds to the tasks'.
        var byTasks = Spending.Weighted(tasks, config);
        return new PlanSpent(byTasks, Spending.Weighted(tasks.Concat(owner), config) - byTasks, state.Budget);
    }

    /// <summary><see cref="Plan"/>, or null when the weights cannot be read, and nothing may be held to the budget.</summary>
    public PlanSpent? TryPlan(Address plan, PlanState state)
    {
        try
        {
            return Plan(plan, state);
        }
        catch (SalonSetupException)
        {
            return null;
        }
    }

    /// <summary>
    /// What each task of a plan has used, by its id, in the weighted tokens <see cref="Plan"/> counts. A task whose
    /// log is not there or cannot be read to its end is left out, though <see cref="Plan"/> counts what can be read
    /// of it. Throws as <see cref="Plan"/> does.
    /// </summary>
    public IReadOnlyDictionary<string, long> EachTask(PlanState state)
    {
        var config = ConfigLoader.Weights(MainRoot);
        var each = new Dictionary<string, long>();
        foreach (var id in TaskIds(state))
        {
            var log = TaskLog(id);
            if (File.Exists(log) && TrySpent(log, whole: true) is { } spent)
            {
                each[id] = Spending.Weighted(spent, config);
            }
        }

        return each;
    }

    /// <summary>The logs <see cref="Plan"/> counts, whether or not each is there.</summary>
    public IReadOnlyList<string> PlanLogs(Address plan, PlanState state) =>
        OwnerLog(plan) is { } owner ? [.. TaskLogs(state), owner] : [.. TaskLogs(state)];

    /// <summary>
    /// Keeps what each log came to, and reads it again only when its size or last write has changed: for one who
    /// counts over and over.
    /// </summary>
    public bool Remembers { get; init; }

    /// <summary>Unweighted, so that weights are those of the time of counting.</summary>
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, (long Length, DateTime Written, IReadOnlyDictionary<string, long> ByModel)> _remembered = new();

    private static readonly IReadOnlyDictionary<string, long> Nothing = new Dictionary<string, long>();

    private int _logsRead;

    /// <summary>How many times this limit has read a log, for the tests.</summary>
    internal int LogsRead => _logsRead;

    private static IEnumerable<string> TaskIds(PlanState state) => state.Tasks.Select(task => task.TaskId).Distinct();

    private string TaskLog(string id) => Path.Combine(Driver.TasksDirectory(_root), id, "events.jsonl");

    private IEnumerable<string> TaskLogs(PlanState state) => TaskIds(state).Select(TaskLog);

    private string? OwnerLog(Address plan) =>
        plansFolder is null ? null : Path.Combine(plansFolder, plan.ToString(), ConversationHost.LogFile);

    /// <summary>An ended task is counted from its record, which is only read: whether this process may write one is not asked.</summary>
    private static (IReadOnlyDictionary<string, long>? ByModel, (long Length, DateTime Written)? Before) Recorded(string log) =>
        (TaskRecords.KeptIn(Path.GetDirectoryName(log)!, out var before)?.CountedByModel, before);

    /// <summary>The unweighted tokens a log reports, by model.</summary>
    /// <param name="recorded">Gives them without the log being read, where something else holds them.</param>
    private IReadOnlyDictionary<string, long> Used(
        string log, Func<string, (IReadOnlyDictionary<string, long>? ByModel, (long Length, DateTime Written)? Before)> recorded)
    {
        var info = new FileInfo(log);
        if (!info.Exists)
        {
            return Nothing;
        }

        if (!Remembers)
        {
            return recorded(log).ByModel ?? Spending.ByModel(Spent(log));
        }

        var (length, written) = (info.Length, info.LastWriteTimeUtc);
        if (_remembered.TryGetValue(log, out var kept) && kept.Length == length && kept.Written == written)
        {
            return kept.ByModel;
        }

        var (byModel, before) = recorded(log);
        (length, written) = before ?? (length, written);
        if (byModel is null)
        {
            // A log that cannot be read now counts as it last did, or nothing where it never has, and is tried again.
            if (TrySpent(log) is not { } spent)
            {
                return kept.ByModel ?? Nothing;
            }

            byModel = Spending.ByModel(spent);
        }

        _remembered[log] = (length, written, byModel);
        return byModel;
    }

    /// <summary>How the repository stands against its limit now. Null when its configuration sets none.</summary>
    public LimitState? Read(SalonConfig config)
    {
        if (config.Limit is not { } limit)
        {
            return null;
        }

        var period = Period.Of(_time.GetUtcNow(), limit.Hours, _time.LocalTimeZone);
        var spent = Logs(period).SelectMany(log => Tell(log).Spent).Where(s => period.Holds(s.At)).Sum(s => s.Tokens * config.WeightOf(s.Model));
        return new LimitState(period, spent, limit.Tokens, Allowed(period));
    }

    /// <summary>
    /// How a Specialist stands against the cap in its effective grant, over the repository's period, or one of
    /// <see cref="LimitConfig.DefaultHours"/> where there is no limit. With no grant in effect its cap is nothing.
    /// </summary>
    public CapState Cap(SalonConfig config, string specialist)
    {
        var (standing, _) = Standing(specialist);
        return Cap(config, standing?.Name ?? specialist, standing);
    }

    /// <summary>The same, for one who has just read how the Specialist stands: no repository is opened and no definition read.</summary>
    public CapState Cap(SalonConfig config, SpecialistStanding standing) => Cap(config, standing.Name, standing);

    private CapState Cap(SalonConfig config, string name, SpecialistStanding? standing)
    {
        var period = Period.Of(_time.GetUtcNow(), config.Limit?.Hours ?? LimitConfig.DefaultHours, _time.LocalTimeZone);
        var own = specialists is { Repository: { } repository }
            ? Path.Combine(SpecialistRoom.Folder(specialists.DataFolder, repository, name), ConversationHost.LogFile)
            : null;
        var spent = Logs(period)
            .Select(log => (Log: log, Told: Tell(log)))
            .Where(l => string.Equals(l.Log, own, StringComparison.OrdinalIgnoreCase)
                || string.Equals(l.Told.Specialist, name, StringComparison.OrdinalIgnoreCase))
            .SelectMany(l => l.Told.Spent)
            .Where(s => period.Holds(s.At))
            .Sum(s => s.Tokens * config.WeightOf(s.Model));
        return new CapState(name, period, spent, standing?.Effective?.Definition.Cap ?? 0);
    }

    /// <summary>
    /// What holds further spending now, or null where nothing does: the repository's limit, and for work of a
    /// Specialist its cap. A task's own budget and its plan's are not looked at. Each agent step of a task is held
    /// to this.
    /// </summary>
    public SpendingHold? Held(SalonConfig config, string? specialist) => Held(config, specialist, Standing);

    private SpendingHold? Held(SalonConfig config, string? specialist, Func<string, (SpecialistStanding? Standing, string? Problem)> standingOf)
    {
        if (Read(config) is { Reached: true } state)
        {
            return new((long)Math.Round(state.Spent), state.Limit + state.Allowed, state.Period.To, null,
                Describe(state) + " Nothing more is spent until then, unless more is allowed with 'salon allow <weighted tokens>'.");
        }

        if (specialist is null)
        {
            return null;
        }

        var (standing, problem) = standingOf(specialist);
        var cap = Cap(config, standing?.Name ?? specialist, standing);
        return cap.Reached
            ? new((long)Math.Round(cap.Spent), cap.Cap, cap.Period.To, cap.Specialist, problem
                ?? $"Specialist {cap.Specialist} has spent {Number(cap.Spent)} weighted tokens of its cap of {Number(cap.Cap)} in the period to {Clock(cap.Period.To)}. Nothing more is spent on it until then.")
            : null;
    }

    /// <summary>Why nothing may be spent now, or null when it may.</summary>
    public string? Refusal(SalonConfig config) => Refusal(config, null);

    /// <summary><see cref="Held"/> in words, or null.</summary>
    public string? Refusal(SalonConfig config, string? specialist) => Held(config, specialist)?.Why;

    /// <summary>Why a Specialist may start nothing new whatever it has spent, or null: it is paused, or no grant is in effect.</summary>
    public string? StandingRefusal(string specialist) => StandingRefusal(Standing(specialist));

    private static string? StandingRefusal((SpecialistStanding? Standing, string? Problem) at) =>
        at.Problem ?? (at.Standing!.Paused ? $"Specialist {at.Standing.Name} is paused: it takes no turn and dispatches nothing." : null);

    /// <summary>Why no agent step is taken for an archived Specialist, or null for one that is not archived.</summary>
    public string? ArchivedRefusal(string specialist) =>
        Standing(specialist) is ({ Archived: true } standing, var problem) ? problem : null;

    /// <summary>
    /// Why a Specialist may not be given a turn or dispatch a task now, or null when it may. Both are checked with
    /// this before they begin.
    /// </summary>
    public string? NewWorkRefusal(SalonConfig config, string specialist) => StandingRefusal(specialist) ?? Refusal(config, specialist);

    /// <summary>
    /// The same by how the Specialist stood when observed: no definition is read and no lock taken. It is no authority
    /// to start: a turn asks again.
    /// </summary>
    internal string? NewWorkRefusal(SalonConfig config, SpecialistStanding standing)
    {
        (SpecialistStanding?, string?) observed = (standing, standing.Effective is null ? SpecialistRoom.NothingRuns(standing) : null);
        return StandingRefusal(observed) ?? Held(config, standing.Name, _ => observed)?.Why;
    }

    /// <summary>A Specialist's effective grant as it stands now, or why nothing may run on it. A paused one keeps its grant.</summary>
    internal (Specialist? Grant, string? Problem) Grant(string name)
    {
        var (standing, problem) = Standing(name);
        if (standing?.Retired is { } retired)
        {
            return (retired, null);
        }

        return problem is null ? (standing!.Effective, null) : (null, problem);
    }

    /// <summary>The Specialist as it stands here, and why nothing may run on it, or null when something may.</summary>
    private (SpecialistStanding? Standing, string? Problem) Standing(string name)
    {
        if (specialists is null)
        {
            return (null, $"Nothing may run on the Specialist {name}: salon's data folder is not known here.");
        }

        try
        {
            var repository = SourceRepositories.OpenOrThrow(SourceControl, _root);
            var standing = new SpecialistActivations(specialists.DataFolder).Look(repository, name);
            if (standing.Effective is not null)
            {
                return (standing, null);
            }

            return (standing, SpecialistRoom.NothingRuns(standing));
        }
        catch (Exception e) when (e is SpecialistActivationException or SalonSetupException or GitException or Salon.SourceControl.SourceControlException)
        {
            return (null, $"Nothing may run on the Specialist {name} on this machine. {e.Message}");
        }
    }

    public string Describe(LimitState state) =>
        $"This repository has spent {Number(state.Spent)} weighted tokens of the {Number(state.Limit + state.Allowed)} it may in the period to {Clock(state.Period.To)}.";

    private string Clock(DateTimeOffset at) => TimeZoneInfo.ConvertTime(at, _time.LocalTimeZone).ToString("HH:mm", CultureInfo.InvariantCulture);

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
            throw new SalonSetupException(SetupError.NothingToActOn, "Allow a number of weighted tokens greater than zero.");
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

        if (specialists is { Repository: { } repository })
        {
            var folder = Path.Combine(specialists.DataFolder, SpecialistRoom.FolderName, repository);
            if (Directory.Exists(folder))
            {
                logs.AddRange(Directory.EnumerateDirectories(folder).Select(d => Path.Combine(d, ConversationHost.LogFile)));
            }
        }

        return logs.Where(log => File.Exists(log) && File.GetLastWriteTimeUtc(log) >= period.From.UtcDateTime);
    }

    private IReadOnlyList<Spent> Spent(string log) => TrySpent(log) ?? [];

    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, (long Length, DateTime Written, string? Specialist, IReadOnlyList<Spent> Spent)> _told = new();

    /// <summary>What a log reports as spent, and the Specialist its task was started for; kept as <see cref="Remembers"/> says.</summary>
    private (string? Specialist, IReadOnlyList<Spent> Spent) Tell(string log)
    {
        // Taken before the read, so that a line written meanwhile is seen at the next count.
        var info = new FileInfo(log);
        var (length, written) = info.Exists ? (info.Length, info.LastWriteTimeUtc) : (-1, default);
        var known = _told.TryGetValue(log, out var kept);
        if (known && kept.Length == length && kept.Written == written)
        {
            return (kept.Specialist, kept.Spent);
        }

        if (TryEvents(log) is not { } events)
        {
            return known ? (kept.Specialist, kept.Spent) : (null, []);
        }

        var told = (events.OfType<TaskStarted>().FirstOrDefault()?.Specialist, Spending.Of(events).ToList());
        if (Remembers)
        {
            _told[log] = (length, written, told.Specialist, told.Item2);
        }

        return told;
    }

    /// <param name="whole">Whether a log with a line that cannot be read gives nothing, rather than what comes before it.</param>
    private IReadOnlyList<Spent>? TrySpent(string log, bool whole = false)
    {
        return TryEvents(log, whole) is { } events ? Spending.Of(events) : null;
    }

    private IReadOnlyList<TaskEvent>? TryEvents(string log, bool whole = false)
    {
        Interlocked.Increment(ref _logsRead);
        try
        {
            var read = new EventStore(log).ReadFrom(0);
            return whole && read.Problem is not null ? null : read.Events;
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string Number(double tokens) => ((long)Math.Round(tokens)).ToString("N0", CultureInfo.InvariantCulture);
}
