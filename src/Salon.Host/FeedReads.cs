namespace Salon.Host;

/// <summary>How many times the feed has read each kind of file of a task, which a reading's cost is counted in.</summary>
internal sealed class FeedReads
{
    private long _identities;
    private long _kept;
    private long _planTaskLogs;
    private long _logOpens;
    private long _planLogs;
    private long _logStats;
    private long _folderListings;
    private long _drivenAsks;
    private long _planLogStats;

    /// <summary>Times the task's own reading asked a task's log for its length and time.</summary>
    public long LogStats => Interlocked.Read(ref _logStats);

    /// <summary>Times a plan's log was asked for its length and time.</summary>
    public long PlanLogStats => Interlocked.Read(ref _planLogStats);

    /// <summary>Listings of a task's folder.</summary>
    public long FolderListings => Interlocked.Read(ref _folderListings);

    /// <summary>Times it was asked who drives a task.</summary>
    public long DrivenAsks => Interlocked.Read(ref _drivenAsks);

    public void CountLogStat() => Interlocked.Increment(ref _logStats);

    public void CountFolderListing() => Interlocked.Increment(ref _folderListings);

    public void CountDrivenAsk() => Interlocked.Increment(ref _drivenAsks);

    public void CountPlanLogStat() => Interlocked.Increment(ref _planLogStats);

    /// <summary>Times a task's log was opened, to read its start or its lines.</summary>
    public long LogOpens => Interlocked.Read(ref _logOpens);

    /// <summary>Reads of the start of a task's log, which names the task's identity.</summary>
    public long Identities => Interlocked.Read(ref _identities);

    /// <summary>Reads of the files a task keeps, its replies.</summary>
    public long Kept => Interlocked.Read(ref _kept);

    /// <summary>Views of a plan's tasks built from their logs, to find what of them waits, whether the log was read for it or by the task's own reading.</summary>
    public long PlanTaskLogs => Interlocked.Read(ref _planTaskLogs);

    /// <summary>Times a plan's log was opened and its events read.</summary>
    public long PlanLogs => Interlocked.Read(ref _planLogs);

    public void CountPlanLog() => Interlocked.Increment(ref _planLogs);

    public void CountIdentity() => Interlocked.Increment(ref _identities);

    public void CountLogOpen() => Interlocked.Increment(ref _logOpens);

    public void CountKept() => Interlocked.Increment(ref _kept);

    public void CountPlanTaskLogs(long reads) => Interlocked.Add(ref _planTaskLogs, reads);
}
