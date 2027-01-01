using Microsoft.Extensions.DependencyInjection;
using Salon.SourceControl;

namespace Salon.Engine;

public static class EngineServices
{
    /// <summary>
    /// Registers the engine's own types. The program registers the source control and the clock, which differ between
    /// programs; a later registration replaces one of these.
    /// </summary>
    public static IServiceCollection AddSalonEngine(this IServiceCollection services) => services
        .AddSingleton<ICommandRunner>(s => new ShellCommandRunner(s.GetRequiredService<ISourceControl>()))
        .AddSingleton<IPageLooker>(s => new PageLooker(s.GetRequiredService<ISourceControl>()))
        .AddSingleton<IProcessEnder, ProcessEnder>()
        .AddSingleton<ReadingRepositoryFactory>()
        .AddSingleton<TaskArchiveFactory>()
        // Records are written, unless the program registers that this process may not.
        .AddSingleton<RecordsWritable>(_ => () => true)
        .AddSingleton<TaskRecordsFactory>()
        .AddSingleton<LookSweep>()
        .AddSingleton<CatalogueFactory>()
        .AddSingleton<SpendingLimitFactory>()
        .AddSingleton(s => new PlanBranchesFactory(
            s.GetRequiredService<TimeProvider>(), s.GetRequiredService<ICommandRunner>(),
            s.GetRequiredService<GateQuoting>(), s.GetRequiredService<IMachineReadings>(),
            s.GetRequiredService<BoardPosts>(), s.GetRequiredService<PausesMaker>(), s.GetRequiredService<LookSweep>(),
            s.GetRequiredService<MergeQueuesMaker>()))
        .AddSingleton<IMachineReadings>(MachineReadings.Live)
        .AddSingleton<PausesMaker>(_ => dataFolder => new PauseFile(dataFolder))
        .AddSingleton<MergeQueuesMaker>(_ => dataFolder => new MergeQueueFile(dataFolder))
        .AddSingleton<CommitHistoryReader>()
        .AddSingleton<SpecialistObservations>()
        .AddSingleton<SpecialistPictures>()
        .AddSingleton<GateQuoting>()
        .AddSingleton<GateShowing>()
        .AddSingleton<LandedWork>()
        .AddSingleton<LandedPieces>()
        // What the draws of samples pick by, which is safe to share.
        .AddSingleton<Random>(Random.Shared)
        .AddSingleton<SampleDraws>()
        .AddSingleton<OutsideMet>()
        .AddSingleton<PlanActivityReading>()
        .AddSingleton<PlanAddressing>()
        // Posts nothing until the program registers one with its data folder.
        .AddSingleton(s => new BoardPosts(dataFolder: null, s.GetRequiredService<ISourceControl>(), s.GetRequiredService<TimeProvider>()))
        .AddSingleton<PlanApprovals>()
        .AddSingleton<PlanBudgets>()
        .AddSingleton<PlanChanges>()
        .AddSingleton<PlanDeclines>()
        .AddSingleton<PlanLandings>()
        .AddSingleton<PlanMarksDone>()
        .AddSingleton<FollowUpMarks>()
        .AddSingleton<PlanNoteFolders>()
        .AddSingleton<PlanSummaries>()
        .AddSingleton<PlanTasks>()
        .AddSingleton<ConversationHostFactory>()
        .AddSingleton<RunningTasksFactory>()
        .AddSingleton<RetryWaitsFactory>()
        .AddSingleton<ProposalWaitsFactory>()
        .AddSingleton<ForkHoldsFactory>()
        .AddSingleton<LimitResetsFactory>()
        .AddSingleton<StalledTasksFactory>()
        .AddSingleton<OwnerNewsFactory>()
        .AddSingleton<PauseChecksFactory>()
        .AddSingleton<PauseMovesFactory>()
        .AddSingleton<PlanSchedulerFactory>()
        .AddSingleton<DeskRoomFactory>()
        .AddSingleton<OwnerRoomFactory>()
        .AddSingleton<SpecialistRoomFactory>()
        .AddSingleton(s => new StepToolsFactory(s.GetRequiredService<ISourceControl>()))
        .AddSingleton(s => new DriverFactory(
            s.GetRequiredService<ISourceControl>(),
            s.GetRequiredService<TimeProvider>(),
            s.GetRequiredService<SpendingLimitFactory>(),
            s.GetRequiredService<TaskArchiveFactory>(),
            s.GetRequiredService<CatalogueFactory>(),
            s.GetRequiredService<RunningTasksFactory>(),
            s.GetRequiredService<StepToolsFactory>(),
            s.GetRequiredService<ICommandRunner>(),
            s.GetRequiredService<IPageLooker>(),
            s.GetRequiredService<PlanTasks>(),
            s.GetRequiredService<PlanNoteFolders>(),
            s.GetRequiredService<IMachineReadings>(),
            s.GetRequiredService<PausesMaker>(),
            s.GetRequiredService<IProcessEnder>(),
            s.GetRequiredService<TaskRecordsFactory>(),
            s.GetRequiredService<LookSweep>(),
            s.GetRequiredService<ForkHoldsFactory>(),
            s.GetRequiredService<MergeQueuesMaker>()));
}
