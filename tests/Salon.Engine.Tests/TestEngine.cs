using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Eval;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>The engine's types as its registration makes them, over what a test hands it.</summary>
internal static partial class TestEngine
{
    public static Driver Driver(string repositoryPath, IAgentProvider provider, ISourceControl sourceControl, TimeProvider? time = null, IToolServer? toolServer = null, string? searchKey = null) =>
        Of<DriverFactory>(sourceControl, time).For(repositoryPath, provider, resources: null, dataFolder: null, searchKey, toolServer);

    /// <summary>
    /// A driver over a simulated repository whose steps run no command, which starts no process. TestTierTests
    /// takes <see cref="Driver"/> to start one, and not this.
    /// </summary>
    public static Driver SimulatedDriver(string repositoryPath, IAgentProvider provider, ISourceControl sourceControl, TimeProvider? time = null, IToolServer? toolServer = null, string? searchKey = null) =>
        Driver(repositoryPath, provider, sourceControl, time, toolServer, searchKey);

    /// <summary>
    /// The pause moves of a simulated repository with a stand-in that ends processes. They read task logs and start
    /// nothing, which TestTierTests cannot tell from the archive they are made with.
    /// </summary>
    public static PauseMoves SimulatedPauseMoves(
        string dataFolder, string repositoryRoot, ISourceControl sourceControl, IProcessEnder processes) =>
        SimulatedPauseMovesFactory(sourceControl, processes).For(dataFolder, repositoryRoot);

    /// <summary>
    /// The forks that hold work, over a simulated repository. They read logs and start nothing, which TestTierTests
    /// cannot tell from the archive they are made with.
    /// </summary>
    public static ForkHolds SimulatedForkHolds(
        string dataFolder, string repository, string repositoryRoot, ISourceControl sourceControl, TimeProvider? time = null) =>
        new(dataFolder, repository, repositoryRoot,
            Of<TaskArchiveFactory>(sourceControl), Of<PauseChecksFactory>(sourceControl), Of<SpendingLimitFactory>(sourceControl, time),
            sourceControl, time ?? TimeProvider.System, TaskStates(repositoryRoot, sourceControl));

    /// <summary>What makes <see cref="SimulatedPauseMoves"/>, for what takes the factory.</summary>
    public static PauseMovesFactory SimulatedPauseMovesFactory(ISourceControl sourceControl, IProcessEnder processes) =>
        new(sourceControl, Of<TaskArchiveFactory>(sourceControl), folder => new PauseFile(folder), TimeProvider.System,
            Of<LandedWork>(sourceControl), processes, Of<ForkHoldsFactory>(sourceControl));

    public static DeskRoom DeskRoom(
        string dataFolder, string repository, string repositoryRoot, IReadOnlyList<string> workflows, string model, ISourceControl sourceControl, SalonConfig? config = null) =>
        Of<DeskRoomFactory>(sourceControl).For(dataFolder, repository, repositoryRoot, workflows, model, config);

    public static OwnerRoom OwnerRoom(
        string dataFolder, string repository, string repositoryRoot, Address plan, string model, ISourceControl sourceControl, SalonConfig? config = null) =>
        Of<OwnerRoomFactory>(sourceControl).For(dataFolder, repository, repositoryRoot, plan, model, config);

    public static SpecialistRoom SpecialistRoom(
        string dataFolder, string repository, string repositoryRoot, string name, string model, ISourceControl sourceControl, SpecialistLaunching? launching = null, SalonConfig? config = null,
        TimeProvider? time = null, Random? random = null, IReadOnlyList<string>? workflows = null) =>
        Of<SpecialistRoomFactory>(sourceControl, time, random).For(dataFolder, repository, repositoryRoot, name, workflows ?? Templates.Names, model, config, launching);

    public static OwnerNews OwnerNews(string dataFolder, string repository, string repositoryRoot, ISourceControl sourceControl, TimeProvider? time = null, Random? random = null) =>
        Of<OwnerNewsFactory>(sourceControl, time, random).For(dataFolder, repository, repositoryRoot);

    public static TaskStates TaskStates(string repositoryRoot, ISourceControl sourceControl) => Of<RetryWaitsFactory>(sourceControl).States(repositoryRoot);

    public static RetryWaits RetryWaits(string repositoryRoot, ISourceControl sourceControl) =>
        Of<RetryWaitsFactory>(sourceControl).For(TaskStates(repositoryRoot, sourceControl));

    public static ProposalWaits ProposalWaits(string dataFolder, string repository, string repositoryRoot, ISourceControl sourceControl) =>
        Of<ProposalWaitsFactory>(sourceControl).For(dataFolder, repository, repositoryRoot);

    public static LimitResets LimitResets(string repositoryRoot, ISourceControl sourceControl) =>
        Of<LimitResetsFactory>(sourceControl).For(TaskStates(repositoryRoot, sourceControl));

    public static SpendingLimit Spending(string folder, string? dataFolder, ISourceControl sourceControl) =>
        Of<SpendingLimitFactory>(sourceControl).OfFolder(folder, dataFolder);

    /// <summary>A host of conversations, by the machine's clock unless a test hands it one.</summary>
    public static ConversationHost Conversations(IAgentProvider? provider = null, TimeProvider? time = null, IToolServer? toolServer = null, IReadOnlyList<string>? thatHold = null) =>
        new(provider, time ?? TimeProvider.System, toolServer, thatHold);

    /// <summary>A limit that counts the repository's tasks alone.</summary>
    public static SpendingLimit Counting(string repositoryRoot, ISourceControl sourceControl, TimeProvider? time = null) =>
        Of<SpendingLimitFactory>(sourceControl, time).For(repositoryRoot);

    public static TaskEvals Evals(ISourceControl sourceControl) =>
        new(sourceControl, Of<DriverFactory>(sourceControl), Of<TaskArchiveFactory>(sourceControl));

    public static T Of<T>(ISourceControl sourceControl, TimeProvider? time = null, Random? random = null)
        where T : notnull =>
        new ServiceCollection()
            .AddSalonEngine()
            .AddSingleton(sourceControl)
            .AddSingleton(time ?? TimeProvider.System)
            .AddSingleton<Random>(random ?? Random.Shared)
            // Every registration is checked for what it needs, whichever one is asked for.
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true })
            .GetRequiredService<T>();
}
