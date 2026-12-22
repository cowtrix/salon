using Microsoft.Extensions.DependencyInjection;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.SourceControl;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>A plan runner whose checks a test answers.</summary>
internal static class PlanRunners
{
    public static PlanRunner Answering(
        IRepositorySource repositories,
        IPlanCommands commands,
        ISourceControl sourceControl,
        TimeProvider? time = null,
        string? dataFolder = null,
        Func<string, bool>? gone = null,
        Func<ListedRepository, OwnerNews?>? owners = null) => new(
            repositories,
            commands,
            TestEngine.Of<PlanSchedulerFactory>(sourceControl, time),
            TestEngine.Of<RetryWaitsFactory>(sourceControl, time),
            TestEngine.Of<LimitResetsFactory>(sourceControl, time),
            TestEngine.Of<StalledTasksFactory>(sourceControl, time),
            TestEngine.Of<SpendingLimitFactory>(sourceControl, time),
            TestEngine.Of<PauseChecksFactory>(sourceControl, time),
            time ?? TimeProvider.System,
            resources: null,
            owners: owners,
            dataFolder: dataFolder)
        {
            Scheduling = scheduler => scheduler.AnswerChecks(),
            Gone = gone,
        };
}

/// <summary>What a test's server is registered with.</summary>
internal static class Served
{
    /// <param name="data">The server's data folder. Without it there is no Desk.</param>
    /// <param name="marked">Whether any folder that is there counts as a repository: simulated source control keeps no <c>.git</c>.</param>
    public static IServiceCollection With(
        IRepositorySource repositories,
        ISourceControl sourceControl,
        ITaskCommands? commands = null,
        IFolders? folders = null,
        ArchivedTasks? archive = null,
        string? data = null,
        bool marked = true)
    {
        var services = new ServiceCollection()
            .AddSingleton(repositories)
            .AddSingleton(sourceControl)
            .AddSingleton(TimeProvider.System);
        if (commands is not null)
        {
            services.AddServedCommands(commands);
        }

        if (folders is not null)
        {
            services.AddSingleton(folders);
        }

        if (archive is not null)
        {
            services.AddSingleton(archive);
        }

        if (data is not null)
        {
            services
                .AddSingleton(new Salon.Host.DataFolder(data))
                .AddSingleton<QueueMaker>(folder => new ResourceQueue(folder, MachineBudget.Read(folder), TimeProvider.System, readings: MachineReadings.Live));
        }

        if (marked)
        {
            services.AddSingleton<RepositoryMark>(Directory.Exists);
        }

        return services;
    }
}
