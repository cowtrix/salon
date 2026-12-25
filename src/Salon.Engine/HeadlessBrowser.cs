using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Nodes;

namespace Salon.Engine;

/// <summary>
/// A headless Edge or Chrome of the machine's, driven over its debugging socket. It reaches nothing but this machine.
/// Disposing it ends it with everything it started and discards its profile folder. Where this process ends first, the
/// browser ends with it, as <see cref="BrowserProcess"/> says, and a later start removes the folder.
/// </summary>
internal sealed class HeadlessBrowser : IAsyncDisposable
{
    internal static readonly TimeSpan BrowserWait = TimeSpan.FromSeconds(30);

    private readonly Cdp _cdp = new();
    private BrowserProcess? _process;
    private BrowserProfile? _record;

    private HeadlessBrowser(string profile) => Profile = profile;

    internal string Profile { get; }

    internal int ProcessId { get; private set; }

    /// <summary>Whether what the browser takes is counted in the measure it was started within.</summary>
    internal bool Measured => _process?.Measured == true;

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

    /// <summary>
    /// Starts the browser and connects to it. Where that fails or is stopped, nothing is left of it. First removes the
    /// profile folders that processes now gone have left.
    /// </summary>
    /// <param name="profile">A folder for this browser alone.</param>
    /// <param name="started">Called with the browser's process once it has started.</param>
    /// <param name="within">A measure the browser is to be counted in; null where it is not measured.</param>
    internal static async Task<HeadlessBrowser> StartAsync(string executable, string profile, Action<Process>? started, CancellationToken token, CommandMeasure? within = null)
    {
        var browser = new HeadlessBrowser(profile);
        try
        {
            await BrowserProfile.RemoveLeftAsync();
            browser._record = BrowserProfile.Make(profile);
            Directory.CreateDirectory(profile);
            browser._process = BrowserProcess.Start(executable, Arguments(profile), within: within?.Job ?? 0);
            var process = browser._process.Process;
            browser.ProcessId = process.Id;
            browser._record?.Started(process);
            started?.Invoke(process);
            await browser._cdp.ConnectAsync(await SocketAsync(process, profile, token), token);
            return browser;
        }
        catch
        {
            await browser.DisposeAsync();
            throw;
        }
    }

    /// <summary>A new, empty tab. What it is asked to do is given up when <paramref name="token"/> is cancelled.</summary>
    internal Task<BrowserTab> OpenTabAsync(CancellationToken token) => BrowserTab.OpenAsync(_cdp, token);

    public async ValueTask DisposeAsync()
    {
        await _cdp.DisposeAsync();
        var process = _process;
        _process = null;
        if (process is not null)
        {
            await process.DisposeAsync();
        }

        var record = _record;
        _record = null;
        await (record?.DiscardAsync() ?? DiscardAsync(Profile));
    }

    /// <summary>Ends a process with everything it started, and waits for all of it as <see cref="BrowserProcess"/> does.</summary>
    internal static async Task EndAsync(Process? process)
    {
        if (process is null)
        {
            return;
        }

        // Found while the process lives: once it has ended, its descendants may no longer be known as its own.
        var tree = BrowserProcess.Tree(process);
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception or AggregateException or NotSupportedException)
        {
            // It had ended, or part of what it started could not be stopped.
        }

        await BrowserProcess.GoneAsync(tree);
        tree.ForEach(member => member.Dispose());
        process.Dispose();
    }

    internal static async Task DiscardAsync(string folder)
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

    private static string[] Arguments(string profile) =>
    [
        "--headless=new", "--remote-debugging-port=0", $"--user-data-dir={profile}", "--no-first-run", "--no-default-browser-check",
        "--disable-gpu", "--disable-extensions", "--disable-background-networking",
        // Every host but this machine is not found, whether named or given as an address.
        "--host-resolver-rules=MAP * ~NOTFOUND, EXCLUDE 127.0.0.1, EXCLUDE localhost",
        "about:blank",
    ];

    /// <summary>The browser writes the port it listens on, and the path of its socket, into its profile once it is up.</summary>
    private static async Task<Uri> SocketAsync(Process browser, string profile, CancellationToken token)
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
}

/// <summary>What is looked for on a page: a thing by its spoken name, and its role where given, or by a CSS selector.</summary>
internal sealed record PageTarget
{
    private PageTarget(string? name, string? role, string? css) => (Name, Role, Css) = (name, role, css);

    public string? Name { get; }

    public string? Role { get; }

    public string? Css { get; }

    /// <summary>A thing whose spoken name is the whole of <paramref name="name"/>, as the browser computes names and roles.</summary>
    public static PageTarget Named(string name, string? role = null) => new(name, role, null);

    public static PageTarget Selected(string css) => new(null, null, css);

    public override string ToString() => Css is not null ? $"the selector \"{Css}\"" : Role is null ? $"\"{Name}\"" : $"the {Role} \"{Name}\"";
}

/// <summary>Where on the window a target is pointed at: its middle.</summary>
internal sealed record PagePoint(double X, double Y);

internal sealed record NamedThing(string Role, string Name);

internal enum TargetRefusal
{
    NoMatch,
    SeveralMatches,
    NotInView,
    Covered,
}

/// <summary>Why a target cannot be acted on.</summary>
internal sealed class TargetRefusedException(
    PageTarget target, TargetRefusal refusal, int count, IReadOnlyList<NamedThing>? others = null, string? coveredBy = null)
    : InvalidOperationException(Say(target, refusal, count, coveredBy))
{
    public PageTarget Target { get; } = target;

    public TargetRefusal Refusal { get; } = refusal;

    /// <summary>How many things matched.</summary>
    public int Count { get; } = count;

    /// <summary>
    /// Where a name matched nothing: the named things of the page, of the role asked for where one was. Empty otherwise.
    /// </summary>
    public IReadOnlyList<NamedThing> Others { get; } = others ?? [];

    /// <summary>The element that lies over the target's middle, where one does.</summary>
    public string? CoveredBy { get; } = coveredBy;

    private static string Say(PageTarget target, TargetRefusal refusal, int count, string? coveredBy) => refusal switch
    {
        TargetRefusal.NoMatch => target.Css is null ? $"Nothing is named {target}." : $"Nothing matches {target}.",
        TargetRefusal.SeveralMatches => target.Css is null ? $"{count} things are named {target}." : $"{count} things match {target}.",
        TargetRefusal.NotInView => $"What was found by {target} is not in view.",
        _ => $"What was found by {target} is covered by {coveredBy}.",
    };
}

/// <summary>
/// One tab of a <see cref="HeadlessBrowser"/>. Pointer and keys are input events of the browser, so a page cannot tell
/// them from a person's.
/// </summary>
internal sealed class BrowserTab : IAsyncDisposable
{
    internal const int MostErrors = 5;
    internal const int LongestError = 300;

    /// <summary>How long a wait for a condition lasts where no other time is given.</summary>
    internal static readonly TimeSpan ConditionWait = TimeSpan.FromSeconds(10);

    private const int DragSteps = 8;

    // Looks at the middle of the target's first box: whether it is in the window, and what a pointer there would meet.
    private const string Aim = """
        function () {
            const target = this.nodeType === 1 ? this : this.parentElement;
            const shown = target.getClientRects()[0];
            if (!shown || (shown.width === 0 && shown.height === 0) || getComputedStyle(target).visibility !== 'visible') {
                return { hidden: true };
            }
            const x = shown.left + shown.width / 2, y = shown.top + shown.height / 2;
            if (x < 0 || y < 0 || x >= innerWidth || y >= innerHeight) {
                return { hidden: true };
            }
            let hit = document.elementFromPoint(x, y);
            while (hit?.shadowRoot) {
                const inner = hit.shadowRoot.elementFromPoint(x, y);
                if (!inner || inner === hit) {
                    break;
                }
                hit = inner;
            }
            for (let n = hit; n; n = n.assignedSlot ?? n.parentNode ?? n.host) {
                if (n === target) {
                    return { x, y };
                }
            }
            // Outside the box of something that clips or scrolls it, the target is out of view rather than covered.
            for (let p = target.parentElement; p && p !== document.body && p !== document.documentElement; p = p.parentElement) {
                const style = getComputedStyle(p);
                const box = p.getBoundingClientRect();
                if ((style.overflowX !== 'visible' || style.overflowY !== 'visible')
                    && (x < box.left || x >= box.right || y < box.top || y >= box.bottom)) {
                    return { hidden: true };
                }
            }
            if (!hit) {
                return { hidden: true };
            }
            const marks = hit.id ? '#' + hit.id : [...hit.classList].map(c => '.' + c).join('');
            const words = (hit.getAttribute('aria-label') ?? hit.textContent ?? '').trim().replace(/\s+/g, ' ').slice(0, 40);
            return { covered: hit.localName + marks + (words ? ` "${words}"` : '') };
        }
        """;

    // The element with focus, through iframes and open shadow roots; null where it is the body.
    private const string Focused = """
        (() => {
            let e = document.activeElement;
            for (;;) {
                let inner = null;
                if (e?.shadowRoot) {
                    inner = e.shadowRoot.activeElement;
                } else if (e?.localName === 'iframe' || e?.localName === 'frame') {
                    try { inner = e.contentDocument?.activeElement; } catch { }
                }
                if (!inner || inner === inner.ownerDocument.body || inner === inner.ownerDocument.documentElement) {
                    break;
                }
                e = inner;
            }
            return !e || e === e.ownerDocument.body || e === e.ownerDocument.documentElement ? null : e;
        })()
        """;

    // Tells the focused element's tag, and where it is: from its nearest ancestor with an id, or from the top of its tree.
    private const string Whereabouts = """
        function () {
            const segments = [];
            let n = this;
            for (; n && n.nodeType === 1; n = n.parentElement) {
                if (n.id) {
                    segments.push('#' + n.id);
                    break;
                }
                if (n.localName === 'body' || n.localName === 'html') {
                    segments.push(n.localName);
                    break;
                }
                const same = n.parentElement ? [...n.parentElement.children].filter(c => c.localName === n.localName) : [n];
                segments.push(same.length > 1 ? `${n.localName}:nth-of-type(${same.indexOf(n) + 1})` : n.localName);
            }
            let within = '';
            const root = this.getRootNode();
            if (root.host) {
                within = `, in the shadow root of <${root.host.localName}>`;
            } else if (this.ownerDocument.defaultView?.frameElement) {
                within = ', in an iframe';
            }
            return { tag: this.localName, path: segments.reverse().join(' > '), within };
        }
        """;

    private static readonly Dictionary<string, (string Key, string Code, int Number, string? Text)> NamedKeys = new(StringComparer.Ordinal)
    {
        ["Enter"] = ("Enter", "Enter", 13, "\r"),
        ["Escape"] = ("Escape", "Escape", 27, null),
        ["Tab"] = ("Tab", "Tab", 9, null),
        ["Backspace"] = ("Backspace", "Backspace", 8, null),
        ["Delete"] = ("Delete", "Delete", 46, null),
        ["Space"] = (" ", "Space", 32, " "),
        ["PageUp"] = ("PageUp", "PageUp", 33, null),
        ["PageDown"] = ("PageDown", "PageDown", 34, null),
        ["End"] = ("End", "End", 35, null),
        ["Home"] = ("Home", "Home", 36, null),
        ["ArrowLeft"] = ("ArrowLeft", "ArrowLeft", 37, null),
        ["ArrowUp"] = ("ArrowUp", "ArrowUp", 38, null),
        ["ArrowRight"] = ("ArrowRight", "ArrowRight", 39, null),
        ["ArrowDown"] = ("ArrowDown", "ArrowDown", 40, null),
    };

    private static readonly (string Name, int Bit)[] Modifiers = [("Alt+", 1), ("Control+", 2), ("Meta+", 4), ("Shift+", 8)];

    private readonly Cdp _cdp;
    private readonly string _target;
    private readonly CancellationToken _token;
    private readonly List<string> _errors = [];
    private string? _session;
    private TaskCompletionSource? _loading;

    private BrowserTab(Cdp cdp, string target, CancellationToken token) => (_cdp, _target, _token) = (cdp, target, token);

    /// <summary>What the page has thrown and written to its console as errors: the first few, each cut short.</summary>
    public IReadOnlyList<string> Errors
    {
        get
        {
            lock (_errors)
            {
                return [.. _errors];
            }
        }
    }

    /// <summary>Whether the page last loaded has said it finished loading.</summary>
    public bool Loaded => Volatile.Read(ref _loading) is { Task.IsCompleted: true };

    internal static async Task<BrowserTab> OpenAsync(Cdp cdp, CancellationToken token)
    {
        var target = (await cdp.SendAsync("Target.createTarget", new JsonObject { ["url"] = "about:blank" }, null, token))?["targetId"]?.GetValue<string>()
            ?? throw new InvalidOperationException("The browser opened no tab.");
        var tab = new BrowserTab(cdp, target, token);
        cdp.Event += tab.Heard;
        try
        {
            tab._session = (await cdp.SendAsync("Target.attachToTarget", new JsonObject { ["targetId"] = target, ["flatten"] = true }, null, token))?["sessionId"]?.GetValue<string>()
                ?? throw new InvalidOperationException("The browser's tab could not be reached.");
            await tab.SendAsync("Page.enable");
            await tab.SendAsync("Runtime.enable");
            return tab;
        }
        catch
        {
            await tab.DisposeAsync();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        _cdp.Event -= Heard;
        try
        {
            await _cdp.SendAsync("Target.closeTarget", new JsonObject { ["targetId"] = _target }, null, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None);
        }
        catch (Exception e) when (e is InvalidOperationException or WebSocketException or TimeoutException or OperationCanceledException)
        {
            // The tab goes when the browser is stopped.
        }
    }

    /// <param name="reducedMotion">Whether the page is told that less motion is asked for. Null leaves it as the machine has it.</param>
    public async Task EmulateAsync(int width, int height, bool dark, bool? reducedMotion = null)
    {
        await SendAsync("Emulation.setDeviceMetricsOverride", new JsonObject
        {
            ["width"] = width, ["height"] = height, ["deviceScaleFactor"] = 1, ["mobile"] = false,
        });
        var features = new JsonArray(new JsonObject { ["name"] = "prefers-color-scheme", ["value"] = dark ? "dark" : "light" });
        if (reducedMotion is { } reduced)
        {
            features.Add((JsonNode)new JsonObject { ["name"] = "prefers-reduced-motion", ["value"] = reduced ? "reduce" : "no-preference" });
        }

        await SendAsync("Emulation.setEmulatedMedia", new JsonObject { ["features"] = features });
    }

    /// <summary>
    /// Goes to an address and waits, at most <paramref name="wait"/>, for the page to finish loading;
    /// <see cref="Loaded"/> says whether it has. Gives why the browser would not go there, or null.
    /// </summary>
    public async Task<string?> LoadAsync(string url, TimeSpan wait)
    {
        var loading = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Volatile.Write(ref _loading, loading);
        var went = await SendAsync("Page.navigate", new JsonObject { ["url"] = url });
        if (went?["errorText"]?.GetValue<string>() is { Length: > 0 } refused)
        {
            return refused;
        }

        // A move within the page loads nothing.
        if (went?["loaderId"] is null)
        {
            loading.TrySetResult();
        }

        await Task.WhenAny(loading.Task, Task.Delay(wait, _token));
        _token.ThrowIfCancellationRequested();
        return null;
    }

    /// <summary>The value of an expression of the page's, a promise being waited for.</summary>
    public Task<JsonNode?> EvaluateAsync(string expression) => EvaluateAsync(expression, _token);

    /// <summary>Waits until an expression of the page's is true. One that throws is not yet true.</summary>
    /// <param name="awaited">What is waited for, in words, for the failure to say.</param>
    public async Task WaitUntilAsync(string expression, string awaited, TimeSpan? within = null)
    {
        var limit = within ?? ConditionWait;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(_token);
        deadline.CancelAfter(limit);
        string? threw = null;
        try
        {
            while (true)
            {
                try
                {
                    var value = await EvaluateAsync($"(async () => !!(await ({expression}\n)))()", deadline.Token);
                    if (value?.GetValue<bool>() == true)
                    {
                        return;
                    }

                    threw = null;
                }
                catch (InvalidOperationException e)
                {
                    threw = e.Message;
                }

                await Task.Delay(20, deadline.Token);
            }
        }
        catch (OperationCanceledException) when (!_token.IsCancellationRequested)
        {
            throw new TimeoutException(
                $"Waited {limit.TotalSeconds.ToString("0.#", CultureInfo.InvariantCulture)} seconds for {awaited}, which did not come."
                + (threw is null ? "" : $" {threw}"));
        }
    }

    /// <summary>A picture of the window, as a PNG.</summary>
    public async Task<byte[]> PictureAsync()
    {
        var shot = (await SendAsync("Page.captureScreenshot", new JsonObject { ["format"] = "png" }))?["data"]?.GetValue<string>()
            ?? throw new InvalidOperationException("The browser gave no picture.");
        return Convert.FromBase64String(shot);
    }

    /// <summary>The one thing the target names, where it is in view with nothing over its middle.</summary>
    /// <exception cref="TargetRefusedException">There is no such thing, or more than one, or it cannot be pointed at.</exception>
    public async Task<PagePoint> FindAsync(PageTarget target)
    {
        var (found, others) = target.Css is { } css ? (await SelectedAsync(css), []) : await NamedAsync(target.Name!, target.Role);
        if (found.Count != 1)
        {
            throw found.Count == 0
                ? new TargetRefusedException(target, TargetRefusal.NoMatch, 0, others)
                : new TargetRefusedException(target, TargetRefusal.SeveralMatches, found.Count);
        }

        var element = (await SendAsync("DOM.resolveNode", found[0]))?["object"]?["objectId"]?.GetValue<string>()
            ?? throw new InvalidOperationException($"What was found by {target} could not be reached.");
        var aimed = (await SendAsync("Runtime.callFunctionOn", new JsonObject { ["objectId"] = element, ["functionDeclaration"] = Aim, ["returnByValue"] = true }))?["result"]?["value"]
            ?? throw new InvalidOperationException($"What was found by {target} could not be looked at.");
        if (aimed["hidden"] is not null)
        {
            throw new TargetRefusedException(target, TargetRefusal.NotInView, 1);
        }

        if (aimed["covered"]?.GetValue<string>() is { } covering)
        {
            throw new TargetRefusedException(target, TargetRefusal.Covered, 1, coveredBy: covering);
        }

        return new PagePoint(aimed["x"]!.GetValue<double>(), aimed["y"]!.GetValue<double>());
    }

    public async Task HoverAsync(PageTarget target) => await MoveAsync(await FindAsync(target));

    public async Task ClickAsync(PageTarget target)
    {
        var at = await FindAsync(target);
        await MoveAsync(at);
        await ButtonAsync("mousePressed", at);
        await ButtonAsync("mouseReleased", at);
    }

    /// <summary>Types, key by key, into the target, which is clicked first, or into what has the focus.</summary>
    public async Task TypeAsync(string text, PageTarget? into = null)
    {
        if (into is not null)
        {
            await ClickAsync(into);
        }

        foreach (var rune in text.ReplaceLineEndings("\n").EnumerateRunes())
        {
            var typed = rune.ToString();
            if (typed == "\n")
            {
                await PressAsync("Enter");
            }
            else
            {
                var (key, code, number, _) = Character(typed);
                await KeyAsync(key, code, number, typed, 0);
            }
        }
    }

    /// <summary>One key, such as <c>Enter</c>, <c>Shift+Tab</c>, <c>Control+K</c> or <c>/</c>, with what the browser does by it.</summary>
    public async Task PressAsync(string stroke)
    {
        var rest = stroke;
        var held = 0;
        while (Modifiers.FirstOrDefault(m => rest.Length > m.Name.Length && rest.StartsWith(m.Name, StringComparison.Ordinal)) is { Name: not null } modifier)
        {
            held |= modifier.Bit;
            rest = rest[modifier.Name.Length..];
        }

        if (!NamedKeys.TryGetValue(rest, out var pressed))
        {
            if (rest.EnumerateRunes().Count() != 1)
            {
                throw new InvalidOperationException($"\"{stroke}\" is not a key.");
            }

            // A letter is written small unless Shift is held, however the stroke writes it.
            pressed = Character(rest.Length == 1 && char.IsAsciiLetter(rest[0]) ? ((held & 8) != 0 ? rest.ToUpperInvariant() : rest.ToLowerInvariant()) : rest);
        }

        // With Alt, Control or Meta held, a key writes nothing.
        await KeyAsync(pressed.Key, pressed.Code, pressed.Number, (held & 7) != 0 ? null : pressed.Text, held);
    }

    /// <summary>
    /// What holds focus, as a person would find it: its role and accessible name as the browser's accessibility tree gives them,
    /// its tag, and where it is. Focus is followed into iframes of the page's own origin and open shadow roots.
    /// </summary>
    public async Task<string> FocusAsync()
    {
        var held = (await SendAsync("Runtime.evaluate", new JsonObject { ["expression"] = Focused, ["returnByValue"] = false }))?["result"];
        if (held?["objectId"]?.GetValue<string>() is not { } element)
        {
            return "nothing is focused: focus is on the page's body.";
        }

        var where = (await SendAsync("Runtime.callFunctionOn", new JsonObject { ["objectId"] = element, ["functionDeclaration"] = Whereabouts, ["returnByValue"] = true }))
            ?["result"]?["value"] ?? throw new InvalidOperationException("What holds focus could not be looked at.");
        string? role = null, name = null;
        try
        {
            var node = (await SendAsync("Accessibility.getPartialAXTree", new JsonObject { ["objectId"] = element, ["fetchRelatives"] = false }))?["nodes"]?[0];
            role = node?["role"]?["value"]?.ToString();
            name = node?["name"]?["value"]?.ToString();
        }
        catch (InvalidOperationException)
        {
            // The tag and place still say what it is.
        }

        var called = string.IsNullOrEmpty(name) ? "" : $" \"{name}\"";
        var its = string.IsNullOrEmpty(role) ? "an element" : role;
        return $"{its}{called} (<{where["tag"]}>, {where["path"]}{where["within"]}).";
    }

    /// <summary>Turns the wheel over the target, in pixels.</summary>
    public async Task WheelAsync(PageTarget target, double x, double y)
    {
        var at = await FindAsync(target);
        await MoveAsync(at);
        await SendAsync("Input.dispatchMouseEvent", new JsonObject { ["type"] = "mouseWheel", ["x"] = at.X, ["y"] = at.Y, ["deltaX"] = x, ["deltaY"] = y });
    }

    /// <summary>Presses on the target, moves that far in pixels, and lets go.</summary>
    public async Task DragAsync(PageTarget target, double x, double y)
    {
        var from = await FindAsync(target);
        await MoveAsync(from);
        await ButtonAsync("mousePressed", from);
        var to = from;
        for (var i = 1; i <= DragSteps; i++)
        {
            to = new PagePoint(from.X + x * i / DragSteps, from.Y + y * i / DragSteps);
            await MoveAsync(to, held: true);
        }

        await ButtonAsync("mouseReleased", to);
    }

    /// <summary>
    /// One touch event: <c>touchStart</c> and <c>touchMove</c> give every finger that is down, <c>touchEnd</c> those
    /// it lifts, or none for all, and <c>touchCancel</c> none.
    /// </summary>
    public Task TouchAsync(string type, params (int Finger, double X, double Y)[] fingers) => SendAsync("Input.dispatchTouchEvent", new JsonObject
    {
        ["type"] = type,
        ["touchPoints"] = new JsonArray([.. fingers.Select(f => (JsonNode)new JsonObject { ["id"] = f.Finger, ["x"] = f.X, ["y"] = f.Y })]),
    });

    private Task<JsonNode?> SendAsync(string method, JsonObject? parameters = null) => _cdp.SendAsync(method, parameters, _session, _token);

    private async Task<JsonNode?> EvaluateAsync(string expression, CancellationToken token)
    {
        var answer = await _cdp.SendAsync("Runtime.evaluate", new JsonObject { ["expression"] = expression, ["returnByValue"] = true, ["awaitPromise"] = true }, _session, token);
        if (answer?["exceptionDetails"] is { } thrown)
        {
            throw new InvalidOperationException($"The page's script failed: {thrown["exception"]?["description"] ?? thrown["exception"]?["value"] ?? thrown["text"]}");
        }

        return answer?["result"]?["value"];
    }

    /// <summary>What the selector matches, each as <c>DOM.resolveNode</c> takes it.</summary>
    private async Task<List<JsonObject>> SelectedAsync(string css)
    {
        var root = (await SendAsync("DOM.getDocument", new JsonObject { ["depth"] = 0 }))?["root"]?["nodeId"]?.GetValue<int>()
            ?? throw new InvalidOperationException("The browser gave no document.");
        var matched = await SendAsync("DOM.querySelectorAll", new JsonObject { ["nodeId"] = root, ["selector"] = css });
        return [.. (matched?["nodeIds"] as JsonArray ?? []).Select(id => new JsonObject { ["nodeId"] = id!.GetValue<int>() })];
    }

    /// <summary>What the browser's accessibility tree holds by that name, and, where it holds none, what it does hold.</summary>
    private async Task<(List<JsonObject> Found, IReadOnlyList<NamedThing> Others)> NamedAsync(string name, string? role)
    {
        var tree = (await SendAsync("Accessibility.getFullAXTree"))?["nodes"] as JsonArray
            ?? throw new InvalidOperationException("The browser gave no accessibility tree.");
        var things = new List<(NamedThing Thing, int Node)>();
        foreach (var node in tree)
        {
            if (node?["ignored"]?.GetValue<bool>() == true || node?["backendDOMNodeId"]?.GetValue<int>() is not { } id)
            {
                continue;
            }

            var its = node["role"]?["value"]?.ToString() ?? "";
            var called = node["name"]?["value"]?.ToString() ?? "";
            // Runs of text carry their words as a name, and the document its title; with no role asked, neither is a thing.
            if (called.Length > 0 && (role is null ? its is not ("StaticText" or "InlineTextBox" or "ListMarker" or "RootWebArea") : its == role))
            {
                things.Add((new NamedThing(its, called), id));
            }
        }

        var found = things.Where(t => t.Thing.Name == name).Select(t => t.Node).Distinct().Select(id => new JsonObject { ["backendNodeId"] = id }).ToList();
        return (found, found.Count == 0 ? [.. things.Select(t => t.Thing)] : []);
    }

    private Task MoveAsync(PagePoint at, bool held = false) => SendAsync("Input.dispatchMouseEvent", new JsonObject
    {
        ["type"] = "mouseMoved", ["x"] = at.X, ["y"] = at.Y, ["button"] = held ? "left" : "none", ["buttons"] = held ? 1 : 0,
    });

    private Task ButtonAsync(string type, PagePoint at) => SendAsync("Input.dispatchMouseEvent", new JsonObject
    {
        ["type"] = type, ["x"] = at.X, ["y"] = at.Y, ["button"] = "left", ["buttons"] = type == "mousePressed" ? 1 : 0, ["clickCount"] = 1,
    });

    private async Task KeyAsync(string key, string code, int number, string? text, int modifiers)
    {
        JsonObject Event(string type) => new()
        {
            ["type"] = type, ["key"] = key, ["code"] = code, ["windowsVirtualKeyCode"] = number, ["modifiers"] = modifiers,
        };

        // Only a key that writes is sent as "keyDown": by its text the browser presses a button and writes into a box.
        var down = Event(text is null ? "rawKeyDown" : "keyDown");
        if (text is not null)
        {
            down["text"] = text;
        }

        await SendAsync("Input.dispatchKeyEvent", down);
        await SendAsync("Input.dispatchKeyEvent", Event("keyUp"));
    }

    private static (string Key, string Code, int Number, string? Text) Character(string typed)
    {
        var first = typed[0];
        return first switch
        {
            _ when char.IsAsciiLetter(first) => (typed, $"Key{char.ToUpperInvariant(first)}", char.ToUpperInvariant(first), typed),
            _ when char.IsAsciiDigit(first) => (typed, $"Digit{first}", first, typed),
            ' ' => (typed, "Space", 32, typed),
            '/' => (typed, "Slash", 191, typed),
            _ => (typed, "", 0, typed),
        };
    }

    private void Heard(string method, string? from, JsonNode? given)
    {
        if (_session is null || from != _session)
        {
            return;
        }

        if (method == "Page.loadEventFired")
        {
            Volatile.Read(ref _loading)?.TrySetResult();
        }

        var said = method switch
        {
            "Runtime.exceptionThrown" => given?["exceptionDetails"]?["exception"]?["description"]?.GetValue<string>() ?? given?["exceptionDetails"]?["text"]?.GetValue<string>(),
            "Runtime.consoleAPICalled" when given?["type"]?.GetValue<string>() == "error" =>
                string.Join(' ', (given["args"] as JsonArray ?? []).Select(a => a?["value"]?.ToString() ?? a?["description"]?.ToString() ?? "")),
            _ => null,
        };
        lock (_errors)
        {
            if (!string.IsNullOrWhiteSpace(said) && _errors.Count < MostErrors)
            {
                _errors.Add(said.Length <= LongestError ? said : said[..LongestError]);
            }
        }
    }
}

/// <summary>The browser's debugging socket: commands answered by number, and what the browser says unasked.</summary>
internal sealed class Cdp : IAsyncDisposable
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

        // A send that is cancelled part way would break the socket for every later command.
        token.ThrowIfCancellationRequested();
        await _socket.SendAsync(Encoding.UTF8.GetBytes(message.ToJsonString()), WebSocketMessageType.Text, true, CancellationToken.None);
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
