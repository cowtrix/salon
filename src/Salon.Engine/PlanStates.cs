using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// The states of one repository's plans as last folded, for those who judge by them: a plan's log is folded again only
/// where its length or last write time has moved. Kept by the plan's address, which another repository may repeat.
/// Not safe for two at once, and nothing of it is on disk. Whoever appends judges the log as read under its lock.
/// </summary>
public sealed class PlanStates
{
    // Each plan's state as last folded, with the stamp its log had before the fold.
    private readonly Dictionary<Address, ((long, DateTime) Stamp, PlanState State)> _folded = [];

    /// <summary>How many plan logs have been folded, for the tests.</summary>
    internal int Folds { get; private set; }

    public PlanState Of(PlanLog log)
    {
        // Taken before the fold, so that a line written meanwhile is seen at the next ask.
        if (log.Stamp() is not { } stamp)
        {
            return PlanState.Initial;
        }

        if (!_folded.TryGetValue(log.Plan, out var kept) || kept.Stamp != stamp)
        {
            _folded[log.Plan] = kept = (stamp, log.State());
            Folds++;
        }

        return kept.State;
    }
}
