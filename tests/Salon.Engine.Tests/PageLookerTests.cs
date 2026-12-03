using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Salon.Core;

namespace Salon.Engine.Tests;

/// <summary>The looker against a real browser of the machine's. The page is served by the test; the command only has to stay up.</summary>
[Trait("Tier", "process")]
public sealed class PageLookerTests : IDisposable
{
    private const string Page = """
        <!doctype html><html><head><title>t</title>
        <style>body { margin: 0; background: #0a0; }</style></head>
        <body><script>
          document.title = (matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light') + ' ' + innerWidth + 'x' + innerHeight + ' ' + location.pathname + location.search;
          if (location.pathname === '/noisy') { console.error('said', 'aloud'); throw new Error('thrown here'); }
        </script></body></html>
        """;

    private readonly string _folder = Directory.CreateTempSubdirectory("salon-looker-").FullName;
    private readonly HttpListener _listener = new();
    private readonly int _port;

    public PageLookerTests()
    {
        using (var probe = new TcpListener(IPAddress.Loopback, 0))
        {
            probe.Start();
            _port = ((IPEndPoint)probe.LocalEndpoint).Port;
        }

        _listener.Prefixes.Add($"http://127.0.0.1:{_port}/");
        _listener.Start();
        _ = ServeAsync();
    }

    public void Dispose()
    {
        _listener.Close();
        Directory.Delete(_folder, recursive: true);
    }

    private async Task ServeAsync()
    {
        try
        {
            while (true)
            {
                var context = await _listener.GetContextAsync();
                var body = Encoding.UTF8.GetBytes(Page);
                context.Response.ContentType = "text/html; charset=utf-8";
                await context.Response.OutputStream.WriteAsync(body);
                context.Response.Close();
            }
        }
        catch (Exception e) when (e is HttpListenerException or ObjectDisposedException or InvalidOperationException)
        {
        }
    }

    /// <summary>A command that stays up for a minute and serves nothing. It carries the port so that the test can see it was given.</summary>
    private static string StaysUp => OperatingSystem.IsWindows() ? "ping -n 60 127.0.0.1 > NUL & rem {port}" : "sleep 60 # {port}";

    private LookJob Job(string serve, params string[] paths) => new(
        new LookRequest(serve, new Dictionary<string, string>(), paths, 800, 600, false, 0, null),
        _folder, _folder, 7, TimeSpan.FromMinutes(2));

    private static bool Gone(int? process)
    {
        Assert.NotNull(process);
        try
        {
            using var found = Process.GetProcessById(process.Value);
            return found.HasExited;
        }
        catch (ArgumentException)
        {
            return true;
        }
    }

    private static (int Width, int Height) SizeOf(string png)
    {
        var bytes = File.ReadAllBytes(png);
        Assert.Equal([0x89, (byte)'P', (byte)'N', (byte)'G'], bytes[..4]);
        return (BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16, 4)), BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20, 4)));
    }

    [Fact]
    public async Task Each_path_has_a_picture_of_the_size_asked_with_its_title_and_nothing_is_left_running_or_behind()
    {
        Assert.NotNull(HeadlessBrowser.FindBrowser());
        int? served = null;
        int? browser = null;
        var job = Job(StaysUp, "/one", "/two?at=x") with { Started = p => served = p.Id };

        var result = await new PageLooker(() => _port, p => browser = p.Id).LookAsync(job, CancellationToken.None);

        Assert.Null(result.Failure);
        Assert.Equal(ToolProcessEnd.Completed, result.End);
        Assert.Equal(["/one", "/two?at=x"], result.Pages.Select(p => p.Path));
        Assert.Equal(["light 800x600 /one", "light 800x600 /two?at=x"], result.Pages.Select(p => p.Title));
        Assert.All(result.Pages, p => Assert.Null(p.Failure));
        Assert.All(result.Pages, p => Assert.Empty(p.Errors));
        Assert.Equal([Path.Combine(_folder, "looks", "7-1.png"), Path.Combine(_folder, "looks", "7-2.png")], result.Pages.Select(p => p.File));
        Assert.All(result.Pages, p => Assert.Equal((800, 600), SizeOf(p.File!)));
        Assert.True(Gone(served));
        Assert.True(Gone(browser));
        Assert.Equal(["looks"], Directory.GetDirectories(_folder).Select(Path.GetFileName));
    }

    [Fact]
    public async Task The_command_is_given_its_environment_with_the_folder_made_for_the_call()
    {
        var job = Job(OperatingSystem.IsWindows() ? "echo [%LOOK_TRIAL%] {port}" : "echo [$LOOK_TRIAL] {port}", "/");
        var env = new Dictionary<string, string> { ["LOOK_TRIAL"] = "at {home} end" };

        var result = await new PageLooker().LookAsync(job with { Request = job.Request with { Env = env } }, CancellationToken.None);

        Assert.Contains($"[at {Path.Combine(_folder, "look-7-home")} end]", result.Served);
    }

    [Fact]
    public async Task The_made_up_page_of_salon_is_served_from_its_build_and_the_plane_is_in_the_picture()
    {
        var output = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        var root = output.Parent!.Parent!.Parent!.Parent!.Parent!.FullName;
        var salon = Path.Combine(root, "src", "Salon.Cli", "bin", output.Parent.Name, output.Name, "salon.dll");
        Assert.True(File.Exists(salon), $"{salon} is not built.");
        var request = new LookRequest(
            $"dotnet \"{salon}\" serve --mock plans --port {{port}}",
            new Dictionary<string, string> { ["SALON_HOME"] = "{home}" },
            ["/plane", "/list"], 1200, 800, false, 5, null);

        var result = await new PageLooker().LookAsync(new LookJob(request, root, _folder, 3, TimeSpan.FromMinutes(3)), CancellationToken.None);

        Assert.Null(result.Failure);
        Assert.Contains("scene plans", result.Served);
        Assert.Equal(["salon", "All tasks · salon"], result.Pages.Select(p => p.Title));
        Assert.All(result.Pages, p => Assert.Null(p.Failure));
        Assert.All(result.Pages, p => Assert.Empty(p.Errors));
        Assert.All(result.Pages, p => Assert.Equal((1200, 800), SizeOf(p.File!)));
        // A picture of the plane with its marks drawn is far larger than one of an empty page.
        Assert.True(new FileInfo(result.Pages[0].File!).Length > 30_000, $"{new FileInfo(result.Pages[0].File!).Length} bytes");
        Assert.Equal(["looks"], Directory.GetDirectories(_folder).Select(Path.GetFileName));
    }

    [Fact]
    public async Task A_dark_look_is_shown_the_dark_page_and_what_a_page_writes_to_its_console_as_errors_is_given()
    {
        var job = Job(StaysUp, "/noisy");

        var result = await new PageLooker(() => _port).LookAsync(job with { Request = job.Request with { Dark = true } }, CancellationToken.None);

        var page = Assert.Single(result.Pages);
        Assert.StartsWith("dark 800x600", page.Title, StringComparison.Ordinal);
        Assert.Contains(page.Errors, e => e.Contains("said aloud", StringComparison.Ordinal));
        Assert.Contains(page.Errors, e => e.Contains("thrown here", StringComparison.Ordinal));
        Assert.NotNull(page.File);
    }

    [Fact]
    public async Task A_command_that_ends_before_its_port_answers_is_said_with_what_it_printed()
    {
        var unused = new PageLooker();

        var result = await unused.LookAsync(Job("echo could not start on {port}", "/"), CancellationToken.None);

        Assert.Empty(result.Pages);
        Assert.Contains("ended with code 0 before the page answered", result.Failure);
        Assert.True(result.ServingEnded);
        Assert.Contains("could not start on ", result.Served);
        Assert.DoesNotContain("{port}", result.Served);
        Assert.Equal(["looks"], Directory.GetDirectories(_folder).Select(Path.GetFileName));
    }

    [Fact]
    public async Task A_look_that_is_stopped_ends_the_command_and_says_so()
    {
        int? served = null;
        using var stop = new CancellationTokenSource();
        var silent = new PageLooker();
        var job = Job(StaysUp, "/") with { Started = p => { served = p.Id; stop.CancelAfter(TimeSpan.FromSeconds(1)); } };

        var result = await silent.LookAsync(job, stop.Token);

        Assert.Equal(ToolProcessEnd.Stopped, result.End);
        Assert.NotNull(result.Failure);
        Assert.True(Gone(served));
    }

    [Fact]
    public async Task A_browser_named_and_not_there_is_said()
    {
        var job = Job(StaysUp, "/");

        var result = await new PageLooker(() => _port).LookAsync(job with { Request = job.Request with { Browser = Path.Combine(_folder, "no-browser") } }, CancellationToken.None);

        Assert.Contains("tools.look.browser", result.Failure);
        Assert.Empty(result.Pages);
    }
}
