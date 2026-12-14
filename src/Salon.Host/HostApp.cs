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
    public static async Task<int> RunAsync(
        IRepositorySource repositories,
        int port,
        TextWriter output,
        ISourceControl sourceControl,
        ITaskCommands? commands = null,
        Action<string>? listening = null,
        IFolders? folders = null,
        CancellationToken cancellationToken = default,
        ArchivedTasks? archive = null,
        string? desks = null,
        string? build = null,
        Func<string, bool>? isRepository = null,
        Action<ILoggingBuilder>? logging = null)
    {
        await using var app = Build(repositories, port, sourceControl, commands, folders, archive, desks, build, isRepository, logging);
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

    /// <summary>The app, with the tasks already read once. Port 0 takes any free port. Without commands the pages only show.</summary>
    public static WebApplication Build(string repositoryPath, int port, ISourceControl sourceControl, ITaskCommands? commands = null) =>
        Build(FixedRepositories.Of(repositoryPath, sourceControl), port, sourceControl, commands);

    /// <param name="desks">Salon's data folder, where each repository's Desk keeps its conversation. Without it no Desk can be talked to.</param>
    /// <param name="build">What the page's header calls the build serving it. Without it the header names none.</param>
    /// <param name="isRepository">Whether a listed folder is still a repository, for a caller whose source control keeps no <c>.git</c> there. Without it, whether it holds one.</param>
    public static WebApplication Build(IRepositorySource repositories, int port, ISourceControl sourceControl, ITaskCommands? commands = null, IFolders? folders = null, ArchivedTasks? archive = null, string? desks = null, string? build = null, Func<string, bool>? isRepository = null, Action<ILoggingBuilder>? logging = null)
    {
        var app = Build(port, build, logging, services =>
        {
            services.AddSingleton(provider => new FolderTaskFeed(repositories, provider.GetRequiredService<ILogger<FolderTaskFeed>>(), sourceControl, archive: archive, dataFolder: desks, isRepository: isRepository));
            services.AddSingleton<ITaskFeed>(provider => provider.GetRequiredService<FolderTaskFeed>());
            if (desks is null)
            {
                services.AddSingleton<IWorldFeed>(provider => new TaskWorldFeed(provider.GetRequiredService<FolderTaskFeed>()));
            }
            else
            {
                services.AddSingleton(provider => new DeskFeed(provider.GetRequiredService<FolderTaskFeed>(), desks, provider.GetRequiredService<ILogger<DeskFeed>>(), commands is null ? null : commands.GiveDeskTurnAsync));
                services.AddSingleton<IWorldFeed>(provider => provider.GetRequiredService<DeskFeed>());
                services.AddHostedService(provider => provider.GetRequiredService<DeskFeed>());
                services.AddSingleton(provider => new MachineFeed(desks, provider.GetRequiredService<ITaskFeed>(), provider.GetRequiredService<ILogger<MachineFeed>>(), readings: MachineReadings.Live));
                services.AddSingleton<IMachineFeed>(provider => provider.GetRequiredService<MachineFeed>());
                services.AddHostedService(provider => provider.GetRequiredService<MachineFeed>());
            }

            AddHeld(services, provider => new UsageFeed(provider.GetRequiredService<ITaskFeed>(), provider.GetService<DeskFeed>(), TimeProvider.System, sourceControl, desks, provider.GetRequiredService<ILogger<UsageFeed>>()));
            services.AddSingleton<IUsageFeed>(provider => provider.GetRequiredService<UsageFeed>());
            services.AddSingleton<IFrictionFeed>(provider => new FrictionFeed(provider.GetRequiredService<ITaskFeed>(), provider.GetRequiredService<IUsageFeed>(), provider.GetRequiredService<ILogger<FrictionFeed>>(), sourceControl));
            if (desks is not null)
            {
                services.AddSingleton<ISpendingCommands>(provider => new SpendingCommands(provider.GetRequiredService<ITaskFeed>(), desks, sourceControl, provider.GetRequiredService<UsageFeed>().RequestRefresh));
                AddHeld(services, provider => new UnchangedPassFeed(provider.GetRequiredService<ITaskFeed>(), desks, provider.GetRequiredService<ILogger<UnchangedPassFeed>>()));
                services.AddSingleton<IUnchangedPassFeed>(provider => provider.GetRequiredService<UnchangedPassFeed>());
            }

            services.AddHostedService(provider => provider.GetRequiredService<FolderTaskFeed>());
            if (commands is IPlanCommands plans)
            {
                services.AddHostedService(provider => new PlanRunner(
                    repositories, plans, sourceControl, provider.GetRequiredService<ILogger<PlanRunner>>(),
                    resources: desks is null ? null : () => new ResourceQueue(desks, MachineBudget.Read(desks), readings: MachineReadings.Live),
                    owners: desks is null ? null : repository => new OwnerNews(desks, repository.Key, repository.Path, sourceControl),
                    dataFolder: desks));
            }

            if (commands is not null)
            {
                AddHeld(services, provider => new WorkflowFeed(provider.GetRequiredService<ITaskFeed>(), commands, provider.GetRequiredService<ILogger<WorkflowFeed>>()));
                services.AddSingleton<ITaskCommands>(provider => new FreshCommands(commands, provider.GetRequiredService<FolderTaskFeed>(), provider.GetRequiredService<WorkflowFeed>()));
                services.AddSingleton<IPlanMoves>(provider => commands is IPlanTaskEnding ending
                    ?new PlanMoves(repositories, ending, sourceControl, desks, () => provider.GetRequiredService<FolderTaskFeed>().RequestRefresh(),
                        resources: desks is null ? null : () => new ResourceQueue(desks, MachineBudget.Read(desks), readings: MachineReadings.Live),
                        broke: e => provider.GetRequiredService<ILogger<PlanMoves>>().LogError(e, "Failed checks of a plan could not be run again."),
                        stopping: provider.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping)
                    : new NoPlanMoves());
            }

            if (folders is not null)
            {
                services.AddSingleton(folders);
            }
        });
        app.Services.GetRequiredService<FolderTaskFeed>().Refresh();
        foreach (var held in app.Services.GetServices<HeldFeed>())
        {
            held.Refresh();
        }

        return app;
    }

    private static void AddHeld<T>(IServiceCollection services, Func<IServiceProvider, T> make)
        where T : HeldFeed
    {
        services.AddSingleton(make);
        services.AddSingleton<HeldFeed>(provider => provider.GetRequiredService<T>());
        services.AddHostedService(provider => provider.GetRequiredService<T>());
    }

    /// <summary>An app that shows what it is handed and reads nothing itself: the feeds, the commands and the folders are the caller's.</summary>
    /// <param name="machine">The machine's budget as the page shows it, when the caller has one to give.</param>
    /// <param name="clock">The time the page reckons elapsed times by, when the caller keeps its own.</param>
    /// <param name="build">What the page's header calls the build serving it, when the caller names one.</param>
    public static WebApplication Build(ITaskFeed feed, IWorldFeed world, int port, ITaskCommands? commands = null, IFolders? folders = null, IMachineFeed? machine = null, IPageClock? clock = null, string? build = null, Action<ILoggingBuilder>? logging = null) =>
        Build(port, build, logging, services =>
        {
            services.AddSingleton(feed);
            services.AddSingleton(world);
            if (machine is not null)
            {
                services.AddSingleton(machine);
            }

            if (clock is not null)
            {
                services.AddSingleton(clock);
            }

            if (feed is IFrictionFeed friction)
            {
                services.AddSingleton(friction);
            }

            if (feed is IUnchangedPassFeed passes)
            {
                services.AddSingleton(passes);
            }

            if (commands is not null)
            {
                services.AddSingleton(commands);
                services.AddSingleton(commands as IPlanMoves ?? new NoPlanMoves());
            }

            if (folders is not null)
            {
                services.AddSingleton(folders);
            }
        });

    /// <summary>For a host whose commands make no move on a plan: each is refused.</summary>
    private sealed class NoPlanMoves : IPlanMoves;

    private static WebApplication Build(int port, string? build, Action<ILoggingBuilder>? logging, Action<IServiceCollection> register)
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
        register(builder.Services);
        if (build is not null)
        {
            builder.Services.AddSingleton(new PageBuild(build));
        }

        builder.Services.TryAddSingleton<IPageClock, SystemPageClock>();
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
