namespace Salon.Host;

/// <summary>How many times the feed has read each kind of file of a task, which a reading's cost is counted in.</summary>
internal sealed class FeedReads
{
    private long _identities;
    private long _kept;
    private long _planTaskLogs;

    /// <summary>Reads of the start of a task's log, which names the task's identity.</summary>
    public long Identities => Interlocked.Read(ref _identities);

    /// <summary>Reads of the files a task keeps, its replies.</summary>
    public long Kept => Interlocked.Read(ref _kept);

    /// <summary>Reads of the logs of a plan's tasks, to find what of them waits.</summary>
    public long PlanTaskLogs => Interlocked.Read(ref _planTaskLogs);

    public void CountIdentity() => Interlocked.Increment(ref _identities);

    public void CountKept() => Interlocked.Increment(ref _kept);

    public void CountPlanTaskLogs(long reads) => Interlocked.Add(ref _planTaskLogs, reads);
}
