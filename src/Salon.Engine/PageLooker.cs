using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using Salon.Core;

namespace Salon.Engine;

/// <param name="Folder">Where the pictures go, and the folders the call needs while it runs.</param>
/// <param name="Call">A number that tells this call's files from another's in the same folder.</param>
/// <param name="Started">Called with the process that serves the page, for the resource queue's attach.</param>
internal sealed record LookJob(LookRequest Request, string WorkingDirectory, string Folder, long Call, TimeSpan Timeout, Action<Process>? Started = null);

/// <summary>One page looked at: the file of its picture, or why there is none.</summary>
internal sealed record LookedPage(string Path, string? File, string Title, IReadOnlyList<string> Errors, string? Failure);

/// <param name="Failure">Why no page was looked at; null when each page has its own outcome.</param>
/// <param name="Served">What the command that serves the page printed.</param>
/// <param name="ServingEnded">Whether the command that serves the page ended before the page answered.</param>
internal sealed record LookResult(IReadOnlyList<LookedPage> Pages, string? Failure, string Served, TimeSpan Duration, ToolProcessEnd End, bool ServingEnded = false);

/// <summary>Carries out a call to <c>look</c>.</summary>
internal interface IPageLooker
{
    Task<LookResult> LookAsync(LookJob job, CancellationToken cancellationToken);
}

/// <summary>
/// Serves the page with the project's command, has a headless browser of the machine's take a picture of each path,
/// and stops both with everything they started.
/// </summary>
/// <param name="port">Gives the port the page is to be served on. Null takes one that is free.</param>
/// <param name="browserStarted">Called with the browser's process once it has started.</param>
internal sealed class PageLooker(Func<int>? port = null, Action<Process>? browserStarted = null) : IPageLooker
{
    internal static readonly TimeSpan ServeWait = TimeSpan.FromSeconds(120);
    internal static readonly TimeSpan LoadWait = TimeSpan.FromSeconds(30);

    public async Task<LookResult> LookAsync(LookJob job, CancellationToken cancellationToken)
    {
        var clock = Stopwatch.StartNew();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(job.Timeout);
        var home = Path.Combine(job.Folder, $"look-{job.Call}-home");
        var profile = Path.Combine(job.Folder, $"look-{job.Call}-browser");
        var served = new CutText(ToolProcess.OutputHead, ToolProcess.OutputLimit - ToolProcess.OutputHead);
        Process? server = null;
        HeadlessBrowser? browser = null;
        var reading = Task.CompletedTask;
        try
        {
            Directory.CreateDirectory(home);
            Directory.CreateDirectory(Path.Combine(job.Folder, "looks"));
            var executable = job.Request.Browser ?? HeadlessBrowser.FindBrowser();
            if (executable is null || !File.Exists(executable))
            {
                return Failed(executable is null
                    ? "No browser was found on this machine. salon.json may name one in tools.look.browser."
                    : $"There is no browser at '{executable}', which salon.json names in tools.look.browser.");
            }

            var on = (port ?? FreePort)();
            var info = Processes.ShellStartInfo(
                job.Request.Serve.Replace(ToolCommands.PortPlaceholder, on.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal),
                job.WorkingDirectory);
            foreach (var (key, value) in job.Request.Env)
            {
                info.Environment[key] = value.Replace(ToolCommands.HomePlaceholder, home, StringComparison.Ordinal);
            }

            server = Process.Start(info) ?? throw new InvalidOperationException($"Could not start '{info.FileName}'.");
            try
            {
                job.Started?.Invoke(server);
            }
            catch (Exception)
            {
                // Telling the queue is a courtesy to other processes; the command runs either way.
            }

            server.StandardInput.Close();
            reading = Task.WhenAll(ReadAsync(server.StandardOutput, served), ReadAsync(server.StandardError, served));
            var origin = $"http://127.0.0.1:{on}";
            if (await AnswersAsync(server, origin, deadline.Token) is { } notServed)
            {
                await Task.WhenAny(reading, Task.Delay(ToolProcess.Drain, CancellationToken.None));
                return Failed(notServed) with { ServingEnded = server.HasExited };
            }

            browser = await HeadlessBrowser.StartAsync(executable, profile, browserStarted, deadline.Token);
            var pages = new List<LookedPage>();
            for (var i = 0; i < job.Request.Paths.Count; i++)
            {
                var file = Path.Combine(job.Folder, "looks", $"{job.Call}-{i + 1}.png");
                try
                {
                    pages.Add(await ShootAsync(browser, job.Request, origin, job.Request.Paths[i], file, deadline.Token));
                }
                catch (Exception e) when (e is InvalidOperationException or WebSocketException or IOException or UnauthorizedAccessException)
                {
                    pages.Add(new LookedPage(job.Request.Paths[i], null, "", [], $"No picture was taken: {e.Message}"));
                }
            }

            return new LookResult(pages, null, served.ToString(), clock.Elapsed, ToolProcessEnd.Completed);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        {
            var end = cancellationToken.IsCancellationRequested ? ToolProcessEnd.Stopped : ToolProcessEnd.TimedOut;
            return new LookResult([], end == ToolProcessEnd.Stopped ? "Stopped before it finished." : "It took longer than a tool call may.", served.ToString(), clock.Elapsed, end);
        }
        catch (Exception e) when (e is WebSocketException or IOException or InvalidOperationException or System.ComponentModel.Win32Exception or HttpRequestException or UnauthorizedAccessException)
        {
            return Failed(e.Message);
        }
        finally
        {
            if (browser is not null)
            {
                await browser.DisposeAsync();
            }

            await HeadlessBrowser.EndAsync(server);
            await HeadlessBrowser.DiscardAsync(home);
        }

        LookResult Failed(string why) => new([], why, served.ToString(), clock.Elapsed, ToolProcessEnd.Completed);
    }

    private static async Task<LookedPage> ShootAsync(HeadlessBrowser browser, LookRequest request, string origin, string path, string file, CancellationToken token)
    {
        await using var tab = await browser.OpenTabAsync(token);
        await tab.EmulateAsync(request.Width, request.Height, request.Dark);
        if (await tab.LoadAsync(origin + path, LoadWait) is { } refused)
        {
            return new LookedPage(path, null, "", [], $"The page did not load: {refused}");
        }

        await Task.Delay(TimeSpan.FromSeconds(request.Settle), token);
        var title = (await tab.EvaluateAsync("document.title"))?.ToString() ?? "";
        await File.WriteAllBytesAsync(file, await tab.PictureAsync(), token);
        return new LookedPage(path, file, title, tab.Errors, tab.Loaded ? null : "The page had not finished loading when its picture was taken.");
    }

    /// <summary>Null once the port answers; else why it never did.</summary>
    private static async Task<string?> AnswersAsync(Process server, string origin, CancellationToken token)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var until = Stopwatch.StartNew();
        while (until.Elapsed < ServeWait)
        {
            if (server.HasExited)
            {
                return $"The command that serves the page ended with code {server.ExitCode} before the page answered.";
            }

            try
            {
                using var answer = await http.GetAsync(origin + "/", HttpCompletionOption.ResponseHeadersRead, token);
                return null;
            }
            catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException && !token.IsCancellationRequested)
            {
                await Task.Delay(250, token);
            }
        }

        return $"The page did not answer within {ServeWait.TotalSeconds:0} seconds.";
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static async Task ReadAsync(StreamReader reader, CutText output)
    {
        var buffer = new char[4096];
        try
        {
            int read;
            while ((read = await reader.ReadAsync(buffer)) > 0)
            {
                output.Append(buffer.AsSpan(0, read));
            }
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException)
        {
        }
    }
}
