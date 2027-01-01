using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Salon.Core;
using Salon.Engine;
using Salon.Eval;
using Salon.Host;
using Salon.Install;
using Salon.Providers;
using Salon.SourceControl;
using Salon.Tools.Mcp;

namespace Salon.Cli;

/// <summary>What <c>salon</c> is made of, which <c>salon serve</c> makes the server of.</summary>
internal sealed record ProgramRegistrations(IServiceCollection All);

/// <summary>The folder a command is given in.</summary>
internal sealed record WorkingFolder(string Path);

/// <summary>Where a run of salon writes. Turned to a file once the run has a task in hand, so it is read at each write.</summary>
internal sealed class Terminal(TextWriter output, TextWriter error)
{
    public TextWriter Out { get; private set; } = output;

    public TextWriter Error { get; private set; } = error;

    public void TurnTo(TextWriter newOutput, TextWriter newError) => (Out, Error) = (newOutput, newError);
}

internal delegate IAgentProvider ProviderMaker(string name, IReadOnlyDictionary<string, string> options);

internal delegate Task<McpToolServer> ToolServerMaker();

/// <summary>The environment's variables, as a command reads them.</summary>
internal delegate string? Variables(string name);

/// <summary>What an entry made for logon depends on: the version this build is, and whether the system is Windows.</summary>
internal sealed record ThisBuild(string Version, bool OnWindows);

/// <summary>Ends a command that otherwise goes on until its process is ended, as a server does.</summary>
internal sealed record StopSignal(CancellationToken Token);

/// <summary>What a command does to the whole of the process it runs in. A caller that shares its process is left alone.</summary>
internal sealed record ProcessEffects(
    Action LeaveTerminal,
    Action EndChildrenWithIt,
    Action<TextWriter> TurnConsoleTo)
{
    public static ProcessEffects None { get; } = new(() => { }, () => { }, _ => { });
}

/// <summary>Where <c>salon</c> is put together: what it is made of is made here and nowhere else.</summary>
internal static class Composition
{
    /// <summary>The registrations of <c>salon</c> as it is started from a shell. A later registration replaces one of these.</summary>
    public static IServiceCollection Services()
    {
        ConfigLoader.Register(ProviderRegistrations.Shipped.ForCore);
        var registrations = new ServiceCollection();
        return Register(registrations.AddSingleton(new ProgramRegistrations(registrations)));
    }

    private static IServiceCollection Register(IServiceCollection registrations) => registrations
        .AddSalonEngine()
        .AddSingleton<TaskEvals>()
        .AddSingleton<PlanCheckFactory>()
        .AddSingleton<StatusCommandFactory>()
        .AddSingleton<GitSourceControl>()
        // The data folder is taken when this is made, as a caller may have replaced it.
        .AddSingleton<ISourceControl>(services => new LibrarySourceControl(
            services.GetRequiredService<GitSourceControl>(), services.GetRequiredService<DataFolder>().Path))
        .AddSingleton(TimeProvider.System)
        .AddSingleton(_ => new DataFolder(SalonHome.Root))
        .AddSingleton(services => new BoardPosts(
            services.GetRequiredService<DataFolder>().Path, services.GetRequiredService<ISourceControl>(), services.GetRequiredService<TimeProvider>()))
        .AddSingleton(_ => new WorkingFolder(Directory.GetCurrentDirectory()))
        .AddSingleton(_ => new Terminal(Console.Out, Console.Error))
        .AddSingleton<QueueMaker>(services =>
        {
            var clock = services.GetRequiredService<TimeProvider>();
            return dataFolder => NewQueue(dataFolder, clock);
        })
        .AddSingleton(ProviderRegistrations.Shipped)
        .AddSingleton<ProviderMaker>(services =>
        {
            var clock = services.GetRequiredService<TimeProvider>();
            var providers = services.GetRequiredService<ProviderRegistrations>();
            return (name, options) => providers.Make(name, options, clock);
        })
        .AddSingleton<ToolServerMaker>(() => McpToolServer.StartAsync())
        .AddSingleton(_ => ThisSalon())
        .AddSingleton(new ThisBuild(Program.Version, OperatingSystem.IsWindows()))
        // Elsewhere than Windows the command is refused before an entry is read.
        .AddSingleton<ILogonEntries>(_ => OperatingSystem.IsWindows() ? new RunKey() : new HeldLogonEntries())
        .AddSingleton<Variables>(_ => Environment.GetEnvironmentVariable)
        // Inside a step no task record is written: only salon, not a step's process, writes under a task's folder.
        .AddSingleton<RecordsWritable>(services =>
        {
            var variables = services.GetRequiredService<Variables>();
            return () => !StepMark.Marked(name => variables(name));
        })
        .AddSingleton<RepositoryMark>(_ => folder => Path.Exists(Path.Combine(folder, ".git")))
        .AddSingleton(new StopSignal(CancellationToken.None))
        // The web app's own loggers stand, which write to the console.
        .AddSingleton<ServerLogging>(_ => _ => { })
        .AddSingleton(new ProcessEffects(
            ChildProcesses.LeaveTerminal,
            ChildProcesses.EndWithThisProcess,
            writer =>
            {
                Console.SetOut(writer);
                Console.SetError(writer);
            }))
        .AddSingleton(services => new Program(
            services.GetRequiredService<ISourceControl>(),
            services.GetRequiredService<TimeProvider>(),
            services.GetRequiredService<DataFolder>(),
            services.GetRequiredService<WorkingFolder>(),
            services.GetRequiredService<Terminal>(),
            services.GetRequiredService<QueueMaker>(),
            services.GetRequiredService<ProviderMaker>(),
            services.GetRequiredService<ToolServerMaker>(),
            services.GetRequiredService<OtherSalon>(),
            services.GetRequiredService<Variables>(),
            services.GetRequiredService<RepositoryMark>(),
            services.GetRequiredService<StopSignal>(),
            services.GetRequiredService<ProcessEffects>(),
            services.GetRequiredService<ServerLogging>(),
            services.GetRequiredService<DriverFactory>(),
            services.GetRequiredService<DeskRoomFactory>(),
            services.GetRequiredService<OwnerRoomFactory>(),
            services.GetRequiredService<SpecialistRoomFactory>(),
            services.GetRequiredService<SpendingLimitFactory>(),
            services.GetRequiredService<PlanCheckFactory>(),
            services.GetRequiredService<FollowUpMarks>(),
            services.GetRequiredService<LandedWork>(),
            services.GetRequiredService<StatusCommandFactory>(),
            services.GetRequiredService<TaskEvals>(),
            services.GetRequiredService<PausesMaker>(),
            services.GetRequiredService<PauseMovesFactory>(),
            services.GetRequiredService<ProgramRegistrations>(),
            services.GetRequiredService<ProviderRegistrations>(),
            services.GetRequiredService<ILogonEntries>(),
            services.GetRequiredService<ThisBuild>()));

    /// <summary>
    /// The registrations of a <c>salon</c> run inside its caller's process: it works in the folders given, writes to the
    /// writers given, sees no environment variable, leaves the process as it is, can start no other <c>salon</c> and
    /// makes no entry for logon. A later registration replaces one of these.
    /// </summary>
    public static IServiceCollection Inside(string workingFolder, string dataFolder, TextWriter output, TextWriter error) => Services()
        .AddSingleton(new WorkingFolder(workingFolder))
        .AddSingleton(new DataFolder(dataFolder))
        .AddSingleton(new Terminal(output, error))
        .AddSingleton<Variables>(_ => _ => null)
        .AddSingleton(ProcessEffects.None)
        .AddSingleton<ILogonEntries, HeldLogonEntries>()
        .AddSingleton<ServerLogging>(services =>
        {
            var terminal = services.GetRequiredService<Terminal>();
            return logging => logging.ClearProviders().AddProvider(new TerminalLog(terminal));
        })
        .AddSingleton(new OtherSalon(Path.Combine(dataFolder, "no-other-salon"), []));

    /// <summary>Runs one command line as <c>salon</c> is started from a shell.</summary>
    public static async Task<int> FromShellAsync(string[] args)
    {
        // Before the registrations hand out Console.Out.
        using var utf8 = Utf8Console.Use();
        return await RunAsync(Services(), args);
    }

    /// <summary>Runs one command line with what is registered, and returns its exit code.</summary>
    public static async Task<int> RunAsync(IServiceCollection registrations, string[] args)
    {
        await using var services = registrations.BuildServiceProvider();
        return await services.GetRequiredService<Program>().CommandAsync(args);
    }

    /// <summary>A budget that cannot be understood is a setup error naming the file.</summary>
    internal static ResourceQueue NewQueue(string dataFolder, TimeProvider time)
    {
        try
        {
            return new ResourceQueue(dataFolder, MachineBudget.Read(dataFolder), time, readings: MachineReadings.Live);
        }
        catch (ResourceQueueException e)
        {
            throw new SalonSetupException(SetupError.ConfigInvalid, e.Message);
        }
    }

    /// <summary>This same build, for commands that are to go on after this process.</summary>
    private static OtherSalon ThisSalon()
    {
        var self = Environment.ProcessPath!;
        return new OtherSalon(self, Path.GetFileNameWithoutExtension(self).Equals("dotnet", StringComparison.OrdinalIgnoreCase)
            ? [typeof(Program).Assembly.Location]
            : []);
    }
}
