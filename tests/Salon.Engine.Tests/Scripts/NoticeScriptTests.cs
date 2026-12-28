namespace Salon.Engine.Tests.Scripts;

/// <summary>What <c>notices.js</c> and <c>worker.js</c> do in a browser whose notices, push and windows stand in for a phone's.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class NoticeScriptTests(ScriptFixture scripts)
{
    // "----____" is base64url for the bytes 251, 239, 190, 255, 255, 255.
    private const string Key = "----____";

    private const string Control = """
        <!doctype html><html><head></head><body>
          <div id="root"><button type="button">Turn on notices</button></div>
          <script>
            window.log = []; window.permission = 'default'; window.answer = 'granted'; window.kept = true; window.held = null;
            Object.defineProperty(window, 'Notification', { configurable: true, value: {
              get permission() { return permission; },
              requestPermission() { log.push('asked'); permission = answer; return Promise.resolve(answer); } } });
            window.made = key => ({
              options: { applicationServerKey: new Uint8Array(key).buffer },
              toJSON: () => ({ endpoint: 'https://push.example.net/e', keys: { p256dh: 'p', auth: 'a' } }),
              unsubscribe: async () => { log.push('unsubscribed'); held = null; return true; } });
            const registration = { pushManager: {
              getSubscription: async () => held,
              subscribe: async o => {
                log.push(`subscribe ${Array.from(o.applicationServerKey)} ${o.userVisibleOnly}`);
                return held = made(o.applicationServerKey);
              } } };
            Object.defineProperty(navigator, 'serviceWorker', { configurable: true, value: { ready: Promise.resolve(registration) } });
          </script>
          <script type="module">
            import * as notices from '/notices.js';
            const page = { invokeMethodAsync: async (name, ...args) => { log.push(`${name} ${args}`); return window.kept; } };
            window.go = () => notices.start(document.querySelector('#root'), '----____', page);
            window.ready = true;
          </script>
        </body></html>
        """;

    private const string Subscribed = "Subscribed https://push.example.net/e,p,a";

    private Task ControlAsync(string setup, Func<BrowserTab, Task> test) => scripts.RunAsync(Control, async tab =>
    {
        await tab.WaitUntilAsync("window.ready", "the script loaded");
        await tab.EvaluateAsync($"(async () => {{ {setup}; await go(); }})()");
        await test(tab);
    });

    private static Task LoggedAsync(BrowserTab tab, string entry) => tab.WaitUntilAsync($"log.includes('{entry}')", $"\"{entry}\"");

    private static async Task<string> LogAsync(BrowserTab tab) => (await tab.EvaluateAsync("log.join('; ')"))!.ToString();

    [Fact]
    public Task A_browser_without_push_is_said_to_have_none() => ControlAsync("delete window.PushManager", async tab =>
    {
        Assert.Equal("Shown unsupported", await LogAsync(tab));
    });

    [Fact]
    public Task Notices_the_phone_refused_are_shown_as_refused() => ControlAsync("permission = 'denied'", async tab =>
    {
        Assert.Equal("Shown denied", await LogAsync(tab));
    });

    [Fact]
    public Task A_press_asks_at_once_then_subscribes_with_the_servers_key() => ControlAsync("0", async tab =>
    {
        Assert.Equal("Shown ask", await LogAsync(tab));

        // A phone gives leave only where it is asked before anything is awaited.
        Assert.Equal("true", (await tab.EvaluateAsync("(document.querySelector('button').click(), String(log.includes('asked')))"))!.ToString());
        await LoggedAsync(tab, "Shown on");

        Assert.Equal($"Shown ask; asked; subscribe 251,239,190,255,255,255 true; {Subscribed}; Shown on", await LogAsync(tab));
    });

    [Fact]
    public Task A_subscription_the_server_does_not_keep_is_shown_as_failed() => ControlAsync("kept = false", async tab =>
    {
        await tab.EvaluateAsync("document.querySelector('button').click()");

        await LoggedAsync(tab, "Shown failed");
    });

    [Fact]
    public Task A_subscription_held_is_told_again_at_a_load_without_a_press() =>
        ControlAsync("permission = 'granted'; held = made([251, 239, 190, 255, 255, 255])", async tab =>
        {
            Assert.Equal($"{Subscribed}; Shown on", await LogAsync(tab));
        });

    [Fact]
    public Task A_subscription_made_with_another_key_is_replaced() => ControlAsync("permission = 'granted'; held = made([1, 2, 3])", async tab =>
    {
        Assert.Equal($"unsubscribed; subscribe 251,239,190,255,255,255 true; {Subscribed}; Shown on", await LogAsync(tab));
    });

    // The worker is run in a page, which stands for its global: its windows and its registration are stand-ins.
    private const string Worker = """
        <!doctype html><html><head></head><body>
          <script>
            window.log = []; window.open = [];
            window.clients = {
              matchAll: async () => open,
              openWindow: async url => { log.push(`opened ${url}`); },
              claim: async () => { } };
            window.registration = { showNotification: async (title, o) => { log.push(`shown ${title}|${o.body}|${o.data}`); } };
            window.client = () => ({ focus: async function () { log.push('focused'); return this; }, navigate: async url => { log.push(`steered ${url}`); } });
            window.send = (type, more) => { let done; dispatchEvent(Object.assign(new Event(type), more, { waitUntil: p => done = p })); return done; };
            window.press = data => send('notificationclick', { notification: { data, close() { } } });
          </script>
          <script src="/worker.js"></script>
        </body></html>
        """;

    private Task WorkerAsync(string run, Func<string, string> expected) => scripts.RunAsync(Worker, async tab =>
    {
        var origin = (await tab.EvaluateAsync("location.origin"))!.ToString();
        await tab.EvaluateAsync($"(async () => {{ {run}; }})()");

        Assert.Equal(expected(origin), (await tab.EvaluateAsync("log.join('; ')"))!.ToString());
    });

    [Fact]
    public Task A_push_is_shown_with_its_kind_its_line_and_where_it_leads() => WorkerAsync(
        "await send('push', { data: { json: () => ({ title: 'Gate', body: 'repo · Name', url: '/plane?at=x' }) } })",
        _ => "shown Gate|repo · Name|/plane?at=x");

    [Fact]
    public Task A_press_on_a_notice_uses_the_window_that_is_open() =>
        WorkerAsync("open = [client()]; await press('/plane?at=x')", origin => $"focused; steered {origin}/plane?at=x");

    [Fact]
    public Task A_press_on_a_notice_opens_a_window_where_none_is_open() =>
        WorkerAsync("await press('/plane?talk=x')", origin => $"opened {origin}/plane?talk=x");

    [Fact]
    public Task A_press_on_a_notice_does_not_leave_salon() =>
        WorkerAsync("await press('https://elsewhere.example/x')", origin => $"opened {origin}/");
}
