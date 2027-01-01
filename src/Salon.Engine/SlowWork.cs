using System.Text.Json;
using System.Text.Json.Serialization;
using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// One piece of work that was slow. <c>Ticked</c> and the times around the tick are a landing's alone, and <c>Part</c>
/// a round's.
/// </summary>
internal sealed record SlowLine(string Kind, DateTimeOffset Began, long DurationMs, string? Repository, string? Plan)
{
    public bool? Ticked { get; init; }

    public long? ToTickMs { get; init; }

    public long? AfterTickMs { get; init; }

    public string? Part { get; init; }
}

/// <summary>
/// The newest slow work of the machine, one JSON object a line in salon's data folder. It is a record beside the
/// work: no failure to write it reaches that. It has a lock of its own, so that it never holds up a check.
/// </summary>
internal sealed class SlowWork(string dataFolder)
{
    public const string FileName = "slow-work.jsonl";
    public const string LockFileName = "slow-work.lock";
    public const int Kept = 200;

    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(1);

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public void Add(SlowLine line)
    {
        try
        {
            Directory.CreateDirectory(dataFolder);
            using var held = Hold();
            var path = Path.Combine(dataFolder, FileName);
            // The lines there are not read as JSON: one that cannot be stops no new one.
            var lines = (QueueFiles.Read(path) ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Append(JsonSerializer.Serialize(line, Json))
                .TakeLast(Kept);
            QueueFiles.Replace(path, string.Join('\n', lines) + "\n");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
        }
    }

    private FileStream Hold()
    {
        var path = Path.Combine(dataFolder, LockFileName);
        for (var waited = TimeSpan.Zero; ; waited += ResourceQueue.LockRetry)
        {
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException && waited < LockWait)
            {
                Thread.Sleep(ResourceQueue.LockRetry);
            }
        }
    }
}

/// <summary>
/// Times one piece of work, from when this is made until it is disposed, and has <see cref="SlowWork"/> keep it where
/// it took longer than <see cref="Slow"/>. Nothing is kept where salon has no data folder.
/// </summary>
internal sealed class SlowTiming : IDisposable
{
    public static readonly TimeSpan Slow = TimeSpan.FromSeconds(30);

    private readonly string? _dataFolder;
    private readonly TimeProvider _time;
    private readonly string _kind;
    private readonly string? _repository;
    private readonly Address? _plan;
    private readonly DateTimeOffset _began;
    private readonly long _start;
    private TimeSpan? _toTick;
    private (string Name, string Repository, long Start)? _part;
    private (string Name, string Repository, TimeSpan Took)? _longest;

    private SlowTiming(string? dataFolder, TimeProvider time, string kind, string? repository, Address? plan)
    {
        (_dataFolder, _time, _kind, _repository, _plan) = (dataFolder, time, kind, repository, plan);
        (_began, _start) = (time.GetUtcNow(), time.GetTimestamp());
    }

    public static SlowTiming Landing(string? dataFolder, TimeProvider time, string repository, Address plan) =>
        new(dataFolder, time, "landing", repository, plan);

    public static SlowTiming TakingIn(string? dataFolder, TimeProvider time, string repository, Address plan) =>
        new(dataFolder, time, "takingIn", repository, plan);

    public static SlowTiming Reading(string? dataFolder, TimeProvider time, string repository, Address plan) =>
        new(dataFolder, time, "reading", repository, plan);

    /// <summary>A round covers every repository: its line names that of the part that took longest.</summary>
    public static SlowTiming Round(string? dataFolder, TimeProvider time) => new(dataFolder, time, "round", null, null);

    /// <summary>A landing has committed its gate's tick.</summary>
    public void Ticked() => _toTick = _time.GetElapsedTime(_start);

    /// <summary>A part of a round begins, in a repository, and the part before it ends.</summary>
    public void Part(string name, string repository)
    {
        EndPart();
        _part = (name, repository, _time.GetTimestamp());
    }

    public void Dispose()
    {
        var took = _time.GetElapsedTime(_start);
        if (_dataFolder is null || took <= Slow)
        {
            return;
        }

        EndPart();
        var line = new SlowLine(_kind, _began, Milliseconds(took), _longest?.Repository ?? _repository, _plan?.ToString()) { Part = _longest?.Name };
        if (_kind == "landing")
        {
            line = line with
            {
                Ticked = _toTick is not null,
                ToTickMs = _toTick is { } to ? Milliseconds(to) : null,
                AfterTickMs = _toTick is { } tick ? Milliseconds(took - tick) : null,
            };
        }

        new SlowWork(_dataFolder).Add(line);
    }

    private void EndPart()
    {
        if (_part is not var (name, repository, start))
        {
            return;
        }

        var took = _time.GetElapsedTime(start);
        if (_longest is null || took > _longest.Value.Took)
        {
            _longest = (name, repository, took);
        }

        _part = null;
    }

    private static long Milliseconds(TimeSpan time) => (long)time.TotalMilliseconds;
}
