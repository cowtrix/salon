using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Eval;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>The engine's types as its registration makes them, over what a test hands it.</summary>
internal static class TestEngine
{
    public static Driver Driver(string repositoryPath, IAgentProvider provider, ISourceControl sourceControl, TimeProvider? time = null, IToolServer? toolServer = null) =>
        Of<DriverFactory>(sourceControl, time).For(repositoryPath, provider, toolServer);

    /// <summary>
    /// A driver over a simulated repository whose steps run no command, which starts no process. TestTierTests
    /// takes <see cref="Driver"/> to start one, and not this.
    /// </summary>
    public static Driver SimulatedDriver(string repositoryPath, IAgentProvider provider, ISourceControl sourceControl, TimeProvider? time = null, IToolServer? toolServer = null) =>
        Driver(repositoryPath, provider, sourceControl, time, toolServer);

    public static DeskRoom DeskRoom(
        string dataFolder, string repository, string repositoryRoot, IReadOnlyList<string> workflows, string model, ISourceControl sourceControl, SalonConfig? config = null) =>
        Of<DeskRoomFactory>(sourceControl).For(dataFolder, repository, repositoryRoot, workflows, model, config);

    public static OwnerRoom OwnerRoom(
        string dataFolder, string repository, string repositoryRoot, Address plan, string model, ISourceControl sourceControl, SalonConfig? config = null) =>
        Of<OwnerRoomFactory>(sourceControl).For(dataFolder, repository, repositoryRoot, plan, model, config);

    public static TaskEvals Evals(ISourceControl sourceControl) =>
        new(sourceControl, Of<DriverFactory>(sourceControl), Of<TaskArchiveFactory>(sourceControl));

    public static T Of<T>(ISourceControl sourceControl, TimeProvider? time = null)
        where T : notnull =>
        new ServiceCollection()
            .AddSalonEngine()
            .AddSingleton(sourceControl)
            .AddSingleton(time ?? TimeProvider.System)
            .BuildServiceProvider()
            .GetRequiredService<T>();
}
