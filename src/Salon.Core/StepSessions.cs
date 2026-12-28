using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Salon.Core;

/// <summary>The setting of <see cref="SalonConfig.AuthorSessions"/> that a task's authors run by in its trial.</summary>
public enum TrialArm
{
    Fresh,
    Kept,
    Compressed,
}

/// <summary>Why an author's attempt does not go on in the session of the attempt before it.</summary>
public enum FreshBecause
{
    /// <summary>No session is kept from an attempt before: there was none, it kept none, or the task had ended.</summary>
    NoSession,

    /// <summary>The attempt before was interrupted, stopped by a pause, or stopped at the provider's limit.</summary>
    Unfinished,

    /// <summary>Salon did not keep the work of the attempt before.</summary>
    Discarded,
    Retried,
    SentBackAgain,
    Expired,
    OtherProvider,
    OtherModel,

    /// <summary>The session before was not begun in the folder that the step's sessions are gone on in.</summary>
    Elsewhere,

    /// <summary>That folder cannot be made again.</summary>
    FolderTaken,
}

/// <summary>The session of a step's last attempt, as the log tells of it.</summary>
/// <param name="Provider">The provider that runs it, by name.</param>
public sealed record AuthorSession(string Id, string Provider, string Model)
{
    public bool Elsewhere { get; init; }

    /// <summary>Whether that attempt itself went on in it.</summary>
    public bool WentOn { get; init; }

    /// <summary>Null while the attempt is under way, and where it did not finish.</summary>
    public SessionLeft? Left { get; init; }

    /// <summary>How long the provider keeps what it wrote; null where it did not say.</summary>
    public TimeSpan? KeptFor { get; init; }

    public bool SentBack { get; init; }
    public bool Retried { get; init; }

    /// <summary>The size the attempt's run reported. Null where it reported none: an older size is not kept here.</summary>
    public long? Size { get; init; }

    /// <summary>What the session had used in all when the attempt's run ended. Null where that run did not say.</summary>
    public SessionTotals? Totals { get; init; }
}

/// <summary>The tokens a session has used since it began, over every model, each count apart.</summary>
public sealed record SessionTotals(long Input, long CacheWritten, long CacheRead, long Output);

/// <summary>What the attempt that last used a session left behind it.</summary>
/// <param name="Commit">The task branch head it left.</param>
/// <param name="Kept">Whether salon kept its work.</param>
public sealed record SessionLeft(DateTimeOffset At, string Commit, bool Kept);

/// <summary>A session an attempt began, and the provider that removes it.</summary>
public sealed record BegunSession(string Id, string Provider);

/// <summary>Whether an author's attempt goes on in its session. It reads no clock: the time is given.</summary>
public static class StepSessions
{
    /// <summary>The size in tokens at or over which a session is compressed before its author goes on.</summary>
    public const long CompressionLine = 150_000;

    /// <summary>
    /// A task's arm in the trial. A task taken up by another process or build must draw the same one, so the hash is
    /// SHA-256 and not <see cref="string.GetHashCode()"/>.
    /// </summary>
    public static TrialArm Arm(string taskId) =>
        (TrialArm)(BinaryPrimitives.ReadUInt32BigEndian(SHA256.HashData(Encoding.UTF8.GetBytes(taskId))) % 3);

    /// <summary>The settings a task's authors run by: under <c>trial</c>, those of its arm.</summary>
    public static SalonConfig For(string taskId, SalonConfig config) =>
        config.TrialsAuthorSessions ? config with { AuthorSessions = Arm(taskId).ToString().ToLowerInvariant() } : config;

    /// <summary>Whether a session that an author goes on in, as <see cref="Decide"/> has said, is compressed first.</summary>
    public static bool Compresses(AuthorSession session, SalonConfig config) =>
        config.CompressesAuthorSessions && session.SentBack && session.Size >= CompressionLine;

    /// <summary>Whether an attempt of the step has a session that is kept after it.</summary>
    /// <param name="resumes">Whether the step's provider can go on in a session.</param>
    public static bool Keeps(Step step, SalonConfig config, bool resumes) =>
        config.KeepsAuthorSessions && step.Kind == StepKind.Author && resumes;

    /// <summary>A run that succeeded, asked, or was stopped at its time with its work committed.</summary>
    public static bool Keeps(StepFinished finished) =>
        !finished.Blocked && (finished.Succeeded || finished.Asking || finished.TimedOut);

    /// <summary>Why the step's next attempt begins fresh; null where it goes on in <see cref="TaskState.AuthorSessions"/>' session.</summary>
    public static FreshBecause? Decide(TaskState state, string stepId, string provider, string model, DateTimeOffset now)
    {
        if (!state.AuthorSessions.TryGetValue(stepId, out var session))
        {
            return FreshBecause.NoSession;
        }

        if (session.Left is not { } left)
        {
            return FreshBecause.Unfinished;
        }

        if (!left.Kept)
        {
            return FreshBecause.Discarded;
        }

        if (session.Retried)
        {
            return FreshBecause.Retried;
        }

        if (session is { WentOn: true, SentBack: true })
        {
            return FreshBecause.SentBackAgain;
        }

        if (session.Provider != provider)
        {
            return FreshBecause.OtherProvider;
        }

        if (session.Model != model)
        {
            return FreshBecause.OtherModel;
        }

        if (session.Elsewhere)
        {
            return FreshBecause.Elsewhere;
        }

        return now - left.At > session.KeptFor ? FreshBecause.Expired : null;
    }
}
