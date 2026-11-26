using System.Collections.Concurrent;
using System.ComponentModel;
using System.Net;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;

namespace Salon.Tools.Mcp;

/// <summary>
/// Serves the tools of running step attempts over MCP, on this machine only. A request reaches the tools of the
/// attempt whose token it carries and nothing else.
/// </summary>
public sealed class McpToolServer : IToolServer, IAsyncDisposable
{
    public const string ServerName = "salon";
    internal const string ToolsItem = "salon.tools";

    private readonly ConcurrentDictionary<string, IStepTools> _registered = new(StringComparer.Ordinal);
    private readonly WebApplication _app;

    private McpToolServer(WebApplication app) => _app = app;

    public Uri Address { get; private set; } = null!;

    public static async Task<McpToolServer> StartAsync(CancellationToken cancellationToken = default)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = AppContext.BaseDirectory });

        // Settings files and environment variables could add a listener on another address, so none are read.
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [WebHostDefaults.ServerUrlsKey] = "",
            [WebHostDefaults.PreferHostingUrlsKey] = "false",
        });
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "");
        builder.WebHost.UseSetting(WebHostDefaults.PreferHostingUrlsKey, "false");
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0));
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddMcpServer().WithHttpTransport(transport => transport.Stateless = true).WithTools<StepToolCalls>();

        var app = builder.Build();
        var server = new McpToolServer(app);
        app.Use(server.Admit);
        app.MapMcp("/mcp");
        await app.StartAsync(cancellationToken);

        var url = app.Urls.Single();
        if (!url.StartsWith($"http://{IPAddress.Loopback}:", StringComparison.Ordinal))
        {
            await app.DisposeAsync();
            throw new InvalidOperationException($"Refusing to serve tools: the server was listening on {url}, and it may listen only on this machine.");
        }

        server.Address = new Uri($"{url}/mcp");
        return server;
    }

    public ToolEndpoint Register(IStepTools tools)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        _registered[token] = tools;
        return new ToolEndpoint(Address, token);
    }

    public void Unregister(ToolEndpoint endpoint) => _registered.TryRemove(endpoint.Token, out _);

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    /// <summary>Lets a request through only from this machine's own programs, not its browsers, and only with the token of a live attempt.</summary>
    private Task Admit(HttpContext context, RequestDelegate next)
    {
        var request = context.Request;
        if (request.Headers.Origin.Count > 0 || request.Host.Value != Address.Authority)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        const string scheme = "Bearer ";
        var authorization = request.Headers.Authorization.ToString();
        if (!authorization.StartsWith(scheme, StringComparison.Ordinal)
            || !_registered.TryGetValue(authorization[scheme.Length..], out var tools))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        context.Items[ToolsItem] = tools;
        return next(context);
    }
}

[McpServerToolType]
internal sealed class StepToolCalls
{
    [McpServerTool(Name = "build")]
    [Description("Builds the project in your working directory and returns the exit code and the output. Takes no arguments.")]
    public static Task<string> Build(IHttpContextAccessor accessor, CancellationToken cancellationToken) =>
        Call(accessor, "build", [], cancellationToken);

    [McpServerTool(Name = "test")]
    [Description("Runs the project's tests in your working directory and returns the exit code and the output.")]
    public static Task<string> Test(
        IHttpContextAccessor accessor,
        [Description("Names of test classes or methods to run, made of letters, digits, '.' and '_'. Leave out to run every test.")] string[]? select = null,
        CancellationToken cancellationToken = default) =>
        Call(accessor, "test", select ?? [], cancellationToken);

    [McpServerTool(Name = TaskNames.Tool)]
    [Description("Names the task you are working on, so that people can find it among many others. Only the step whose instructions say to name the task may call it; from any other it is refused.")]
    public static Task<string> NameTask(
        IHttpContextAccessor accessor,
        [Description("A few plain words that say what the task is, not a sentence.")] string name,
        [Description("One emoji that stands for the task.")] string icon,
        CancellationToken cancellationToken = default) =>
        Call(accessor, TaskNames.Tool, [name, icon], cancellationToken);

    private static async Task<string> Call(IHttpContextAccessor accessor, string tool, IReadOnlyList<string> select, CancellationToken cancellationToken)
    {
        var tools = (IStepTools)accessor.HttpContext!.Items[McpToolServer.ToolsItem]!;
        return (await tools.CallAsync(tool, select, cancellationToken)).Text;
    }
}
