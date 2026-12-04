using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Salon.Engine.Tests.Scripts;

/// <summary>The tests that run a page's scripts: they share one browser and run one after another.</summary>
[CollectionDefinition(Name)]
public sealed class ScriptCollection : ICollectionFixture<ScriptFixture>
{
    public const string Name = "scripts";
}

/// <summary>
/// Serves, on this machine, pages that tests supply and the files of <c>src/Salon.UI/wwwroot</c> at the root, so that a
/// page imports a module as <c>/plane.js</c>. One headless browser is started when first wanted and ended with the run.
/// </summary>
public sealed class ScriptFixture : IAsyncLifetime
{
    private static readonly TimeSpan StartWait = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan LoadWait = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan TestWait = TimeSpan.FromMinutes(2);

    private readonly Func<string?> _find;
    private readonly ConcurrentDictionary<string, string> _pages = new();
    private readonly string _files = WebRoot();
    private HttpListener? _listener;
    private string _origin = "";
    private int _last;

    public ScriptFixture()
        : this(HeadlessBrowser.FindBrowser)
    {
    }

    internal ScriptFixture(Func<string?> find) => _find = find;

    /// <summary>The shared browser, once a test has wanted it.</summary>
    internal HeadlessBrowser? Browser { get; private set; }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        if (Browser is { } browser)
        {
            Browser = null;
            await browser.DisposeAsync();
        }

        _listener?.Close();
    }

    /// <summary>
    /// Loads the page in a new tab and runs the test on it. The test fails where the page throws, or writes an error to
    /// its console, and where there is no browser.
    /// </summary>
    internal async Task RunAsync(string page, Func<BrowserTab, Task> test, int width = 800, int height = 600, bool dark = false, bool reducedMotion = false)
    {
        // The pages are served only once there is a browser to ask for them.
        await BrowserAsync();
        var path = $"/page-{Interlocked.Increment(ref _last)}";
        _pages[path] = page;
        await VisitAsync(_origin + path, test, width, height, dark, reducedMotion);
    }

    /// <summary>As <see cref="RunAsync"/>, on a page that something else on this machine serves.</summary>
    internal async Task VisitAsync(string url, Func<BrowserTab, Task> test, int width = 800, int height = 600, bool dark = false, bool reducedMotion = false)
    {
        var browser = await BrowserAsync();
        using var deadline = new CancellationTokenSource(TestWait);
        await using var tab = await browser.OpenTabAsync(deadline.Token);
        await tab.EmulateAsync(width, height, dark, reducedMotion);
        Assert.Null(await tab.LoadAsync(url, LoadWait));
        try
        {
            Assert.True(tab.Loaded, $"The page had not finished loading after {LoadWait.TotalSeconds:0} seconds.");
            await test(tab);
            // What the page threw before it answers this has been heard by the time it does.
            await tab.EvaluateAsync("new Promise(done => setTimeout(done, 0))");
        }
        catch (Exception e) when (tab.Errors.Count > 0)
        {
            Assert.Fail($"{Thrown(tab)}\nThe test also failed: {e.Message}");
        }

        if (tab.Errors.Count > 0)
        {
            Assert.Fail(Thrown(tab));
        }
    }

    private static string Thrown(BrowserTab tab) => "The page threw:\n" + string.Join('\n', tab.Errors);

    private async Task<HeadlessBrowser> BrowserAsync()
    {
        if (Browser is not null)
        {
            return Browser;
        }

        var executable = _find();
        if (executable is null)
        {
            Assert.Fail("No Edge or Chrome was found on this machine, and the page's scripts are tested by running them in one.");
        }

        if (_listener is null)
        {
            Serve();
        }

        using var deadline = new CancellationTokenSource(StartWait);
        var profile = Path.Combine(Path.GetTempPath(), $"salon-scripts-{Guid.NewGuid():N}");
        return Browser = await HeadlessBrowser.StartAsync(executable, profile, null, deadline.Token);
    }

    private void Serve()
    {
        int port;
        using (var probe = new TcpListener(IPAddress.Loopback, 0))
        {
            probe.Start();
            port = ((IPEndPoint)probe.LocalEndpoint).Port;
        }

        _origin = $"http://127.0.0.1:{port}";
        _listener = new HttpListener();
        _listener.Prefixes.Add(_origin + "/");
        _listener.Start();
        _ = ServeAsync(_listener);
    }

    private async Task ServeAsync(HttpListener listener)
    {
        try
        {
            while (true)
            {
                var context = await listener.GetContextAsync();
                try
                {
                    await AnswerAsync(context);
                }
                catch (Exception e) when (e is HttpListenerException or IOException)
                {
                    // The tab that asked has gone.
                }
            }
        }
        catch (Exception e) when (e is HttpListenerException or ObjectDisposedException or InvalidOperationException)
        {
        }
    }

    private async Task AnswerAsync(HttpListenerContext context)
    {
        var path = context.Request.Url!.AbsolutePath;
        byte[]? body = null;
        var type = "text/html; charset=utf-8";
        if (_pages.TryGetValue(path, out var page))
        {
            body = Encoding.UTF8.GetBytes(page);
        }
        else
        {
            var file = Path.GetFullPath(Path.Combine(_files, path.TrimStart('/')));
            if (file.StartsWith(_files + Path.DirectorySeparatorChar, StringComparison.Ordinal) && File.Exists(file))
            {
                body = await File.ReadAllBytesAsync(file);
                type = Path.GetExtension(file) switch
                {
                    ".js" => "text/javascript; charset=utf-8",
                    ".css" => "text/css; charset=utf-8",
                    ".svg" => "image/svg+xml",
                    _ => "application/octet-stream",
                };
            }
        }

        context.Response.StatusCode = body is null ? 404 : 200;
        context.Response.ContentType = type;
        if (body is not null)
        {
            await context.Response.OutputStream.WriteAsync(body);
        }

        context.Response.Close();
    }

    private static string WebRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "Salon.slnx")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory.FullName, "src", "Salon.UI", "wwwroot");
    }
}
