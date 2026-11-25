using System.Net;
using System.Reflection;
using Microsoft.AspNetCore.HostFiltering;
using Salon.Engine;
using Salon.Host.Components;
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
        ITaskCommands? commands = null,
        Action<string>? listening = null,
        IFolders? folders = null,
        CancellationToken cancellationToken = default)
    {
        await using var app = Build(repositories, port, commands, folders);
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
    public static WebApplication Build(string repositoryPath, int port, ITaskCommands? commands = null) =>
        Build(FixedRepositories.Of(repositoryPath), port, commands);

    public static WebApplication Build(IRepositorySource repositories, int port, ITaskCommands? commands = null, IFolders? folders = null)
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

        builder.Services.AddRazorComponents().AddInteractiveServerComponents();
        builder.Services.AddSingleton(services => new FolderTaskFeed(repositories, services.GetRequiredService<ILogger<FolderTaskFeed>>()));
        builder.Services.AddSingleton<ITaskFeed>(services => services.GetRequiredService<FolderTaskFeed>());
        builder.Services.AddHostedService(services => services.GetRequiredService<FolderTaskFeed>());
        if (commands is not null)
        {
            builder.Services.AddSingleton<ITaskCommands>(services => new FreshCommands(commands, services.GetRequiredService<FolderTaskFeed>()));
        }

        if (folders is not null)
        {
            builder.Services.AddSingleton(folders);
        }

        var app = builder.Build();
        app.Use(RefuseOtherOrigins);
        app.UseStatusCodePagesWithReExecute("/not-found");
        app.UseAntiforgery();
        app.MapStaticAssets(AssetManifest());
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode()
            .AddAdditionalAssemblies(typeof(ITaskFeed).Assembly);

        app.Services.GetRequiredService<FolderTaskFeed>().Refresh();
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
