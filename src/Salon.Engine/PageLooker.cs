using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <param name="Folder">Where the pictures go, and the folders the call needs while it runs.</param>
/// <param name="Call">A number that tells this call's files from another's in the same folder.</param>
/// <param name="Started">Called with the process that serves the page, for the resource queue's attach.</param>
/// <param name="JobName">A name for the job the look is measured by, so that the queue can read what it holds.</param>
internal sealed record LookJob(LookRequest Request, string WorkingDirectory, string Folder, long Call, TimeSpan Timeout, Action<Process>? Started = null, string? JobName = null);

/// <summary>One page looked at: the files of its pictures, in the order taken, or why there is none.</summary>
/// <param name="Title">The page's title when the last picture was taken.</param>
/// <param name="Failure">Why there is no picture, or what else is to be said of the pictures: that the page was slow or unfinished.</param>
internal sealed record LookedPage(string Path, IReadOnlyList<string> Files, string Title, IReadOnlyList<string> Errors, string? Failure)
{
    /// <summary>The step that could not be done, and why; null where every step was.</summary>
    public string? Undone { get; init; }

    /// <summary>What held focus, each as a line: at each <c>focus</c> step, and last, at the end.</summary>
    public IReadOnlyList<string> Focus { get; init; } = [];
}

/// <param name="Failure">Why no page was looked at; null when each page has its own outcome.</param>
/// <param name="Served">What the command that serves the page printed.</param>
/// <param name="ServingEnded">Whether the command that serves the page ended before the page answered.</param>
internal sealed record LookResult(IReadOnlyList<LookedPage> Pages, string? Failure, string Served, TimeSpan Duration, ToolProcessEnd End, bool ServingEnded = false)
{
    /// <summary>
    /// What the server, the browser and everything they started took together; null where not all of that was
    /// measured, and where the look did not reach its end.
    /// </summary>
    public CommandUsage? Usage { get; init; }
}

/// <summary>Carries out a call to <c>look</c>.</summary>
internal interface IPageLooker
{
    Task<LookResult> LookAsync(LookJob job, CancellationToken cancellationToken);
}

/// <summary>
/// Serves the page with the project's command, has a headless browser of the machine's take a picture of each path,
/// or do the call's steps on it, and stops both with everything they started.
/// </summary>
/// <param name="port">Gives the port the page is to be served on. Null takes one that is free.</param>
/// <param name="browserStarted">Called with the browser's process once it has started.</param>
internal sealed class PageLooker(ISourceControl sourceControl, Func<int>? port = null, Action<Process>? browserStarted = null) : IPageLooker
{
    internal static readonly TimeSpan ServeWait = TimeSpan.FromSeconds(120);
    internal static readonly TimeSpan LoadWait = TimeSpan.FromSeconds(30);

    /// <summary>How long a step may take before it is given up.</summary>
    internal static readonly TimeSpan StepWait = TimeSpan.FromSeconds(30);

    /// <summary>A load or a step that takes longer than this is said to have.</summary>
    internal static readonly TimeSpan SlowAfter = TimeSpan.FromSeconds(10);

    /// <summary>How long is waited before the picture taken after a last step that is not one.</summary>
    internal static readonly TimeSpan LastWait = TimeSpan.FromSeconds(1);

    private const int MostListed = 20;
    private const int LongestListed = 80;

    public async Task<LookResult> LookAsync(LookJob job, CancellationToken cancellationToken)
    {
        var clock = Stopwatch.StartNew();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(job.Timeout);
        var home = Path.Combine(job.Folder, $"look-{job.Call}-home");
        var profile = Path.Combine(job.Folder, $"look-{job.Call}-browser");
        var served = new CutText(ToolProcess.OutputHead, ToolProcess.OutputLimit - ToolProcess.OutputHead);
        Process? server = null;
        CommandMeasure? measure = null;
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
            var info = Shell.StartInfo(
                job.Request.Serve.Replace(ToolCommands.PortPlaceholder, on.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal),
                job.WorkingDirectory,
                sourceControl);
            foreach (var (key, value) in job.Request.Env)
            {
                info.Environment[key] = value.Replace(ToolCommands.HomePlaceholder, home, StringComparison.Ordinal);
            }

            server = Process.Start(info) ?? throw new InvalidOperationException($"Could not start '{info.FileName}'.");
            measure = CommandMeasure.Of(server, job.JobName);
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

            browser = await HeadlessBrowser.StartAsync(executable, profile, browserStarted, deadline.Token, measure);
            var pages = new List<LookedPage>();
            for (var i = 0; i < job.Request.Paths.Count; i++)
            {
                var stem = Path.Combine(job.Folder, "looks", $"{job.Call}-{i + 1}");
                var files = new List<string>();
                try
                {
                    pages.Add(await ShootAsync(browser, job.Request, origin, job.Request.Paths[i], stem, files, deadline.Token));
                }
                catch (Exception e) when (e is InvalidOperationException or WebSocketException or IOException or UnauthorizedAccessException)
                {
                    pages.Add(new LookedPage(job.Request.Paths[i], files, "", [], $"{(files.Count == 0 ? "No picture was taken" : "No further picture was taken")}: {e.Message}"));
                }
            }

            return new LookResult(pages, null, served.ToString(), clock.Elapsed, ToolProcessEnd.Completed) { Usage = browser.Measured ? measure?.Read() : null };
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
            measure?.Dispose();
            await HeadlessBrowser.DiscardAsync(home);
        }

        LookResult Failed(string why) => new([], why, served.ToString(), clock.Elapsed, ToolProcessEnd.Completed);
    }

    /// <param name="stem">What the files of this path's pictures begin with.</param>
    /// <param name="files">Is given each picture's file once it is written, so that they are known should the rest fail.</param>
    private static async Task<LookedPage> ShootAsync(HeadlessBrowser browser, LookRequest request, string origin, string path, string stem, List<string> files, CancellationToken token)
    {
        // The tab takes one token for all it is asked, so a step's limit is put on this one and lifted when the step ends.
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        await using var tab = await browser.OpenTabAsync(limit.Token);
        await tab.EmulateAsync(request.Width, request.Height, request.Dark);
        var clock = Stopwatch.StartNew();
        if (await tab.LoadAsync(origin + path, LoadWait) is { } refused)
        {
            return new LookedPage(path, files, "", [], $"The page did not load: {refused}");
        }

        var remarks = new List<string>();
        if (SlowLoad(clock.Elapsed) is { } slowLoad)
        {
            remarks.Add(slowLoad);
        }

        await Task.Delay(TimeSpan.FromSeconds(request.Settle), token);
        var title = "";
        var focus = new List<string>();
        string? undone = null;
        if (request.Steps.Count == 0)
        {
            clock.Restart();
            await LimitedAsync(() => PictureAsync($"{stem}.png"));
            if (limit.IsCancellationRequested)
            {
                if (files.Count == 0)
                {
                    remarks.Add(UnansweredPicture());
                }
            }
            else if (SlowPicture(clock.Elapsed) is { } slowPicture)
            {
                remarks.Add(slowPicture);
            }
        }
        else
        {
            for (var i = 0; i < request.Steps.Count && undone is null; i++)
            {
                undone = await TryAsync(i + 1, request.Steps[i]);
            }

            if (undone is null && request.Steps[^1].Do != LookStep.Picture)
            {
                await Task.Delay(LastWait, token);
                undone = await TryAsync(request.Steps.Count + 1, new LookStep(LookStep.Picture));
            }
        }

        token.ThrowIfCancellationRequested();

        // A step or a picture stopped at its limit has spent the tab's token: the tab can be asked nothing more.
        if (!limit.IsCancellationRequested)
        {
            clock.Restart();
            try
            {
                string? held = null;
                await LimitedAsync(async () => held = await tab.FocusAsync());
                focus.Add(held is null ? UnansweredFocus() : $"Focus at the end: {held}");
            }
            catch (Exception e) when (e is InvalidOperationException or WebSocketException)
            {
                focus.Add($"Focus at the end could not be told: {e.Message.ReplaceLineEndings(" ")}");
            }

            if (!limit.IsCancellationRequested && SlowFocus(clock.Elapsed) is { } slowFocus)
            {
                remarks.Add(slowFocus);
            }
        }

        if (files.Count > 0 && !tab.Loaded)
        {
            remarks.Add("The page had not finished loading when its picture was taken.");
        }

        return new LookedPage(path, files, title, tab.Errors, remarks.Count == 0 ? null : string.Join(' ', remarks)) { Undone = undone, Focus = focus };

        async Task PictureAsync(string file)
        {
            var now = (await tab.EvaluateAsync("document.title"))?.ToString() ?? "";
            await File.WriteAllBytesAsync(file, await tab.PictureAsync(), token);
            files.Add(file);
            title = now;
        }

        // Asks the page with StepWait as the limit. Where the limit passes, the tab's token is spent, even if the answer
        // came just then: limit says so.
        async Task LimitedAsync(Func<Task> ask)
        {
            limit.CancelAfter(StepWait);
            try
            {
                await ask();
            }
            catch (OperationCanceledException) when (limit.IsCancellationRequested && !token.IsCancellationRequested)
            {
            }

            limit.CancelAfter(Timeout.InfiniteTimeSpan);
            token.ThrowIfCancellationRequested();
        }

        // Null once the step is done; else what is said of it.
        async Task<string?> TryAsync(int number, LookStep step)
        {
            var clock = Stopwatch.StartNew();
            string? said = null;
            await LimitedAsync(async () => said = await DoAsync(number, step));
            if (limit.IsCancellationRequested)
            {
                return Unanswered(number, step);
            }

            if (SlowStep(number, step, clock.Elapsed) is { } slow)
            {
                remarks.Add(slow);
            }

            return said;
        }

        async Task<string?> DoAsync(int number, LookStep step)
        {
            try
            {
                if (step.Do == LookStep.Wait)
                {
                    await Task.Delay(step.Ms, token);
                    return null;
                }

                // A step may have led the tab elsewhere on this machine, which is not to be acted on or pictured.
                var at = (await tab.EvaluateAsync("location.origin"))?.ToString();
                if (at != origin && at != origin.Replace("127.0.0.1", "localhost", StringComparison.Ordinal))
                {
                    return Said(number, step, "the page is no longer one that the repository's command serves.");
                }

                if (step.Do == LookStep.Picture)
                {
                    await PictureAsync($"{stem}-{files.Count + 1}.png");
                }
                else if (step.Do == LookStep.Focus)
                {
                    focus.Add($"Focus at step {number}: {await tab.FocusAsync()}");
                }
                else
                {
                    await ActAsync(tab, step);
                }

                return null;
            }
            catch (TargetRefusedException e)
            {
                return Said(number, step, e);
            }
            catch (Exception e) when (e is InvalidOperationException or ArgumentException)
            {
                return Said(number, step, e.Message);
            }
        }
    }

    private static async Task ActAsync(BrowserTab tab, LookStep step)
    {
        var target = step.Target switch
        {
            null => null,
            { Css: { } css } => PageTarget.Selected(css),
            var named => PageTarget.Named(named.Name!, named.Role),
        };
        await (step.Do switch
        {
            LookStep.Click => tab.ClickAsync(target!),
            LookStep.Hover => tab.HoverAsync(target!),
            LookStep.Type => tab.TypeAsync(step.Text, target),
            LookStep.Press => PressAsync(),
            LookStep.Wheel => tab.WheelAsync(target!, step.By.X, step.By.Y),
            LookStep.Drag => tab.DragAsync(target!, step.By.X, step.By.Y),
            _ => throw new InvalidOperationException($"\"{step.Do}\" is not something a step does."),
        });

        async Task PressAsync()
        {
            for (var i = 0; i < step.Times; i++)
            {
                await tab.PressAsync(step.Key);
            }
        }
    }

    private static string Said(int number, LookStep step, string why) => $"Step {number} ({step.Do}): {why.ReplaceLineEndings(" ")}";

    /// <summary>What is said of a load that was slow; null of one that was not.</summary>
    internal static string? SlowLoad(TimeSpan took) => took > SlowAfter ? $"The load took {took.TotalSeconds:0} seconds." : null;

    /// <summary>What is said of a step that was slow; null of one that was not.</summary>
    internal static string? SlowStep(int number, LookStep step, TimeSpan took)
    {
        // The time a wait asks for is not the page's slowness.
        var its = took - TimeSpan.FromMilliseconds(step.Ms);
        return its > SlowAfter ? $"Step {number} ({step.Do}) took {its.TotalSeconds:0} seconds." : null;
    }

    /// <summary>What is said where the picture of a call without steps was slow; null where it was not.</summary>
    internal static string? SlowPicture(TimeSpan took) => took > SlowAfter ? $"The picture took {took.TotalSeconds:0} seconds." : null;

    /// <summary>What is said where the look at focus at the end was slow; null where it was not.</summary>
    internal static string? SlowFocus(TimeSpan took) => took > SlowAfter ? $"The look at focus at the end took {took.TotalSeconds:0} seconds." : null;

    /// <summary>What is said of a step stopped at <see cref="StepWait"/>.</summary>
    internal static string Unanswered(int number, LookStep step) => Said(number, step, NoAnswer);

    /// <summary>What is said where the picture of a call without steps is stopped at <see cref="StepWait"/>.</summary>
    internal static string UnansweredPicture() => $"No picture was taken: {NoAnswer}";

    /// <summary>What is said where the look at focus at the end is stopped at <see cref="StepWait"/>.</summary>
    internal static string UnansweredFocus() => $"Focus at the end could not be told: {NoAnswer}";

    private static string NoAnswer => $"the page did not answer within {StepWait.TotalSeconds:0} seconds.";

    /// <summary>What is said of a step whose target cannot be acted on.</summary>
    internal static string Said(int number, LookStep step, TargetRefusedException refused)
    {
        var (name, css) = (refused.Target.Name, refused.Target.Css);
        var found = css is null ? $"\"{name}\"" : $"what matches the selector \"{css}\"";
        var why = refused.Refusal switch
        {
            TargetRefusal.NoMatch when css is not null => $"nothing matches the selector \"{css}\".",
            TargetRefusal.NoMatch => $"nothing is named \"{name}\". {OnThePage(step, refused)}",
            TargetRefusal.SeveralMatches when css is not null => $"{refused.Count} things match the selector \"{css}\".",
            TargetRefusal.SeveralMatches => $"{refused.Count} things are named \"{name}\".",
            TargetRefusal.NotInView => $"{found} is not in view.",
            _ => $"{found} is covered by {refused.CoveredBy}.",
        };
        return Said(number, step, why);
    }

    /// <summary>The names there are of the role asked for; where none was, of what the step would most likely act on.</summary>
    private static string OnThePage(LookStep step, TargetRefusedException refused)
    {
        var role = refused.Target.Role ?? (step.Do == LookStep.Type ? "textbox" : "button");
        var names = refused.Others.Where(o => o.Role == role).Select(o => o.Name).Distinct(StringComparer.Ordinal).ToList();
        if (names.Count == 0)
        {
            return $"No {role} on the page has a name.";
        }

        var plural = role + (role.EndsWith('x') || role.EndsWith('s') || role.EndsWith("ch", StringComparison.Ordinal) ? "es" : "s");
        var listed = string.Join(", ", names.Take(MostListed).Select(n => $"\"{(n.Length <= LongestListed ? n : n[..LongestListed] + "…")}\""));
        var more = names.Count > MostListed ? $" and {names.Count - MostListed} more" : "";
        return $"{char.ToUpperInvariant(plural[0])}{plural[1..]} on the page: {listed}{more}.";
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
