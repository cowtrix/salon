using System.Globalization;
using System.Text.Json.Nodes;

namespace Salon.Engine.Tests.Scripts;

/// <summary>What the page object was told by <c>ViewSettled</c>.</summary>
internal sealed record ToldView(double X, double Y, double Width, double Height, double Zoom, bool ByWheel, int Passage);

/// <summary>
/// A page with a plane of 600 by 400 on it, marked up as the component marks it up, which <c>/plane.js</c> is started on.
/// <c>#spot</c> is a place on the plane off its middle, at 155, 105 from its corner.
/// </summary>
internal static class PlaneFixturePage
{
    public const double Width = 600;
    public const double Height = 400;

    /// <summary>Longer than the 150 ms a report is held back after a change.</summary>
    private const int Silence = 500;

    private const string Template = """
        <!doctype html><html><head><style>
          body { margin: 0; width: 3000px; height: 3000px }
          .plane { position: absolute; left: 100px; top: 50px; width: 600px; height: 400px; overflow: hidden; touch-action: none; user-select: none }
          .plane svg { display: block; width: 100%; height: 100% }
          #spot { position: absolute; left: 150px; top: 100px; width: 10px; height: 10px; background: #888 }
          .plane-key { position: absolute; left: 10px; bottom: 10px; width: 100px; height: 60px; overflow-y: auto; background: #ccc }
          .plane-key button { display: block; height: 20px }
          .plane-key div { height: 600px }
        </style></head><body>
          <div class="plane" tabindex="0">
            <svg><g class="plane-view" data-passage=""></g></svg>
            <div id="spot" role="button" aria-label="Spot"></div>
            <div class="plane-key"><button id="entry">Key</button><div></div></div>
          </div>
          <script type="module">
            import * as plane from '/plane.js';
            window.plane = plane;
            window.element = document.querySelector('.plane');
            window.told = [];
            const page = { invokeMethodAsync: (name, ...said) => { if (name === 'ViewSettled') told.push(said); return Promise.resolve(); } };
            localStorage.clear();
            /*before*/
            plane.start(element, page, { bounds: { x: 0, y: 0, width: 1200, height: 800 }, maxZoom: 2, grid: 100, key: 'trial-view', /*options*/ });
          </script>
        </body></html>
        """;

    /// <param name="options">Members of the options <c>start</c> is given, over the usual ones.</param>
    /// <param name="before">What the page does before the plane is started.</param>
    public static string With(string options = "", string before = "") =>
        Template.Replace("/*before*/", before).Replace("/*options*/", options);

    /// <summary>A page whose tab has kept this view, which the plane therefore starts on.</summary>
    public static string At(double x, double y, double zoom, string options = "") => With(options, Kept(x, y, zoom));

    /// <summary>For <c>before</c>: the tab has kept this view.</summary>
    public static string Kept(double x, double y, double zoom, string scene = "") =>
        FormattableString.Invariant($$"""sessionStorage.setItem('trial-view', JSON.stringify({ x: {{x}}, y: {{y}}, zoom: {{zoom}}, scene: '{{scene}}' }));""");

    /// <summary>
    /// For <c>before</c>: frames and the clock frames are timed by stand still. <c>frame(ms)</c> moves the clock on and runs
    /// the frames asked for, <c>finish()</c> runs frames until none is asked for, <c>queued</c> holds those asked for and
    /// <c>turns</c> counts the turns of the wheel the plane has heard.
    /// </summary>
    public const string HeldFrames = """
        let clock = 0, asked = 0;
        window.queued = new Map();
        performance.now = () => clock;
        window.requestAnimationFrame = run => { queued.set(++asked, run); return asked; };
        window.cancelAnimationFrame = id => { queued.delete(id); };
        window.frame = (ms = 16) => {
          clock += ms;
          const due = [...queued.values()];
          queued.clear();
          for (const run of due) run(clock);
        };
        window.finish = () => { for (let i = 0; queued.size && i < 100; i++) frame(); };
        window.turns = 0;
        addEventListener('wheel', () => turns++, { passive: true });
        """;

    /// <summary>For <c>before</c>: <c>seen</c> gathers each view the picture is put to, as x, y and zoom.</summary>
    public const string Recorded = """
        window.seen = [];
        const drawn = document.querySelector('.plane-view');
        new MutationObserver(() => {
          const m = new DOMMatrix(drawn.style.transform);
          seen.push([-m.e / m.a, -m.f / m.a, m.a]);
        }).observe(drawn, { attributes: true, attributeFilter: ['style'] });
        """;

    /// <summary>The views gathered by <see cref="Recorded"/>.</summary>
    public static async Task<List<(double X, double Y, double Zoom)>> SeenAsync(this BrowserTab tab) =>
        [.. (await tab.EvaluateAsync("seen"))!.AsArray().Select(v => (v![0]!.GetValue<double>(), v[1]!.GetValue<double>(), v[2]!.GetValue<double>()))];

    /// <summary>The picture is at this view, as nearly as the browser writes a transform.</summary>
    public static async Task AssertDrawnAsync(this BrowserTab tab, double x, double y, double zoom)
    {
        var at = (await tab.EvaluateAsync("(m => [-m.e / m.a, -m.f / m.a, m.a])(new DOMMatrix(element.querySelector('.plane-view').style.transform))"))!.AsArray();
        Assert.Equal(zoom, at[2]!.GetValue<double>(), 0.001);
        Assert.Equal(x, at[0]!.GetValue<double>(), 0.05);
        Assert.Equal(y, at[1]!.GetValue<double>(), 0.05);
    }

    /// <summary>What is in view after zooming from 300, 200 at 1 about the spot, 155, 105 from the plane's corner.</summary>
    public static void AssertZoomedAboutTheSpot(ToldView told, double zoom) => AssertView(told, 455 - 155 / zoom, 305 - 105 / zoom, zoom);

    /// <summary>
    /// Waits for the plane to have started and told of its first view twice, at once and again when its size is first
    /// observed. Gives what was told first, and forgets both.
    /// </summary>
    public static async Task<ToldView> StartedAsync(this BrowserTab tab)
    {
        await tab.WaitUntilAsync("window.told?.length >= 2", "the plane's first reports");
        var first = await tab.NextToldAsync();
        await tab.EvaluateAsync("told.length = 0");
        return first;
    }

    /// <summary>The earliest report not yet taken, waited for where there is none.</summary>
    public static async Task<ToldView> NextToldAsync(this BrowserTab tab)
    {
        await tab.WaitUntilAsync("told.length > 0", "a report of the view");
        var said = (await tab.EvaluateAsync("told.shift()"))!.AsArray();
        double Number(int i) => said[i]!.GetValue<double>();
        return new ToldView(Number(0), Number(1), Number(2), Number(3), Number(4), said[5]!.GetValue<bool>(), (int)Number(6));
    }

    public static async Task AssertNothingMoreToldAsync(this BrowserTab tab, int milliseconds = Silence)
    {
        await tab.PauseAsync(milliseconds);
        Assert.Equal("[]", await tab.TextAsync("JSON.stringify(told)"));
    }

    /// <summary>For a claim that nothing happens; anything else is waited for as a condition.</summary>
    public static Task PauseAsync(this BrowserTab tab, int milliseconds = Silence) =>
        tab.EvaluateAsync($"new Promise(done => setTimeout(done, {milliseconds}))");

    public static async Task<string> TextAsync(this BrowserTab tab, string expression) => (await tab.EvaluateAsync(expression))!.ToString();

    public static Task<string> TransformAsync(this BrowserTab tab) => tab.TextAsync("element.querySelector('.plane-view').style.transform");

    public static void AssertView(ToldView told, double x, double y, double zoom)
    {
        Assert.Equal(zoom, told.Zoom, 6);
        Assert.Equal(x, told.X, 6);
        Assert.Equal(y, told.Y, 6);
        Assert.Equal(Width / zoom, told.Width, 6);
        Assert.Equal(Height / zoom, told.Height, 6);
    }
}
