using Salon.SourceControl;

namespace Salon.Engine.Tests;

// Apart from TestEngine.cs, which projects that do not see the engine's internals compile too.
internal static partial class TestEngine
{
    public static PlanScheduler PlanScheduler(
        string folder, ISourceControl sourceControl, ICommandRunner? commands = null, bool holdsGates = false, string? dataFolder = null, TimeProvider? time = null)
    {
        var scheduler = Of<PlanSchedulerFactory>(sourceControl, time).For(folder, resources: null, dataFolder, root => Counting(root, sourceControl, time));
        (scheduler.Commands, scheduler.HoldsGates) = (commands, holdsGates);
        return scheduler;
    }

    /// <summary>A repository's plan branches, with no queue and no data folder unless a test hands them one.</summary>
    public static PlanBranches Branches(
        IRepository repository, ISourceControl sourceControl, ICommandRunner? commands = null, IResourceQueue? resources = null,
        string? dataFolder = null, TimeSpan? watchEvery = null)
    {
        var branches = Of<PlanBranchesFactory>(sourceControl).For(repository, resources, dataFolder);
        branches.Commands = commands ?? branches.Commands;
        branches.WatchEvery = watchEvery ?? branches.WatchEvery;
        return branches;
    }

    /// <summary>A taking in as made where no queue orders the plan's branch.</summary>
    public static TakenIn? TakeIn(this PlanBranches branches, PlanLog log) => branches.TakeIn(log, null);
}
