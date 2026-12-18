using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

internal static partial class TestEngine
{
    public static PlanRunner Runner(
        IRepositorySource repositories,
        IPlanCommands commands,
        ISourceControl sourceControl,
        TimeProvider? time = null,
        TimeSpan? interval = null,
        Func<IResourceQueue?>? resources = null,
        Func<ListedRepository, OwnerNews?>? owners = null,
        string? dataFolder = null) => new(
            repositories,
            commands,
            Of<PlanSchedulerFactory>(sourceControl, time),
            Of<RetryWaitsFactory>(sourceControl, time),
            Of<LimitResetsFactory>(sourceControl, time),
            Of<StalledTasksFactory>(sourceControl, time),
            Of<SpendingLimitFactory>(sourceControl, time),
            Of<PauseChecksFactory>(sourceControl, time),
            time ?? TimeProvider.System,
            interval: interval,
            resources: resources,
            owners: owners,
            dataFolder: dataFolder);
}
