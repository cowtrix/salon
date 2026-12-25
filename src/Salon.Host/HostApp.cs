using System.Net;
using System.Reflection;
using Microsoft.AspNetCore.HostFiltering;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Salon.Engine;
using Salon.Host.Components;
using Salon.SourceControl;
using Salon.UI;

namespace Salon.Host;

public static class HostApp
{
    public const int DefaultPort = 5140;

    private static readonly string[] LocalNames = ["localhost", "127.0.0.1"];

    public static int Main()
    {
        Console.Error.WriteLine("The server is started with `salon serve`.");
        return 1;
    }

    /// <summary>
    /// Serves the tasks of the listed repositories until told to stop. <paramref name="listening"/> is given the
    /// address once the server answers on it.
    /// </summary>
    /// <param name="program">As for <see cref="Build"/>.</param>
    public static async Task<int> RunAsync(IServiceCollection program, int port, TextWriter output, Action<string>? listening = null, CancellationToken cancellationToken = default)
    {
        await using var app = Build(program, port);
        return await ServeAsync(app, output, listening, cancellationToken);
    }

    /// <summary>Serves an app that was built here until told to stop.</summary>
    public static async Task<int> ServeAsync(WebApplication app, TextWriter output, Action<string>? listening = null, CancellationToken cancellationToken = default)
    {
        await app.StartAsync(cancellationToken);
        if (app.Urls.Any(url => !url.StartsWith($"http://{IPAddress.Loopback}:", StringComparison.Ordinal)))
        {
            var found = string.Join(", ", app.Urls);
            await app.StopAsync(CancellationToken.None);
            throw new InvalidOperationException($"Refusing to serve: the server was listening on {found}, and it may listen only on this machine.");
        }

        listening?.Invoke(app.Urls.First());
        output.WriteLine($"repositories {app.Services.GetRequiredService<ITaskFeed>().Repositories.Count}");
        output.WriteLine($"listening on {app.Urls.First()}");
        await app.WaitForShutdownAsync(cancellationToken);
        return 0;
    }

    /// <summary>The app, with the tasks already read once. Port 0 takes any free port.</summary>
    /// <param name="program">
    /// What the program registers: the <see cref="IRepositorySource"/>, the source control and the clock, and what it
    /// has of <see cref="DataFolder"/> with its <see cref="QueueMaker"/>, <see cref="ServedRegistrations.AddServedCommands"/>,
    /// <see cref="IFolders"/>, <see cref="ArchivedTasks"/>, <see cref="RepositoryMark"/>, <see cref="ServerLogging"/>,
    /// <see cref="PageBuild"/> and <see cref="SearchKey"/>. It is read and not changed.
    /// </param>
    public static WebApplication Build(IServiceCollection program, int port)
    {
        var app = Build(port, Logging(program), services =>
        {
            // The engine's first, so that what the program registers replaces it.
            services.AddSalonEngine();
            foreach (var registration in program)
            {
                services.Add(registration);
            }

            AddServer(
                services,
                desk: Registers<DataFolder>(program),
                commanded: Registers<ServedCommands>(program),
                plans: Registers<IPlanCommands>(program),
                searchKeyed: Registers<SearchKey>(program));
        });
        app.Services.GetRequiredService<FolderTaskFeed>().Refresh();
        foreach (var held in app.Services.GetServices<HeldFeed>())
        {
            held.Refresh();
        }

        return app;
    }

    private static bool Registers<T>(IServiceCollection program) => program.Any(registration => registration.ServiceType == typeof(T));

    /// <summary>Taken before the app is built, since its logging is settled as it is put together.</summary>
    private static ServerLogging? Logging(IServiceCollection program)
    {
        using var given = program.BuildServiceProvider();
        return given.GetService<ServerLogging>();
    }

    private static string? Data(IServiceProvider provider) => provider.GetService<DataFolder>()?.Path;

    private static Func<IResourceQueue>? Queues(IServiceProvider provider)
    {
        if (Data(provider) is not { } data)
        {
            return null;
        }

        var queues = provider.GetRequiredService<QueueMaker>();
        return () => queues(data);
    }

    /// <summary>The server's own registrations, over the program's.</summary>
    private static void AddServer(IServiceCollection services, bool desk, bool commanded, bool plans, bool searchKeyed)
    {
        if (searchKeyed)
        {
            // Not a HeldFeed: it asks only when the page of spending is opened.
            services.AddSingleton<ISearchFiguresFeed>(provider =>
            {
                var time = provider.GetRequiredService<TimeProvider>();
                return new SearchUsageFeed(
                    new SearchUsageReader(new HttpSearchUsageTransport(), time), provider.GetRequiredService<SearchKey>(), time,
                    provider.GetRequiredService<ILogger<SearchUsageFeed>>());
            });
        }

        services.AddSingleton(provider => new FolderTaskFeed(
            provider.GetRequiredService<IRepositorySource>(), provider.GetRequiredService<ILogger<FolderTaskFeed>>(),
            provider.GetRequiredService<ISourceControl>(), provider.GetRequiredService<OutsideMet>(), provider.GetRequiredService<PlanActivityReading>(),
            provider.GetRequiredService<TimeProvider>(), Data(provider), provider.GetRequiredService<SpendingLimitFactory>(),
            provider.GetRequiredService<PausesMaker>(), archive: provider.GetService<ArchivedTasks>(), isRepository: provider.GetService<RepositoryMark>() is { } mark ? folder => mark(folder) : null));
        services.AddSingleton<ITaskFeed>(provider => provider.GetRequiredService<FolderTaskFeed>());
        if (!desk)
        {
            services.AddSingleton<IWorldFeed>(provider => TasksOnly(provider.GetRequiredService<FolderTaskFeed>()));
        }
        else
        {
            services.AddSingleton(provider => new DeskFeed(
                provider.GetRequiredService<FolderTaskFeed>(), Data(provider)!, provider.GetRequiredService<ILogger<DeskFeed>>(),
                provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<CommitHistoryReader>(),
                provider.GetService<ServedCommands>() is { } served ? served.Commands.GiveDeskTurnAsync : null,
                provider.GetRequiredService<SpecialistPictures>()));
            services.AddSingleton<IWorldFeed>(provider => provider.GetRequiredService<DeskFeed>());
            services.AddHostedService(provider => provider.GetRequiredService<DeskFeed>());
            services.AddSingleton(provider =>
            {
                var (data, time) = (Data(provider)!, provider.GetRequiredService<TimeProvider>());
                return new MachineFeed(
                    data, provider.GetRequiredService<ITaskFeed>(), budget => new ResourceQueue(data, budget, time),
                    provider.GetRequiredService<ILogger<MachineFeed>>(), readings: MachineReadings.Live);
            });
            services.AddSingleton<IMachineFeed>(provider => provider.GetRequiredService<MachineFeed>());
            services.AddHostedService(provider => provider.GetRequiredService<MachineFeed>());
        }

        AddHeld(services, provider => new UsageFeed(
            provider.GetRequiredService<ITaskFeed>(), provider.GetService<DeskFeed>(), provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<SpendingLimitFactory>(), Data(provider),
            provider.GetRequiredService<ILogger<UsageFeed>>()));
        services.AddSingleton<IUsageFeed>(provider => provider.GetRequiredService<UsageFeed>());
        services.AddSingleton<IFrictionFeed>(provider => new FrictionFeed(
            provider.GetRequiredService<ITaskFeed>(), provider.GetRequiredService<IUsageFeed>(),
            provider.GetRequiredService<ILogger<FrictionFeed>>(), provider.GetRequiredService<ISourceControl>()));
        if (desk)
        {
            services.AddSingleton<ISpendingCommands>(provider => new SpendingCommands(
                provider.GetRequiredService<ITaskFeed>(), Data(provider)!, provider.GetRequiredService<SpendingLimitFactory>(),
                provider.GetRequiredService<UsageFeed>().RequestRefresh));
            services.AddSingleton<ISpecialistCommands>(provider => new SpecialistCommands(
                provider.GetRequiredService<IRepositorySource>(), provider.GetRequiredService<ISourceControl>(), Data(provider)!,
                provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<SpendingLimitFactory>(), provider.GetRequiredService<LandedWork>(),
                () => provider.GetService<ITaskCommands>(), () => provider.GetService<IPlanCommands>(), provider.GetRequiredService<PauseMovesFactory>()));
            AddHeld(services, provider => new UnchangedPassFeed(provider.GetRequiredService<ITaskFeed>(), Data(provider)!, provider.GetRequiredService<ILogger<UnchangedPassFeed>>()));
            services.AddSingleton<IUnchangedPassFeed>(provider => provider.GetRequiredService<UnchangedPassFeed>());
        }

        services.AddHostedService(provider => provider.GetRequiredService<FolderTaskFeed>());
        if (plans)
        {
            services.AddHostedService(provider =>
            {
                var owners = provider.GetRequiredService<OwnerNewsFactory>();
                var data = Data(provider);
                return new PlanRunner(
                    provider.GetRequiredService<IRepositorySource>(), provider.GetRequiredService<IPlanCommands>(),
                    provider.GetRequiredService<PlanSchedulerFactory>(), provider.GetRequiredService<RetryWaitsFactory>(),
                    provider.GetRequiredService<LimitResetsFactory>(), provider.GetRequiredService<StalledTasksFactory>(),
                    provider.GetRequiredService<SpendingLimitFactory>(), provider.GetRequiredService<PauseChecksFactory>(),
                    provider.GetRequiredService<TimeProvider>(),
                    Queues(provider), data,
                    provider.GetRequiredService<ILogger<PlanRunner>>(),
                    owners: data is null ? null : repository => owners.For(data, repository.Key, repository.Path));
            });
        }

        if (commanded)
        {
            AddHeld(services, provider => new WorkflowFeed(provider.GetRequiredService<ITaskFeed>(), provider.GetRequiredService<ServedCommands>().Commands, provider.GetRequiredService<ILogger<WorkflowFeed>>()));
            services.AddSingleton<ITaskCommands>(provider => new FreshCommands(
                provider.GetRequiredService<ServedCommands>().Commands, provider.GetRequiredService<FolderTaskFeed>(), provider.GetRequiredService<WorkflowFeed>(),
                provider.GetRequiredService<IPlanMoves>(), provider.GetService<DeskFeed>()));
            if (desk)
            {
                services.AddSingleton<IPauseCommands>(provider => new PauseCommands(
                    provider.GetRequiredService<IRepositorySource>(), provider.GetRequiredService<ISourceControl>(), Data(provider)!,
                    () => provider.GetService<IPlanCommands>(), provider.GetRequiredService<PauseMovesFactory>(),
                    () => provider.GetRequiredService<FolderTaskFeed>().RequestRefresh()));
            }
            services.AddSingleton<IPlanMoves>(provider => provider.GetService<IPlanTaskEnding>() is { } ending
                ? new PlanMoves(
                    provider.GetRequiredService<IRepositorySource>(), ending, provider.GetRequiredService<ISourceControl>(),
                    provider.GetRequiredService<PlanBranchesFactory>(), provider.GetRequiredService<SpendingLimitFactory>(),
                    provider.GetRequiredService<PlanApprovals>(), provider.GetRequiredService<PlanMarksDone>(), provider.GetRequiredService<PlanLandings>(),
                    provider.GetRequiredService<PlanChanges>(), provider.GetRequiredService<PlanBudgets>(), provider.GetRequiredService<PlanDeclines>(),
                    Data(provider),
                    Queues(provider),
                    () => provider.GetRequiredService<FolderTaskFeed>().RequestRefresh(),
                    broke: e => provider.GetRequiredService<ILogger<PlanMoves>>().LogError(e, "Failed checks of a plan could not be run again."),
                    stopping: provider.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping)
                : new NoPlanMoves());
        }
    }

    /// <summary>The world of a server with no Desk: evidence needs none, so it reads the origins of a quotation all the same.</summary>
    internal static TaskWorldFeed TasksOnly(FolderTaskFeed tasks) => new(tasks) { ReadOrigins = about => tasks.Evidence.Read(about) };

    private static void AddHeld<T>(IServiceCollection services, Func<IServiceProvider, T> make)
        where T : HeldFeed
    {
        services.AddSingleton(make);
        services.AddSingleton<HeldFeed>(provider => provider.GetRequiredService<T>());
        services.AddHostedService(provider => provider.GetRequiredService<T>());
    }

    /// <summary>An app that shows what it is handed and reads nothing itself: the feeds, the commands and the folders are the caller's.</summary>
    /// <param name="program">What the page's components are given, registered by the caller.</param>
    public static WebApplication BuildShown(IServiceCollection program, int port) =>
        Build(port, Logging(program), services =>
        {
            foreach (var registration in program)
            {
                services.Add(registration);
            }
        });

    /// <summary>For a host whose commands make no move on a plan: each is refused.</summary>
    private sealed class NoPlanMoves : IPlanMoves;

    private static WebApplication Build(int port, ServerLogging? logging, Action<IServiceCollection> register)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(HostApp).Assembly.GetName().Name,
            ContentRootPath = AppContext.BaseDirectory,
        });
        builder.WebHost.UseStaticWebAssets();

        // Settings from files and the environment could add a listener on another address, so the app keeps none.
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AllowedHosts"] = string.Join(';', LocalNames),
            [WebHostDefaults.ServerUrlsKey] = "",
            [WebHostDefaults.PreferHostingUrlsKey] = "false",
        });
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "");
        builder.WebHost.UseSetting(WebHostDefaults.PreferHostingUrlsKey, "false");
        builder.Services.Configure<HostFilteringOptions>(options => options.AllowEmptyHosts = false);
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, port));
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        logging?.Invoke(builder.Logging);

        builder.Services.AddRazorComponents().AddInteractiveServerComponents();
        builder.Services.AddScoped<WorldSession>();
        builder.Services.AddScoped<SentMoves>();
        builder.Services.AddScoped<OptionalParts>();
        register(builder.Services);
        builder.Services.TryAddSingleton<IPageClock>(provider => new SystemPageClock(provider.GetRequiredService<TimeProvider>()));
        var app = builder.Build();
        app.Use(RefuseOtherOrigins);
        app.UseStatusCodePagesWithReExecute("/not-found");
        app.UseAntiforgery();
        app.MapStaticAssets(AssetManifest());
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode()
            .AddAdditionalAssemblies(typeof(ITaskFeed).Assembly);
        return app;
    }

    /// <summary>The list of the page's files: the host's own in a build output, the executable's in a published build.</summary>
    private static string AssetManifest()
    {
        const string suffix = ".staticwebassets.endpoints.json";
        var own = Path.Combine(AppContext.BaseDirectory, typeof(HostApp).Assembly.GetName().Name + suffix);
        var entry = Assembly.GetEntryAssembly()?.GetName().Name;
        if (Path.Exists(own) || entry is null)
        {
            return own;
        }

        return Path.Combine(AppContext.BaseDirectory, entry + suffix);
    }

    /// <summary>Only this server's own pages may send it requests: an origin must be the address the request came to.</summary>
    private static Task RefuseOtherOrigins(HttpContext context, RequestDelegate next)
    {
        var origin = context.Request.Headers.Origin.ToString();
        if (origin.Length > 0 && !string.Equals(origin, $"http://{context.Request.Host.Value}", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        return next(context);
    }
}
