using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Net.Http.Headers;
using Salon.Engine;
using Salon.Host.Components;
using SameSiteMode = Microsoft.Net.Http.Headers.SameSiteMode;

namespace Salon.Host;

/// <summary>Why a server that might have been reached is not: its reach file could not be read as it started.</summary>
internal sealed record ReachUnread(string Why);

/// <summary>The port phones reach the server on could not be taken, since something has it.</summary>
public sealed class ReachPortInUseException(int port, Exception inner) : IOException($"Port {port} is in use.", inner)
{
    public int Port { get; } = port;
}

/// <summary>
/// The sign-in in front of the reach listener. A request from it goes no further than this unless a paired device sent
/// it, and a request that goes on is ended when its device no longer stands.
/// </summary>
/// <param name="host">The outside name as the server started with it. A later change of it waits for the next start.</param>
internal sealed class ReachSignIn(Reach reach, string host, int port, TimeProvider time)
{
    private const string PairPath = "/pair";

    private const string Cookie = "__Host-salon-reach";

    // The longest a browser keeps a cookie. The store decides when a device is signed out, so the cookie must outlast that.
    private static readonly TimeSpan CookieLife = TimeSpan.FromDays(400);

    // Together these stay inside the 5 seconds in which an open page stops.
    private static readonly TimeSpan CheckEvery = TimeSpan.FromSeconds(1);
    private const int UnreadTries = 3;

    // The pairing page's stylesheet, and what a phone takes to add salon to its home screen, which it may ask for without
    // the cookie. An unpaired device gets these files and no others.
    private static readonly PathString[] OpenFiles =
    [
        "/_content/Salon.UI/salon.css",
        "/_content/Salon.UI/salon.webmanifest",
        "/_content/Salon.UI/icons/salon.svg",
        "/_content/Salon.UI/icons/salon-180.png",
        "/_content/Salon.UI/icons/salon-192.png",
        "/_content/Salon.UI/icons/salon-512.png",
        "/_content/Salon.UI/worker.js",
    ];

    public string Host => host;

    public int Port => port;

    public async Task Invoke(HttpContext context, RequestDelegate next)
    {
        var request = context.Request;
        var reading = (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
            && context.Features.Get<IHttpUpgradeFeature>() is not { IsUpgradableRequest: true };
        var origin = request.Headers.Origin.ToString();
        if (origin.Length == 0 ? !reading : !string.Equals(origin, $"https://{host}", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        if (request.Path == PairPath)
        {
            await PairAsync(context);
            return;
        }

        // A file's endpoint is called here, so that nothing an unpaired device sends goes further: the page for a status
        // with no body lists the repositories.
        if (reading && OpenFiles.Contains(request.Path) && context.GetEndpoint()?.RequestDelegate is { } file)
        {
            await file(context);
            return;
        }

        var secret = request.Cookies[Cookie];
        ReachDevice? device = null;
        try
        {
            if (!string.IsNullOrEmpty(secret))
            {
                // What an open connection sends is no use of the device: a tab left open would stay signed in for ever.
                var connection = request.Path.StartsWithSegments("/_blazor") && request.Query.ContainsKey("id");
                device = connection ? reach.Find(secret) : reach.Recognise(secret);
            }
        }
        catch (Exception e) when (e is ReachException or IOException or UnauthorizedAccessException)
        {
            // Not a device forgotten: the cookie is left as it is.
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsync("Salon could not read its reach file. Try again.");
            return;
        }

        if (device is null)
        {
            if (reading && !request.Path.StartsWithSegments("/_blazor"))
            {
                // Relative, since the request arrives as http.
                context.Response.Redirect(PairPath);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Not paired.");
            return;
        }

        // Renewed as pages are asked for, so that a device in use never loses it.
        if (request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase))
        {
            Keep(context, secret!);
        }

        using var served = new CancellationTokenSource();
        var watch = EndWhenSignedOutAsync(context, device.Id, served.Token);
        // Blazor hands a request's user to the page it draws, and a connection's to the circuit it opens.
        context.User = PairedPage.Device(device.Id);
        try
        {
            await next(context);
        }
        finally
        {
            await served.CancelAsync();
            await watch;
        }
    }

    /// <summary>An open page is one long request, whose cookie is read only as it opens.</summary>
    private async Task EndWhenSignedOutAsync(HttpContext context, string device, CancellationToken served)
    {
        using var timer = new PeriodicTimer(CheckEvery, time);
        try
        {
            for (var unread = 0; unread < UnreadTries;)
            {
                await timer.WaitForNextTickAsync(served);
                try
                {
                    // Not Recognise, which would count this as use.
                    if (reach.Host() is null || reach.Devices().All(standing => standing.Id != device))
                    {
                        break;
                    }

                    unread = 0;
                }
                catch (ReachException)
                {
                    unread++;
                }
            }

            context.Abort();
        }
        catch (OperationCanceledException)
        {
            // The request ended first.
        }
    }

    private async Task PairAsync(HttpContext context)
    {
        var request = context.Request;
        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
        {
            await ShowAsync(context, StatusCodes.Status200OK, null);
            return;
        }

        if (!HttpMethods.IsPost(request.Method))
        {
            context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
            return;
        }

        // A code is a few letters, and anyone who reaches the port may send one.
        if (context.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } body)
        {
            body.MaxRequestBodySize = 4096;
        }

        var typed = request.HasFormContentType ? (await request.ReadFormAsync())["code"].ToString() : "";
        PairedDevice? paired;
        try
        {
            paired = reach.Take(typed);
        }
        catch (Exception e) when (e is ReachException or IOException or UnauthorizedAccessException)
        {
            await ShowAsync(context, StatusCodes.Status503ServiceUnavailable, "Salon could not pair just now. Try again.");
            return;
        }

        if (paired is null)
        {
            await ShowAsync(context, StatusCodes.Status403Forbidden, "That code did not work.");
            return;
        }

        Keep(context, paired.Secret);
        context.Response.StatusCode = StatusCodes.Status303SeeOther;
        context.Response.Headers.Location = "/";
    }

    private static Task ShowAsync(HttpContext context, int status, string? refusal)
    {
        context.Response.Headers.CacheControl = "no-store";
        return new RazorComponentResult<PairPage>(new Dictionary<string, object?> { [nameof(PairPage.Refusal)] = refusal }) { StatusCode = status }
            .ExecuteAsync(context);
    }

    // Secure although the request arrives as http: the browser's own connection, to the proxy, is https.
    private static void Keep(HttpContext context, string secret) =>
        context.Response.Headers.SetCookie = new SetCookieHeaderValue(Cookie, secret)
        {
            Secure = true,
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            MaxAge = CookieLife,
        }.ToString();
}
