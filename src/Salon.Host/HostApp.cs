using System.Net;
using System.Reflection;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.HostFiltering;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Salon.Engine;
using Salon.Host.Components;
using Salon.SourceControl;
using Salon.UI;
using FeedbackPicture = Salon.Core.FeedbackPicture;

namespace Salon.Host;

public static class HostApp
{
    public const int DefaultPort = 5140;

    private static readonly string[] LocalNames = ["localhost", "127.0.0.1"];

    private static readonly string[] ProxyHeaders = ["X-Forwarded-For", "X-Forwarded-Host", "X-Forwarded-Proto", "Forwarded", "Tailscale-User-Login"];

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
        try
        {
            await app.StartAsync(cancellationToken);
        }
        catch (IOException e) when (e.InnerException is AddressInUseException
            && app.Services.GetService<ReachSignIn>() is { } reach && e.Message.Contains($":{reach.Port}:", StringComparison.Ordinal))
        {
            throw new ReachPortInUseException(reach.Port, e);
        }

        if (app.Urls.Any(url => !url.StartsWith($"http://{IPAddress.Loopback}:", StringComparison.Ordinal)))
        {
            var found = string.Join(", ", app.Urls);
            await app.StopAsync(CancellationToken.None);
            throw new InvalidOperationException($"Refusing to serve: the server was listening on {found}, and it may listen only on this machine.");
        }

        if (app.Services.GetService<ReachUnread>() is { } unread)
        {
            output.WriteLine($"reach is off: {unread.Why}");
        }

        // The first is the machine's own: the reach listener is added after it.
        listening?.Invoke(app.Urls.First());
        output.WriteLine($"repositories {app.Services.GetRequiredService<ITaskFeed>().Repositories.Count}");
        output.WriteLine($"listening on {app.Urls.First()}");
        await app.WaitForShutdownAsync(cancellationToken);
        return 0;
    }

    /// <summary>
    /// The app, with the tasks already read once. Port 0 takes any free port. Where reach is on in the data folder now,
    /// the app also has the listener that phones reach.
    /// </summary>
    /// <param name="program">
    /// What the program registers: the <see cref="IRepositorySource"/>, the source control and the clock, and what it
    /// has of <see cref="DataFolder"/> with its <see cref="QueueMaker"/>, <see cref="ServedRegistrations.AddServedCommands"/>,
    /// <see cref="IFolders"/>, <see cref="ArchivedTasks"/>, <see cref="RepositoryMark"/>, <see cref="ServerLogging"/>,
    /// <see cref="PageBuild"/>, <see cref="ServedBuild"/>, <see cref="RunningBuild"/> and <see cref="SearchKey"/>, and may have of
    /// <see cref="ReachPort"/>. It is read and not changed.
    /// </param>
    public static WebApplication Build(IServiceCollection program, int port)
    {
        var (reach, unread) = ReachAtStart(program);
        var app = Build(port, Logging(program), reach, services =>
        {
            if (unread is not null)
            {
                services.AddSingleton(unread);
            }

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
                searchKeyed: Registers<SearchKey>(program),
                versioned: Registers<PageBuild>(program));
            if (reach is not null && Registers<DataFolder>(program))
            {
                AddNotices(services);
            }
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

    /// <summary>
    /// Reach as the server starts, which settles whether there is a second listener and what name it goes by. Neither is
    /// read again while the server runs.
    /// </summary>
    private static (ReachSignIn?, ReachUnread?) ReachAtStart(IServiceCollection program)
    {
        using var given = program.BuildServiceProvider();
        if (given.GetService<DataFolder>() is not { } data)
        {
            return default;
        }

        var time = given.GetRequiredService<TimeProvider>();
        var reach = new Reach(data.Path, time);
        try
        {
            return reach.Host() is { } host
                ? (new ReachSignIn(reach, host, given.GetService<ReachPort>()?.Number ?? Reach.Port, time), null)
                : default;
        }
        catch (ReachException e)
        {
            return (null, new ReachUnread(e.Message));
        }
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

    /// <summary>
    /// The notices a paired device may ask for. Only a server that phones reach has them; what comes to wait while none
    /// runs is sent when one does.
    /// </summary>
    private static void AddNotices(IServiceCollection services)
    {
        // The program's stands, so that a test can stand in for the push service.
        services.TryAddSingleton(_ => new PushTransport(WebPush.Handler()));
        services.AddSingleton(provider => new Reach(Data(provider)!, provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton(provider => new WebPush(
            Data(provider)!, provider.GetRequiredService<Reach>(), provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<PushTransport>().Handler));
        services.AddHostedService(provider => new PhoneNotices(
            provider.GetRequiredService<DeskFeed>(), provider.GetRequiredService<FolderTaskFeed>(), new NoticeRecord(Data(provider)!, provider.GetRequiredService<TimeProvider>()),
            provider.GetRequiredService<WebPush>(), provider.GetRequiredService<ILogger<PhoneNotices>>()));
    }

    /// <summary>The server's own registrations, over the program's.</summary>
    private static void AddServer(IServiceCollection services, bool desk, bool commanded, bool plans, bool searchKeyed, bool versioned)
    {
        // A piece says which build it was given in, so a program that names none takes no feedback.
        if (desk && versioned)
        {
            services.AddSingleton<IFeedback>(provider =>
            {
                var store = new FeedbackStore(Data(provider)!, provider.GetRequiredService<TimeProvider>());
                var standing = new FeedbackStanding(
                    store, provider.GetRequiredService<ReadingRepositoryFactory>().Reader(), provider.GetRequiredService<LandedWork>());
                return new PageFeedback(store, provider.GetRequiredService<PageBuild>(), standing);
            });
        }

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
            provider.GetRequiredService<PausesMaker>(), provider.GetRequiredService<MergeQueuesMaker>(),
            provider.GetRequiredService<ReadingRepositoryFactory>(), provider.GetRequiredService<TaskRecordsFactory>(), archive: provider.GetService<ArchivedTasks>(), isRepository: provider.GetService<RepositoryMark>() is { } mark ? folder => mark(folder) : null,
            builds: provider.GetService<RunningBuild>() is { } running ? new BuildWork(provider.GetRequiredService<LandedWork>(), running) : null));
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
                    provider.GetRequiredService<ILogger<MachineFeed>>(), readings: MachineReadings.Live, served: provider.GetService<ServedBuild>());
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
        services.AddHostedService(provider => new LookSweeps(
            provider.GetRequiredService<IRepositorySource>(), provider.GetRequiredService<LookSweep>(), provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<ILogger<LookSweeps>>()));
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
                    provider.GetRequiredService<PlanApprovals>(), provider.GetRequiredService<PlanMarksDone>(), provider.GetRequiredService<FollowUpMarks>(),
                    provider.GetRequiredService<PlanLandings>(),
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
    /// <param name="paired">Gives every page what a paired device's is given, with no device signed in.</param>
    public static WebApplication BuildShown(IServiceCollection program, int port, bool paired = false) =>
        Build(port, Logging(program), reach: null, services =>
        {
            foreach (var registration in program)
            {
                services.Add(registration);
            }

            if (paired)
            {
                services.AddScoped(provider => PairedPage.Limit(
                    ActivatorUtilities.CreateInstance<OptionalParts>(provider), provider.GetRequiredService<ITaskFeed>()));
            }
        });

    /// <summary>For a host whose commands make no move on a plan: each is refused.</summary>
    private sealed class NoPlanMoves : IPlanMoves;

    private static WebApplication Build(int port, ServerLogging? logging, ReachSignIn? reach, Action<IServiceCollection> register)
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
            // One list for both listeners: the machine's own refuses the outside name itself.
            ["AllowedHosts"] = string.Join(';', reach is null ? LocalNames : [.. LocalNames, reach.Host]),
            [WebHostDefaults.ServerUrlsKey] = "",
            [WebHostDefaults.PreferHostingUrlsKey] = "false",
        });
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "");
        builder.WebHost.UseSetting(WebHostDefaults.PreferHostingUrlsKey, "false");
        builder.Services.Configure<HostFilteringOptions>(options => options.AllowEmptyHosts = false);
        builder.WebHost.ConfigureKestrel(kestrel =>
        {
            kestrel.Listen(IPAddress.Loopback, port);
            if (reach is not null)
            {
                // Which listener a connection came in on is what tells a phone from the machine's own browser.
                kestrel.Listen(IPAddress.Loopback, reach.Port, listener => listener.Use(next => connection =>
                {
                    connection.Features.Set(new FromReach());
                    return next(connection);
                }));
            }
        });
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        logging?.Invoke(builder.Logging);

        // A session the server has let go is not resumed: the framework would do it under the drawn page, with an empty
        // session and the scripts still holding the old elements. The page is loaded anew instead (lost.js).
        builder.Services.AddRazorComponents().AddInteractiveServerComponents(o => o.PersistedCircuitInMemoryMaxRetained = 0);
        builder.Services.AddScoped<WorldSession>();
        builder.Services.AddScoped<SentMoves>();
        builder.Services.AddScoped<OptionalParts>();
        builder.Services.AddScoped<Salon.UI.Components.WorkIndex>();
        register(builder.Services);
        if (reach is not null)
        {
            builder.Services.AddSingleton(reach);
            builder.Services.AddScoped(PageParts);
        }

        builder.Services.TryAddSingleton<IPageClock>(provider => new SystemPageClock(provider.GetRequiredService<TimeProvider>()));
        var app = builder.Build();
        // A worker may claim no more than its own folder unless its answer says so, and the page is all of `/`. It stays
        // with the page's other files, which a published build and the sign-in already know how to serve.
        app.Use((context, next) =>
        {
            if (context.Request.Path == "/_content/Salon.UI/worker.js")
            {
                context.Response.Headers["Service-Worker-Allowed"] = "/";
            }

            return next(context);
        });
        // Ahead of the status pages, so that a refusal is never answered with a page of salon's.
        app.Use((context, next) => reach is not null && context.Features.Get<FromReach>() is not null
            ? reach.Invoke(context, next)
            : FromThisMachine(context, next));
        app.UseStatusCodePagesWithReExecute("/not-found");
        app.UseAntiforgery();
        var assets = AssetManifest();
        app.MapStaticAssets(assets);
        app.MapGet("/" + FeedbackListPlace.PictureRoute, FeedbackPictureAsync);
        app.MapGet("/" + LookPlace.PictureRoute, LookPictureAsync);
        // Without the manifest a published build's pages name plain addresses, under which a browser may hold an
        // earlier build's files.
        app.MapRazorComponents<App>()
            .WithStaticAssets(assets)
            .AddInteractiveServerRenderMode()
            .AddAdditionalAssemblies(typeof(ITaskFeed).Assembly);
        return app;
    }

    /// <summary>
    /// One piece's picture, which the list asks for apart from its drawing. No other site may show it, and no browser
    /// keeps it, so that none holds it after a delete.
    /// </summary>
    private static async Task<IResult> FeedbackPictureAsync(long number, HttpContext context)
    {
        if (context.RequestServices.GetService<IFeedback>() is not { } feedback || await feedback.PictureAsync(number) is not { } picture)
        {
            return Results.NotFound();
        }

        return Served(picture, context);
    }

    /// <summary>A picture a <c>look</c> call of a task kept, with the headers of <see cref="FeedbackPictureAsync"/>.</summary>
    private static async Task<IResult> LookPictureAsync(string repository, string taskId, string name, HttpContext context) =>
        await context.RequestServices.GetRequiredService<ITaskFeed>().PictureAsync(repository, taskId, name) is { } picture
            ? Served(picture, context)
            : Results.NotFound();

    private static IResult Served(FeedbackPicture picture, HttpContext context)
    {
        var headers = context.Response.Headers;
        headers.XContentTypeOptions = "nosniff";
        headers.CacheControl = "no-store";
        headers["Cross-Origin-Resource-Policy"] = "same-origin";
        return Results.Bytes(picture.Bytes, picture.Type);
    }

    /// <summary>What a page's components are given, which is limited where a paired device asked for the page.</summary>
    private static OptionalParts PageParts(IServiceProvider provider)
    {
        var own = ActivatorUtilities.CreateInstance<OptionalParts>(provider);
        // The request's user, or in a circuit the user of the connection that opened it. Both are known by now.
        var user = provider.GetRequiredService<AuthenticationStateProvider>().GetAuthenticationStateAsync().GetAwaiter().GetResult().User;
        if (!PairedPage.Is(user))
        {
            return own;
        }

        var notices = provider.GetService<WebPush>() is { } push
            ? new DeviceNotices(push, provider.GetRequiredService<Reach>(), PairedPage.Id(user)!, provider.GetRequiredService<ILogger<DeviceNotices>>())
            : null;
        return PairedPage.Limit(own, provider.GetRequiredService<ITaskFeed>(), notices);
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

    /// <summary>Marks a connection made to the reach listener.</summary>
    private sealed class FromReach;

    /// <summary>
    /// The listener for this machine, which asks for no sign-in. A request a proxy passed on is refused, as is another
    /// host name, and an origin that is not the address the request came to: only this server's own pages may send it
    /// requests.
    /// </summary>
    private static Task FromThisMachine(HttpContext context, RequestDelegate next)
    {
        var request = context.Request;
        var origin = request.Headers.Origin.ToString();
        if (ProxyHeaders.Any(request.Headers.ContainsKey)
            || (origin.Length > 0 && !string.Equals(origin, $"http://{request.Host.Value}", StringComparison.OrdinalIgnoreCase)))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        if (!LocalNames.Contains(request.Host.Host, StringComparer.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return Task.CompletedTask;
        }

        return next(context);
    }
}
