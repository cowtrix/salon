using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Nodes;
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
    internal static readonly TimeSpan BrowserWait = TimeSpan.FromSeconds(30);
    internal static readonly TimeSpan LoadWait = TimeSpan.FromSeconds(30);
    private const int MostErrors = 5;
    private const int LongestError = 300;

    public async Task<LookResult> LookAsync(LookJob job, CancellationToken cancellationToken)
    {
        var clock = Stopwatch.StartNew();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(job.Timeout);
        var home = Path.Combine(job.Folder, $"look-{job.Call}-home");
        var profile = Path.Combine(job.Folder, $"look-{job.Call}-browser");
        var served = new CutText(ToolProcess.OutputHead, ToolProcess.OutputLimit - ToolProcess.OutputHead);
        Process? server = null;
        Process? browser = null;
        var reading = Task.CompletedTask;
        try
        {
            Directory.CreateDirectory(home);
            Directory.CreateDirectory(profile);
            Directory.CreateDirectory(Path.Combine(job.Folder, "looks"));
            var executable = job.Request.Browser ?? FindBrowser();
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

            browser = Process.Start(BrowserStartInfo(executable, profile)) ?? throw new InvalidOperationException($"Could not start '{executable}'.");
            browserStarted?.Invoke(browser);
            browser.StandardInput.Close();
            var unread = new CutText(0, 0);
            _ = ReadAsync(browser.StandardOutput, unread);
            _ = ReadAsync(browser.StandardError, unread);
            await using var cdp = new Cdp();
            await cdp.ConnectAsync(await BrowserSocketAsync(browser, profile, deadline.Token), deadline.Token);
            var pages = new List<LookedPage>();
            for (var i = 0; i < job.Request.Paths.Count; i++)
            {
                var file = Path.Combine(job.Folder, "looks", $"{job.Call}-{i + 1}.png");
                try
                {
                    pages.Add(await ShootAsync(cdp, job.Request, origin, job.Request.Paths[i], file, deadline.Token));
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
            await EndAsync(browser);
            await EndAsync(server);
            await DiscardAsync(home);
            await DiscardAsync(profile);
        }

        LookResult Failed(string why) => new([], why, served.ToString(), clock.Elapsed, ToolProcessEnd.Completed);
    }

    private static async Task<LookedPage> ShootAsync(Cdp cdp, LookRequest request, string origin, string path, string file, CancellationToken token)
    {
        var errors = new List<string>();
        var loaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        string? session = null;
        var going = false;
        void Heard(string method, string? from, JsonNode? given)
        {
            if (from != session)
            {
                return;
            }

            var said = method switch
            {
                "Page.loadEventFired" => null,
                "Runtime.exceptionThrown" => given?["exceptionDetails"]?["exception"]?["description"]?.GetValue<string>() ?? given?["exceptionDetails"]?["text"]?.GetValue<string>(),
                "Runtime.consoleAPICalled" when given?["type"]?.GetValue<string>() == "error" =>
                    string.Join(' ', (given["args"] as JsonArray ?? []).Select(a => a?["value"]?.ToString() ?? a?["description"]?.ToString() ?? "")),
                _ => null,
            };
            if (method == "Page.loadEventFired" && Volatile.Read(ref going))
            {
                loaded.TrySetResult();
            }

            lock (errors)
            {
                if (!string.IsNullOrWhiteSpace(said) && errors.Count < MostErrors)
                {
                    errors.Add(said.Length <= LongestError ? said : said[..LongestError]);
                }
            }
        }

        var target = (await cdp.SendAsync("Target.createTarget", new JsonObject { ["url"] = "about:blank" }, null, token))?["targetId"]?.GetValue<string>()
            ?? throw new InvalidOperationException("The browser opened no tab.");
        cdp.Event += Heard;
        try
        {
            session = (await cdp.SendAsync("Target.attachToTarget", new JsonObject { ["targetId"] = target, ["flatten"] = true }, null, token))?["sessionId"]?.GetValue<string>()
                ?? throw new InvalidOperationException("The browser's tab could not be reached.");
            await cdp.SendAsync("Page.enable", null, session, token);
            await cdp.SendAsync("Runtime.enable", null, session, token);
            await cdp.SendAsync("Emulation.setDeviceMetricsOverride", new JsonObject
            {
                ["width"] = request.Width, ["height"] = request.Height, ["deviceScaleFactor"] = 1, ["mobile"] = false,
            }, session, token);
            await cdp.SendAsync("Emulation.setEmulatedMedia", new JsonObject
            {
                ["features"] = new JsonArray(new JsonObject { ["name"] = "prefers-color-scheme", ["value"] = request.Dark ? "dark" : "light" }),
            }, session, token);
            Volatile.Write(ref going, true);
            var went = await cdp.SendAsync("Page.navigate", new JsonObject { ["url"] = origin + path }, session, token);
            if (went?["errorText"]?.GetValue<string>() is { Length: > 0 } refused)
            {
                return new LookedPage(path, null, "", [], $"The page did not load: {refused}");
            }

            await Task.WhenAny(loaded.Task, Task.Delay(LoadWait, token));
            token.ThrowIfCancellationRequested();
            await Task.Delay(TimeSpan.FromSeconds(request.Settle), token);
            var title = (await cdp.SendAsync("Runtime.evaluate", new JsonObject { ["expression"] = "document.title", ["returnByValue"] = true }, session, token))
                ?["result"]?["value"]?.ToString() ?? "";
            var shot = (await cdp.SendAsync("Page.captureScreenshot", new JsonObject { ["format"] = "png" }, session, token))?["data"]?.GetValue<string>()
                ?? throw new InvalidOperationException("The browser gave no picture.");
            await File.WriteAllBytesAsync(file, Convert.FromBase64String(shot), token);
            lock (errors)
            {
                return new LookedPage(path, file, title, [.. errors], loaded.Task.IsCompleted ? null : "The page had not finished loading when its picture was taken.");
            }
        }
        finally
        {
            cdp.Event -= Heard;
            try
            {
                await cdp.SendAsync("Target.closeTarget", new JsonObject { ["targetId"] = target }, null, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None);
            }
            catch (Exception e) when (e is InvalidOperationException or WebSocketException or TimeoutException or OperationCanceledException)
            {
                // The browser is stopped whole when the call ends.
            }
        }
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

    private static ProcessStartInfo BrowserStartInfo(string executable, string profile)
    {
        var info = new ProcessStartInfo(executable)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in new[]
        {
            "--headless=new", "--remote-debugging-port=0", $"--user-data-dir={profile}", "--no-first-run", "--no-default-browser-check",
            "--disable-gpu", "--hide-scrollbars", "--disable-extensions", "--disable-background-networking",
            // Every host but this machine is not found, whether named or given as an address.
            "--host-resolver-rules=MAP * ~NOTFOUND, EXCLUDE 127.0.0.1, EXCLUDE localhost",
            "about:blank",
        })
        {
            info.ArgumentList.Add(argument);
        }

        return info;
    }

    /// <summary>The browser writes the port it listens on, and the path of its socket, into its profile once it is up.</summary>
    private static async Task<Uri> BrowserSocketAsync(Process browser, string profile, CancellationToken token)
    {
        var file = Path.Combine(profile, "DevToolsActivePort");
        var until = Stopwatch.StartNew();
        while (until.Elapsed < BrowserWait)
        {
            if (browser.HasExited)
            {
                throw new InvalidOperationException($"The browser ended with code {browser.ExitCode} before it could be reached.");
            }

            try
            {
                if (File.Exists(file) && await File.ReadAllLinesAsync(file, token) is [var port, var path, ..] && int.TryParse(port, out _))
                {
                    return new Uri($"ws://127.0.0.1:{port}{path}");
                }
            }
            catch (IOException)
            {
                // Still being written.
            }

            await Task.Delay(100, token);
        }

        throw new InvalidOperationException($"The browser could not be reached within {BrowserWait.TotalSeconds:0} seconds.");
    }

    /// <summary>Edge or Chrome where each is usually installed, or null.</summary>
    internal static string? FindBrowser()
    {
        IEnumerable<string> candidates;
        if (OperatingSystem.IsWindows())
        {
            var roots = new[] { "ProgramFiles(x86)", "ProgramFiles", "LocalAppData" }
                .Select(Environment.GetEnvironmentVariable).Where(root => !string.IsNullOrEmpty(root)).Select(root => root!).ToList();
            candidates = roots.Select(root => Path.Combine(root, "Microsoft", "Edge", "Application", "msedge.exe"))
                .Concat(roots.Select(root => Path.Combine(root, "Google", "Chrome", "Application", "chrome.exe")));
        }
        else if (OperatingSystem.IsMacOS())
        {
            candidates =
            [
                "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome",
                "/Applications/Microsoft Edge.app/Contents/MacOS/Microsoft Edge",
                "/Applications/Chromium.app/Contents/MacOS/Chromium",
            ];
        }
        else
        {
            var folders = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
            candidates = new[] { "google-chrome", "google-chrome-stable", "chromium", "chromium-browser", "microsoft-edge" }
                .SelectMany(name => folders.Select(folder => Path.Combine(folder, name)));
        }

        return candidates.FirstOrDefault(File.Exists);
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static async Task EndAsync(Process? process)
    {
        if (process is null)
        {
            return;
        }

        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception or AggregateException or NotSupportedException)
        {
            // It had ended, or part of what it started could not be stopped.
        }

        try
        {
            await process.WaitForExitAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10), CancellationToken.None);
        }
        catch (Exception e) when (e is TimeoutException or InvalidOperationException)
        {
        }

        process.Dispose();
    }

    private static async Task DiscardAsync(string folder)
    {
        // A browser that has just ended may hold a file of its profile a moment longer.
        for (var attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, recursive: true);
                }

                return;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                await Task.Delay(200, CancellationToken.None);
            }
        }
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

    /// <summary>The browser's debugging socket: commands answered by number, and what the browser says unasked.</summary>
    private sealed class Cdp : IAsyncDisposable
    {
        private readonly ClientWebSocket _socket = new();
        private readonly ConcurrentDictionary<int, TaskCompletionSource<JsonNode?>> _waiting = new();
        private readonly CancellationTokenSource _closed = new();
        private Task _reading = Task.CompletedTask;
        private volatile bool _ended;
        private int _last;

        /// <summary>The method, the session it came from, and what it carried.</summary>
        public event Action<string, string?, JsonNode?>? Event;

        public async Task ConnectAsync(Uri uri, CancellationToken token)
        {
            await _socket.ConnectAsync(uri, token);
            _reading = ReadAsync();
        }

        public async Task<JsonNode?> SendAsync(string method, JsonObject? parameters, string? session, CancellationToken token)
        {
            var id = Interlocked.Increment(ref _last);
            var answer = new TaskCompletionSource<JsonNode?>(TaskCreationOptions.RunContinuationsAsynchronously);
            _waiting[id] = answer;
            if (_ended)
            {
                _waiting.TryRemove(id, out _);
                throw new InvalidOperationException("The browser went away.");
            }

            var message = new JsonObject { ["id"] = id, ["method"] = method, ["params"] = parameters ?? new JsonObject() };
            if (session is not null)
            {
                message["sessionId"] = session;
            }

            await _socket.SendAsync(Encoding.UTF8.GetBytes(message.ToJsonString()), WebSocketMessageType.Text, true, token);
            await using var stop = token.Register(() => answer.TrySetCanceled(token));
            try
            {
                return await answer.Task;
            }
            finally
            {
                _waiting.TryRemove(id, out _);
            }
        }

        private async Task ReadAsync()
        {
            var buffer = new byte[64 * 1024];
            try
            {
                while (_socket.State == WebSocketState.Open)
                {
                    using var whole = new MemoryStream();
                    WebSocketReceiveResult part;
                    do
                    {
                        part = await _socket.ReceiveAsync(buffer, _closed.Token);
                        if (part.MessageType == WebSocketMessageType.Close)
                        {
                            return;
                        }

                        whole.Write(buffer, 0, part.Count);
                    }
                    while (!part.EndOfMessage);

                    var message = JsonNode.Parse(whole.ToArray());
                    if (message?["id"]?.GetValue<int>() is { } id)
                    {
                        if (_waiting.TryGetValue(id, out var answer))
                        {
                            if (message["error"]?["message"]?.GetValue<string>() is { } error)
                            {
                                answer.TrySetException(new InvalidOperationException($"The browser refused: {error}"));
                            }
                            else
                            {
                                answer.TrySetResult(message["result"]);
                            }
                        }
                    }
                    else if (message?["method"]?.GetValue<string>() is { } method)
                    {
                        try
                        {
                            Event?.Invoke(method, message["sessionId"]?.GetValue<string>(), message["params"]);
                        }
                        catch (InvalidOperationException)
                        {
                            // Something said in a shape that was not expected is not heard.
                        }
                    }
                }
            }
            catch (Exception e) when (e is WebSocketException or OperationCanceledException or IOException or System.Text.Json.JsonException or InvalidOperationException)
            {
            }
            finally
            {
                _ended = true;
                foreach (var answer in _waiting.Values)
                {
                    answer.TrySetException(new InvalidOperationException("The browser went away."));
                }
            }
        }

        public async ValueTask DisposeAsync()
        {
            await _closed.CancelAsync();
            try
            {
                await _reading.WaitAsync(TimeSpan.FromSeconds(5));
            }
            catch (TimeoutException)
            {
            }

            _socket.Dispose();
            _closed.Dispose();
        }
    }
}
