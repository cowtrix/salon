using Salon.SourceControl;

namespace Salon.Engine.Tests;

// Apart from TestEngine.cs, which projects that do not see the engine's internals compile too.
internal static partial class TestEngine
{
    public static PlanScheduler PlanScheduler(
        string folder, ISourceControl sourceControl, ICommandRunner? commands = null, bool holdsGates = false, string? dataFolder = null, TimeProvider? time = null)
    {
        var scheduler = Of<PlanSchedulerFactory>(sourceControl, time).For(folder);
        (scheduler.Commands, scheduler.HoldsGates, scheduler.DataFolder) = (commands, holdsGates, dataFolder);
        return scheduler;
    }
}
