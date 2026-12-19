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
        .AddSingleton<TaskArchiveFactory>()
        .AddSingleton<CatalogueFactory>()
        .AddSingleton<SpendingLimitFactory>()
        .AddSingleton(s => new PlanBranchesFactory(
            s.GetRequiredService<TimeProvider>(), s.GetRequiredService<ICommandRunner>(),
<<<<<<< b067fe57a0c5cbe29a645378e6ee3f7471b0aa76
            s.GetRequiredService<GateQuoting>(), s.GetRequiredService<IMachineReadings>(), s.GetRequiredService<PausesMaker>()))
=======
            s.GetRequiredService<GateQuoting>(), s.GetRequiredService<IMachineReadings>(),
            s.GetRequiredService<BoardPosts>()))
>>>>>>> 3fd3022db4a05b77cffea3824bedffb4db98f778
        .AddSingleton<IMachineReadings>(MachineReadings.Live)
        .AddSingleton<PausesMaker>(_ => dataFolder => new PauseFile(dataFolder))
        .AddSingleton<CommitHistoryReader>()
        .AddSingleton<SpecialistPictures>()
        .AddSingleton<GateQuoting>()
        .AddSingleton<GateShowing>()
        .AddSingleton<LandedWork>()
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
        .AddSingleton<PlanNoteFolders>()
        .AddSingleton<PlanSummaries>()
        .AddSingleton<PlanTasks>()
        .AddSingleton<ConversationHostFactory>()
        .AddSingleton<RunningTasksFactory>()
        .AddSingleton<RetryWaitsFactory>()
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
            s.GetRequiredService<IProcessEnder>()));
}
