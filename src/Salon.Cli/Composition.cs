using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Engine;
using Salon.Install;
using Salon.Providers;
using Salon.Providers.ClaudeCode;
using Salon.Providers.Fake;
using Salon.SourceControl;
using Salon.Tools.Mcp;

namespace Salon.Cli;

/// <summary>The data folder salon keeps what is this machine's in.</summary>
internal sealed record DataFolder(string Path);

/// <summary>The folder a command is given in.</summary>
internal sealed record WorkingFolder(string Path);

/// <summary>Where a run of salon writes. Turned to a file once the run has a task in hand, so it is read at each write.</summary>
internal sealed class Terminal(TextWriter output, TextWriter error)
{
    public TextWriter Out { get; private set; } = output;

    public TextWriter Error { get; private set; } = error;

    public void TurnTo(TextWriter newOutput, TextWriter newError) => (Out, Error) = (newOutput, newError);
}

/// <summary>The machine's queue for memory and processors, as kept in a data folder.</summary>
internal delegate ResourceQueue QueueMaker(string dataFolder);

internal delegate IAgentProvider ProviderMaker(string name, IReadOnlyDictionary<string, string> options);

internal delegate Task<McpToolServer> ToolServerMaker();

/// <summary>Where <c>salon</c> is put together: what it is made of is made here and nowhere else.</summary>
internal static class Composition
{
    /// <summary>The registrations of <c>salon</c> as it is started from a shell. A later registration replaces one of these.</summary>
    public static IServiceCollection Services() => new ServiceCollection()
        .AddSingleton<ISourceControl, GitSourceControl>()
        .AddSingleton(TimeProvider.System)
        .AddSingleton(_ => new DataFolder(SalonHome.Root))
        .AddSingleton(_ => new WorkingFolder(Directory.GetCurrentDirectory()))
        .AddSingleton(_ => new Terminal(Console.Out, Console.Error))
        .AddSingleton<QueueMaker>(services =>
        {
            var clock = services.GetRequiredService<TimeProvider>();
            return dataFolder => NewQueue(dataFolder, clock);
        })
        .AddSingleton<ProviderMaker>(NewProvider)
        .AddSingleton<ToolServerMaker>(() => McpToolServer.StartAsync())
        .AddSingleton(_ => ThisSalon())
        .AddSingleton(services => new Program(
            services.GetRequiredService<ISourceControl>(),
            services.GetRequiredService<TimeProvider>(),
            services.GetRequiredService<DataFolder>(),
            services.GetRequiredService<WorkingFolder>(),
            services.GetRequiredService<Terminal>(),
            services.GetRequiredService<QueueMaker>(),
            services.GetRequiredService<ProviderMaker>(),
            services.GetRequiredService<ToolServerMaker>(),
            services.GetRequiredService<OtherSalon>()));

    /// <summary>Runs one command line with what is registered, and returns its exit code.</summary>
    public static async Task<int> RunAsync(IServiceCollection registrations, string[] args)
    {
        await using var services = registrations.BuildServiceProvider();
        return await services.GetRequiredService<Program>().CommandAsync(args);
    }

    /// <summary>A budget that cannot be understood is a setup error naming the file.</summary>
    internal static ResourceQueue NewQueue(string dataFolder, TimeProvider? time = null)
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

    private static IAgentProvider NewProvider(string name, IReadOnlyDictionary<string, string> options) => name switch
    {
        "fake" when options.TryGetValue("script", out var script) => new FakeProvider(FakeScript.Load(script)),
        "fake" => throw new ArgumentException("The fake provider needs --script <script.json>."),
        ClaudeCodeProvider.ProviderName => new ClaudeCodeProvider(options.GetValueOrDefault("claude-path", "claude")),
        _ => throw new ArgumentException($"Unknown provider '{name}'."),
    };

    /// <summary>This same build, for commands that are to go on after this process.</summary>
    private static OtherSalon ThisSalon()
    {
        var self = Environment.ProcessPath!;
        return new OtherSalon(self, Path.GetFileNameWithoutExtension(self).Equals("dotnet", StringComparison.OrdinalIgnoreCase)
            ? [typeof(Program).Assembly.Location]
            : []);
    }
}
